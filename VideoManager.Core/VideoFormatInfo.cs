namespace VideoManager.Core;

/// <summary>캡처 장치에서 실제로 선택된 입력 포맷.</summary>
public sealed record VideoFormatInfo(int Width, int Height, double FrameRate, string Subtype)
{
    public override string ToString() => $"{Width}x{Height} @ {FrameRate:0.##}fps ({Subtype})";
}

/// <summary>미리보기용으로 축소 변환된 한 프레임 (32bpp BGRA, top-down).</summary>
public sealed record PreviewFrame(byte[] Bgra, int Width, int Height)
{
    public int Stride => Width * 4;
}

/// <summary>녹화 스레드가 끝났을 때 전달되는 결과.</summary>
public sealed record RecorderStopped(string OutputPath, long FramesWritten, long FramesDropped, Exception? Error)
{
    public bool Succeeded => Error is null;
}
