namespace VideoManager.Core;

/// <summary>
/// 시스템에 붙어 있는 비디오 캡처 입력 하나. 캡처카드가 입력 2개를 제공하면
/// 보통 서로 다른 <see cref="SymbolicLink"/> 를 가진 항목 2개로 열거된다.
/// </summary>
/// <param name="Name">장치 표시 이름.</param>
/// <param name="SymbolicLink">장치를 다시 열 때 쓰는 고유 키 (DirectShow 의 DevicePath).</param>
public sealed record CaptureDevice(string Name, string SymbolicLink)
{
    /// <summary>같은 이름의 장치가 여러 개일 때 구분되도록 만든 콤보박스 표시용 문자열.</summary>
    public string DisplayName { get; init; } = Name;

    /// <summary>
    /// 같은 물리 캡처카드에서 나온 입력인지 구분하는 키. 장치 경로 앞부분을 쓴다.
    /// 예: <c>\\?\pci#ven_1461&amp;dev_0054&amp;...</c> 가 같으면 같은 카드의 입력이다.
    /// </summary>
    public string HardwareKey => ExtractHardwareKey(SymbolicLink);

    public override string ToString() => DisplayName;

    private static string ExtractHardwareKey(string link)
    {
        // \\?\pci#ven_1461&dev_0054&subsys_57301461&rev_00#<인스턴스>#{클래스}\{인터페이스}
        // → 앞의 두 토큰까지가 물리 장치를 가리킨다. 인스턴스 부분은 입력마다 다르다.
        string[] parts = link.Split('#');
        return parts.Length >= 2 ? $"{parts[0]}#{parts[1]}" : link;
    }
}

public static class CaptureDeviceEnumerator
{
    /// <summary>
    /// 비디오 캡처 장치를 모두 열거한다. 반드시 MTA 스레드(예: <c>Task.Run</c>)에서 호출한다.
    /// </summary>
    /// <remarks>
    /// 열거는 DirectShow 로 한다. 대상 캡처카드(AVerMedia GC573)가 Media Foundation 으로는
    /// 열리지 않고, DirectShow 쪽이 더 많은 장치를 보여 주기 때문이다.
    /// </remarks>
    public static List<CaptureDevice> Enumerate() => DisambiguateNames(DirectShowDevices.Enumerate());

    /// <summary>
    /// 채널 1/2 의 기본 선택을 제안한다. 같은 물리 카드에서 나온 입력 2개를 우선하며,
    /// 그런 짝이 없으면 열거 순서상 앞의 두 개를 쓴다. 후보가 2개 미만이면 <c>null</c>.
    /// </summary>
    /// <remarks>
    /// 가상 카메라 같은 무관한 장치가 목록에 섞여 있어 단순히 앞의 두 개를 고르면
    /// 엉뚱한 조합이 된다.
    /// </remarks>
    public static (CaptureDevice First, CaptureDevice Second)? SuggestChannelPair(IReadOnlyList<CaptureDevice> devices)
    {
        var sameCard = devices
            .GroupBy(d => d.HardwareKey)
            .FirstOrDefault(g => g.Count() >= 2);

        if (sameCard is not null)
        {
            // "... 1", "... 2" 처럼 이름에 순번이 들어가므로 이름순이 곧 입력 순서다.
            var ordered = sameCard.OrderBy(d => d.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
            return (ordered[0], ordered[1]);
        }

        return devices.Count >= 2 ? (devices[0], devices[1]) : null;
    }

    /// <summary>입력 2채널 카드는 이름이 같게 나오는 경우가 있어 "#1 / #2" 를 붙여 구분한다.</summary>
    private static List<CaptureDevice> DisambiguateNames(List<CaptureDevice> devices)
    {
        var renamed = new Dictionary<string, CaptureDevice>();
        foreach (var group in devices.GroupBy(d => d.Name))
        {
            var items = group.ToList();
            for (int i = 0; i < items.Count; i++)
            {
                CaptureDevice d = items[i];
                renamed[d.SymbolicLink] = items.Count == 1
                    ? d
                    : d with { DisplayName = $"{d.Name} #{i + 1}" };
            }
        }

        // 원래 열거 순서를 유지한다.
        return devices.Select(d => renamed[d.SymbolicLink]).ToList();
    }
}
