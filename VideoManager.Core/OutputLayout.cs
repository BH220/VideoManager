namespace VideoManager.Core;

/// <summary>
/// 소스 리더가 내보내는 버퍼의 실제 메모리 배치. 인코더 입력 타입과 미리보기 변환이
/// 같은 값을 공유해야 하므로 한 곳에 모아 둔다.
/// </summary>
/// <param name="Format">해상도 / 프레임레이트 / 서브타입 이름.</param>
/// <param name="Subtype">Media Foundation 서브타입 GUID.</param>
/// <param name="Stride">줄 간격. RGB 계열은 음수(bottom-up)일 수 있다.</param>
internal sealed record OutputLayout(VideoFormatInfo Format, Guid Subtype, int Stride);
