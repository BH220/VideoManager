using Velopack;
using Velopack.Sources;

namespace VideoManager;

/// <summary>
/// GitHub Releases 에서 새 버전을 찾아 설치한다.
/// </summary>
/// <remarks>
/// 업데이트를 적용하면 프로그램이 재시작되므로, 녹화나 재생이 진행 중일 때는 절대 하지 않는다.
/// 그래서 확인 시점을 모드 선택 화면으로 잡았다.
/// </remarks>
public static class AppUpdater
{
    /// <summary>배포 저장소. Releases 에 vpk 가 올린 파일을 읽는다.</summary>
    public const string RepositoryUrl = "https://github.com/BH220/VideoManager";

    /// <summary>
    /// Velopack 으로 설치된 상태인지. 개발 중 빌드 폴더에서 직접 실행하면 <c>false</c> 이고,
    /// 이때는 업데이트 확인을 건너뛴다.
    /// </summary>
    public static bool IsInstalled => TryCreateManager()?.IsInstalled ?? false;

    /// <summary>설치된 버전. 확인할 수 없으면 <c>null</c>.</summary>
    public static string? CurrentVersion => TryCreateManager()?.CurrentVersion?.ToString();

    /// <summary>
    /// 새 버전이 있는지 확인한다. 있으면 버전 문자열을, 없으면 <c>null</c> 을 돌려준다.
    /// 네트워크 오류 등으로 확인하지 못하면 <paramref name="Error"/> 에 이유가 담긴다.
    /// </summary>
    public static async Task<(string? NewVersion, string? Error)> CheckAsync()
    {
        UpdateManager? manager = TryCreateManager();
        if (manager is null || !manager.IsInstalled) return (null, null);

        try
        {
            UpdateInfo? update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
            return (update?.TargetFullRelease.Version.ToString(), null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    /// <summary>
    /// 업데이트를 내려받아 적용하고 프로그램을 재시작한다.
    /// 성공하면 이 호출 뒤로 코드가 진행되지 않는다. 실패하면 이유를 돌려준다.
    /// </summary>
    public static async Task<string?> DownloadAndRestartAsync(IProgress<int>? progress = null)
    {
        UpdateManager? manager = TryCreateManager();
        if (manager is null || !manager.IsInstalled) return "설치된 상태가 아니라 업데이트할 수 없습니다.";

        try
        {
            UpdateInfo? update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
            if (update is null) return "적용할 업데이트가 없습니다.";

            await manager.DownloadUpdatesAsync(update, p => progress?.Report(p)).ConfigureAwait(false);
            manager.ApplyUpdatesAndRestart(update.TargetFullRelease);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    /// <summary>
    /// 업데이트 관리자를 만든다. 설치되지 않은 환경에서는 생성 자체가 실패할 수 있어 감싼다.
    /// </summary>
    private static UpdateManager? TryCreateManager()
    {
        try
        {
            return new UpdateManager(new GithubSource(RepositoryUrl, null, prerelease: false));
        }
        catch
        {
            return null;
        }
    }
}
