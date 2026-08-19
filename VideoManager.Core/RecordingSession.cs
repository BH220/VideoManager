namespace VideoManager.Core;

/// <summary>
/// 두 채널을 한 세션으로 묶어 같은 시각 기준의 파일명으로 동시에 녹화한다.
/// </summary>
public sealed class RecordingSession : IDisposable
{
    /// <summary>사용자 요청 형식. HH-mm-ss 의 mm 은 분(minute)이다.</summary>
    public const string FileNameTimestampFormat = "yyyy-MM-dd_HH-mm-ss";

    private readonly ManualResetEventSlim _startBarrier = new(false);
    private bool _started;

    public RecordingSession(string outputFolder,
                            CaptureDevice channel1, CaptureFormat format1,
                            CaptureDevice channel2, CaptureFormat format2)
    {
        if (string.IsNullOrWhiteSpace(outputFolder))
            throw new ArgumentException("영상 저장 위치가 지정되지 않았습니다.", nameof(outputFolder));

        OutputFolder = outputFolder;
        StartedAt = DateTime.Now;

        string stamp = ResolveUniqueStamp(outputFolder, StartedAt);
        Channel1 = new VideoRecorder(channel1, Path.Combine(outputFolder, $"{stamp}_1.mp4"), format1);
        Channel2 = new VideoRecorder(channel2, Path.Combine(outputFolder, $"{stamp}_2.mp4"), format2);
    }

    public string OutputFolder { get; }
    public DateTime StartedAt { get; }
    public VideoRecorder Channel1 { get; }
    public VideoRecorder Channel2 { get; }

    public IEnumerable<VideoRecorder> Recorders => new[] { Channel1, Channel2 };

    /// <summary>
    /// 두 채널을 초기화한 뒤 동시에 출발시킨다. 한쪽이라도 초기화에 실패하면
    /// 양쪽 모두 정리하고 예외를 던진다.
    /// </summary>
    public void Start(TimeSpan initializeTimeout)
    {
        if (_started) throw new InvalidOperationException("이미 시작된 세션입니다.");
        _started = true;

        Channel1.Start(_startBarrier);
        Channel2.Start(_startBarrier);

        try
        {
            Channel1.WaitUntilReady(initializeTimeout);
            Channel2.WaitUntilReady(initializeTimeout);
        }
        catch
        {
            // 초기화 실패. 대기 중인 스레드를 풀어 준 뒤 파일을 정상적으로 닫는다.
            _startBarrier.Set();
            Stop();
            throw;
        }

        _startBarrier.Set();
    }

    public void Stop()
    {
        // 배리어를 기다리는 스레드가 남아 있을 수 있으니 먼저 풀어 준다.
        _startBarrier.Set();
        foreach (VideoRecorder r in Recorders) r.RequestStop();
        foreach (VideoRecorder r in Recorders) r.WaitForExit(TimeSpan.FromSeconds(30));
    }

    public void Dispose()
    {
        Stop();
        foreach (VideoRecorder r in Recorders) r.Dispose();
        _startBarrier.Dispose();
    }

    /// <summary>같은 초에 재시작해도 기존 파일을 덮어쓰지 않도록 접미사를 붙인다.</summary>
    private static string ResolveUniqueStamp(string folder, DateTime at)
    {
        string baseStamp = at.ToString(FileNameTimestampFormat);
        if (!Exists(baseStamp)) return baseStamp;

        for (int i = 2; i < 100; i++)
        {
            string candidate = $"{baseStamp}({i})";
            if (!Exists(candidate)) return candidate;
        }
        throw new IOException($"'{folder}' 에 같은 시각의 파일이 너무 많습니다.");

        bool Exists(string stamp) =>
            File.Exists(Path.Combine(folder, $"{stamp}_1.mp4")) ||
            File.Exists(Path.Combine(folder, $"{stamp}_2.mp4"));
    }
}
