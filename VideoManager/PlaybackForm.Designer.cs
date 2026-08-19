namespace VideoManager;

partial class PlaybackForm
{
    private System.ComponentModel.IContainer components = null!;

    private TableLayoutPanel _root = null!;
    private TableLayoutPanel _displayRow = null!;
    private Label _displayLabel = null!;
    private Label _displaySummary = null!;
    private Button _refreshButton = null!;
    private TableLayoutPanel _channels = null!;
    private PlaybackChannelPanel _channel1 = null!;
    private PlaybackChannelPanel _channel2 = null!;
    private TableLayoutPanel _seekRow = null!;
    private Label _seekPositionLabel = null!;
    private TrackBar _seekBar = null!;
    private Label _seekDurationLabel = null!;
    private TableLayoutPanel _bottomRow = null!;
    private Button _playButton = null!;
    private Button _pauseButton = null!;
    private Button _stopButton = null!;
    private Button _hideButton = null!;
    private Label _statusLabel = null!;
    private System.Windows.Forms.Timer _tickTimer = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PlaybackForm));
        _root = new TableLayoutPanel();
        _displayRow = new TableLayoutPanel();
        _displayLabel = new Label();
        _displaySummary = new Label();
        _refreshButton = new Button();
        _channels = new TableLayoutPanel();
        _channel1 = new PlaybackChannelPanel();
        _channel2 = new PlaybackChannelPanel();
        _seekRow = new TableLayoutPanel();
        _seekPositionLabel = new Label();
        _seekBar = new TrackBar();
        _seekDurationLabel = new Label();
        _bottomRow = new TableLayoutPanel();
        _playButton = new Button();
        _pauseButton = new Button();
        _stopButton = new Button();
        _hideButton = new Button();
        _statusLabel = new Label();
        _tickTimer = new System.Windows.Forms.Timer(components);
        _root.SuspendLayout();
        _displayRow.SuspendLayout();
        _channels.SuspendLayout();
        _seekRow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_seekBar).BeginInit();
        _bottomRow.SuspendLayout();
        SuspendLayout();
        // 
        // _root
        // 
        _root.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
        _root.ColumnCount = 1;
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _root.Controls.Add(_displayRow, 0, 0);
        _root.Controls.Add(_channels, 0, 1);
        _root.Controls.Add(_seekRow, 0, 2);
        _root.Controls.Add(_bottomRow, 0, 3);
        _root.Dock = DockStyle.Fill;
        _root.Location = new Point(0, 0);
        _root.Name = "_root";
        _root.RowCount = 4;
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));  // 탐색 바
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        _root.Size = new Size(1060, 700);
        _root.TabIndex = 0;
        // 
        // _displayRow
        // 
        _displayRow.ColumnCount = 3;
        _displayRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        _displayRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _displayRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        _displayRow.Controls.Add(_displayLabel, 0, 0);
        _displayRow.Controls.Add(_displaySummary, 1, 0);
        _displayRow.Controls.Add(_refreshButton, 2, 0);
        _displayRow.Dock = DockStyle.Fill;
        _displayRow.Location = new Point(4, 4);
        _displayRow.Name = "_displayRow";
        _displayRow.Padding = new Padding(6);
        _displayRow.RowCount = 1;
        _displayRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _displayRow.Size = new Size(1052, 50);
        _displayRow.TabIndex = 0;
        // 
        // _displayLabel
        // 
        _displayLabel.Dock = DockStyle.Fill;
        _displayLabel.Location = new Point(9, 6);
        _displayLabel.Name = "_displayLabel";
        _displayLabel.Size = new Size(104, 38);
        _displayLabel.TabIndex = 0;
        _displayLabel.Text = "사용 가능 화면";
        _displayLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _displaySummary
        // 
        _displaySummary.Dock = DockStyle.Fill;
        _displaySummary.Location = new Point(119, 6);
        _displaySummary.Name = "_displaySummary";
        _displaySummary.Size = new Size(794, 38);
        _displaySummary.TabIndex = 1;
        _displaySummary.Text = "확인 중...";
        _displaySummary.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _refreshButton
        // 
        _refreshButton.Dock = DockStyle.Fill;
        _refreshButton.Location = new Point(922, 6);
        _refreshButton.Margin = new Padding(6, 0, 0, 0);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(124, 38);
        _refreshButton.TabIndex = 2;
        _refreshButton.Text = "화면 다시 검색";
        _refreshButton.UseVisualStyleBackColor = true;
        _refreshButton.Click += OnRefreshClick;
        // 
        // _channels
        // 
        _channels.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
        _channels.ColumnCount = 2;
        _channels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _channels.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _channels.Controls.Add(_channel1, 0, 0);
        _channels.Controls.Add(_channel2, 1, 0);
        _channels.Dock = DockStyle.Fill;
        _channels.Location = new Point(4, 61);
        _channels.Name = "_channels";
        _channels.RowCount = 1;
        _channels.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _channels.Size = new Size(1052, 578);
        _channels.TabIndex = 1;
        //
        // _channel1
        //
        _channel1.ChannelTitle = "영상 1";
        _channel1.Dock = DockStyle.Fill;
        _channel1.Location = new Point(1, 1);
        _channel1.Margin = new Padding(0);
        _channel1.Name = "_channel1";
        _channel1.Size = new Size(524, 576);
        _channel1.TabIndex = 0;
        //
        // _channel2
        //
        _channel2.ChannelTitle = "영상 2";
        _channel2.Dock = DockStyle.Fill;
        _channel2.Location = new Point(526, 1);
        _channel2.Margin = new Padding(0);
        _channel2.Name = "_channel2";
        _channel2.Size = new Size(525, 576);
        _channel2.TabIndex = 1;
        //
        // _seekRow — 미디어 플레이어 하단 탐색 바
        //
        _seekRow.ColumnCount = 3;
        _seekRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
        _seekRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _seekRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
        _seekRow.Controls.Add(_seekPositionLabel, 0, 0);
        _seekRow.Controls.Add(_seekBar, 1, 0);
        _seekRow.Controls.Add(_seekDurationLabel, 2, 0);
        _seekRow.Dock = DockStyle.Fill;
        _seekRow.Location = new Point(4, 646);
        _seekRow.Name = "_seekRow";
        _seekRow.Padding = new Padding(6, 4, 6, 4);
        _seekRow.RowCount = 1;
        _seekRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _seekRow.Size = new Size(1052, 46);
        _seekRow.TabIndex = 2;
        //
        // _seekPositionLabel
        //
        _seekPositionLabel.Dock = DockStyle.Fill;
        _seekPositionLabel.Name = "_seekPositionLabel";
        _seekPositionLabel.Text = "00:00";
        _seekPositionLabel.TextAlign = ContentAlignment.MiddleRight;
        //
        // _seekBar — 항상 영상 1 의 길이를 기준으로 0~1000 눈금으로 다룬다
        //
        _seekBar.AutoSize = false;
        _seekBar.Dock = DockStyle.Fill;
        _seekBar.Enabled = false;
        _seekBar.LargeChange = 50;
        _seekBar.Maximum = 1000;
        _seekBar.Minimum = 0;
        _seekBar.Name = "_seekBar";
        _seekBar.SmallChange = 10;
        _seekBar.TickStyle = TickStyle.None;
        _seekBar.Scroll += OnSeekBarScroll;
        _seekBar.MouseDown += OnSeekBarMouseDown;
        _seekBar.MouseUp += OnSeekBarMouseUp;
        //
        // _seekDurationLabel
        //
        _seekDurationLabel.Dock = DockStyle.Fill;
        _seekDurationLabel.Name = "_seekDurationLabel";
        _seekDurationLabel.Text = "00:00";
        _seekDurationLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // _bottomRow
        //
        _bottomRow.ColumnCount = 5;
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _bottomRow.Controls.Add(_playButton, 0, 0);
        _bottomRow.Controls.Add(_pauseButton, 1, 0);
        _bottomRow.Controls.Add(_stopButton, 2, 0);
        _bottomRow.Controls.Add(_hideButton, 3, 0);
        _bottomRow.Controls.Add(_statusLabel, 4, 0);
        _bottomRow.Dock = DockStyle.Fill;
        _bottomRow.Location = new Point(4, 646);
        _bottomRow.Name = "_bottomRow";
        _bottomRow.Padding = new Padding(6);
        _bottomRow.RowCount = 1;
        _bottomRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _bottomRow.Size = new Size(1052, 50);
        _bottomRow.TabIndex = 2;
        // 
        // _playButton
        // 
        _playButton.Dock = DockStyle.Fill;
        _playButton.Enabled = false;
        _playButton.Location = new Point(6, 6);
        _playButton.Margin = new Padding(0, 0, 4, 0);
        _playButton.Name = "_playButton";
        _playButton.Size = new Size(116, 38);
        _playButton.TabIndex = 0;
        _playButton.Text = "재생";
        _playButton.UseVisualStyleBackColor = true;
        _playButton.Click += OnPlayClick;
        //
        // _pauseButton — 재생 중이면 일시정지, 일시정지 상태면 이어서 재생
        //
        _pauseButton.Dock = DockStyle.Fill;
        _pauseButton.Enabled = false;
        _pauseButton.Margin = new Padding(4, 0, 4, 0);
        _pauseButton.Name = "_pauseButton";
        _pauseButton.Text = "일시정지";
        _pauseButton.UseVisualStyleBackColor = true;
        _pauseButton.Click += OnPauseClick;
        // 
        // _stopButton
        // 
        _stopButton.Dock = DockStyle.Fill;
        _stopButton.Enabled = false;
        _stopButton.Location = new Point(130, 6);
        _stopButton.Margin = new Padding(4, 0, 4, 0);
        _stopButton.Name = "_stopButton";
        _stopButton.Size = new Size(112, 38);
        _stopButton.TabIndex = 1;
        _stopButton.Text = "중지";
        _stopButton.UseVisualStyleBackColor = true;
        _stopButton.Click += OnStopClick;
        //
        // _hideButton
        //
        _hideButton.Dock = DockStyle.Fill;
        _hideButton.Location = new Point(250, 6);
        _hideButton.Margin = new Padding(4, 0, 12, 0);
        _hideButton.Name = "_hideButton";
        _hideButton.Size = new Size(124, 38);
        _hideButton.TabIndex = 2;
        _hideButton.Text = "화면 숨김";
        _hideButton.UseVisualStyleBackColor = true;
        _hideButton.Click += OnHideScreenClick;
        //
        // _statusLabel
        //
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.Location = new Point(386, 6);
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Size = new Size(657, 38);
        _statusLabel.TabIndex = 3;
        _statusLabel.Text = "영상과 출력 화면을 선택하세요.";
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _tickTimer
        // 
        // 250ms 주기로 돌린다. 정지 감지는 매 틱, 미리보기·상태 갱신은 4틱(1초)마다 한다.
        _tickTimer.Interval = 250;
        _tickTimer.Tick += OnTick;
        // 
        // PlaybackForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1060, 700);
        Controls.Add(_root);
        Icon = (Icon)resources.GetObject("$this.Icon");
        MinimumSize = new Size(900, 580);
        Name = "PlaybackForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "VideoManager — 재생 모드";
        _root.ResumeLayout(false);
        _displayRow.ResumeLayout(false);
        _channels.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_seekBar).EndInit();
        _seekRow.ResumeLayout(false);
        _bottomRow.ResumeLayout(false);
        ResumeLayout(false);
    }
}
