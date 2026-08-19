using System.Runtime.InteropServices;

namespace VideoManager.Core.Interop;

/// <summary>
/// Media Foundation 쪽에서 실제로 쓰는 부분 — H.264 인코딩과 MP4 먹싱.
/// 캡처는 DirectShow 가 담당한다 (<see cref="DirectShowDevices"/>).
/// </summary>
internal static class MfCapture
{
    /// <summary>
    /// H.264 / MP4 싱크 라이터를 만들고, <paramref name="layout"/> 을 입력 타입으로 등록한다.
    /// 반환된 라이터는 아직 <c>BeginWriting</c> 전 상태다.
    /// </summary>
    public static (IMFSinkWriter Writer, int StreamIndex) CreateSinkWriter(string path, OutputLayout layout)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        VideoFormatInfo f = layout.Format;
        uint fpsNum = (uint)Math.Round(f.FrameRate * 1000);
        const uint fpsDen = 1000;

        MfApi.MFCreateAttributes(out IMFAttributes attrs, 2);
        IMFSinkWriter writer;
        try
        {
            attrs.SetUINT32(ref MfGuids.MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS, 1);
            attrs.SetUINT32(ref MfGuids.MF_SINK_WRITER_DISABLE_THROTTLING, 1);
            MfApi.MFCreateSinkWriterFromURL(path, IntPtr.Zero, attrs, out writer);
        }
        finally { Marshal.ReleaseComObject(attrs); }

        try
        {
            // --- 출력(인코딩) 타입: H.264 ---
            MfApi.MFCreateMediaType(out IMFMediaType outType);
            int streamIndex;
            try
            {
                outType.SetGUID(ref MfGuids.MF_MT_MAJOR_TYPE, ref MfGuids.MFMediaType_Video);
                outType.SetGUID(ref MfGuids.MF_MT_SUBTYPE, ref MfGuids.MFVideoFormat_H264);
                outType.SetUINT32(ref MfGuids.MF_MT_AVG_BITRATE, EstimateBitrate(f));
                outType.SetUINT64(ref MfGuids.MF_MT_FRAME_SIZE, MfApi.Pack2UInt32((uint)f.Width, (uint)f.Height));
                outType.SetUINT64(ref MfGuids.MF_MT_FRAME_RATE, MfApi.Pack2UInt32(fpsNum, fpsDen));
                outType.SetUINT64(ref MfGuids.MF_MT_PIXEL_ASPECT_RATIO, MfApi.Pack2UInt32(1, 1));
                outType.SetUINT32(ref MfGuids.MF_MT_INTERLACE_MODE, MfConst.MFVideoInterlace_Progressive);
                MfApi.Check(writer.AddStream(outType, out streamIndex), "H.264 출력 스트림 추가");
            }
            finally { Marshal.ReleaseComObject(outType); }

            // --- 입력 타입: 캡처가 내보내는 그대로. 색공간 변환은 인코더 앞단 MFT 가 맡는다. ---
            MfApi.MFCreateMediaType(out IMFMediaType inType);
            try
            {
                Guid sub = layout.Subtype;
                inType.SetGUID(ref MfGuids.MF_MT_MAJOR_TYPE, ref MfGuids.MFMediaType_Video);
                inType.SetGUID(ref MfGuids.MF_MT_SUBTYPE, ref sub);
                inType.SetUINT64(ref MfGuids.MF_MT_FRAME_SIZE, MfApi.Pack2UInt32((uint)f.Width, (uint)f.Height));
                inType.SetUINT64(ref MfGuids.MF_MT_FRAME_RATE, MfApi.Pack2UInt32(fpsNum, fpsDen));
                inType.SetUINT64(ref MfGuids.MF_MT_PIXEL_ASPECT_RATIO, MfApi.Pack2UInt32(1, 1));
                inType.SetUINT32(ref MfGuids.MF_MT_INTERLACE_MODE, MfConst.MFVideoInterlace_Progressive);
                inType.SetUINT32(ref MfGuids.MF_MT_ALL_SAMPLES_INDEPENDENT, 1);
                inType.SetUINT32(ref MfGuids.MF_MT_DEFAULT_STRIDE, layout.Stride);
                MfApi.Check(writer.SetInputMediaType(streamIndex, inType, null), "인코더 입력 타입 설정");
            }
            finally { Marshal.ReleaseComObject(inType); }

            return (writer, streamIndex);
        }
        catch
        {
            Marshal.ReleaseComObject(writer);
            throw;
        }
    }

    /// <summary>해상도·프레임레이트에 비례한 평균 비트레이트 (1080p60 ≈ 12Mbps).</summary>
    public static int EstimateBitrate(VideoFormatInfo f)
    {
        double bits = f.Width * (double)f.Height * f.FrameRate * 0.10;
        return (int)Math.Clamp(bits, 2_000_000, 60_000_000);
    }

    /// <summary>실패한 단계를 알 수 있도록 예외 메시지에 단계 이름을 붙인다.</summary>
    public static T Step<T>(string what, Func<T> action)
    {
        try { return action(); }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"[{what}] {ex.Message}", ex);
        }
    }

    public static void Step(string what, Action action) => Step<object?>(what, () => { action(); return null; });
}
