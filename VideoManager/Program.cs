using VideoManager.Core;

namespace VideoManager;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // 이 프로그램은 항상 관리자 권한으로 동작한다. 권한이 없으면 스스로 승격 재시작한다.
        if (!AdminElevation.EnsureElevated(args)) return;

        Application.ThreadException += (_, e) => ReportFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportFatal(e.ExceptionObject as Exception);

        // 영상이 끊기지 않도록 프로세스를 실시간에 가까운 조건으로 올린다.
        // 승격이 끝난 뒤(관리자 권한 상태)에 적용해야 전원 제한 해제까지 먹는다.
        PriorityStatus = RealtimePriority.Apply();

        MediaFoundationRuntime.EnsureStarted();
        try
        {
            using var modeSelect = new ModeSelectForm();
            if (modeSelect.ShowDialog() != DialogResult.OK) return;

            Form main = modeSelect.SelectedMode switch
            {
                AppMode.Record => new RecordForm(),
                AppMode.Playback => new PlaybackForm(),
                _ => throw new InvalidOperationException($"알 수 없는 모드: {modeSelect.SelectedMode}"),
            };
            Application.Run(main);
        }
        finally
        {
            RealtimePriority.Release();
            MediaFoundationRuntime.Shutdown();
        }
    }

    /// <summary>실시간 우선순위 적용 결과. 화면에 표시해 확인할 수 있게 남겨 둔다.</summary>
    internal static string PriorityStatus { get; private set; } = "미적용";

    private static void ReportFatal(Exception? ex)
    {
        MessageBox.Show(
            $"예기치 않은 오류가 발생했습니다.\n\n{ex?.Message}\n\n{ex?.StackTrace}",
            "오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}