using System.Runtime.InteropServices;
using VideoManager.Core.Interop;

namespace VideoManager.Core;

/// <summary>
/// 영상 파일에서 특정 위치의 한 프레임을 뽑아 미리보기용 축소 이미지로 돌려준다.
/// </summary>
/// <remarks>
/// Media Engine 은 HWND 재생 모드에서 프레임을 넘겨주지 않으므로, 미리보기는 같은 파일을
/// 별도의 <c>IMFSourceReader</c> 로 열어 현재 재생 위치의 프레임을 하나 디코딩해서 만든다.
/// 1초에 한 번만 호출되는 경로라 비용은 무시할 수 있다.
/// </remarks>
public sealed class VideoThumbnailReader : IDisposable
{
    private const int Stream = MfConst.MF_SOURCE_READER_FIRST_VIDEO_STREAM;
    private static readonly Guid Rgb32 = new("00000016-0000-0010-8000-00aa00389b71");
    private const int VT_I8 = 20;

    private readonly object _gate = new();
    private IMFSourceReader? _reader;
    private OutputLayout? _layout;
    private bool _disposed;

    private VideoThumbnailReader(IMFSourceReader reader, OutputLayout layout)
    {
        _reader = reader;
        _layout = layout;
    }

    /// <summary>실제로 디코딩되는 프레임 크기와 형식.</summary>
    public VideoFormatInfo? Format => _layout?.Format;

    /// <summary>
    /// 파일을 열어 리더를 준비한다. 반드시 MTA 스레드(예: <c>Task.Run</c>)에서 호출한다.
    /// 열 수 없으면 <c>null</c> 을 돌려준다 (미리보기는 부가 기능이므로 예외로 막지 않는다).
    /// </summary>
    public static VideoThumbnailReader? TryOpen(string filePath)
    {
        if (!File.Exists(filePath)) return null;

        try
        {
            MediaFoundationRuntime.EnsureStarted();

            MfApi.MFCreateAttributes(out IMFAttributes attrs, 1);
            IMFSourceReader reader;
            try
            {
                // 디코더와 색공간 변환기를 리더가 알아서 끼우게 한다.
                attrs.SetUINT32(ref MfGuids.MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING, 1);
                MfApi.MFCreateSourceReaderFromURL(filePath, attrs, out reader);
            }
            finally { Marshal.ReleaseComObject(attrs); }

            try
            {
                reader.SetStreamSelection(MfConst.MF_SOURCE_READER_ALL_STREAMS, 0);
                MfApi.Check(reader.SetStreamSelection(Stream, 1), "비디오 스트림 선택");

                // 미리보기 변환이 가장 단순한 RGB32 로 받는다.
                // 원본 크기 그대로 받으면 1080p 프레임을 매초 변환·복사하게 되어
                // 재생 엔진과 하드웨어 디코더를 다투게 된다. 축소된 크기를 요청해 비용을 줄인다.
                (int reqW, int reqH) = RequestedPreviewSize(reader);

                MfApi.MFCreateMediaType(out IMFMediaType target);
                try
                {
                    Guid sub = Rgb32;
                    target.SetGUID(ref MfGuids.MF_MT_MAJOR_TYPE, ref MfGuids.MFMediaType_Video);
                    target.SetGUID(ref MfGuids.MF_MT_SUBTYPE, ref sub);
                    if (reqW > 0 && reqH > 0)
                        target.SetUINT64(ref MfGuids.MF_MT_FRAME_SIZE, MfApi.Pack2UInt32((uint)reqW, (uint)reqH));

                    int hr = reader.SetCurrentMediaType(Stream, IntPtr.Zero, target);
                    if (hr < 0 && reqW > 0)
                    {
                        // 축소 크기를 거부하는 경우가 있다. 크기 지정 없이 다시 시도한다.
                        target.DeleteItem(ref MfGuids.MF_MT_FRAME_SIZE);
                        hr = reader.SetCurrentMediaType(Stream, IntPtr.Zero, target);
                    }
                    MfApi.Check(hr, "RGB32 출력 설정");
                }
                finally { Marshal.ReleaseComObject(target); }

                OutputLayout layout = ReadLayout(reader);
                return new VideoThumbnailReader(reader, layout);
            }
            catch
            {
                Marshal.ReleaseComObject(reader);
                throw;
            }
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// <paramref name="position"/> 근처의 프레임 하나를 축소해서 돌려준다.
    /// 실패하면 <c>null</c>. MTA 스레드에서 호출한다.
    /// </summary>
    public PreviewFrame? TryGetFrameAt(TimeSpan position)
    {
        lock (_gate)
        {
            if (_disposed || _reader is null || _layout is null) return null;

            try
            {
                Seek(_reader, position);

                // 탐색 직후 몇 프레임은 비어 올 수 있어 몇 번 더 읽어 본다.
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    int hr = _reader.ReadSample(Stream, 0, out _, out int flags, out _, out IMFSample? sample);
                    if (hr < 0) return null;
                    if ((flags & MfConst.MF_SOURCE_READERF_ENDOFSTREAM) != 0) return null;

                    if (sample is null) continue;
                    try
                    {
                        return ConvertSample(sample, _layout);
                    }
                    finally { Marshal.ReleaseComObject(sample); }
                }
            }
            catch
            {
                // 미리보기 실패는 조용히 넘긴다.
            }
            return null;
        }
    }

    private static PreviewFrame? ConvertSample(IMFSample sample, OutputLayout layout)
    {
        if (sample.ConvertToContiguousBuffer(out IMFMediaBuffer buffer) < 0) return null;
        try
        {
            if (buffer.Lock(out IntPtr data, out _, out int length) < 0) return null;
            try { return PreviewConverter.Convert(layout, data, length); }
            finally { buffer.Unlock(); }
        }
        finally { Marshal.ReleaseComObject(buffer); }
    }

    /// <summary>100ns 단위 위치로 탐색한다. PROPVARIANT(VT_I8) 를 직접 만들어 넘긴다.</summary>
    private static void Seek(IMFSourceReader reader, TimeSpan position)
    {
        // PROPVARIANT: vt(2) + 예약 3x2 = 8바이트 헤더, 그다음 8바이트 정렬된 값.
        // x64 에서 넉넉하게 24바이트를 0으로 채워 쓴다.
        IntPtr pv = Marshal.AllocCoTaskMem(24);
        try
        {
            for (int i = 0; i < 24; i++) Marshal.WriteByte(pv, i, 0);
            Marshal.WriteInt16(pv, 0, VT_I8);
            Marshal.WriteInt64(pv, 8, Math.Max(0, position.Ticks));

            Guid timeFormat = Guid.Empty; // GUID_NULL = 100ns 단위
            reader.SetCurrentPosition(ref timeFormat, pv);
        }
        finally { Marshal.FreeCoTaskMem(pv); }
    }

    /// <summary>
    /// 미리보기로 요청할 크기. 원본 종횡비를 유지하면서 가로 640 이하로 줄인다.
    /// 원본 크기를 읽지 못하면 (0,0) 을 돌려 크기 지정을 생략한다.
    /// </summary>
    private static (int Width, int Height) RequestedPreviewSize(IMFSourceReader reader)
    {
        const int maxWidth = 640;

        if (reader.GetNativeMediaType(Stream, 0, out IMFMediaType? native) < 0 || native is null) return (0, 0);
        try
        {
            if (native.GetUINT64(ref MfGuids.MF_MT_FRAME_SIZE, out long size) < 0) return (0, 0);
            MfApi.Unpack2UInt32(size, out uint w, out uint h);
            if (w == 0 || h == 0) return (0, 0);
            if (w <= maxWidth) return ((int)w, (int)h);

            // 2로 나눠떨어지게 맞춘다. 홀수 크기를 거부하는 변환기가 있다.
            int outW = maxWidth;
            int outH = (int)Math.Round(h * (maxWidth / (double)w));
            return (outW & ~1, Math.Max(2, outH & ~1));
        }
        finally { Marshal.ReleaseComObject(native); }
    }

    private static OutputLayout ReadLayout(IMFSourceReader reader)
    {
        MfApi.Check(reader.GetCurrentMediaType(Stream, out IMFMediaType? current), "현재 출력 타입 조회");
        try
        {
            if (current!.GetUINT64(ref MfGuids.MF_MT_FRAME_SIZE, out long size) < 0)
                throw new InvalidOperationException("프레임 크기를 읽을 수 없습니다.");
            MfApi.Unpack2UInt32(size, out uint w, out uint h);

            double fps = 0;
            if (current.GetUINT64(ref MfGuids.MF_MT_FRAME_RATE, out long rate) >= 0)
            {
                MfApi.Unpack2UInt32(rate, out uint num, out uint den);
                if (den > 0) fps = num / (double)den;
            }

            current.GetGUID(ref MfGuids.MF_MT_SUBTYPE, out Guid subtype);
            int stride = current.GetUINT32(ref MfGuids.MF_MT_DEFAULT_STRIDE, out int s) >= 0 && s != 0
                ? s
                : (int)w * 4;

            return new OutputLayout(
                new VideoFormatInfo((int)w, (int)h, fps, MfGuids.DescribeSubtype(subtype)), subtype, stride);
        }
        finally { Marshal.ReleaseComObject(current!); }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            if (_reader is not null)
            {
                try { Marshal.ReleaseComObject(_reader); } catch { /* 무시 */ }
                _reader = null;
            }
            _layout = null;
        }
    }
}
