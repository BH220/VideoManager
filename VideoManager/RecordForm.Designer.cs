namespace VideoManager;

partial class RecordForm
{
    private System.ComponentModel.IContainer components = null!;

    private TableLayoutPanel _root = null!;
    private TableLayoutPanel _folderRow = null!;
    private Label _folderLabel = null!;
    private TextBox _folderText = null!;
    private Button _browseButton = null!;
    private Button _refreshButton = null!;
    private TableLayoutPanel _channels = null!;
    private ChannelPanel _channel1 = null!;
    private ChannelPanel _channel2 = null!;
    private TableLayoutPanel _bottomRow = null!;
    private Button _startButton = null!;
    private Button _stopButton = null!;
    private Label _statusLabel = null!;
    private System.Windows.Forms.Timer _statusTimer = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(RecordForm));
        _root = new TableLayoutPanel();
        _folderRow = new TableLayoutPanel();
        _folderLabel = new Label();
        _folderText = new TextBox();
        _browseButton = new Button();
        _refreshButton = new Button();
        _channels = new TableLayoutPanel();
        _channel1 = new ChannelPanel();
        _channel2 = new ChannelPanel();
        _bottomRow = new TableLayoutPanel();
        _startButton = new Button();
        _stopButton = new Button();
        _statusLabel = new Label();
        _statusTimer = new System.Windows.Forms.Timer(components);
        _root.SuspendLayout();
        _folderRow.SuspendLayout();
        _channels.SuspendLayout();
        _bottomRow.SuspendLayout();
        SuspendLayout();
        // 
        // _root
        // 
        _root.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;
        _root.ColumnCount = 1;
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _root.Controls.Add(_folderRow, 0, 0);
        _root.Controls.Add(_channels, 0, 1);
        _root.Controls.Add(_bottomRow, 0, 2);
        _root.Dock = DockStyle.Fill;
        _root.Location = new Point(0, 0);
        _root.Name = "_root";
        _root.RowCount = 3;
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        _root.Size = new Size(1060, 720);
        _root.TabIndex = 0;
        // 
        // _folderRow
        // 
        _folderRow.ColumnCount = 4;
        _folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        _folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
        _folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        _folderRow.Controls.Add(_folderLabel, 0, 0);
        _folderRow.Controls.Add(_folderText, 1, 0);
        _folderRow.Controls.Add(_browseButton, 2, 0);
        _folderRow.Controls.Add(_refreshButton, 3, 0);
        _folderRow.Dock = DockStyle.Fill;
        _folderRow.Location = new Point(4, 4);
        _folderRow.Name = "_folderRow";
        _folderRow.Padding = new Padding(6);
        _folderRow.RowCount = 1;
        _folderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _folderRow.Size = new Size(1052, 38);
        _folderRow.TabIndex = 0;
        // 
        // _folderLabel
        // 
        _folderLabel.Dock = DockStyle.Fill;
        _folderLabel.Location = new Point(9, 6);
        _folderLabel.Name = "_folderLabel";
        _folderLabel.Size = new Size(104, 26);
        _folderLabel.TabIndex = 0;
        _folderLabel.Text = "영상 저장 위치";
        _folderLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _folderText
        // 
        _folderText.Dock = DockStyle.Fill;
        _folderText.Location = new Point(119, 9);
        _folderText.Name = "_folderText";
        _folderText.PlaceholderText = "저장할 폴더를 선택하세요 (필수)";
        _folderText.ReadOnly = true;
        _folderText.Size = new Size(704, 23);
        _folderText.TabIndex = 1;
        // 
        // _browseButton
        // 
        _browseButton.Dock = DockStyle.Fill;
        _browseButton.Location = new Point(832, 6);
        _browseButton.Margin = new Padding(6, 0, 3, 0);
        _browseButton.Name = "_browseButton";
        _browseButton.Size = new Size(91, 26);
        _browseButton.TabIndex = 2;
        _browseButton.Text = "폴더 선택...";
        _browseButton.UseVisualStyleBackColor = true;
        _browseButton.Click += OnBrowseClick;
        // 
        // _refreshButton
        // 
        _refreshButton.Dock = DockStyle.Fill;
        _refreshButton.Location = new Point(929, 6);
        _refreshButton.Margin = new Padding(3, 0, 0, 0);
        _refreshButton.Name = "_refreshButton";
        _refreshButton.Size = new Size(117, 26);
        _refreshButton.TabIndex = 3;
        _refreshButton.Text = "장치 다시 검색";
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
        _channels.Location = new Point(4, 49);
        _channels.Name = "_channels";
        _channels.RowCount = 1;
        _channels.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _channels.Size = new Size(1052, 610);
        _channels.TabIndex = 1;
        // 
        // _channel1
        // 
        _channel1.ChannelTitle = "채널 1  →  ..._1.mp4";
        _channel1.Dock = DockStyle.Fill;
        _channel1.Location = new Point(1, 1);
        _channel1.Margin = new Padding(0);
        _channel1.Name = "_channel1";
        _channel1.Size = new Size(524, 608);
        _channel1.TabIndex = 0;
        // 
        // _channel2
        // 
        _channel2.ChannelTitle = "채널 2  →  ..._2.mp4";
        _channel2.Dock = DockStyle.Fill;
        _channel2.Location = new Point(526, 1);
        _channel2.Margin = new Padding(0);
        _channel2.Name = "_channel2";
        _channel2.Size = new Size(525, 608);
        _channel2.TabIndex = 1;
        // 
        // _bottomRow
        // 
        _bottomRow.ColumnCount = 3;
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        _bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _bottomRow.Controls.Add(_startButton, 0, 0);
        _bottomRow.Controls.Add(_stopButton, 1, 0);
        _bottomRow.Controls.Add(_statusLabel, 2, 0);
        _bottomRow.Dock = DockStyle.Fill;
        _bottomRow.Location = new Point(4, 666);
        _bottomRow.Name = "_bottomRow";
        _bottomRow.Padding = new Padding(6);
        _bottomRow.RowCount = 1;
        _bottomRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _bottomRow.Size = new Size(1052, 50);
        _bottomRow.TabIndex = 2;
        // 
        // _startButton
        // 
        _startButton.Dock = DockStyle.Fill;
        _startButton.Enabled = false;
        _startButton.Location = new Point(6, 6);
        _startButton.Margin = new Padding(0, 0, 4, 0);
        _startButton.Name = "_startButton";
        _startButton.Size = new Size(116, 38);
        _startButton.TabIndex = 0;
        _startButton.Text = "시작";
        _startButton.UseVisualStyleBackColor = true;
        _startButton.Click += OnStartClick;
        // 
        // _stopButton
        // 
        _stopButton.Dock = DockStyle.Fill;
        _stopButton.Enabled = false;
        _stopButton.Location = new Point(130, 6);
        _stopButton.Margin = new Padding(4, 0, 8, 0);
        _stopButton.Name = "_stopButton";
        _stopButton.Size = new Size(108, 38);
        _stopButton.TabIndex = 1;
        _stopButton.Text = "중지";
        _stopButton.UseVisualStyleBackColor = true;
        _stopButton.Click += OnStopClick;
        // 
        // _statusLabel
        // 
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.Location = new Point(249, 6);
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Size = new Size(794, 38);
        _statusLabel.TabIndex = 2;
        _statusLabel.Text = "장치를 검색하는 중...";
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _statusTimer
        // 
        _statusTimer.Interval = 500;
        _statusTimer.Tick += OnStatusTick;
        // 
        // RecordForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1060, 720);
        Controls.Add(_root);
        Icon = (Icon)resources.GetObject("$this.Icon");
        MinimumSize = new Size(900, 600);
        Name = "RecordForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "VideoManager — 녹화 모드";
        _root.ResumeLayout(false);
        _folderRow.ResumeLayout(false);
        _folderRow.PerformLayout();
        _channels.ResumeLayout(false);
        _bottomRow.ResumeLayout(false);
        ResumeLayout(false);
    }
}
