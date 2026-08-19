namespace VideoManager;

/// <summary>프로그램 시작 시 녹화 / 재생 모드를 고르는 팝업.</summary>
public partial class ModeSelectForm : Form
{
    public ModeSelectForm()
    {
        InitializeComponent();

        if (AppUpdater.CurrentVersion is string version) Text = $"모드 선택 — v{version}";
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await CheckForUpdateAsync();
    }

    /// <summary>
    /// 새 버전이 있으면 지금 설치할지 묻는다. 녹화·재생이 시작되기 전인 이 화면에서만 한다.
    /// 업데이트를 적용하면 프로그램이 재시작되기 때문이다.
    /// </summary>
    private async Task CheckForUpdateAsync()
    {
        (string? newVersion, string? error) = await AppUpdater.CheckAsync();

        // 확인 실패는 조용히 넘긴다. 인터넷이 없어도 프로그램은 써야 한다.
        if (error is not null || newVersion is null || IsDisposed) return;

        DialogResult answer = MessageBox.Show(
            $"새 버전 {newVersion} 이 있습니다. (현재 {AppUpdater.CurrentVersion})\n\n" +
            "지금 설치하시겠습니까? 설치 후 프로그램이 다시 시작됩니다.",
            "업데이트", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (answer != DialogResult.Yes || IsDisposed) return;

        _promptLabel.Text = $"업데이트 {newVersion} 내려받는 중...";
        SetButtonsEnabled(false);

        var progress = new Progress<int>(percent =>
        {
            if (!IsDisposed) _promptLabel.Text = $"업데이트 {newVersion} 내려받는 중... {percent}%";
        });

        string? failure = await AppUpdater.DownloadAndRestartAsync(progress);

        // 성공하면 여기까지 오지 않는다 (재시작됨).
        if (IsDisposed) return;
        _promptLabel.Text = "어떤 모드로 시작하시겠습니까?";
        SetButtonsEnabled(true);
        MessageBox.Show($"업데이트에 실패했습니다.\n\n{failure}",
            "업데이트 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void SetButtonsEnabled(bool enabled)
    {
        _recordButton.Enabled = enabled;
        _playbackButton.Enabled = enabled;
    }

    /// <summary><see cref="DialogResult.OK"/> 로 닫혔을 때만 유효하다.</summary>
    public AppMode SelectedMode { get; private set; }

    private void OnRecordClick(object? sender, EventArgs e) => Choose(AppMode.Record);

    private void OnPlaybackClick(object? sender, EventArgs e) => Choose(AppMode.Playback);

    private void Choose(AppMode mode)
    {
        SelectedMode = mode;
        DialogResult = DialogResult.OK;
        Close();
    }
}
