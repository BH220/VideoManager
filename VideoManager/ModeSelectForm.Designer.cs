namespace VideoManager;

partial class ModeSelectForm
{
    private System.ComponentModel.IContainer components = null!;

    private Label _promptLabel = null!;
    private Button _recordButton = null!;
    private Button _playbackButton = null!;
    private Button _cancelButton = null!;
    private TableLayoutPanel _layout = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ModeSelectForm));
        _layout = new TableLayoutPanel();
        _promptLabel = new Label();
        _recordButton = new Button();
        _playbackButton = new Button();
        _cancelButton = new Button();
        _layout.SuspendLayout();
        SuspendLayout();
        // 
        // _layout
        // 
        _layout.ColumnCount = 2;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _layout.Controls.Add(_promptLabel, 0, 0);
        _layout.Controls.Add(_recordButton, 0, 1);
        _layout.Controls.Add(_playbackButton, 1, 1);
        _layout.Controls.Add(_cancelButton, 1, 2);
        _layout.Dock = DockStyle.Fill;
        _layout.Location = new Point(0, 0);
        _layout.Name = "_layout";
        _layout.Padding = new Padding(16);
        _layout.RowCount = 3;
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        _layout.Size = new Size(520, 300);
        _layout.TabIndex = 0;
        // 
        // _promptLabel
        // 
        _layout.SetColumnSpan(_promptLabel, 2);
        _promptLabel.Dock = DockStyle.Fill;
        _promptLabel.Font = new Font("맑은 고딕", 12F, FontStyle.Bold);
        _promptLabel.Location = new Point(19, 16);
        _promptLabel.Name = "_promptLabel";
        _promptLabel.Size = new Size(482, 56);
        _promptLabel.TabIndex = 0;
        _promptLabel.Text = "어떤 모드로 시작하시겠습니까?";
        _promptLabel.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _recordButton
        // 
        _recordButton.Dock = DockStyle.Fill;
        _recordButton.Location = new Point(22, 78);
        _recordButton.Margin = new Padding(6);
        _recordButton.Name = "_recordButton";
        _recordButton.Size = new Size(232, 156);
        _recordButton.TabIndex = 1;
        _recordButton.Text = "녹화 모드\r\n\r\n캡처카드 입력 2채널을\r\n동시에 MP4 로 저장";
        _recordButton.UseVisualStyleBackColor = true;
        _recordButton.Click += OnRecordClick;
        // 
        // _playbackButton
        // 
        _playbackButton.Dock = DockStyle.Fill;
        _playbackButton.Location = new Point(266, 78);
        _playbackButton.Margin = new Padding(6);
        _playbackButton.Name = "_playbackButton";
        _playbackButton.Size = new Size(232, 156);
        _playbackButton.TabIndex = 2;
        _playbackButton.Text = "재생 모드\r\n\r\n저장된 영상을 불러와\r\n재생";
        _playbackButton.UseVisualStyleBackColor = true;
        _playbackButton.Click += OnPlaybackClick;
        // 
        // _cancelButton
        // 
        _cancelButton.Anchor = AnchorStyles.Right;
        _cancelButton.DialogResult = DialogResult.Cancel;
        _cancelButton.Location = new Point(405, 247);
        _cancelButton.Name = "_cancelButton";
        _cancelButton.Size = new Size(96, 30);
        _cancelButton.TabIndex = 3;
        _cancelButton.Text = "종료";
        _cancelButton.UseVisualStyleBackColor = true;
        // 
        // ModeSelectForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        CancelButton = _cancelButton;
        ClientSize = new Size(520, 300);
        Controls.Add(_layout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        Icon = (Icon)resources.GetObject("$this.Icon");
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ModeSelectForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "모드 선택";
        _layout.ResumeLayout(false);
        ResumeLayout(false);
    }
}
