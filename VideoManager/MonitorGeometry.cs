using System.Runtime.InteropServices;

namespace VideoManager;

/// <summary>
/// 모니터의 실제 물리 픽셀 영역을 Win32 에서 직접 읽는다.
/// </summary>
/// <remarks>
/// WinForms 의 <see cref="Screen.Bounds"/> 는 프로세스의 DPI 인식 모드에 따라 값이 달라진다.
/// 출력 창은 모니터를 픽셀 단위로 정확히 덮어야 하므로, 배율 보정이 끼어들지 않는
/// <c>EnumDisplayMonitors</c> / <c>GetMonitorInfo</c> 값을 기준으로 삼는다.
/// </remarks>
internal static class MonitorGeometry
{
    /// <summary>장치 이름(<c>\\.\DISPLAY2</c>)으로 모니터의 물리 영역을 찾는다.</summary>
    public static bool TryGetPhysicalBounds(string deviceName, out Rectangle bounds)
    {
        Rectangle found = Rectangle.Empty;
        bool ok = false;

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr _, ref RECT _, IntPtr _) =>
        {
            var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
            if (GetMonitorInfo(monitor, ref info) &&
                string.Equals(info.szDevice, deviceName, StringComparison.OrdinalIgnoreCase))
            {
                found = Rectangle.FromLTRB(info.rcMonitor.left, info.rcMonitor.top,
                                           info.rcMonitor.right, info.rcMonitor.bottom);
                ok = true;
                return false; // 찾았으니 멈춘다
            }
            return true;
        }, IntPtr.Zero);

        bounds = found;
        return ok;
    }

    /// <summary>창을 지정한 영역에 정확히 맞춘다. WinForms 의 좌표 보정을 우회한다.</summary>
    public static void SnapWindowTo(IntPtr handle, Rectangle bounds)
    {
        if (handle == IntPtr.Zero || bounds.Width <= 0 || bounds.Height <= 0) return;

        const uint SWP_NOZORDER = 0x0004;
        const uint SWP_NOACTIVATE = 0x0010;
        SetWindowPos(handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Width, bounds.Height,
            SWP_NOZORDER | SWP_NOACTIVATE);
    }

    /// <summary>창이 실제로 차지하고 있는 물리 영역. 진단용.</summary>
    public static Rectangle GetWindowBounds(IntPtr handle)
    {
        if (handle == IntPtr.Zero || !GetWindowRect(handle, out RECT r)) return Rectangle.Empty;
        return Rectangle.FromLTRB(r.left, r.top, r.right, r.bottom);
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, ref RECT rect, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFOEX info);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter,
        int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }
}
