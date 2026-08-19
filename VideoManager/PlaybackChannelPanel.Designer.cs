namespace VideoManager;

partial class PlaybackChannelPanel
{
    private System.ComponentModel.IContainer components = null!;

    private TableLayoutPanel _layout = null!;
    private Label _titleLabel = null!;
    private TableLayoutPanel _fileRow = null!;
    private Label _fileLabel = null!;
    private TextBox _fileText = null!;
    private Button _browseButton = null!;
    private TableLayoutPanel _outputRow = null!;
    private Label _outputLabel = null!;
    private ComboBox _outputCombo = null!;
    private CheckBox _livePreviewCheck = null!;
    private PictureBox _previewBox = null!;
    private Label _previewPlaceholder = null!;
    private Label _statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_previewBox is not null) _previewBox.Image = null;
            _previewBitmap?.Dispose();
            _previewBitmap = null;
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        _layout = new TableLayoutPanel();
        _titleLabel = new Label();
        _fileRow = new TableLayoutPanel();
        _fileLabel = new Label();
        _fileText = new TextBox();
        _browseButton = new Button();
        _outputRow = new TableLayoutPanel();
        _outputLabel = new Label();
        _outputCombo = new ComboBox();
        _livePreviewCheck = new CheckBox();
        _previewBox = new PictureBox();
        _previewPlaceholder = new Label();
        _statusLabel = new Label();
        _layout.SuspendLayout();
        _fileRow.SuspendLayout();
        _outputRow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_previewBox).BeginInit();
        SuspendLayout();

        // _layout
        _layout.ColumnCount = 1;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _layout.RowCount = 6;
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));  // 제목
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));  // 영상 선택
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));  // 출력 선택
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));  // 실시간 미리보기 체크박스
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // 미리보기
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));  // 상태 (진단 정보까지 표시)
        _layout.Dock = DockStyle.Fill;
        _layout.Name = "_layout";
        _layout.Padding = new Padding(8);
        _layout.Controls.Add(_titleLabel, 0, 0);
        _layout.Controls.Add(_fileRow, 0, 1);
        _layout.Controls.Add(_outputRow, 0, 2);
        _layout.Controls.Add(_livePreviewCheck, 0, 3);
        _layout.Controls.Add(_previewBox, 0, 4);
        _layout.Controls.Add(_statusLabel, 0, 5);

        // _titleLabel
        _titleLabel.Dock = DockStyle.Fill;
        _titleLabel.Font = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        _titleLabel.Name = "_titleLabel";
        _titleLabel.Text = "영상";
        _titleLabel.TextAlign = ContentAlignment.MiddleLeft;

        // _fileRow
        _fileRow.ColumnCount = 3;
        _fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
        _fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _fileRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
        _fileRow.RowCount = 1;
        _fileRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _fileRow.Dock = DockStyle.Fill;
        _fileRow.Margin = new Padding(0);
        _fileRow.Name = "_fileRow";
        _fileRow.Controls.Add(_fileLabel, 0, 0);
        _fileRow.Controls.Add(_fileText, 1, 0);
        _fileRow.Controls.Add(_browseButton, 2, 0);

        // _fileLabel
        _fileLabel.Dock = DockStyle.Fill;
        _fileLabel.Name = "_fileLabel";
        _fileLabel.Text = "영상 선택";
        _fileLabel.TextAlign = ContentAlignment.MiddleLeft;

        // _fileText
        _fileText.Dock = DockStyle.Fill;
        _fileText.Name = "_fileText";
        _fileText.PlaceholderText = "재생할 영상 파일을 선택하세요 (필수)";
        _fileText.ReadOnly = true;

        // _browseButton
        _browseButton.Dock = DockStyle.Fill;
        _browseButton.Margin = new Padding(6, 0, 0, 0);
        _browseButton.Name = "_browseButton";
        _browseButton.Text = "불러오기...";
        _browseButton.UseVisualStyleBackColor = true;
        _browseButton.Click += OnBrowseClick;

        // _outputRow
        _outputRow.ColumnCount = 2;
        _outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
        _outputRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _outputRow.RowCount = 1;
        _outputRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _outputRow.Dock = DockStyle.Fill;
        _outputRow.Margin = new Padding(0);
        _outputRow.Name = "_outputRow";
        _outputRow.Controls.Add(_outputLabel, 0, 0);
        _outputRow.Controls.Add(_outputCombo, 1, 0);

        // _outputLabel
        _outputLabel.Dock = DockStyle.Fill;
        _outputLabel.Name = "_outputLabel";
        _outputLabel.Text = "출력 선택";
        _outputLabel.TextAlign = ContentAlignment.MiddleLeft;

        // _outputCombo
        _outputCombo.Dock = DockStyle.Fill;
        _outputCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputCombo.Name = "_outputCombo";
        _outputCombo.SelectedIndexChanged += OnOutputSelectionChanged;

        // _livePreviewCheck — 켜면 재생 중 매초 프레임을 디코딩한다.
        // 하드웨어 디코더를 재생 엔진과 다투므로 사양이 낮은 PC 에서는 끊김의 원인이 될 수 있다.
        _livePreviewCheck.AutoSize = true;
        _livePreviewCheck.Checked = false;
        _livePreviewCheck.Dock = DockStyle.Fill;
        _livePreviewCheck.Name = "_livePreviewCheck";
        _livePreviewCheck.Text = "재생 중 미리보기 갱신 (끊기면 끄세요)";
        _livePreviewCheck.UseVisualStyleBackColor = true;

        // _previewBox
        _previewBox.BackColor = Color.Black;
        _previewBox.Dock = DockStyle.Fill;
        _previewBox.Name = "_previewBox";
        _previewBox.SizeMode = PictureBoxSizeMode.Zoom;
        _previewBox.TabStop = false;
        _previewBox.Controls.Add(_previewPlaceholder);

        // _previewPlaceholder
        _previewPlaceholder.BackColor = Color.Transparent;
        _previewPlaceholder.Dock = DockStyle.Fill;
        _previewPlaceholder.ForeColor = Color.Gainsboro;
        _previewPlaceholder.Name = "_previewPlaceholder";
        _previewPlaceholder.Text = "미리보기 (재생 시 1초에 한 프레임)";
        _previewPlaceholder.TextAlign = ContentAlignment.MiddleCenter;

        // _statusLabel
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.ForeColor = SystemColors.GrayText;
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Text = "대기 중";
        _statusLabel.TextAlign = ContentAlignment.TopLeft;

        // PlaybackChannelPanel
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(_layout);
        Name = "PlaybackChannelPanel";
        Size = new Size(460, 480);
        ((System.ComponentModel.ISupportInitialize)_previewBox).EndInit();
        _outputRow.ResumeLayout(false);
        _fileRow.ResumeLayout(false);
        _layout.ResumeLayout(false);
        ResumeLayout(false);
    }
}
