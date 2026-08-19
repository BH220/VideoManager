using System.Runtime.InteropServices;
using VideoManager.Core.Interop;

namespace VideoManager.Core;

/// <summary>
/// 영상 파일 하나를 지정한 창(HWND) 전체에 재생한다.
/// </summary>
/// <remarks>
/// Media Foundation 의 Media Engine 을 쓴다. DirectShow 는 최신 Windows 에서 MP4/H.264 를
/// 디먹싱하지 못해(<c>VFW_E_UNSUPPORTED_STREAM</c>) 재생에 쓸 수 없다.
///
/// 화면마다 <see cref="VideoPlayer"/> 를 하나씩 두면 서로 다른 모니터에 서로 다른 영상을
/// 동시에 출력할 수 있다. 만든 스레드(보통 UI 스레드)에서만 조작한다.
/// </remarks>
public sealed class VideoPlayer : IDisposable
{
    private readonly EngineNotify _notify;
    private IMFMediaEngine? _engine;
    private bool _disposed;

    /// <summary>
    /// 대상 창에 붙은 플레이어를 만든다. 이 시점에 파일을 열기 시작하고,
    /// 준비가 끝나면 <see cref="Ready"/> 가 발생한다.
    /// </summary>
    /// <param name="filePath">재생할 파일.</param>
    /// <param name="targetWindow">영상을 채울 창의 핸들.</param>
    public VideoPlayer(string filePath, IntPtr targetWindow)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("재생할 영상 파일이 없습니다.", filePath);
        if (targetWindow == IntPtr.Zero)
            throw new ArgumentException("유효한 창 핸들이 필요합니다.", nameof(targetWindow));

        MediaFoundationRuntime.EnsureStarted();
        FilePath = filePath;

        _notify = new EngineNotify(OnEngineEvent);

        IMFMediaEngineClassFactory factory = MeApi.CreateFactory();
        try
        {
            MfApi.MFCreateAttributes(out IMFAttributes attrs, 3);
            try
            {
                MfApi.Check(attrs.SetUnknown(ref MeGuids.MF_MEDIA_ENGINE_CALLBACK, _notify), "재생 콜백 지정");
                MfApi.Check(attrs.SetUINT64(ref MeGuids.MF_MEDIA_ENGINE_PLAYBACK_HWND, targetWindow.ToInt64()),
                    "출력 창 지정");

                MfApi.Check(factory.CreateInstance(0, attrs, out IntPtr enginePtr), "Media Engine 생성");
                if (enginePtr == IntPtr.Zero)
                    throw new InvalidOperationException("Media Engine 을 만들지 못했습니다.");
                try
                {
                    _engine = (IMFMediaEngine)Marshal.GetObjectForIUnknown(enginePtr);
                }
                finally { Marshal.Release(enginePtr); }
            }
            finally { Marshal.ReleaseComObject(attrs); }

            // 영상만 쓴다. 소리는 내지 않는다.
            _engine.SetMuted(true);
            _engine.SetAutoPlay(false);

            // 엔진 자체 반복은 끈다. 길이가 서로 다른 영상들을 함께 묶어 되돌려야 하므로,
            // 끝났을 때 Ended 를 받아서 호출자가 전체를 다시 시작하게 한다.
            _engine.SetLoop(false);
            MfApi.Check(_engine.SetSource(filePath), $"'{Path.GetFileName(filePath)}' 열기");
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    /// <summary>
    /// Media Engine 이 이 PC 에서 만들어지는지 단계별로 확인한다. 재생이 안 될 때 원인을 좁히는 용도.
    /// </summary>
    public static string Diagnose(IntPtr targetWindow)
    {
        var lines = new List<string>();
        MediaFoundationRuntime.EnsureStarted();
        lines.Add("MFStartup: OK");

        // 1) 콜백 객체가 COM 으로 노출되는지 (CCW QI 확인)
        var notify = new EngineNotify(_ => { });
        IntPtr unk = Marshal.GetIUnknownForObject(notify);
        try
        {
            Guid iid = typeof(IMFMediaEngineNotify).GUID;
            int hr = Marshal.QueryInterface(unk, ref iid, out IntPtr found);
            lines.Add($"콜백 CCW → IMFMediaEngineNotify QI: 0x{hr:X8} {(hr >= 0 ? "OK" : "실패")}");
            if (found != IntPtr.Zero) Marshal.Release(found);
        }
        finally { Marshal.Release(unk); }

        // 2) 팩토리
        IMFMediaEngineClassFactory factory;
        try
        {
            factory = MeApi.CreateFactory();
            lines.Add("MediaEngineClassFactory: OK");
        }
        catch (Exception ex)
        {
            lines.Add($"MediaEngineClassFactory: 실패 — {ex.Message}");
            return string.Join(Environment.NewLine, lines);
        }

        try
        {
            // 3) 조합별로 CreateInstance 를 시도해 무엇이 걸리는지 본다.
            TryCreate("콜백만", withCallback: true, withHwnd: false, withOutputFormat: false);
            TryCreate("콜백 + HWND", withCallback: true, withHwnd: true, withOutputFormat: false);
            TryCreate("콜백 + HWND + 출력포맷", withCallback: true, withHwnd: true, withOutputFormat: true);
            TryCreate("HWND만 (콜백 없음)", withCallback: false, withHwnd: true, withOutputFormat: false);
        }
        finally { Marshal.ReleaseComObject(factory); }

        return string.Join(Environment.NewLine, lines);

        void TryCreate(string label, bool withCallback, bool withHwnd, bool withOutputFormat)
        {
            MfApi.MFCreateAttributes(out IMFAttributes attrs, 4);
            try
            {
                if (withCallback)
                {
                    var cb = new EngineNotify(_ => { });
                    int shr = attrs.SetUnknown(ref MeGuids.MF_MEDIA_ENGINE_CALLBACK, cb);
                    if (shr < 0) { lines.Add($"{label}: SetUnknown 실패 0x{shr:X8}"); return; }
                }
                if (withHwnd) attrs.SetUINT64(ref MeGuids.MF_MEDIA_ENGINE_PLAYBACK_HWND, targetWindow.ToInt64());
                if (withOutputFormat)
                {
                    Guid rgb32 = new("00000016-0000-0010-8000-00aa00389b71"); // MFVideoFormat_RGB32
                    attrs.SetGUID(ref MeGuids.MF_MEDIA_ENGINE_VIDEO_OUTPUT_FORMAT, ref rgb32);
                }

                int hr = factory.CreateInstance(0, attrs, out IntPtr engine);
                lines.Add($"CreateInstance({label}): 0x{hr:X8} {(hr >= 0 ? "OK" : "실패")}");
                if (engine != IntPtr.Zero)
                {
                    Guid iid = typeof(IMFMediaEngine).GUID;
                    int qhr = Marshal.QueryInterface(engine, ref iid, out IntPtr me);
                    lines.Add($"    → IMFMediaEngine QI: 0x{qhr:X8}");
                    if (me != IntPtr.Zero) Marshal.Release(me);
                    Marshal.Release(engine);
                }
            }
            finally { Marshal.ReleaseComObject(attrs); }
        }
    }

    public string FilePath { get; }

    /// <summary>재생 준비가 끝났는지. 이 값이 참이 된 뒤에 <see cref="Play"/> 를 부른다.</summary>
    public bool IsReady { get; private set; }

    /// <summary>파일을 열지 못했을 때의 오류. 없으면 <c>null</c>.</summary>
    public string? Error { get; private set; }

    /// <summary>재생 준비가 끝났을 때. Media Engine 스레드에서 올라오므로 UI 는 마셜링해야 한다.</summary>
    public event Action? Ready;

    /// <summary>재생할 수 없을 때. Media Engine 스레드에서 올라온다.</summary>
    public event Action<string>? Failed;

    public bool IsPlaying => _engine is not null && !_engine.IsPaused() && IsReady;

    /// <summary>끝까지 재생했을 때. Media Engine 스레드에서 올라오므로 UI 는 마셜링해야 한다.</summary>
    public event Action? Ended;

    /// <summary>
    /// <see cref="Seek"/> 로 요청한 위치 이동이 끝났을 때. Media Engine 스레드에서 올라온다.
    /// </summary>
    /// <remarks>
    /// 탐색은 비동기다. 완료 전에 <see cref="Play"/> 를 부르면 요청이 삼켜져 엔진이 그 자리에
    /// 멈춘 채로 남는 일이 있다. 여러 영상을 함께 되돌릴 때는 이 이벤트를 기다려야 한다.
    /// </remarks>
    public event Action? SeekCompleted;

    public TimeSpan Duration
    {
        get
        {
            double seconds = _engine?.GetDuration() ?? 0;
            return double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0
                ? TimeSpan.Zero
                : TimeSpan.FromSeconds(seconds);
        }
    }

    public TimeSpan Position
    {
        get
        {
            double seconds = _engine?.GetCurrentTime() ?? 0;
            return double.IsNaN(seconds) || seconds < 0 ? TimeSpan.Zero : TimeSpan.FromSeconds(seconds);
        }
    }

    /// <summary>원본 영상 크기. 메타데이터를 읽기 전에는 (0,0).</summary>
    public (int Width, int Height) NativeSize
    {
        get
        {
            if (_engine is null || _engine.GetNativeVideoSize(out int w, out int h) < 0) return (0, 0);
            return (w, h);
        }
    }

    /// <summary>
    /// 영상이 화면에 그려질 때의 표시 종횡비. 픽셀 종횡비(PAR)가 1:1 이 아니면
    /// 인코딩 크기와 달라지고, 이 값이 실제 여백(레터박스)을 결정한다.
    /// </summary>
    public (int X, int Y) DisplayAspectRatio
    {
        get
        {
            if (_engine is null || _engine.GetVideoAspectRatio(out int x, out int y) < 0) return (0, 0);
            return (x, y);
        }
    }

    public void Play() => _engine?.Play();

    public void Pause() => _engine?.Pause();

    /// <summary>정지하고 처음으로 되돌린다.</summary>
    public void Stop()
    {
        if (_engine is null) return;
        _engine.Pause();
        _engine.SetCurrentTime(0);
    }

    public void Seek(TimeSpan position) => _engine?.SetCurrentTime(Math.Max(0, position.TotalSeconds));

    private void OnEngineEvent(MediaEngineEvent e)
    {
        switch (e)
        {
            case MediaEngineEvent.CanPlay:
                IsReady = true;
                Ready?.Invoke();
                break;

            case MediaEngineEvent.Ended:
                Ended?.Invoke();
                break;

            case MediaEngineEvent.Seeked:
                SeekCompleted?.Invoke();
                break;

            case MediaEngineEvent.Error:
                Error = DescribeError();
                Failed?.Invoke(Error);
                break;
        }
    }

    private string DescribeError()
    {
        // IMFMediaError 까지 풀어 보지 않고, 흔한 원인을 알려 주는 선에서 멈춘다.
        return $"'{Path.GetFileName(FilePath)}' 을 재생할 수 없습니다. " +
               "코덱이 지원되지 않거나 파일이 손상되었을 수 있습니다.";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _notify.Detach();

        if (_engine is not null)
        {
            try { _engine.Pause(); } catch { /* 무시 */ }
            try { _engine.Shutdown(); } catch { /* 무시 */ }
            try { Marshal.ReleaseComObject(_engine); } catch { /* 무시 */ }
            _engine = null;
        }
    }

    /// <summary>관리 객체를 COM 콜백으로 넘기기 위한 얇은 래퍼.</summary>
    private sealed class EngineNotify : IMFMediaEngineNotify
    {
        private Action<MediaEngineEvent>? _onEvent;

        public EngineNotify(Action<MediaEngineEvent> onEvent) => _onEvent = onEvent;

        /// <summary>해제 후 콜백이 남아 들어오는 것을 막는다.</summary>
        public void Detach() => _onEvent = null;

        public int EventNotify(int @event, IntPtr param1, int param2)
        {
            try { _onEvent?.Invoke((MediaEngineEvent)@event); }
            catch { /* 콜백에서 예외를 COM 경계 밖으로 던지지 않는다 */ }
            return 0;
        }
    }
}
