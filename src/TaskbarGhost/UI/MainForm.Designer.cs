#nullable enable

namespace TaskbarGhost.UI;

partial class MainForm
{
    private readonly System.ComponentModel.IContainer? components = null;
    private DataGridView _windowGrid = null!;
    private Button _hideTaskbarButton = null!;
    private Button _restoreTaskbarButton = null!;
    private Button _restoreAllButton = null!;
    private Button _refreshButton = null!;
    private Label _statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _taskbarManager.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _windowGrid = new DataGridView();
        _hideTaskbarButton = new Button();
        _restoreTaskbarButton = new Button();
        _restoreAllButton = new Button();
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

        _hideTaskbarButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _hideTaskbarButton.Location = new Point(20, 20);
        _hideTaskbarButton.Size = new Size(132, 34);
        _hideTaskbarButton.Text = "隐藏任务栏按钮";
        _hideTaskbarButton.UseVisualStyleBackColor = true;
        _hideTaskbarButton.Click += HideTaskbarButton_Click;

        _restoreTaskbarButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _restoreTaskbarButton.Location = new Point(164, 20);
        _restoreTaskbarButton.Size = new Size(132, 34);
        _restoreTaskbarButton.Text = "恢复任务栏按钮";
        _restoreTaskbarButton.UseVisualStyleBackColor = true;
        _restoreTaskbarButton.Click += RestoreTaskbarButton_Click;

        _restoreAllButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _restoreAllButton.Location = new Point(308, 20);
        _restoreAllButton.Size = new Size(116, 34);
        _restoreAllButton.Text = "恢复全部";
        _restoreAllButton.UseVisualStyleBackColor = true;
        _restoreAllButton.Click += RestoreAllButton_Click;

        _refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _refreshButton.Location = new Point(920, 20);
        _refreshButton.Size = new Size(96, 34);
        _refreshButton.Text = "刷新列表";
        _refreshButton.UseVisualStyleBackColor = true;
        _refreshButton.Click += RefreshButton_Click;

        _statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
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
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.Title), HeaderText = "窗口标题", FillWeight = 24 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ProcessName), HeaderText = "进程", FillWeight = 13 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.TaskbarStatusText), HeaderText = "任务栏状态", FillWeight = 12 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ExecutablePath), HeaderText = "可执行文件路径", FillWeight = 30 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.HandleHex), HeaderText = "HWND", FillWeight = 10 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ProcessId), HeaderText = "PID", FillWeight = 7 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ClassName), HeaderText = "窗口类名", FillWeight = 14 });

        Controls.Add(_windowGrid);
        Controls.Add(_hideTaskbarButton);
        Controls.Add(_restoreTaskbarButton);
        Controls.Add(_restoreAllButton);
        Controls.Add(_refreshButton);
        Controls.Add(_statusLabel);

        ((System.ComponentModel.ISupportInitialize)_windowGrid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
