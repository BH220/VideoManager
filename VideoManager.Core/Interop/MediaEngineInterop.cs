using System.Runtime.InteropServices;

namespace VideoManager.Core.Interop;

/// <summary>
/// Media Foundation Media Engine — "이 HWND 안에서 이 영상 파일을 재생해라" 를 담당하는 API.
/// MP4/H.264 를 기본 지원하고 하드웨어 디코딩 경로를 쓴다.
/// </summary>
internal static class MeGuids
{
    public static Guid CLSID_MFMediaEngineClassFactory = new("B44392DA-499B-446B-A4CB-005FEAD0E6D5");

    // 생성 특성
    public static Guid MF_MEDIA_ENGINE_CALLBACK = new("C60381B8-83A4-41F8-A3D0-DE05076849A9");
    public static Guid MF_MEDIA_ENGINE_PLAYBACK_HWND = new("D988879B-67C9-4D92-BAA7-6EADD446039D");
    public static Guid MF_MEDIA_ENGINE_VIDEO_OUTPUT_FORMAT = new("5066893C-8CF9-42BC-8B8A-472212E52726");
}

/// <summary>Media Engine 이 올려 보내는 이벤트 (필요한 것만).</summary>
internal enum MediaEngineEvent
{
    LoadStart = 1,
    Error = 5,
    Stalled = 7,
    Play = 8,
    Pause = 9,
    LoadedMetadata = 10,
    Waiting = 12,
    Playing = 13,
    CanPlay = 14,
    Seeked = 17,
    TimeUpdate = 18,
    Ended = 19,
    DurationChange = 21,
}

internal static class MeApi
{
    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern int CoCreateInstance(ref Guid clsid, IntPtr unkOuter, int context,
        ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object? instance);

    public static IMFMediaEngineClassFactory CreateFactory()
    {
        Guid clsid = MeGuids.CLSID_MFMediaEngineClassFactory;
        Guid iid = typeof(IMFMediaEngineClassFactory).GUID;
        int hr = CoCreateInstance(ref clsid, IntPtr.Zero, 1 /* INPROC_SERVER */, ref iid, out object? obj);
        if (hr < 0 || obj is null)
            throw new COMException($"MediaEngineClassFactory 생성 실패 (HRESULT 0x{hr:X8})", hr);
        return (IMFMediaEngineClassFactory)obj;
    }
}

[ComImport, Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaEngineClassFactory
{
    /// <summary>
    /// 반환값을 IntPtr 로 받는다. 인터페이스로 받으면 마셜러가 끼어들어 HRESULT 와
    /// 마셜링 실패를 구분하기 어려워진다.
    /// </summary>
    [PreserveSig] int CreateInstance(int flags, IMFAttributes attributes, out IntPtr engine);
    [PreserveSig] int CreateTimeRange(out IntPtr timeRange);
    [PreserveSig] int CreateError(out IntPtr error);
}

[ComImport, Guid("98A1B0BB-03EB-4935-AE7C-93C1FA0E1C93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaEngine
{
    [PreserveSig] int GetError(out IntPtr error);
    [PreserveSig] int SetErrorCode(int error);
    [PreserveSig] int SetSourceElements(IntPtr sourceElements);
    [PreserveSig] int SetSource([MarshalAs(UnmanagedType.BStr)] string url);
    [PreserveSig] int GetCurrentSource([MarshalAs(UnmanagedType.BStr)] out string url);
    [PreserveSig] int GetNetworkState(out int state);
    [PreserveSig] int GetPreload(out int preload);
    [PreserveSig] int SetPreload(int preload);
    [PreserveSig] int GetBuffered(out IntPtr buffered);
    [PreserveSig] int Load();
    [PreserveSig] int CanPlayType([MarshalAs(UnmanagedType.BStr)] string type, out int answer);
    [PreserveSig] int GetReadyState(out int state);
    [PreserveSig] int IsSeeking([MarshalAs(UnmanagedType.Bool)] out bool seeking);
    [PreserveSig] double GetCurrentTime();
    [PreserveSig] int SetCurrentTime(double seconds);
    [PreserveSig] double GetStartTime();
    [PreserveSig] double GetDuration();
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool IsPaused();
    [PreserveSig] double GetDefaultPlaybackRate();
    [PreserveSig] int SetDefaultPlaybackRate(double rate);
    [PreserveSig] double GetPlaybackRate();
    [PreserveSig] int SetPlaybackRate(double rate);
    [PreserveSig] int GetPlayed(out IntPtr played);
    [PreserveSig] int GetSeekable(out IntPtr seekable);
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool IsEnded();
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool GetAutoPlay();
    [PreserveSig] int SetAutoPlay([MarshalAs(UnmanagedType.Bool)] bool autoPlay);
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool GetLoop();
    [PreserveSig] int SetLoop([MarshalAs(UnmanagedType.Bool)] bool loop);
    [PreserveSig] int Play();
    [PreserveSig] int Pause();
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool GetMuted();
    [PreserveSig] int SetMuted([MarshalAs(UnmanagedType.Bool)] bool muted);
    [PreserveSig] double GetVolume();
    [PreserveSig] int SetVolume(double volume);
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool HasVideo();
    [PreserveSig]
    [return: MarshalAs(UnmanagedType.Bool)]
    bool HasAudio();
    [PreserveSig] int GetNativeVideoSize(out int width, out int height);
    [PreserveSig] int GetVideoAspectRatio(out int x, out int y);
    [PreserveSig] int Shutdown();
    [PreserveSig] int TransferVideoFrame(IntPtr destination, IntPtr src, ref MfVideoNormalizedRect dst, ref MfArgb borderColor);
    [PreserveSig] int OnVideoStreamTick(out long pts);
}

/// <summary>Media Engine 이 상태 변화를 알려 주는 콜백. 관리 객체가 구현해 넘긴다.</summary>
[ComImport, Guid("FEE7C112-E776-42B5-9BBF-0048524E2BD5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaEngineNotify
{
    [PreserveSig] int EventNotify(int @event, IntPtr param1, int param2);
}

[StructLayout(LayoutKind.Sequential)]
internal struct MfVideoNormalizedRect
{
    public float Left, Top, Right, Bottom;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MfArgb
{
    public byte B, G, R, A;
}
