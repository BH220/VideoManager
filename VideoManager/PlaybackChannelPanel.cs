using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using VideoManager.Core;

namespace VideoManager;

/// <summary>
/// 재생 화면의 좌·우 한 칸. 영상 파일 선택, 출력 모니터 선택, 미리보기 표시를 담당한다.
/// </summary>
public partial class PlaybackChannelPanel : UserControl
{
    /// <summary>미리보기 비트맵. 크기가 같으면 재사용해 매초 할당을 피한다.</summary>
    private Bitmap? _previewBitmap;

    public PlaybackChannelPanel()
    {
        InitializeComponent();
    }

    /// <summary>"영상 1" 처럼 칸 상단에 표시되는 제목.</summary>
    [Category("VideoManager"), DefaultValue("영상")]
    public string ChannelTitle
    {
        get => _titleLabel.Text;
        set => _titleLabel.Text = value;
    }

    /// <summary>선택된 영상 파일 경로. 없으면 <c>null</c>.</summary>
    [Browsable(false)]
    public string? SelectedFile { get; private set; }

    /// <summary>선택된 출력 디스플레이. 없으면 <c>null</c>.</summary>
    [Browsable(false)]
    public DisplayTarget? SelectedOutput => _outputCombo.SelectedItem as DisplayTarget;

    /// <summary>
    /// 재생 중 미리보기를 계속 갱신할지. 켜면 매초 프레임을 디코딩하므로
    /// 하드웨어 디코더를 재생과 다툰다. 기본은 꺼짐.
    /// </summary>
    [Browsable(false)]
    public bool LivePreviewEnabled => _livePreviewCheck.Checked;

    /// <summary>영상 또는 출력 선택이 바뀌었을 때 (필수값 검증용).</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>새 영상 파일을 골랐을 때. 호출자가 해상도를 확인해 표시한다.</summary>
    public event EventHandler? FileSelected;

    /// <summary>
    /// 파일을 코드에서 지정한다 (마지막 재생 목록 복원용). 파일이 없으면 아무것도 하지 않는다.
    /// </summary>
    public bool TryLoadFile(string? path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;

        SelectedFile = path;
        _fileText.Text = path;
        SetStatus($"{Path.GetFileName(path)}\n해상도 확인 중...");
        ClearPreview();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        FileSelected?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>출력 화면을 장치 이름으로 지정한다. 없으면 번호로 맞춰 본다.</summary>
    public bool TrySelectOutput(string? deviceName, int fallbackIndex)
    {
        for (int i = 0; i < _outputCombo.Items.Count; i++)
        {
            if (_outputCombo.Items[i] is DisplayTarget t && t.DeviceName == deviceName)
            {
                _outputCombo.SelectedIndex = i;
                return true;
            }
        }

        for (int i = 0; i < _outputCombo.Items.Count; i++)
        {
            if (_outputCombo.Items[i] is DisplayTarget t && t.Index == fallbackIndex)
            {
                _outputCombo.SelectedIndex = i;
                return true;
            }
        }
        return false;
    }

    /// <summary>출력 디스플레이 목록을 채운다. 기존 선택은 장치 이름으로 복원한다.</summary>
    public void SetOutputs(IReadOnlyList<DisplayTarget> targets, DisplayTarget? preferred)
    {
        string? previous = SelectedOutput?.DeviceName;

        _outputCombo.BeginUpdate();
        try
        {
            _outputCombo.Items.Clear();
            foreach (DisplayTarget t in targets) _outputCombo.Items.Add(t);

            int index = -1;
            if (previous is not null)
                index = targets.ToList().FindIndex(t => t.DeviceName == previous);
            if (index < 0 && preferred is not null)
                index = targets.ToList().FindIndex(t => t.DeviceName == preferred.DeviceName);

            _outputCombo.SelectedIndex = index;
        }
        finally { _outputCombo.EndUpdate(); }
    }

    /// <summary>재생 중에는 영상·출력을 바꿀 수 없게 잠근다.</summary>
    public void SetInputsEnabled(bool enabled)
    {
        _browseButton.Enabled = enabled;
        _outputCombo.Enabled = enabled;
    }

    public void SetStatus(string text) => _statusLabel.Text = text;

    /// <summary>미리보기 프레임을 표시한다. 어느 스레드에서 호출해도 안전하다.</summary>
    public void ShowPreview(PreviewFrame frame)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;

        if (InvokeRequired)
        {
            try { BeginInvoke(() => ShowPreview(frame)); }
            catch (ObjectDisposedException) { /* 종료 중 */ }
            catch (InvalidOperationException) { /* 핸들 소멸 중 */ }
            return;
        }

        DrawInto(ref _previewBitmap, frame);
        if (!ReferenceEquals(_previewBox.Image, _previewBitmap)) _previewBox.Image = _previewBitmap;
        _previewBox.Invalidate();
        _previewPlaceholder.Visible = false;
    }

    /// <summary>
    /// 프레임을 비트맵에 옮긴다. 크기가 같으면 기존 비트맵을 재사용해
    /// 매초 새 비트맵을 할당하지 않는다 (GC 로 인한 재생 끊김 방지).
    /// </summary>
    private static void DrawInto(ref Bitmap? bitmap, PreviewFrame frame)
    {
        if (bitmap is null || bitmap.Width != frame.Width || bitmap.Height != frame.Height)
        {
            bitmap?.Dispose();
            bitmap = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppRgb);
        }

        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, frame.Width, frame.Height),
            ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        try
        {
            // 비트맵의 stride 는 4바이트 정렬 때문에 원본과 다를 수 있어 줄 단위로 복사한다.
            for (int y = 0; y < frame.Height; y++)
                Marshal.Copy(frame.Bgra, y * frame.Stride, IntPtr.Add(data.Scan0, y * data.Stride), frame.Stride);
        }
        finally { bitmap.UnlockBits(data); }
    }

    /// <summary>미리보기를 비우고 안내 문구를 되돌린다.</summary>
    public void ClearPreview(string placeholderText = "미리보기 (재생 시 1초에 한 프레임)")
    {
        if (IsDisposed) return;

        _previewBox.Image = null;
        _previewBitmap?.Dispose();
        _previewBitmap = null;
        _previewPlaceholder.Text = placeholderText;
        _previewPlaceholder.Visible = true;
    }

    private void OnBrowseClick(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "재생할 영상 파일 선택",
            Filter = "영상 파일 (*.mp4;*.mov;*.m4v;*.avi;*.mkv;*.wmv)|*.mp4;*.mov;*.m4v;*.avi;*.mkv;*.wmv|모든 파일 (*.*)|*.*",
            CheckFileExists = true,
        };
        if (!string.IsNullOrEmpty(SelectedFile))
        {
            string? dir = Path.GetDirectoryName(SelectedFile);
            if (dir is not null && Directory.Exists(dir)) dialog.InitialDirectory = dir;
        }

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        SelectedFile = dialog.FileName;
        _fileText.Text = dialog.FileName;
        SetStatus($"{Path.GetFileName(dialog.FileName)}\n해상도 확인 중...");
        ClearPreview();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        FileSelected?.Invoke(this, EventArgs.Empty);
    }

    private void OnOutputSelectionChanged(object? sender, EventArgs e)
        => SelectionChanged?.Invoke(this, EventArgs.Empty);
}
