using System.Text.Json;
using System.Text.Json.Serialization;

namespace VideoManager;

/// <summary>한 채널의 마지막 선택.</summary>
public sealed class ChannelSelection
{
    /// <summary>재생했던 영상 파일 경로.</summary>
    public string? FilePath { get; set; }

    /// <summary>출력했던 화면의 장치 이름 (<c>\\.\DISPLAY2</c>).</summary>
    public string? OutputDeviceName { get; set; }

    /// <summary>장치 이름으로 못 찾을 때 쓰는 화면 번호. 구성이 바뀌면 이쪽으로 복원한다.</summary>
    public int OutputIndex { get; set; }
}

/// <summary>재생 모드에서 마지막으로 재생한 목록.</summary>
public sealed class PlaybackHistory
{
    public List<ChannelSelection> Channels { get; set; } = new();

    /// <summary>기록 시각. 사람이 파일을 열어 볼 때 참고용.</summary>
    public DateTimeOffset SavedAt { get; set; }
}

/// <summary>
/// 마지막 재생 목록을 파일에 남기고 다시 읽어 온다.
/// </summary>
/// <remarks>
/// 저장 위치를 고를 때 두 가지를 피해야 한다.
/// <list type="number">
/// <item>실행 폴더 — Program Files 등에 설치되면 쓸 수 없다.</item>
/// <item><c>%LOCALAPPDATA%\VideoManager</c> — Velopack 설치 폴더와 겹친다.
///       설치·업데이트 때 Velopack 이 그 폴더를 정리해서 설정이 지워진다.
///       (실제로 이 경로를 쓰다가 설치 한 번에 파일이 사라지는 것을 확인했다.)</item>
/// </list>
/// 그래서 Roaming 쪽의 별도 폴더에 둔다.
/// </remarks>
public static class PlaybackSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>기록 파일 경로. Velopack 설치 폴더와 겹치지 않는 곳이어야 한다.</summary>
    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BH Soft", "VideoManager", "playback-last.json");

    /// <summary>마지막 재생 목록을 읽는다. 없거나 읽지 못하면 <c>null</c>.</summary>
    public static PlaybackHistory? Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            return JsonSerializer.Deserialize<PlaybackHistory>(File.ReadAllText(FilePath), JsonOptions);
        }
        catch
        {
            // 기록이 깨져 있어도 프로그램이 뜨는 것을 막지 않는다.
            return null;
        }
    }

    /// <summary>재생을 시작한 시점의 선택을 기록한다. 실패해도 재생을 막지 않는다.</summary>
    public static void Save(IEnumerable<ChannelSelection> channels)
    {
        try
        {
            var history = new PlaybackHistory
            {
                Channels = channels.ToList(),
                SavedAt = DateTimeOffset.Now,
            };

            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(history, JsonOptions));
        }
        catch
        {
            // 기록 실패는 조용히 넘긴다.
        }
    }
}
