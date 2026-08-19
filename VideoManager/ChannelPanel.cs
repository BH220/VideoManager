using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using VideoManager.Core;

namespace VideoManager;

/// <summary>
/// 녹화 화면의 좌·우 한 칸. 입력 소스/해상도 선택, 미리보기 토글, 미리보기 표시, 상태 표기를 담당한다.
/// </summary>
public partial class ChannelPanel : UserControl
{
    public ChannelPanel()
    {
        InitializeComponent();
    }

    /// <summary>"채널 1" 처럼 칸 상단에 표시되는 제목.</summary>
    [Category("VideoManager"), DefaultValue("채널")]
    public string ChannelTitle
    {
        get => _titleLabel.Text;
        set => _titleLabel.Text = value;
    }

    /// <summary>미리보기 체크 여부.</summary>
    [Browsable(false)]
    public bool PreviewEnabled => _previewCheck.Checked;

    /// <summary>선택된 입력 소스. 선택이 없으면 <c>null</c>.</summary>
    [Browsable(false)]
    public CaptureDevice? SelectedDevice => _sourceCombo.SelectedItem as CaptureDevice;

    /// <summary>선택된 캡처 포맷. 선택이 없으면 <c>null</c>.</summary>
    [Browsable(false)]
    public CaptureFormat? SelectedFormat => _formatCombo.SelectedItem as CaptureFormat;

    /// <summary>입력 소스가 바뀌었을 때. 호출자가 포맷 목록을 다시 채워야 한다.</summary>
    public event EventHandler? SourceChanged;

    /// <summary>입력 소스 또는 포맷 선택이 바뀌었을 때 (필수값 검증용).</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>미리보기 체크가 바뀌었을 때.</summary>
    public event EventHandler? PreviewToggled;

    /// <summary>콤보박스를 다시 채운다. 기존 선택은 심볼릭 링크로 복원한다.</summary>
    public void SetDevices(IReadOnlyList<CaptureDevice> devices)
    {
        string? previous = SelectedDevice?.SymbolicLink;

        _sourceCombo.BeginUpdate();
        try
        {
            _sourceCombo.Items.Clear();
            foreach (CaptureDevice d in devices) _sourceCombo.Items.Add(d);

            int index = previous is null
                ? -1
                : devices.ToList().FindIndex(d => d.SymbolicLink == previous);
            _sourceCombo.SelectedIndex = index;
        }
        finally
        {
            _sourceCombo.EndUpdate();
        }
    }

    /// <summary>기본 선택을 지정한다. 목록에 없거나 <c>null</c> 이면 아무것도 하지 않는다.</summary>
    public void TrySelectDevice(CaptureDevice? device)
    {
        if (device is null) return;
        int index = _sourceCombo.Items.IndexOf(device);
        if (index >= 0) _sourceCombo.SelectedIndex = index;
    }

    /// <summary>
    /// 해상도 목록을 채운다. <paramref name="preferred"/> 가 목록에 있으면 그것을 고른다.
    /// </summary>
    public void SetFormats(IReadOnlyList<CaptureFormat> formats, CaptureFormat? preferred)
    {
        _formatCombo.BeginUpdate();
        try
        {
            _formatCombo.Items.Clear();
            // 큰 해상도부터, 같은 해상도면 높은 fps 부터 — 사람이 찾기 쉬운 순서.
            foreach (CaptureFormat f in formats
                         .OrderByDescending(f => f.PixelCount)
                         .ThenByDescending(f => f.FrameRate)
                         .ThenBy(f => f.Subtype))
            {
                _formatCombo.Items.Add(f);
            }

            _formatCombo.SelectedIndex = preferred is null ? -1 : _formatCombo.Items.IndexOf(preferred);
            if (_formatCombo.SelectedIndex < 0 && _formatCombo.Items.Count > 0)
                _formatCombo.SelectedIndex = 0;
        }
        finally
        {
            _formatCombo.EndUpdate();
        }
        _formatCombo.Enabled = _formatCombo.Items.Count > 0;
    }

    public void ClearFormats()
    {
        _formatCombo.Items.Clear();
        _formatCombo.Enabled = false;
    }

    /// <summary>녹화 중에는 입력 소스·해상도를 바꿀 수 없게 잠근다.</summary>
    public void SetInputsEnabled(bool enabled)
    {
        _sourceCombo.Enabled = enabled;
        _formatCombo.Enabled = enabled && _formatCombo.Items.Count > 0;
    }

    public void SetStatus(string text) => _statusLabel.Text = text;

    /// <summary>
    /// 캡처 스레드에서 올라온 미리보기 프레임을 표시한다. 어느 스레드에서 호출해도 안전하다.
    /// </summary>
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

        if (!_previewCheck.Checked) return;

        Image? old = _previewBox.Image;
        _previewBox.Image = ToBitmap(frame);
        old?.Dispose();
        _previewPlaceholder.Visible = false;
    }

    /// <summary>미리보기 화면을 비우고 안내 문구를 되돌린다.</summary>
    public void ClearPreview(string placeholderText = "미리보기 꺼짐")
    {
        if (IsDisposed) return;

        Image? old = _previewBox.Image;
        _previewBox.Image = null;
        old?.Dispose();
        _previewPlaceholder.Text = placeholderText;
        _previewPlaceholder.Visible = true;
    }

    private static Bitmap ToBitmap(PreviewFrame frame)
    {
        var bitmap = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppRgb);
        BitmapData data = bitmap.LockBits(
            new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        try
        {
            // 비트맵의 stride 는 4바이트 정렬 때문에 원본과 다를 수 있어 줄 단위로 복사한다.
            for (int y = 0; y < frame.Height; y++)
                Marshal.Copy(frame.Bgra, y * frame.Stride, IntPtr.Add(data.Scan0, y * data.Stride), frame.Stride);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return bitmap;
    }

    private void OnSourceSelectionChanged(object? sender, EventArgs e)
    {
        SourceChanged?.Invoke(this, EventArgs.Empty);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFormatSelectionChanged(object? sender, EventArgs e)
        => SelectionChanged?.Invoke(this, EventArgs.Empty);

    private void OnPreviewCheckedChanged(object? sender, EventArgs e)
    {
        if (!_previewCheck.Checked) ClearPreview();
        else _previewPlaceholder.Text = "첫 프레임 대기 중...";
        PreviewToggled?.Invoke(this, EventArgs.Empty);
    }
}
