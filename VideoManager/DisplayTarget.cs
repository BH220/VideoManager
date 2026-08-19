using System.Runtime.InteropServices;

namespace VideoManager;

/// <summary>
/// 영상을 출력할 수 있는 디스플레이 하나.
/// </summary>
/// <param name="Index">사람이 읽는 번호 (1부터). 주 디스플레이가 1번이 되도록 정렬한다.</param>
/// <param name="DeviceName"><c>\\.\DISPLAY2</c> 같은 장치 이름.</param>
/// <param name="Bounds">가상 데스크톱 좌표계에서의 영역.</param>
/// <param name="IsPrimary">주 디스플레이인지.</param>
/// <param name="AdapterName">이 화면을 구동하는 어댑터 이름. USB 그래픽(DisplayLink 등) 판별에 쓴다.</param>
/// <param name="MonitorName">모니터 자체의 이름.</param>
/// <param name="ScalePercent">Windows 표시 배율(%). 화면마다 다르면 출력이 찌그러지는 원인이 된다.</param>
public sealed record DisplayTarget(
    int Index,
    string DeviceName,
    Rectangle Bounds,
    bool IsPrimary,
    string AdapterName,
    string MonitorName,
    int ScalePercent)
{
    /// <summary>USB 그래픽 어댑터로 보이는지. 이 경로는 영상 재생 성능이 크게 떨어진다.</summary>
    public bool LooksLikeUsbGraphics =>
        AdapterName.Contains("DisplayLink", StringComparison.OrdinalIgnoreCase) ||
        AdapterName.Contains("USB", StringComparison.OrdinalIgnoreCase);

    /// <summary>콤보박스에 표시할 문자열.</summary>
    public override string ToString()
    {
        string role = IsPrimary ? " (주 디스플레이)" : "";
        string usb = LooksLikeUsbGraphics ? " [USB 그래픽]" : "";
        // 배율은 100% 여도 항상 보여 준다. 값이 안 보이면 확인이 안 된 것과 구분되지 않는다.
        return $"{Index}번 · {Bounds.Width}x{Bounds.Height} · 배율 {ScalePercent}%{role} — {MonitorName}{usb}";
    }
}

public static class DisplayEnumerator
{
    /// <summary>
    /// 현재 Windows 가 인식하는 디스플레이를 모두 돌려준다. 주 디스플레이가 1번이고,
    /// 나머지는 화면 좌표 왼쪽부터 번호가 붙는다.
    /// </summary>
    /// <remarks>
    /// 동시에 몇 대까지 쓸 수 있는지는 노트북의 GPU·드라이버·허브가 정하는 값이라
    /// 프로그램이 늘릴 수 없다. 여기서는 "지금 실제로 붙어 있어 쓸 수 있는" 화면을 보고한다.
    /// </remarks>
    public static List<DisplayTarget> Enumerate()
    {
        Dictionary<string, string> adapters = ReadAdapterNames();

        // 주 디스플레이 먼저, 그다음 왼쪽에서 오른쪽으로.
        List<Screen> ordered = Screen.AllScreens
            .OrderByDescending(s => s.Primary)
            .ThenBy(s => s.Bounds.X)
            .ThenBy(s => s.Bounds.Y)
            .ToList();

        var result = new List<DisplayTarget>(ordered.Count);
        for (int i = 0; i < ordered.Count; i++)
        {
            Screen s = ordered[i];
            adapters.TryGetValue(s.DeviceName, out string? adapter);

            // 배율 보정이 끼어들지 않은 물리 픽셀을 쓴다. WinForms 값은 폴백으로만.
            Rectangle bounds = MonitorGeometry.TryGetPhysicalBounds(s.DeviceName, out Rectangle physical)
                ? physical
                : s.Bounds;

            result.Add(new DisplayTarget(
                Index: i + 1,
                DeviceName: s.DeviceName,
                Bounds: bounds,
                IsPrimary: s.Primary,
                AdapterName: adapter ?? "알 수 없음",
                MonitorName: ReadMonitorName(s.DeviceName) ?? "모니터",
                ScalePercent: ReadScalePercent(bounds)));
        }
        return result;
    }

    /// <summary>장치 이름이 가리키는 화면을 다시 찾는다. 구성이 바뀌었으면 <c>null</c>.</summary>
    public static Screen? FindScreen(string deviceName) =>
        Screen.AllScreens.FirstOrDefault(s => s.DeviceName == deviceName);

    private static Dictionary<string, string> ReadAdapterNames()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (uint i = 0; ; i++)
        {
            var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
            if (!EnumDisplayDevices(null, i, ref dd, 0)) break;
            map[dd.DeviceName] = dd.DeviceString;
        }
        return map;
    }

    /// <summary>이 화면의 Windows 표시 배율(%). 읽지 못하면 100 으로 본다.</summary>
    private static int ReadScalePercent(Rectangle bounds)
    {
        const uint MONITOR_DEFAULTTONEAREST = 2;
        const int MDT_EFFECTIVE_DPI = 0;

        var point = new POINT { X = bounds.Left + 10, Y = bounds.Top + 10 };
        IntPtr monitor = MonitorFromPoint(point, MONITOR_DEFAULTTONEAREST);
        if (monitor == IntPtr.Zero) return 100;

        return GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out uint dpiX, out _) >= 0 && dpiX > 0
            ? (int)Math.Round(dpiX * 100.0 / 96.0)
            : 100;
    }

    private static string? ReadMonitorName(string adapterDeviceName)
    {
        var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        return EnumDisplayDevices(adapterDeviceName, 0, ref dd, 0) ? dd.DeviceString : null;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? device, uint devNum,
        ref DISPLAY_DEVICE displayDevice, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT point, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }
}
