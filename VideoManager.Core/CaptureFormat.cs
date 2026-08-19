namespace VideoManager.Core;

/// <summary>
/// 캡처 장치가 제공하는 하나의 입력 포맷.
/// </summary>
/// <param name="Index">
/// <c>IAMStreamConfig.GetStreamCaps</c> 의 인덱스. 녹화 시작 시 이 인덱스로 포맷을 다시 가져와
/// 그대로 적용한다. 같은 장치에서 인덱스는 안정적이다.
/// </param>
public sealed record CaptureFormat(int Index, int Width, int Height, double FrameRate, string Subtype)
{
    public long PixelCount => (long)Width * Height;

    /// <summary>인코더에 그대로 넣을 수 있는(변환 불필요) 포맷인지.</summary>
    public bool IsPreferredForEncoding => Subtype == "NV12";

    /// <summary>미리보기 화면으로 그릴 수 있는 포맷인지. P010 같은 10비트는 지원하지 않는다.</summary>
    public bool CanPreview => Subtype is "NV12" or "YUY2" or "RGB24" or "RGB32";

    public override string ToString() => $"{Width}x{Height} @ {FrameRate:0.##}fps ({Subtype})";
}
