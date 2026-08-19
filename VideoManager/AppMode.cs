namespace VideoManager;

/// <summary>프로그램 시작 시 선택하는 동작 모드.</summary>
public enum AppMode
{
    /// <summary>캡처카드 입력 2채널을 동시에 MP4 로 녹화한다.</summary>
    Record,

    /// <summary>저장된 영상을 재생한다.</summary>
    Playback,
}
