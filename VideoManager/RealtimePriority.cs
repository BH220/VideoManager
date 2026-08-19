using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;

namespace VideoManager;

/// <summary>
/// 이 프로그램은 영상 재생·녹화가 끊기면 안 되므로, 프로세스를 실시간에 가까운 조건으로 올린다.
/// </summary>
/// <remarks>
/// 노트북에서 특히 중요한 항목들이다.
/// <list type="bullet">
/// <item>프로세스 우선순위 — 다른 작업에 CPU 를 양보하지 않게 한다.</item>
/// <item>전원 제한 해제 — Windows 가 앱을 효율(E) 코어로 내리거나 클럭을 낮추는 것을 막는다.
///       노트북 끊김의 흔한 원인이다.</item>
/// <item>MMCSS 등록 — 멀티미디어 스케줄러가 재생 스레드에 CPU 를 보장해 준다.</item>
/// <item>타이머 해상도 1ms — 타이머 기반 처리의 지터를 줄인다.</item>
/// <item>GC 지연 모드 — 재생 중 GC 로 인한 멈춤을 줄인다.</item>
/// </list>
/// </remarks>
public static class RealtimePriority
{
    private static IntPtr _mmcssHandle = IntPtr.Zero;
    private static bool _timerPeriodRaised;

    /// <summary>
    /// 적용 결과를 사람이 읽을 수 있게 돌려준다 (진단 표시용).
    /// </summary>
    public static string Apply()
    {
        var notes = new List<string>();

        // --- 프로세스 우선순위 ---
        // RealTime 은 입력·오디오까지 굶길 수 있어 쓰지 않는다. High 가 실무상 상한이다.
        try
        {
            Process current = Process.GetCurrentProcess();
            current.PriorityClass = ProcessPriorityClass.High;
            notes.Add($"우선순위 {current.PriorityClass}");
        }
        catch (Exception ex) { notes.Add($"우선순위 실패({ex.GetType().Name})"); }

        // --- 전원 제한(EcoQoS) 해제 ---
        try
        {
            notes.Add(DisablePowerThrottling() ? "전원제한 해제" : "전원제한 해제 실패");
        }
        catch (Exception ex) { notes.Add($"전원제한 실패({ex.GetType().Name})"); }

        // --- MMCSS: 이 스레드(UI/재생)를 멀티미디어 작업으로 등록 ---
        try
        {
            uint taskIndex = 0;
            _mmcssHandle = AvSetMmThreadCharacteristics("Playback", ref taskIndex);
            if (_mmcssHandle != IntPtr.Zero)
            {
                AvSetMmThreadPriority(_mmcssHandle, AVRT_PRIORITY_HIGH);
                notes.Add("MMCSS Playback 등록");
            }
            else notes.Add("MMCSS 등록 실패");
        }
        catch (Exception ex) { notes.Add($"MMCSS 실패({ex.GetType().Name})"); }

        // --- 타이머 해상도 ---
        try
        {
            _timerPeriodRaised = timeBeginPeriod(1) == 0;
            notes.Add(_timerPeriodRaised ? "타이머 1ms" : "타이머 설정 실패");
        }
        catch (Exception ex) { notes.Add($"타이머 실패({ex.GetType().Name})"); }

        // --- GC 로 인한 멈춤 최소화 ---
        try
        {
            GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
            notes.Add($"GC {GCSettings.LatencyMode}");
        }
        catch (Exception ex) { notes.Add($"GC 실패({ex.GetType().Name})"); }

        // --- UI 스레드 우선순위 ---
        try
        {
            Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;
            notes.Add("UI 스레드 AboveNormal");
        }
        catch (Exception ex) { notes.Add($"스레드 우선순위 실패({ex.GetType().Name})"); }

        return string.Join(" / ", notes);
    }

    /// <summary>프로그램 종료 시 전역 설정을 되돌린다.</summary>
    public static void Release()
    {
        if (_mmcssHandle != IntPtr.Zero)
        {
            try { AvRevertMmThreadCharacteristics(_mmcssHandle); } catch { /* 무시 */ }
            _mmcssHandle = IntPtr.Zero;
        }
        if (_timerPeriodRaised)
        {
            try { timeEndPeriod(1); } catch { /* 무시 */ }
            _timerPeriodRaised = false;
        }
    }

    /// <summary>
    /// 프로세스를 전원 절약 대상에서 제외한다. ControlMask 로 항목을 지정하고
    /// StateMask 를 0 으로 두면 "제한하지 않음" 이 된다.
    /// </summary>
    private static bool DisablePowerThrottling()
    {
        var state = new PROCESS_POWER_THROTTLING_STATE
        {
            Version = PROCESS_POWER_THROTTLING_CURRENT_VERSION,
            ControlMask = PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
            StateMask = 0,
        };

        return SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling,
            ref state, Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>());
    }

    private const int ProcessPowerThrottling = 4;
    private const uint PROCESS_POWER_THROTTLING_CURRENT_VERSION = 1;
    private const uint PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1;
    private const int AVRT_PRIORITY_HIGH = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_POWER_THROTTLING_STATE
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessInformation(IntPtr process, int informationClass,
        ref PROCESS_POWER_THROTTLING_STATE information, int size);

    [DllImport("avrt.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr AvSetMmThreadCharacteristics(string taskName, ref uint taskIndex);

    [DllImport("avrt.dll", SetLastError = true)]
    private static extern bool AvSetMmThreadPriority(IntPtr handle, int priority);

    [DllImport("avrt.dll", SetLastError = true)]
    private static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);

    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint period);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint period);
}
