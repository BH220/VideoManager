using System.Diagnostics;

namespace VideoManager;

/// <summary>
/// 지정한 화면을 검게 덮는 창. 모니터가 꺼진 것처럼 보이게 만든다.
/// </summary>
/// <remarks>
/// 자기 화면 영역만 덮으므로 다른 모니터에서 재생 중인 영상은 그대로 계속된다.
/// 실수로 걷히지 않도록 <b>Esc 를 빠르게 두 번</b> 눌러야 닫힌다.
/// </remarks>
public sealed class BlackoutWindow : Form
{
    /// <summary>이 시간 안에 Esc 가 두 번 들어와야 "연타"로 본다.</summary>
    private static readonly TimeSpan DoubleTapWindow = TimeSpan.FromMilliseconds(600);

    private readonly Rectangle _targetBounds;
    private readonly Stopwatch _sinceFirstEscape = new();
    private bool _cursorHidden;
    private bool _dismissing;

    public BlackoutWindow(Rectangle bounds)
    {
        _targetBounds = bounds;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        Text = "VideoManager 화면 숨김";
    }

    /// <summary>Esc 두 번 연타로 덮개를 걷었을 때.</summary>
    public event EventHandler? Dismissed;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Show 후 다시 맞춘다. DPI 배율이 다른 화면에서 크기가 흔들리는 것을 막는다.
        Bounds = _targetBounds;
        Activate();
        HideCursor();
    }

    /// <summary>
    /// 다른 창을 클릭해 포커스를 잃으면 Esc 를 받지 못한다. 다시 가져와 항상 걷을 수 있게 한다.
    /// </summary>
    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (_dismissing || IsDisposed || !Visible) return;

        try { BeginInvoke(() => { if (!_dismissing && Visible) Activate(); }); }
        catch (ObjectDisposedException) { /* 닫히는 중 */ }
        catch (InvalidOperationException) { /* 핸들 소멸 중 */ }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.Handled = true;

            // 첫 번째 Esc 이거나 연타 시간이 지났으면 다시 처음부터 센다.
            if (!_sinceFirstEscape.IsRunning || _sinceFirstEscape.Elapsed > DoubleTapWindow)
            {
                _sinceFirstEscape.Restart();
                return;
            }

            _sinceFirstEscape.Reset();
            _dismissing = true;
            Dismissed?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ShowCursor();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) ShowCursor();
        base.Dispose(disposing);
    }

    // Cursor.Hide/Show 는 프로세스 전체에 걸리므로 반드시 짝을 맞춘다.
    private void HideCursor()
    {
        if (_cursorHidden) return;
        Cursor.Hide();
        _cursorHidden = true;
    }

    private void ShowCursor()
    {
        if (!_cursorHidden) return;
        _cursorHidden = false;
        Cursor.Show();
    }
}
