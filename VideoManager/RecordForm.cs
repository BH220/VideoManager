using System.Diagnostics;
using VideoManager.Core;

namespace VideoManager;

/// <summary>
/// 녹화 모드 화면. 캡처카드 입력 2채널을 동시에 60fps MP4 로 저장한다.
/// </summary>
public partial class RecordForm : Form
{
    private const int TargetFps = 60;
    private static readonly TimeSpan InitializeTimeout = TimeSpan.FromSeconds(20);

    private readonly ChannelPanel[] _panels;
    private RecordingSession? _session;
    private Stopwatch? _elapsed;
    private bool _stopping;

    public RecordForm()
    {
        InitializeComponent();
        EnsureChannelPanels();
        _panels = new[] { _channel1, _channel2 };

        foreach (ChannelPanel panel in _panels)
        {
            panel.SourceChanged += OnChannelSourceChanged;
            panel.SelectionChanged += (_, _) => UpdateStartButton();
            panel.PreviewToggled += OnPreviewToggled;
        }
    }

    private bool IsRecording => _session is not null;

    /// <summary>
    /// 두 채널 칸을 확보한다. 셀에 이미 있으면 그것을 쓰고, 없으면 코드로 만들어 넣는다.
    /// </summary>
    /// <remarks>
    /// Visual Studio 디자이너가 폼을 다시 직렬화할 때 커스텀 컨트롤 생성 코드를 빼먹는 일이
    /// 있어(실제로 PlaybackForm 에서 발생), 그 경우에도 프로그램이 뜨도록 방어한다.
    /// </remarks>
    private void EnsureChannelPanels()
    {
        _channel1 = TakeOrCreateChannel(column: 0, name: "_channel1", title: "채널 1  →  ..._1.mp4");
        _channel2 = TakeOrCreateChannel(column: 1, name: "_channel2", title: "채널 2  →  ..._2.mp4");
    }

    private ChannelPanel TakeOrCreateChannel(int column, string name, string title)
    {
        if (_channels.GetControlFromPosition(column, 0) is not ChannelPanel panel)
        {
            panel = new ChannelPanel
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

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RestoreSaveFolder();
        await RefreshDevicesAsync(suggestDefaults: true);
    }

    /// <summary>
    /// 저장 폴더를 채운다. 기억된 위치가 있으면 그것을, 처음이면 내 문서\VideoManager 를 만들어 쓴다.
    /// </summary>
    private void RestoreSaveFolder()
    {
        string folder = RecordingSettings.GetOrCreateSaveFolder(out bool isFirstRun);
        _folderText.Text = folder;

        _statusLabel.Text = isFirstRun
            ? $"저장 폴더를 새로 만들었습니다 — {folder}"
            : $"지난번 저장 폴더를 불러왔습니다 — {folder}";

        // 처음 실행이면 기본 폴더를 바로 기억해 둔다. 다음 실행부터 같은 곳을 쓴다.
        if (isFirstRun) RecordingSettings.SaveFolder(folder);

        UpdateStartButton();
    }

    // ------------------------------------------------------------------ 장치 검색

    private async void OnRefreshClick(object? sender, EventArgs e) => await RefreshDevicesAsync(suggestDefaults: false);

    private async Task RefreshDevicesAsync(bool suggestDefaults)
    {
        if (IsRecording) return;

        _refreshButton.Enabled = false;
        _statusLabel.Text = "캡처 장치를 검색하는 중...";
        try
        {
            // COM 호출은 MTA 스레드에서 한다.
            List<CaptureDevice> devices = await Task.Run(CaptureDeviceEnumerator.Enumerate);

            foreach (ChannelPanel panel in _panels) panel.SetDevices(devices);

            if (suggestDefaults)
            {
                // 가상 카메라 등이 목록에 섞이므로 같은 카드의 입력 짝을 우선한다.
                var pair = CaptureDeviceEnumerator.SuggestChannelPair(devices);
                if (pair is not null)
                {
                    _channel1.TrySelectDevice(pair.Value.First);
                    _channel2.TrySelectDevice(pair.Value.Second);
                }
            }

            if (devices.Count == 0)
            {
                _statusLabel.Text = "캡처 장치를 찾지 못했습니다.";
                MessageBox.Show(
                    "비디오 캡처 장치를 찾지 못했습니다.\n\n" +
                    "캡처카드가 연결되어 있는지, 드라이버가 설치되어 있는지 확인한 뒤 " +
                    "[장치 다시 검색]을 눌러 주세요.",
                    "캡처카드 없음", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (devices.Count == 1)
            {
                _statusLabel.Text = "입력이 1개만 검색되었습니다. 2채널 녹화에는 입력 2개가 필요합니다.";
                MessageBox.Show(
                    "비디오 입력이 1개만 검색되었습니다.\n\n" +
                    "이 프로그램은 입력 2개를 동시에 녹화합니다. 캡처카드가 입력 2개를 제공하는지 확인해 주세요.",
                    "입력 부족", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                _statusLabel.Text = $"입력 {devices.Count}개 검색됨. 저장 위치와 입력 소스를 선택하세요.";
            }
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "장치 검색 실패";
            MessageBox.Show($"캡처 장치를 검색하지 못했습니다.\n\n{ex.Message}",
                "장치 검색 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _refreshButton.Enabled = true;
            UpdateStartButton();
        }
    }

    /// <summary>입력 소스가 바뀌면 그 장치가 제공하는 해상도 목록을 다시 채운다.</summary>
    private async void OnChannelSourceChanged(object? sender, EventArgs e)
    {
        if (sender is not ChannelPanel panel) return;

        CaptureDevice? device = panel.SelectedDevice;
        if (device is null)
        {
            panel.ClearFormats();
            UpdateStartButton();
            return;
        }

        panel.SetStatus("지원 해상도를 조회하는 중...");
        try
        {
            List<CaptureFormat> formats = await Task.Run(() => CaptureDeviceInspector.ListFormats(device));
            CaptureFormat? preferred = DirectShowDevices.PickDefaultFormat(formats, TargetFps);

            // 조회 중에 사용자가 다른 장치로 바꿨으면 결과를 버린다.
            if (panel.SelectedDevice != device) return;

            panel.SetFormats(formats, preferred);
            panel.SetStatus(formats.Count == 0
                ? "이 장치가 사용 가능한 포맷을 보고하지 않았습니다."
                : $"{formats.Count}개 포맷 사용 가능");
        }
        catch (Exception ex)
        {
            if (panel.SelectedDevice != device) return;
            panel.ClearFormats();
            panel.SetStatus($"해상도 조회 실패: {ex.Message}");
        }
        finally
        {
            UpdateStartButton();
        }
    }

    // ------------------------------------------------------------------ 저장 위치

    private void OnBrowseClick(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "녹화한 영상을 저장할 폴더를 선택하세요.",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
        };
        if (!string.IsNullOrEmpty(_folderText.Text) && Directory.Exists(_folderText.Text))
            dialog.SelectedPath = _folderText.Text;

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _folderText.Text = dialog.SelectedPath;

        // 고른 즉시 기억한다. 녹화하지 않고 끄더라도 다음 실행에서 같은 곳을 쓴다.
        if (!RecordingSettings.SaveFolder(dialog.SelectedPath))
            _statusLabel.Text = $"저장 폴더를 기억하지 못했습니다 (레지스트리 쓰기 실패) — {RecordingSettings.RegistryDisplayPath}";

        UpdateStartButton();
    }

    // ------------------------------------------------------------------ 필수값 검증

    /// <summary>필수값(저장 위치 + 양쪽 입력 소스/해상도)이 모두 채워졌는지 본다.</summary>
    private bool TryValidate(out string reason)
    {
        if (string.IsNullOrWhiteSpace(_folderText.Text))
        {
            reason = "영상 저장 위치를 선택하세요.";
            return false;
        }
        if (!Directory.Exists(_folderText.Text))
        {
            reason = "선택한 저장 폴더가 존재하지 않습니다.";
            return false;
        }
        if (_channel1.SelectedDevice is null || _channel2.SelectedDevice is null)
        {
            reason = "채널 1과 채널 2의 영상 입력 소스를 모두 선택하세요.";
            return false;
        }
        if (_channel1.SelectedDevice.SymbolicLink == _channel2.SelectedDevice.SymbolicLink)
        {
            reason = "두 채널에 같은 입력을 선택할 수 없습니다.";
            return false;
        }
        if (_channel1.SelectedFormat is null || _channel2.SelectedFormat is null)
        {
            reason = "채널 1과 채널 2의 해상도를 모두 선택하세요.";
            return false;
        }
        reason = string.Empty;
        return true;
    }

    private void UpdateStartButton() => _startButton.Enabled = !IsRecording && TryValidate(out _);

    // ------------------------------------------------------------------ 시작 / 중지

    private void OnStartClick(object? sender, EventArgs e)
    {
        if (IsRecording) return;

        if (!TryValidate(out string reason))
        {
            MessageBox.Show(reason, "확인 필요", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // 실제로 저장하는 위치를 기억한다.
        RecordingSettings.SaveFolder(_folderText.Text);

        var session = new RecordingSession(
            _folderText.Text,
            _channel1.SelectedDevice!, _channel1.SelectedFormat!,
            _channel2.SelectedDevice!, _channel2.SelectedFormat!);

        // 각 채널의 recorder 를 화면 패널과 연결한다.
        for (int i = 0; i < _panels.Length; i++)
        {
            ChannelPanel panel = _panels[i];
            VideoRecorder recorder = i == 0 ? session.Channel1 : session.Channel2;
            recorder.PreviewEnabled = panel.PreviewEnabled;
            recorder.PreviewFrameReady += panel.ShowPreview;
            recorder.Stopped += OnRecorderStopped;
        }

        SetUiRecording(true);
        _statusLabel.Text = "장치를 여는 중...";

        // Start 전에 대입한다. 초기화 직후 장치가 빠져도 OnRecorderStopped 가 세션을 인식할 수 있어야 한다.
        _session = session;
        try
        {
            session.Start(InitializeTimeout);
        }
        catch (Exception ex)
        {
            _session = null;
            SetUiRecording(false);
            _statusLabel.Text = "녹화를 시작하지 못했습니다.";
            session.Dispose();
            MessageBox.Show($"녹화를 시작하지 못했습니다.\n\n{ex.Message}",
                "시작 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateStartButton();
            return;
        }

        _elapsed = Stopwatch.StartNew();
        _statusTimer.Start();

        for (int i = 0; i < _panels.Length; i++)
        {
            VideoRecorder recorder = i == 0 ? session.Channel1 : session.Channel2;
            _panels[i].SetStatus($"녹화 중\n{recorder.Format}\n{Path.GetFileName(recorder.OutputPath)}");
            if (_panels[i].PreviewEnabled) _panels[i].ClearPreview("첫 프레임 대기 중...");
        }

        _statusLabel.Text = $"녹화 중 — {session.StartedAt:yyyy-MM-dd HH:mm:ss} 시작";
        WarnIfBelowTargetFps(session);
    }

    /// <summary>선택된 포맷이 60fps 미만이면 알린다.</summary>
    private void WarnIfBelowTargetFps(RecordingSession session)
    {
        var slow = session.Recorders
            .Where(r => r.Format is not null && r.Format.FrameRate < TargetFps - 0.5)
            .ToList();
        if (slow.Count == 0) return;

        string detail = string.Join("\n", slow.Select(r => $"  · {r.Device.DisplayName}: {r.Format}"));
        _statusLabel.Text += "  (일부 채널이 60fps 미만)";
        MessageBox.Show(
            $"다음 채널은 {TargetFps}fps 가 아닌 포맷으로 녹화됩니다.\n\n{detail}\n\n" +
            "60fps 로 녹화하려면 중지 후 [해상도 / fps] 에서 60fps 항목을 선택하세요.",
            "프레임레이트 안내", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async void OnStopClick(object? sender, EventArgs e) => await StopAsync();

    private async Task StopAsync()
    {
        RecordingSession? session = _session;
        if (session is null || _stopping) return;

        _stopping = true;
        _stopButton.Enabled = false;
        _statusTimer.Stop();
        _statusLabel.Text = "녹화를 마무리하는 중... (파일을 닫고 있습니다)";
        UseWaitCursor = true;

        try
        {
            // Stop 은 그래프 정지와 인코더 플러시까지 기다리므로 백그라운드에서 돌린다.
            await Task.Run(session.Stop);
        }
        finally
        {
            UseWaitCursor = false;
            _session = null;
            _elapsed = null;
            _stopping = false;
            SetUiRecording(false);

            foreach (ChannelPanel panel in _panels) panel.ClearPreview();
            ReportResults(session);
            session.Dispose();
            UpdateStartButton();
        }
    }

    private void ReportResults(RecordingSession session)
    {
        // 이벤트 도착 순서에 의존하지 않고 recorder 가 직접 남긴 결과를 읽는다.
        var failed = session.Recorders
            .Select(r => r.Result)
            .Where(r => r is not null && !r.Succeeded)
            .Select(r => r!)
            .ToList();

        string summary = string.Join("\n", session.Recorders.Select(r =>
            $"  · {Path.GetFileName(r.OutputPath)} — {r.FramesWritten:N0} 프레임" +
            (r.FramesDropped > 0 ? $" (누락 {r.FramesDropped:N0})" : "")));

        foreach (VideoRecorder r in session.Recorders)
        {
            ChannelPanel panel = r == session.Channel1 ? _channel1 : _channel2;
            panel.SetStatus($"저장 완료\n{Path.GetFileName(r.OutputPath)}\n{r.FramesWritten:N0} 프레임");
        }

        if (failed.Count > 0)
        {
            _statusLabel.Text = "녹화가 오류로 종료되었습니다.";
            string detail = string.Join("\n",
                failed.Select(f => $"  · {Path.GetFileName(f.OutputPath)}: {f.Error!.Message}"));
            MessageBox.Show(
                $"녹화 중 오류가 발생했습니다. 오류 시점까지의 영상은 저장되었습니다.\n\n{detail}\n\n{summary}",
                "녹화 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _statusLabel.Text = $"저장 완료 — {session.OutputFolder}";
        MessageBox.Show($"녹화를 저장했습니다.\n\n{session.OutputFolder}\n\n{summary}",
            "저장 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>캡처 스레드에서 호출된다. 장치가 빠지는 등 스스로 멈춘 경우도 여기로 들어온다.</summary>
    private void OnRecorderStopped(RecorderStopped result)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (result.Succeeded) return;

        try
        {
            // 사용자가 중지를 누르지 않았는데 오류로 멈췄으면 세션 전체를 정리한다.
            BeginInvoke(() =>
            {
                if (IsRecording && !_stopping) _ = StopAsync();
            });
        }
        catch (ObjectDisposedException) { /* 종료 중 */ }
        catch (InvalidOperationException) { /* 핸들 소멸 중 */ }
    }

    private void OnPreviewToggled(object? sender, EventArgs e)
    {
        if (_session is null) return;

        for (int i = 0; i < _panels.Length; i++)
        {
            VideoRecorder recorder = i == 0 ? _session.Channel1 : _session.Channel2;
            recorder.PreviewEnabled = _panels[i].PreviewEnabled;
        }
    }

    private void OnStatusTick(object? sender, EventArgs e)
    {
        if (_session is null || _elapsed is null) return;

        TimeSpan t = _elapsed.Elapsed;
        _statusLabel.Text = $"녹화 중 — {_session.StartedAt:yyyy-MM-dd HH:mm:ss} 시작 / 경과 {t:hh\\:mm\\:ss}";

        for (int i = 0; i < _panels.Length; i++)
        {
            VideoRecorder r = i == 0 ? _session.Channel1 : _session.Channel2;
            double fps = t.TotalSeconds > 0.5 ? r.FramesWritten / t.TotalSeconds : 0;
            _panels[i].SetStatus(
                $"녹화 중 — {r.Format}\n" +
                $"{Path.GetFileName(r.OutputPath)}\n" +
                $"{r.FramesWritten:N0} 프레임 (평균 {fps:0.#}fps)" +
                (r.FramesDropped > 0 ? $" / 누락 {r.FramesDropped:N0}" : ""));
        }
    }

    private void SetUiRecording(bool recording)
    {
        _startButton.Enabled = !recording;
        _stopButton.Enabled = recording;
        _browseButton.Enabled = !recording;
        _refreshButton.Enabled = !recording;
        foreach (ChannelPanel panel in _panels) panel.SetInputsEnabled(!recording);
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        if (IsRecording)
        {
            DialogResult answer = MessageBox.Show(
                "녹화가 진행 중입니다. 중지하고 종료하시겠습니까?",
                "녹화 중", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }

            // 파일을 정상적으로 닫으려면 비동기 중지가 끝난 뒤에 닫아야 한다.
            e.Cancel = true;
            await StopAsync();
            Close();
            return;
        }
        base.OnFormClosing(e);
    }
}
