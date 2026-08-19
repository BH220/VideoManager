namespace VideoManager;

/// <summary>
/// 지정한 디스플레이를 꽉 채우는 테두리 없는 창. 영상 출력 화면으로만 쓴다.
/// </summary>
/// <remarks>
/// 창 위치·크기는 <see cref="MonitorGeometry"/> 로 읽은 <b>물리 픽셀</b>에 맞춘다.
/// WinForms 의 좌표는 DPI 인식 모드에 따라 보정이 끼어들어, 배율이 다른 모니터에서
/// 화면을 정확히 덮지 못하고 영상이 찌그러지는 원인이 된다.
///
/// Esc 를 누르면 닫힌다 (출력 화면에 갇히지 않도록).
/// </remarks>
public sealed class PlaybackWindow : Form
{
    public PlaybackWindow(DisplayTarget target)
    {
        Target = target;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = target.Bounds;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        KeyPreview = true;
        Text = $"VideoManager 출력 — {target.Index}번";
    }

    public DisplayTarget Target { get; }

    /// <summary>사용자가 Esc 로 이 창을 닫았을 때.</summary>
    public event EventHandler? ClosedByUser;

    /// <summary>이 창이 실제로 덮고 있는 물리 영역. 진단·표시용.</summary>
    public Rectangle ActualBounds =>
        IsHandleCreated ? MonitorGeometry.GetWindowBounds(Handle) : Bounds;

    /// <summary>모니터를 정확히 덮고 있는지. 어긋나면 영상이 찌그러져 보인다.</summary>
    public bool CoversTargetExactly
    {
        get
        {
            Rectangle actual = ActualBounds;
            return MonitorGeometry.TryGetPhysicalBounds(Target.DeviceName, out Rectangle physical)
                ? actual == physical
                : actual.Size == Target.Bounds.Size;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        SnapToMonitor();
    }

    /// <summary>
    /// 창을 대상 모니터의 물리 영역에 정확히 맞춘다.
    /// 배율이 다른 모니터로 옮겨지면 크기가 흔들리므로 표시 후 한 번 더 맞춘다.
    /// </summary>
    private void SnapToMonitor()
    {
        Rectangle bounds = MonitorGeometry.TryGetPhysicalBounds(Target.DeviceName, out Rectangle physical)
            ? physical
            : Target.Bounds;

        MonitorGeometry.SnapWindowTo(Handle, bounds);
    }

    /// <summary>DPI 가 다른 모니터로 옮겨졌을 때 WinForms 가 크기를 바꾸는 것을 되돌린다.</summary>
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        if (IsHandleCreated) SnapToMonitor();
    }

    /// <summary>
    /// 창이 실제로 덮고 있는 영역을 화면에 직접 그린다. 영상이 재생되면 그 위에 덮여 안 보인다.
    /// </summary>
    /// <remarks>
    /// 출력 창이 모니터를 정확히 덮지 못하면 영상이 찌그러지거나 여백이 생긴다.
    /// 원격에서 확인할 수 없는 PC 에서도 화면만 보고 수치를 알 수 있게 해 둔다.
    /// </remarks>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Rectangle client = ClientRectangle;
        if (client.Width <= 0 || client.Height <= 0) return;

        // 창의 경계를 눈에 보이게 그린다. 검은 배경에서 창의 끝이 어디인지 알 수 있다.
        using var edge = new Pen(Color.Magenta, 4);
        e.Graphics.DrawRectangle(edge, 2, 2, client.Width - 4, client.Height - 4);

        // 모서리 표식 — 화면 밖으로 잘렸는지 바로 보인다.
        int mark = Math.Min(120, Math.Min(client.Width, client.Height) / 4);
        using var corner = new Pen(Color.Lime, 8);
        e.Graphics.DrawLine(corner, 0, 0, mark, 0);
        e.Graphics.DrawLine(corner, 0, 0, 0, mark);
        e.Graphics.DrawLine(corner, client.Right, client.Bottom, client.Right - mark, client.Bottom);
        e.Graphics.DrawLine(corner, client.Right, client.Bottom, client.Right, client.Bottom - mark);

        Rectangle actual = ActualBounds;
        bool haveMonitor = MonitorGeometry.TryGetPhysicalBounds(Target.DeviceName, out Rectangle monitor);
        double clientAspect = client.Height > 0 ? client.Width / (double)client.Height : 0;

        string[] lines =
        {
            $"{Target.Index}번 화면  {Target.DeviceName}",
            $"모니터(물리)  {(haveMonitor ? $"{monitor.Width}x{monitor.Height} @({monitor.X},{monitor.Y})" : "읽기 실패")}",
            $"요청한 크기   {Target.Bounds.Width}x{Target.Bounds.Height} @({Target.Bounds.X},{Target.Bounds.Y})",
            $"실제 창       {actual.Width}x{actual.Height} @({actual.X},{actual.Y})",
            $"그림 영역     {client.Width}x{client.Height}  비율 {clientAspect:0.000}",
            $"창 배율       {(IsHandleCreated ? DeviceDpi : 96)} DPI  ({(IsHandleCreated ? DeviceDpi : 96) * 100 / 96}%)",
            $"화면을 정확히 덮음 = {CoversTargetExactly}",
        };

        using var font = new Font(FontFamily.GenericMonospace, 16F, FontStyle.Bold);
        using var back = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
        using var text = new SolidBrush(CoversTargetExactly ? Color.Lime : Color.Yellow);

        float y = 40;
        foreach (string line in lines)
        {
            SizeF size = e.Graphics.MeasureString(line, font);
            e.Graphics.FillRectangle(back, 36, y - 2, size.Width + 12, size.Height + 4);
            e.Graphics.DrawString(line, font, text, 42, y);
            y += size.Height + 6;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.Handled = true;
            ClosedByUser?.Invoke(this, EventArgs.Empty);
            return;
        }
        base.OnKeyDown(e);
    }
}
