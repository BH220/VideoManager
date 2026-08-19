using System.Runtime.InteropServices;
using VideoManager.Core.Interop;

namespace VideoManager.Core;

/// <summary>
/// 장치가 실제로 무엇을 제공하는지, 이 PC 에서 인코딩이 되는지 들여다본다.
/// 현장에서 "왜 60fps 가 안 되냐", "왜 이 카드가 안 열리냐" 를 확인할 때 쓴다.
/// MTA 스레드에서 호출한다.
/// </summary>
public static class CaptureDeviceInspector
{
    /// <summary>그래프 구성에 필요한 COM 컴포넌트가 등록되어 있는지.</summary>
    public static string CheckComponents() => DirectShowDevices.CheckComponents();

    /// <summary>장치가 제공하는 캡처 포맷 전체.</summary>
    public static List<CaptureFormat> ListFormats(CaptureDevice device) => DirectShowDevices.ListFormats(device);

    /// <summary>장치가 열리는지, 몇 개의 포맷을 주는지 요약한다.</summary>
    public static string Probe(CaptureDevice device)
    {
        var lines = new List<string> { $"장치: {device.DisplayName}" };
        try
        {
            List<CaptureFormat> formats = DirectShowDevices.ListFormats(device);
            lines.Add($"  열기: OK, 포맷 {formats.Count}개");

            foreach (var group in formats.GroupBy(f => f.Subtype).OrderBy(g => g.Key))
            {
                var top = group.OrderByDescending(f => f.PixelCount)
                               .ThenByDescending(f => f.FrameRate)
                               .Take(4);
                lines.Add($"    {group.Key,-6}({group.Count(),3}): " +
                          string.Join(", ", top.Select(f => $"{f.Width}x{f.Height}@{f.FrameRate:0.##}")));
            }

            CaptureFormat? pick = DirectShowDevices.PickDefaultFormat(formats);
            lines.Add($"  기본 선택: {pick?.ToString() ?? "없음"}");
        }
        catch (Exception ex)
        {
            lines.Add($"  열기: 실패 — {ex.Message}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// 캡처 장치 없이 H.264 인코더와 MP4 먹서만 시험한다. 합성 NV12 프레임을 넣어
    /// 재생 가능한 파일이 나오는지 본다. "이 PC 에서 인코딩 자체가 되는가" 를 가르는 진단이다.
    /// </summary>
    public static string SelfTestEncoder(string outputPath, int width = 1920, int height = 1080,
                                         int fps = 60, int frameCount = 60)
    {
        MediaFoundationRuntime.EnsureStarted();

        var layout = new OutputLayout(
            new VideoFormatInfo(width, height, fps, "NV12"), MfGuids.MFVideoFormat_NV12, width);

        (IMFSinkWriter writer, int streamIndex) = MfCapture.CreateSinkWriter(outputPath, layout);
        try
        {
            MfApi.Check(writer.BeginWriting(), "BeginWriting");

            int ySize = width * height;
            int bufferSize = ySize * 3 / 2;          // NV12 = Y 평면 + 절반 크기 UV 평면
            long frameDuration = 10_000_000L / fps;  // 100ns 단위

            for (int i = 0; i < frameCount; i++)
            {
                MfApi.MFCreateMemoryBuffer(bufferSize, out IMFMediaBuffer buffer);
                try
                {
                    MfApi.Check(buffer.Lock(out IntPtr data, out _, out _), "버퍼 Lock");
                    try { WriteTestPattern(data, width, height, ySize, i); }
                    finally { buffer.Unlock(); }
                    MfApi.Check(buffer.SetCurrentLength(bufferSize), "버퍼 길이 설정");

                    MfApi.MFCreateSample(out IMFSample sample);
                    try
                    {
                        MfApi.Check(sample.AddBuffer(buffer), "샘플에 버퍼 추가");
                        MfApi.Check(sample.SetSampleTime(i * frameDuration), "샘플 시각 설정");
                        MfApi.Check(sample.SetSampleDuration(frameDuration), "샘플 길이 설정");
                        MfApi.Check(writer.WriteSample(streamIndex, sample), $"프레임 {i} 기록");
                    }
                    finally { Marshal.ReleaseComObject(sample); }
                }
                finally { Marshal.ReleaseComObject(buffer); }
            }

            MfApi.Check(writer.FinalizeWriting(), "FinalizeWriting");
        }
        finally { Marshal.ReleaseComObject(writer); }

        var info = new FileInfo(outputPath);
        return $"인코더 자체 진단: {width}x{height}@{fps} NV12 {frameCount}프레임 → " +
               $"{info.Name} {(info.Exists ? $"{info.Length:N0} bytes" : "파일 없음")}";
    }

    /// <summary>프레임마다 밝기가 변하는 세로 그라데이션. 인코더가 실제로 데이터를 소비하는지 확인용.</summary>
    private static unsafe void WriteTestPattern(IntPtr data, int width, int height, int ySize, int frameIndex)
    {
        byte* p = (byte*)data;

        for (int y = 0; y < height; y++)
        {
            byte luma = (byte)(16 + ((y * 219 / Math.Max(1, height - 1)) + frameIndex * 3) % 220);
            byte* row = p + (long)y * width;
            for (int x = 0; x < width; x++) row[x] = luma;
        }

        // UV 평면은 무채색(128)으로 채운다.
        byte* uv = p + ySize;
        for (int i = 0; i < ySize / 2; i++) uv[i] = 128;
    }
}
