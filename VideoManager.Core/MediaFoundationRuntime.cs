using VideoManager.Core.Interop;

namespace VideoManager.Core;

/// <summary>
/// 프로세스 전체에서 한 번만 MFStartup / MFShutdown 을 호출하도록 감싼 헬퍼.
/// </summary>
public static class MediaFoundationRuntime
{
    private static readonly object Gate = new();
    private static bool _started;

    public static void EnsureStarted()
    {
        lock (Gate)
        {
            if (_started) return;
            MfApi.MFStartup(MfConst.MF_VERSION, MfConst.MFSTARTUP_FULL);
            _started = true;
        }
    }

    public static void Shutdown()
    {
        lock (Gate)
        {
            if (!_started) return;
            try { MfApi.MFShutdown(); }
            catch { /* 종료 경로에서는 무시한다 */ }
            _started = false;
        }
    }
}
