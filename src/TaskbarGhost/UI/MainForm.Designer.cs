#nullable enable

namespace TaskbarGhost.UI;

partial class MainForm
{
    private readonly System.ComponentModel.IContainer? components = null;
    private DataGridView _windowGrid = null!;
    private Button _refreshButton = null!;
    private Label _statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _windowGrid = new DataGridView();
        _refreshButton = new Button();
        _statusLabel = new Label();
        ((System.ComponentModel.ISupportInitialize)_windowGrid).BeginInit();
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(245, 246, 248);
        ClientSize = new Size(1040, 680);
        MinimumSize = new Size(800, 520);
        Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "TaskbarGhost";

        _refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _refreshButton.Location = new Point(920, 20);
        _refreshButton.Size = new Size(96, 34);
        _refreshButton.Text = "刷新列表";
        _refreshButton.UseVisualStyleBackColor = true;
        _refreshButton.Click += RefreshButton_Click;

        _statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _statusLabel.AutoSize = true;
        _statusLabel.Location = new Point(20, 642);
        _statusLabel.Text = "正在读取窗口...";

        _windowGrid.AllowUserToAddRows = false;
        _windowGrid.AllowUserToDeleteRows = false;
        _windowGrid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _windowGrid.AutoGenerateColumns = false;
        _windowGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _windowGrid.BackgroundColor = Color.White;
        _windowGrid.BorderStyle = BorderStyle.None;
        _windowGrid.Location = new Point(20, 70);
        _windowGrid.MultiSelect = false;
        _windowGrid.ReadOnly = true;
        _windowGrid.RowHeadersVisible = false;
        _windowGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _windowGrid.Size = new Size(996, 550);
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowInfo.Title), HeaderText = "窗口标题", FillWeight = 25 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowInfo.ProcessName), HeaderText = "进程", FillWeight = 15 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowInfo.ExecutablePath), HeaderText = "可执行文件路径", FillWeight = 35 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowInfo.HandleHex), HeaderText = "HWND", FillWeight = 12 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowInfo.ProcessId), HeaderText = "PID", FillWeight = 8 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowInfo.ClassName), HeaderText = "窗口类名", FillWeight = 15 });

        Controls.Add(_windowGrid);
        Controls.Add(_refreshButton);
        Controls.Add(_statusLabel);

        ((System.ComponentModel.ISupportInitialize)_windowGrid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
