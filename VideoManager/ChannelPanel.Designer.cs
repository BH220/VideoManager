namespace VideoManager;

partial class ChannelPanel
{
    private System.ComponentModel.IContainer components = null!;

    private TableLayoutPanel _layout = null!;
    private Label _titleLabel = null!;
    private TableLayoutPanel _sourceRow = null!;
    private Label _sourceLabel = null!;
    private ComboBox _sourceCombo = null!;
    private TableLayoutPanel _formatRow = null!;
    private Label _formatLabel = null!;
    private ComboBox _formatCombo = null!;
    private CheckBox _previewCheck = null!;
    private PictureBox _previewBox = null!;
    private Label _previewPlaceholder = null!;
    private Label _statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _previewBox?.Image?.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        _layout = new TableLayoutPanel();
        _titleLabel = new Label();
        _sourceRow = new TableLayoutPanel();
        _sourceLabel = new Label();
        _sourceCombo = new ComboBox();
        _formatRow = new TableLayoutPanel();
        _formatLabel = new Label();
        _formatCombo = new ComboBox();
        _previewCheck = new CheckBox();
        _previewBox = new PictureBox();
        _previewPlaceholder = new Label();
        _statusLabel = new Label();
        _layout.SuspendLayout();
        _sourceRow.SuspendLayout();
        _formatRow.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_previewBox).BeginInit();
        SuspendLayout();

        // _layout
        _layout.ColumnCount = 1;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _layout.RowCount = 6;
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));  // 제목
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));  // 입력 소스
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));  // 해상도
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));  // 미리보기 체크박스
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // 미리보기 화면
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));  // 상태
        _layout.Dock = DockStyle.Fill;
        _layout.Name = "_layout";
        _layout.Padding = new Padding(8);
        _layout.Controls.Add(_titleLabel, 0, 0);
        _layout.Controls.Add(_sourceRow, 0, 1);
        _layout.Controls.Add(_formatRow, 0, 2);
        _layout.Controls.Add(_previewCheck, 0, 3);
        _layout.Controls.Add(_previewBox, 0, 4);
        _layout.Controls.Add(_statusLabel, 0, 5);

        // _titleLabel
        _titleLabel.Dock = DockStyle.Fill;
        _titleLabel.Font = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        _titleLabel.Name = "_titleLabel";
        _titleLabel.Text = "채널";
        _titleLabel.TextAlign = ContentAlignment.MiddleLeft;

        // _sourceRow
        _sourceRow.ColumnCount = 2;
        _sourceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
        _sourceRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _sourceRow.RowCount = 1;
        _sourceRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _sourceRow.Dock = DockStyle.Fill;
        _sourceRow.Margin = new Padding(0);
        _sourceRow.Name = "_sourceRow";
        _sourceRow.Controls.Add(_sourceLabel, 0, 0);
        _sourceRow.Controls.Add(_sourceCombo, 1, 0);

        // _sourceLabel
        _sourceLabel.Dock = DockStyle.Fill;
        _sourceLabel.Name = "_sourceLabel";
        _sourceLabel.Text = "영상 입력 소스";
        _sourceLabel.TextAlign = ContentAlignment.MiddleLeft;

        // _sourceCombo
        _sourceCombo.Dock = DockStyle.Fill;
        _sourceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _sourceCombo.Name = "_sourceCombo";
        _sourceCombo.SelectedIndexChanged += OnSourceSelectionChanged;

        // _formatRow
        _formatRow.ColumnCount = 2;
        _formatRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
        _formatRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _formatRow.RowCount = 1;
        _formatRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _formatRow.Dock = DockStyle.Fill;
        _formatRow.Margin = new Padding(0);
        _formatRow.Name = "_formatRow";
        _formatRow.Controls.Add(_formatLabel, 0, 0);
        _formatRow.Controls.Add(_formatCombo, 1, 0);

        // _formatLabel
        _formatLabel.Dock = DockStyle.Fill;
        _formatLabel.Name = "_formatLabel";
        _formatLabel.Text = "해상도 / fps";
        _formatLabel.TextAlign = ContentAlignment.MiddleLeft;

        // _formatCombo
        _formatCombo.Dock = DockStyle.Fill;
        _formatCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _formatCombo.Enabled = false;
        _formatCombo.Name = "_formatCombo";
        _formatCombo.SelectedIndexChanged += OnFormatSelectionChanged;

        // _previewCheck
        _previewCheck.AutoSize = true;
        _previewCheck.Dock = DockStyle.Fill;
        _previewCheck.Name = "_previewCheck";
        _previewCheck.Text = "미리보기 (1초에 한 프레임)";
        _previewCheck.UseVisualStyleBackColor = true;
        _previewCheck.CheckedChanged += OnPreviewCheckedChanged;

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
        _previewPlaceholder.Text = "미리보기 꺼짐";
        _previewPlaceholder.TextAlign = ContentAlignment.MiddleCenter;

        // _statusLabel
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.ForeColor = SystemColors.GrayText;
        _statusLabel.Name = "_statusLabel";
        _statusLabel.Text = "대기 중";
        _statusLabel.TextAlign = ContentAlignment.TopLeft;

        // ChannelPanel
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(_layout);
        Name = "ChannelPanel";
        Size = new Size(460, 520);
        ((System.ComponentModel.ISupportInitialize)_previewBox).EndInit();
        _formatRow.ResumeLayout(false);
        _sourceRow.ResumeLayout(false);
        _layout.ResumeLayout(false);
        ResumeLayout(false);
    }
}
