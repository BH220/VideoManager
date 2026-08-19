namespace VideoManager;

/// <summary>프로그램 시작 시 녹화 / 재생 모드를 고르는 팝업.</summary>
public partial class ModeSelectForm : Form
{
    public ModeSelectForm()
    {
        InitializeComponent();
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
