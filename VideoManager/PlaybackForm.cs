using System.Diagnostics;
using VideoManager.Core;

namespace VideoManager;

/// <summary>
/// 재생 모드 화면. 영상 2개를 각각 다른 모니터에 전체화면으로 동시 출력한다.
/// </summary>
/// <remarks>
/// 이 창은 주 디스플레이에 남고, 출력은 사용자가 고른 다른 화면으로 나간다.
/// 동시에 몇 대까지 쓸 수 있는지는 노트북의 GPU·드라이버·허브가 정하므로 프로그램은
/// 지금 붙어 있는 화면만 보고한다.
/// </remarks>
public partial class PlaybackForm : Form
{
    private readonly PlaybackChannelPanel[] _panels;
    private readonly List<Channel> _activeChannels = new();
    private List<DisplayTarget> _displays = new();
    private BlackoutWindow? _blackout;

    /// <summary>두 영상이 거의 동시에 끝날 때 되돌리기가 두 번 걸리는 것을 막는 최소 간격.</summary>
    private static readonly TimeSpan RestartCooldown = TimeSpan.FromMilliseconds(400);

    /// <summary>타이머 4틱마다 미리보기·상태를 갱신한다 (250ms × 4 = 1초).</summary>
    private const int TicksPerSecond = 4;

    /// <summary>탐색 바 눈금 수. 위치를 0~이 값의 비율로 다룬다.</summary>
    private const int SeekTicks = 1000;

    /// <summary>이 시간이 지난 뒤부터 "위치가 흐르지 않는다" 판단을 시작한다.</summary>
    private static readonly TimeSpan StallGracePeriod = TimeSpan.FromMilliseconds(500);

    /// <summary>탐색 완료 통보를 이만큼 기다려도 안 오면 그냥 재생을 건다.</summary>
    private static readonly TimeSpan SeekTimeout = TimeSpan.FromMilliseconds(900);

    private readonly Stopwatch _sinceRestart = new();
    private readonly Stopwatch _elapsedInLoop = new();
    private int _loopCount;
    private int _pendingSeeks;
    private int _tickCount;
    private int _stallRecoveries;

    /// <summary>사용자가 탐색 바를 잡고 있는 동안에는 위치를 자동으로 덮어쓰지 않는다.</summary>
    private bool _userIsSeeking;

    public PlaybackForm()
    {
        InitializeComponent();
        EnsureChannelPanels();
        EnsureRowLayout();
        _panels = new[] { _channel1, _channel2 };

        foreach (PlaybackChannelPanel panel in _panels)
        {
            panel.SelectionChanged += (_, _) => UpdatePlayButton();
            panel.FileSelected += OnChannelFileSelected;
        }
    }

    /// <summary>
    /// 두 채널 칸을 확보한다. 셀에 이미 있으면 그것을 쓰고, 없으면 코드로 만들어 넣는다.
    /// </summary>
    /// <remarks>
    /// Visual Studio 디자이너가 이 폼을 다시 직렬화할 때 커스텀 컨트롤인
    /// <see cref="PlaybackChannelPanel"/> 생성 코드를 빼먹은 적이 있다. 그러면 필드가 null 인
    /// 채로 생성자가 진행되어 NullReferenceException 으로 프로그램이 뜨지 못한다.
    /// TableLayoutPanel 의 셀을 기준으로 삼아 그 상황에서도 정상 동작하게 한다.
    /// </remarks>
    private void EnsureChannelPanels()
    {
        _channel1 = TakeOrCreateChannel(column: 0, name: "_channel1", title: "영상 1");
        _channel2 = TakeOrCreateChannel(column: 1, name: "_channel2", title: "영상 2");
    }

    /// <summary>
    /// 바깥 4행 구성을 코드에서 확정한다: 화면요약 / 채널 / 탐색 바 / 버튼.
    /// </summary>
    /// <remarks>
    /// 디자이너 파일의 속성 설정 순서에 따라 <c>RowStyles</c> 가 제대로 반영되지 않아
    /// 탐색 바 행과 버튼 행이 같은 위치에 겹치는 일이 있었다. 여기서 다시 못박는다.
    /// </remarks>
    private void EnsureRowLayout()
    {
        _root.SuspendLayout();
        try
        {
            _root.RowCount = 4;
            _root.RowStyles.Clear();
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));   // 사용 가능 화면 요약
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // 영상 1 / 영상 2
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));   // 탐색 바
            _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));   // 재생 / 중지 / 화면 숨김

            _root.SetCellPosition(_displayRow, new TableLayoutPanelCellPosition(0, 0));
            _root.SetCellPosition(_channels, new TableLayoutPanelCellPosition(0, 1));
            _root.SetCellPosition(_seekRow, new TableLayoutPanelCellPosition(0, 2));
            _root.SetCellPosition(_bottomRow, new TableLayoutPanelCellPosition(0, 3));
        }
        finally
        {
            // true 로 두어 지금 바로 다시 계산하게 한다.
            _root.ResumeLayout(true);
        }

        EnsureSeekRowLayout();
        EnsureBottomRowLayout();
    }

    /// <summary>탐색 바 행: [현재시각] [트랙바] [전체시각].</summary>
    private void EnsureSeekRowLayout()
    {
        _seekRow.SuspendLayout();
        try
        {
            _seekRow.ColumnCount = 3;
            _seekRow.ColumnStyles.Clear();
            _seekRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
            _seekRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _seekRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));

            _seekRow.SetCellPosition(_seekPositionLabel, new TableLayoutPanelCellPosition(0, 0));
            _seekRow.SetCellPosition(_seekBar, new TableLayoutPanelCellPosition(1, 0));
            _seekRow.SetCellPosition(_seekDurationLabel, new TableLayoutPanelCellPosition(2, 0));
        }
        finally { _seekRow.ResumeLayout(true); }
    }

    /// <summary>버튼 행: [재생] [일시정지] [중지] [화면 숨김] [상태].</summary>
    private void EnsureBottomRowLayout()
    {
        _bottomRow.SuspendLayout();
        try
        {
            _bottomRow.ColumnCount = 5;
            _bottomRow.ColumnStyles.Clear();
            _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
            _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            _bottomRow.SetCellPosition(_playButton, new TableLayoutPanelCellPosition(0, 0));
            _bottomRow.SetCellPosition(_pauseButton, new TableLayoutPanelCellPosition(1, 0));
            _bottomRow.SetCellPosition(_stopButton, new TableLayoutPanelCellPosition(2, 0));
            _bottomRow.SetCellPosition(_hideButton, new TableLayoutPanelCellPosition(3, 0));
            _bottomRow.SetCellPosition(_statusLabel, new TableLayoutPanelCellPosition(4, 0));

            // 디자이너가 남긴 예전 위치·크기 대신 셀에 꽉 채우게 한다.
            foreach (Control c in new Control[] { _playButton, _pauseButton, _stopButton, _hideButton, _statusLabel })
                c.Dock = DockStyle.Fill;
        }
        finally { _bottomRow.ResumeLayout(true); }
    }

    private PlaybackChannelPanel TakeOrCreateChannel(int column, string name, string title)
    {
        if (_channels.GetControlFromPosition(column, 0) is not PlaybackChannelPanel panel)
        {
            panel = new PlaybackChannelPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Name = name,
            };
            _channels.Controls.Add(panel, column, 0);
        }

        panel.ChannelTitle = title;
        return panel;
    }

    private bool IsPlaying => _activeChannels.Count > 0;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RefreshDisplays(suggestDefaults: true);
        RestoreLastSelection();
    }

    /// <summary>
    /// 마지막으로 재생했던 파일과 출력 화면을 되살린다.
    /// 화면 목록이 채워진 뒤에 호출해야 출력 선택이 맞는다.
    /// </summary>
    private void RestoreLastSelection()
    {
        // 파일 경로는 레지스트리(PlayTop / PlaySide)에서 읽는다.
        (string? top, string? side) = RecordingSettings.ReadLastPlayedFiles();
        string?[] files = { top, side };

        int restoredFiles = 0, missingFiles = 0;
        for (int i = 0; i < _panels.Length && i < files.Length; i++)
        {
            if (_panels[i].TryLoadFile(files[i])) restoredFiles++;
            else if (!string.IsNullOrEmpty(files[i])) missingFiles++;
        }

        // 출력 화면 선택은 레지스트리에 지정된 항목이 아니라서 별도 기록에서 되살린다.
        PlaybackHistory? history = PlaybackSettings.Load();
        if (history is not null)
        {
            for (int i = 0; i < _panels.Length && i < history.Channels.Count; i++)
                _panels[i].TrySelectOutput(history.Channels[i].OutputDeviceName, history.Channels[i].OutputIndex);
        }

        if (restoredFiles > 0)
        {
            _statusLabel.Text = missingFiles > 0
                ? $"지난번 재생 파일을 불러왔습니다 (파일 {missingFiles}개는 찾을 수 없어 비워 둠)."
                : "지난번 재생 파일을 불러왔습니다.";
        }
        else if (missingFiles > 0)
        {
            _statusLabel.Text = "지난번에 재생한 파일을 찾을 수 없습니다. 다시 선택해 주세요.";
        }

        UpdatePlayButton();
    }

    /// <summary>재생을 시작한 시점의 선택을 기록한다.</summary>
    private void SaveCurrentSelection()
    {
        // 파일 경로는 요청받은 대로 레지스트리 PlayTop / PlaySide 에 남긴다.
        if (!RecordingSettings.SaveLastPlayedFiles(_panels[0].SelectedFile, _panels[1].SelectedFile))
            _statusLabel.Text = $"재생 파일 경로를 기억하지 못했습니다 (레지스트리 쓰기 실패) — {RecordingSettings.RegistryDisplayPath}";

        // 출력 화면 선택은 레지스트리 항목에 없으므로 별도 기록에 남긴다.
        PlaybackSettings.Save(_panels.Select(p => new ChannelSelection
        {
            FilePath = p.SelectedFile,
            OutputDeviceName = p.SelectedOutput?.DeviceName,
            OutputIndex = p.SelectedOutput?.Index ?? 0,
        }));
    }

    // ------------------------------------------------------------------ 화면 탐지

    private void OnRefreshClick(object? sender, EventArgs e) => RefreshDisplays(suggestDefaults: false);

    private void RefreshDisplays(bool suggestDefaults)
    {
        if (IsPlaying) return;

        _displays = DisplayEnumerator.Enumerate();
        List<DisplayTarget> external = _displays.Where(d => !d.IsPrimary).ToList();

        // 출력 후보는 주 디스플레이를 뺀 화면. 이 창이 주 디스플레이에 떠 있기 때문이다.
        foreach (PlaybackChannelPanel panel in _panels) panel.SetOutputs(external, null);

        if (suggestDefaults && external.Count >= 2)
        {
            _channel1.SetOutputs(external, external[0]);
            _channel2.SetOutputs(external, external[1]);
        }
        else if (suggestDefaults && external.Count == 1)
        {
            _channel1.SetOutputs(external, external[0]);
        }

        _displaySummary.Text = BuildDisplaySummary(external);
        _statusLabel.Text = external.Count switch
        {
            0 => "외부 화면이 없습니다. 모니터를 연결한 뒤 [화면 다시 검색]을 눌러 주세요.",
            1 => "외부 화면이 1개입니다. 2개를 동시에 출력하려면 화면이 2개 필요합니다.",
            _ => "영상과 출력 화면을 선택한 뒤 [재생]을 누르세요.",
        };

        UpdatePlayButton();
    }

    private string BuildDisplaySummary(List<DisplayTarget> external)
    {
        string total = $"총 {_displays.Count}개 인식 / 출력 가능 {external.Count}개";
        if (_displays.Count == 0) return total;

        // 배율은 100% 여도 항상 표시한다.
        string detail = string.Join("   ", _displays.Select(d =>
            $"{d.Index}번 {d.Bounds.Width}x{d.Bounds.Height}@{d.ScalePercent}%{(d.IsPrimary ? "(주)" : "")}"));

        var notes = new List<string>();
        if (external.Any(d => d.LooksLikeUsbGraphics))
            notes.Add("USB 그래픽 화면 포함 — 재생이 끊길 수 있음");
        // 배율이 섞여 있으면 예전에 영상이 찌그러지는 원인이었다. 지금은 보정하지만 표시해 둔다.
        if (_displays.Select(d => d.ScalePercent).Distinct().Count() > 1)
            notes.Add("화면별 배율이 다름");

        string note = notes.Count > 0 ? $"   ※ {string.Join(" / ", notes)}" : "";
        // 실시간 우선순위가 실제로 적용됐는지 확인할 수 있게 함께 보여 준다.
        return $"{total}   |   {detail}{note}\n{Program.PriorityStatus}";
    }

    // ------------------------------------------------------------------ 필수값 검증

    private bool TryValidate(out string reason)
    {
        for (int i = 0; i < _panels.Length; i++)
        {
            if (string.IsNullOrEmpty(_panels[i].SelectedFile))
            {
                reason = $"영상 {i + 1} 의 파일을 선택하세요.";
                return false;
            }
            if (!File.Exists(_panels[i].SelectedFile!))
            {
                reason = $"영상 {i + 1} 의 파일을 찾을 수 없습니다.";
                return false;
            }
            if (_panels[i].SelectedOutput is null)
            {
                reason = $"영상 {i + 1} 의 출력 화면을 선택하세요.";
                return false;
            }
        }

        if (_channel1.SelectedOutput!.DeviceName == _channel2.SelectedOutput!.DeviceName)
        {
            reason = "두 영상을 같은 화면으로 출력할 수 없습니다.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private void UpdatePlayButton() => _playButton.Enabled = !IsPlaying && TryValidate(out _);

    // ------------------------------------------------------------------ 재생 / 중지

    private void OnPlayClick(object? sender, EventArgs e)
    {
        if (IsPlaying) return;

        if (!TryValidate(out string reason))
        {
            MessageBox.Show(reason, "확인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 재생하는 시점의 선택을 남긴다. 다음 실행에서 그대로 복원된다.
        SaveCurrentSelection();

        SetUiPlaying(true);
        _statusLabel.Text = "출력 화면을 여는 중...";

        try
        {
            for (int i = 0; i < _panels.Length; i++)
                _activeChannels.Add(OpenChannel(_panels[i], i + 1));
        }
        catch (Exception ex)
        {
            StopAll();
            SetUiPlaying(false);
            _statusLabel.Text = "재생을 시작하지 못했습니다.";
            MessageBox.Show($"재생을 시작하지 못했습니다.\n\n{ex.Message}",
                "재생 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdatePlayButton();
            return;
        }

        // 준비가 끝나는 즉시 동시에 출발시킨다. 이미 준비된 채널이 있으면 바로 반영된다.
        TryStartWhenAllReady();
        _tickTimer.Start();
        _statusLabel.Text = "재생 준비 중...";
    }

    private Channel OpenChannel(PlaybackChannelPanel panel, int number)
    {
        DisplayTarget target = panel.SelectedOutput!;
        string file = panel.SelectedFile!;

        // 화면 구성이 바뀌었을 수 있으니 다시 확인한다.
        if (DisplayEnumerator.FindScreen(target.DeviceName) is null)
            throw new InvalidOperationException(
                $"{target.Index}번 화면을 더 이상 찾을 수 없습니다. [화면 다시 검색] 후 다시 선택하세요.");

        var window = new PlaybackWindow(target);
        window.ClosedByUser += (_, _) => StopFromUi();
        window.Show();

        var player = new VideoPlayer(file, window.Handle);
        var channel = new Channel(number, panel, window, player, file);

        player.Ready += () => BeginInvokeSafe(() =>
        {
            panel.SetStatus(DescribeGeometry(channel));
            TryStartWhenAllReady();
        });
        // 길이가 서로 달라도 어긋나지 않게, 하나라도 끝나면 전체를 처음부터 다시 시작한다.
        player.Ended += () => BeginInvokeSafe(() => RestartAll(endedFile: Path.GetFileName(file)));
        player.SeekCompleted += () => BeginInvokeSafe(OnSeekCompleted);

        player.Failed += msg => BeginInvokeSafe(() =>
        {
            panel.SetStatus($"재생 실패: {msg}");
            _statusLabel.Text = "재생 실패";
            MessageBox.Show(msg, "재생 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            StopFromUi();
        });

        panel.SetStatus($"여는 중 — {Path.GetFileName(file)}");
        return channel;
    }

    /// <summary>모든 채널이 준비되면 한 번만 동시에 재생을 건다.</summary>
    private void TryStartWhenAllReady()
    {
        if (_activeChannels.Count != _panels.Length) return;
        if (_activeChannels.Any(c => !c.Player.IsReady)) return;
        if (_activeChannels.All(c => c.Started)) return;

        _loopCount = 0;
        _pendingSeeks = 0;
        _sinceRestart.Reset();
        _elapsedInLoop.Restart();

        foreach (Channel c in _activeChannels)
        {
            c.ResetStallTracking();
            c.Player.Play();
            c.Started = true;
            // 미리보기용 리더는 재생과 무관하게 따로 연다 (Media Engine 은 프레임을 주지 않는다).
            // 사용자가 미리보기를 켰을 때만 열어 불필요한 디코더 점유를 피한다.
            if (c.Panel.LivePreviewEnabled) c.StartThumbnailLoader();
        }
        _statusLabel.Text = "재생 중";
    }

    // ------------------------------------------------------------------ 일시정지 / 이어서 재생

    /// <summary>사용자가 일시정지를 눌러 멈춘 상태. 정지 감지가 오작동하지 않게 구분해 둔다.</summary>
    private bool _paused;

    /// <summary>재생 중이면 일시정지, 일시정지 상태면 이어서 재생한다.</summary>
    private void OnPauseClick(object? sender, EventArgs e)
    {
        if (!IsPlaying) return;

        if (_paused) ResumeAll();
        else PauseAll();
    }

    private void PauseAll()
    {
        _paused = true;
        foreach (Channel c in _activeChannels) c.Player.Pause();

        // 멈춘 동안에는 "위치가 흐르지 않는다" 감시가 돌지 않아야 한다.
        _elapsedInLoop.Stop();
        _pauseButton.Text = "이어서 재생";
        _statusLabel.Text = "일시정지";
    }

    private void ResumeAll()
    {
        _paused = false;
        foreach (Channel c in _activeChannels)
        {
            c.ResetStallTracking();
            c.Player.Play();
        }

        _elapsedInLoop.Restart();
        _pauseButton.Text = "일시정지";
        _statusLabel.Text = "재생 중";
    }

    // ------------------------------------------------------------------ 탐색 바

    /// <summary>
    /// 탐색 바의 기준 채널. 두 영상의 길이가 달라도 <b>항상 영상 1</b> 을 기준으로 삼는다.
    /// </summary>
    private Channel? SeekReference => _activeChannels.Count > 0 ? _activeChannels[0] : null;

    private void OnSeekBarMouseDown(object? sender, MouseEventArgs e) => _userIsSeeking = true;

    private void OnSeekBarMouseUp(object? sender, MouseEventArgs e)
    {
        _userIsSeeking = false;
        SeekAllToBarPosition();
    }

    /// <summary>드래그 중에는 시간 표시만 갱신하고, 놓을 때 실제로 이동한다.</summary>
    private void OnSeekBarScroll(object? sender, EventArgs e)
    {
        TimeSpan target = BarPositionToTime();
        _seekPositionLabel.Text = $"{target:mm\\:ss}";

        // 키보드(방향키)로 움직인 경우에는 MouseUp 이 오지 않으므로 바로 이동한다.
        if (!_userIsSeeking) SeekAllToBarPosition();
    }

    /// <summary>탐색 바 눈금을 영상 1 의 재생 시각으로 바꾼다.</summary>
    private TimeSpan BarPositionToTime()
    {
        TimeSpan duration = SeekReference?.Player.Duration ?? TimeSpan.Zero;
        if (duration <= TimeSpan.Zero) return TimeSpan.Zero;
        return duration * (_seekBar.Value / (double)SeekTicks);
    }

    /// <summary>
    /// 탐색 바가 가리키는 시각으로 두 영상을 함께 이동시킨다.
    /// 영상 2 가 더 짧아 그 시각을 넘으면 영상 2 는 끝 근처로 맞춘다.
    /// </summary>
    private void SeekAllToBarPosition()
    {
        if (!IsPlaying) return;

        TimeSpan target = BarPositionToTime();

        _pendingSeeks = _activeChannels.Count;
        foreach (Channel c in _activeChannels)
        {
            TimeSpan duration = c.Player.Duration;
            TimeSpan clamped = duration > TimeSpan.Zero && target > duration
                ? duration - TimeSpan.FromMilliseconds(80)
                : target;

            c.ResetStallTracking();
            c.Player.Seek(clamped < TimeSpan.Zero ? TimeSpan.Zero : clamped);
        }

        // 되돌리기와 같은 경로를 쓴다. 탐색이 모두 끝나면 함께 재생이 걸린다.
        _sinceRestart.Restart();
        _elapsedInLoop.Restart();
    }

    /// <summary>재생 위치에 맞춰 탐색 바를 움직인다. 사용자가 드래그 중이면 건드리지 않는다.</summary>
    private void UpdateSeekBar()
    {
        Channel? reference = SeekReference;
        if (reference is null)
        {
            _seekBar.Enabled = false;
            _seekBar.Value = 0;
            _seekPositionLabel.Text = "00:00";
            _seekDurationLabel.Text = "00:00";
            return;
        }

        TimeSpan duration = reference.Player.Duration;
        TimeSpan position = reference.Player.Position;

        _seekBar.Enabled = duration > TimeSpan.Zero;
        _seekDurationLabel.Text = $"{duration:mm\\:ss}";

        if (_userIsSeeking) return;

        _seekPositionLabel.Text = $"{position:mm\\:ss}";
        if (duration <= TimeSpan.Zero) return;

        int value = (int)Math.Round(position / duration * SeekTicks);
        _seekBar.Value = Math.Clamp(value, _seekBar.Minimum, _seekBar.Maximum);
    }

    // ------------------------------------------------------------------ 화면 숨김

    /// <summary>
    /// 이 창이 올라가 있는 화면을 검게 덮는다. 다른 모니터의 영상 재생은 그대로 계속된다.
    /// </summary>
    private void OnHideScreenClick(object? sender, EventArgs e)
    {
        if (_blackout is not null) return; // 이미 덮여 있다

        Screen screen = Screen.FromControl(this);
        var blackout = new BlackoutWindow(screen.Bounds);
        blackout.Dismissed += (_, _) => RevealScreen();
        blackout.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_blackout, blackout)) _blackout = null;
            _hideButton.Enabled = true;
        };

        _blackout = blackout;
        _hideButton.Enabled = false;
        _statusLabel.Text = "화면을 숨겼습니다. Esc 를 빠르게 두 번 누르면 해제됩니다.";
        blackout.Show();
    }

    private void RevealScreen()
    {
        BlackoutWindow? blackout = _blackout;
        _blackout = null;
        if (blackout is null) return;

        if (!blackout.IsDisposed)
        {
            blackout.Close();
            blackout.Dispose();
        }

        _hideButton.Enabled = true;
        Activate();
        _statusLabel.Text = IsPlaying ? "재생 중" : "화면 숨김을 해제했습니다.";
    }

    // ------------------------------------------------------------------ 중지

    /// <summary>
    /// 영상·화면·출력 창의 실제 크기를 한눈에 보여 준다. 화면이 찌그러져 보일 때
    /// 무엇이 어긋났는지(창이 화면을 못 덮는지, 비율이 안 맞는지) 바로 알 수 있다.
    /// </summary>
    private static string DescribeGeometry(Channel channel)
    {
        var (vw, vh) = channel.Player.NativeSize;
        var (arX, arY) = channel.Player.DisplayAspectRatio;
        Rectangle screen = channel.Window.Target.Bounds;
        Rectangle actual = channel.Window.ActualBounds;

        // 표시 종횡비가 인코딩 크기와 다르면(PAR ≠ 1:1) 그것이 실제로 그려지는 비율이다.
        double encoded = vh > 0 ? vw / (double)vh : 0;
        double displayed = arY > 0 ? arX / (double)arY : encoded;

        var lines = new List<string>
        {
            Path.GetFileName(channel.FilePath),
            $"영상 {vw}x{vh}  →  {channel.Window.Target.Index}번 화면 {screen.Width}x{screen.Height}",
        };

        if (arX > 0 && arY > 0 && Math.Abs(displayed - encoded) > 0.01)
            lines.Add($"⚠ 표시 종횡비 {arX}:{arY} ({displayed:0.00}) 가 인코딩 {vw}x{vh} ({encoded:0.00}) 와 다름");

        // 출력 창이 화면을 정확히 덮지 못하면 OS 가 창을 늘려 영상이 찌그러진다.
        if (!channel.Window.CoversTargetExactly)
            lines.Add($"⚠ 출력 창이 화면과 다름: 창 {actual.Width}x{actual.Height} @({actual.X},{actual.Y})");

        // 비율이 다르면 여백(레터박스)은 피할 수 없다. 어느 쪽에 생기는지 알려 준다.
        if (displayed > 0 && screen.Height > 0)
        {
            double target = screen.Width / (double)screen.Height;
            if (Math.Abs(displayed - target) > 0.01)
            {
                string side = target > displayed ? "좌우" : "상하";
                lines.Add($"그려질 비율 {displayed:0.00} vs 화면 {target:0.00} → {side} 여백");
            }
        }

        return string.Join("\n", lines);
    }

    /// <summary>영상을 고른 직후, 재생 전에 실제 해상도를 확인해 보여 준다.</summary>
    private async void OnChannelFileSelected(object? sender, EventArgs e)
    {
        if (sender is not PlaybackChannelPanel panel) return;
        string? file = panel.SelectedFile;
        if (string.IsNullOrEmpty(file)) return;

        // 파일 열기·디코딩은 MTA 스레드에서 한다.
        (VideoFormatInfo? format, PreviewFrame? frame) = await Task.Run(() =>
        {
            using VideoThumbnailReader? reader = VideoThumbnailReader.TryOpen(file);
            return (reader?.Format, reader?.TryGetFrameAt(TimeSpan.Zero));
        });

        // 확인하는 동안 사용자가 다른 파일을 골랐으면 결과를 버린다.
        if (panel.SelectedFile != file) return;

        if (format is null)
        {
            panel.SetStatus($"{Path.GetFileName(file)}\n⚠ 해상도를 읽지 못했습니다 (코덱 미지원 가능)");
            return;
        }

        double aspect = format.Height > 0 ? format.Width / (double)format.Height : 0;
        panel.SetStatus($"{Path.GetFileName(file)}\n" +
                        $"영상 {format.Width}x{format.Height} · 비율 {aspect:0.00} ({NameOfRatio(aspect)})");

        if (frame is not null) panel.ShowPreview(frame);
    }

    /// <summary>흔한 종횡비를 이름으로 바꿔 준다.</summary>
    private static string NameOfRatio(double aspect) => aspect switch
    {
        > 2.30 and < 2.45 => "21:9",
        > 1.75 and < 1.80 => "16:9",
        > 1.58 and < 1.62 => "16:10",
        > 1.30 and < 1.36 => "4:3",
        > 1.23 and < 1.27 => "5:4",
        < 1.0 => "세로",
        _ => "기타",
    };

    // ------------------------------------------------------------------ 묶음 반복

    /// <summary>
    /// 영상 하나가 끝나면 전체를 정지하고 처음부터 다시 시작한다.
    /// 두 영상의 길이가 달라도 매 회차의 시작점이 어긋나지 않는다 (짧은 쪽 길이가 한 주기가 된다).
    /// </summary>
    private void RestartAll(string endedFile)
    {
        if (!IsPlaying || _paused) return;

        // 두 영상이 거의 동시에 끝나면 Ended 가 연달아 올라온다. 한 회차에 한 번만 되돌린다.
        if (_sinceRestart.IsRunning && _sinceRestart.Elapsed < RestartCooldown) return;
        _sinceRestart.Restart();

        // 탐색은 비동기다. 전부 완료된 뒤에 함께 재생을 걸어야 한쪽이 0초에 멈춘 채로 남지 않는다.
        _pendingSeeks = _activeChannels.Count;
        foreach (Channel c in _activeChannels)
        {
            c.ResetStallTracking();
            c.Player.Seek(TimeSpan.Zero);
        }

        _loopCount++;
        _elapsedInLoop.Restart();
        _statusLabel.Text = $"재생 중 — '{endedFile}' 종료로 전체 되돌림 (반복 {_loopCount}회)";
    }

    /// <summary>한 채널의 탐색이 끝났다. 전부 끝나면 함께 재생을 시작한다.</summary>
    private void OnSeekCompleted()
    {
        if (_pendingSeeks <= 0) return;
        if (--_pendingSeeks > 0) return;

        // 일시정지 중에 탐색했다면 그 지점에서 멈춘 상태를 유지한다.
        if (_paused) return;
        PlayAllNow();
    }

    private void PlayAllNow()
    {
        _pendingSeeks = 0;
        foreach (Channel c in _activeChannels)
        {
            c.ResetStallTracking();
            c.Player.Play();
        }
    }

    /// <summary>
    /// 되돌리기 안전망. 탐색 완료 통보가 오지 않거나, 재생이 걸렸는데도 위치가 흐르지 않는
    /// 채널이 있으면 바로잡는다.
    /// </summary>
    private void ResumeStalledChannels()
    {
        // 사용자가 일시정지한 것은 정상 상태다. 되살리려 들면 안 된다.
        if (_paused) return;

        // 탐색 완료를 기다리는 중인데 너무 오래 걸리면 그냥 재생을 건다.
        if (_pendingSeeks > 0)
        {
            if (_elapsedInLoop.IsRunning && _elapsedInLoop.Elapsed > SeekTimeout) PlayAllNow();
            return;
        }

        if (!_elapsedInLoop.IsRunning || _elapsedInLoop.Elapsed < StallGracePeriod) return;

        // 위치가 흐르지 않는 채널을 찾는다. IsPlaying 은 탐색 중에도 true 라 판단 기준이 못 된다.
        bool stalled = false;
        foreach (Channel c in _activeChannels)
        {
            if (c.ObservePositionAndCheckStall(c.Player.Position)) stalled = true;
        }

        // 한 채널이라도 멈췄으면 전체를 다시 맞춘다 (개별 복구는 동기가 어긋난다).
        if (stalled)
        {
            _stallRecoveries++;
            _sinceRestart.Reset();
            RestartAll(endedFile: "정지 감지");
        }
    }

    // ------------------------------------------------------------------ 중지

    private void OnStopClick(object? sender, EventArgs e) => StopFromUi();

    private void StopFromUi()
    {
        if (!IsPlaying) return;
        StopAll();
        SetUiPlaying(false);
        foreach (PlaybackChannelPanel panel in _panels)
        {
            panel.ClearPreview();
            panel.SetStatus("정지됨");
        }
        _statusLabel.Text = "정지했습니다.";
        UpdatePlayButton();
    }

    private void StopAll()
    {
        _tickTimer.Stop();
        _sinceRestart.Reset();
        _elapsedInLoop.Reset();
        _loopCount = 0;
        _pendingSeeks = 0;
        _tickCount = 0;
        _stallRecoveries = 0;
        foreach (Channel c in _activeChannels) c.Dispose();
        _activeChannels.Clear();
    }

    // ------------------------------------------------------------------ 1초 주기 갱신

    private void OnTick(object? sender, EventArgs e)
    {
        if (!IsPlaying) return;

        // 매 틱(250ms): 멈춘 채널을 빨리 찾아 되살리고, 탐색 바를 부드럽게 따라가게 한다.
        ResumeStalledChannels();
        UpdateSeekBar();

        // 아래부터는 1초 주기.
        if (++_tickCount % TicksPerSecond != 0) return;

        foreach (Channel c in _activeChannels)
        {
            TimeSpan pos = c.Player.Position;
            TimeSpan dur = c.Player.Duration;

            // 진단 정보를 계속 붙여 둔다. 예전에는 준비 시점에만 보여 1초 뒤 덮여 사라졌다.
            c.Panel.SetStatus($"{DescribeGeometry(c)}\n{pos:mm\\:ss} / {dur:mm\\:ss}");

            // 미리보기 갱신은 프레임 디코딩을 새로 하므로 사용자가 켰을 때만 한다.
            if (c.Panel.LivePreviewEnabled) c.RequestThumbnail(pos);
        }

        // 일시정지 중에는 상태 문구를 덮어쓰지 않는다.
        if (_paused) return;

        // 짧은 쪽 영상이 한 주기를 정한다. 현재 회차의 경과 시간을 함께 보여 준다.
        string recovered = _stallRecoveries > 0 ? $" / 정지 복구 {_stallRecoveries}회" : "";
        _statusLabel.Text = _loopCount == 0
            ? $"재생 중 — {_elapsedInLoop.Elapsed:mm\\:ss}{recovered}"
            : $"재생 중 — 반복 {_loopCount}회 / 현재 회차 {_elapsedInLoop.Elapsed:mm\\:ss}{recovered}";
    }

    private void SetUiPlaying(bool playing)
    {
        _playButton.Enabled = !playing;
        _pauseButton.Enabled = playing;
        _stopButton.Enabled = playing;
        _refreshButton.Enabled = !playing;
        _seekBar.Enabled = playing;
        foreach (PlaybackChannelPanel panel in _panels) panel.SetInputsEnabled(!playing);

        if (!playing)
        {
            _paused = false;
            _pauseButton.Text = "일시정지";
            _userIsSeeking = false;
            _seekBar.Value = 0;
            _seekPositionLabel.Text = "00:00";
            _seekDurationLabel.Text = "00:00";
        }
    }

    private void BeginInvokeSafe(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(action); }
        catch (ObjectDisposedException) { /* 종료 중 */ }
        catch (InvalidOperationException) { /* 핸들 소멸 중 */ }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // 덮개를 먼저 걷는다. 남겨 두면 커서가 숨겨진 채로 프로세스가 끝난다.
        RevealScreen();
        StopAll();
        base.OnFormClosing(e);
    }

    /// <summary>한 채널의 출력 창 / 플레이어 / 미리보기 리더를 묶어 둔다.</summary>
    private sealed class Channel : IDisposable
    {
        private VideoThumbnailReader? _thumbnails;
        private volatile bool _thumbnailBusy;
        private bool _loaderStarted;
        private bool _disposed;

        public Channel(int number, PlaybackChannelPanel panel, PlaybackWindow window,
                       VideoPlayer player, string filePath)
        {
            Number = number;
            Panel = panel;
            Window = window;
            Player = player;
            FilePath = filePath;
        }

        public int Number { get; }
        public PlaybackChannelPanel Panel { get; }
        public PlaybackWindow Window { get; }
        public VideoPlayer Player { get; }
        public string FilePath { get; }
        public bool Started { get; set; }

        private TimeSpan _lastObservedPosition = TimeSpan.MinValue;
        private int _stallTicks;

        /// <summary>되돌린 직후에는 이전 위치 비교가 의미 없으므로 초기화한다.</summary>
        public void ResetStallTracking()
        {
            _lastObservedPosition = TimeSpan.MinValue;
            _stallTicks = 0;
        }

        /// <summary>
        /// 재생 위치를 기록하고, 연속 두 번 이상 제자리면 멈춘 것으로 본다.
        /// </summary>
        public bool ObservePositionAndCheckStall(TimeSpan position)
        {
            TimeSpan previous = _lastObservedPosition;
            _lastObservedPosition = position;

            if (previous == TimeSpan.MinValue) return false;

            bool sameSpot = (position - previous).Duration() < TimeSpan.FromMilliseconds(20);
            _stallTicks = sameSpot ? _stallTicks + 1 : 0;
            return _stallTicks >= 2;
        }

        /// <summary>미리보기용 리더를 백그라운드에서 준비한다. 두 번 불려도 한 번만 연다.</summary>
        public void StartThumbnailLoader()
        {
            if (_loaderStarted || _disposed) return;
            _loaderStarted = true;

            string path = FilePath;
            Task.Run(() =>
            {
                VideoThumbnailReader? reader = VideoThumbnailReader.TryOpen(path);
                if (_disposed) { reader?.Dispose(); return; }
                _thumbnails = reader;
            });
        }

        /// <summary>지금 재생 위치의 미리보기 한 장을 요청한다. 이전 요청이 진행 중이면 건너뛴다.</summary>
        public void RequestThumbnail(TimeSpan position)
        {
            // 재생 중에 미리보기를 켰을 수도 있으니 필요할 때 리더를 연다.
            if (!_loaderStarted) { StartThumbnailLoader(); return; }

            VideoThumbnailReader? reader = _thumbnails;
            if (reader is null || _thumbnailBusy || _disposed) return;

            _thumbnailBusy = true;
            Task.Run(() =>
            {
                try
                {
                    PreviewFrame? frame = reader.TryGetFrameAt(position);
                    if (frame is not null && !_disposed) Panel.ShowPreview(frame);
                }
                finally { _thumbnailBusy = false; }
            });
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            Player.Dispose();
            _thumbnails?.Dispose();
            _thumbnails = null;

            if (!Window.IsDisposed)
            {
                Window.Close();
                Window.Dispose();
            }
        }
    }
}
