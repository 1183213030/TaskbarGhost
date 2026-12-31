#nullable enable

namespace TaskbarGhost.UI;

partial class MainForm
{
    private readonly System.ComponentModel.IContainer? components = null;
    private DataGridView _windowGrid = null!;
    private Button _hideTaskbarButton = null!;
    private Button _hideWindowButton = null!;
    private Button _restoreSelectedButton = null!;
    private Button _restoreAllButton = null!;
    private Button _refreshButton = null!;
    private Label _statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _trayContextMenu.Dispose();
            _windowManager.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _windowGrid = new DataGridView();
        _hideTaskbarButton = new Button();
        _hideWindowButton = new Button();
        _restoreSelectedButton = new Button();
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
        _hideTaskbarButton.Size = new Size(124, 34);
        _hideTaskbarButton.Text = "仅隐藏任务栏";
        _hideTaskbarButton.UseVisualStyleBackColor = true;
        _hideTaskbarButton.Click += HideTaskbarButton_Click;

        _hideWindowButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _hideWindowButton.Location = new Point(156, 20);
        _hideWindowButton.Size = new Size(116, 34);
        _hideWindowButton.Text = "隐藏窗口";
        _hideWindowButton.UseVisualStyleBackColor = true;
        _hideWindowButton.Click += HideWindowButton_Click;

        _restoreSelectedButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _restoreSelectedButton.Location = new Point(284, 20);
        _restoreSelectedButton.Size = new Size(124, 34);
        _restoreSelectedButton.Text = "恢复选中窗口";
        _restoreSelectedButton.UseVisualStyleBackColor = true;
        _restoreSelectedButton.Click += RestoreSelectedButton_Click;

        _restoreAllButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _restoreAllButton.Location = new Point(420, 20);
        _restoreAllButton.Size = new Size(124, 34);
        _restoreAllButton.Text = "恢复全部窗口";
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
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.Title), HeaderText = "窗口标题", FillWeight = 22 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ProcessName), HeaderText = "进程", FillWeight = 12 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.WindowStatusText), HeaderText = "窗口状态", FillWeight = 9 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.TaskbarStatusText), HeaderText = "任务栏状态", FillWeight = 12 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ExecutablePath), HeaderText = "可执行文件路径", FillWeight = 26 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.HandleHex), HeaderText = "HWND", FillWeight = 9 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ProcessId), HeaderText = "PID", FillWeight = 6 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(TaskbarGhost.Models.WindowListItem.ClassName), HeaderText = "窗口类名", FillWeight = 12 });

        Controls.Add(_windowGrid);
        Controls.Add(_hideTaskbarButton);
        Controls.Add(_hideWindowButton);
        Controls.Add(_restoreSelectedButton);
        Controls.Add(_restoreAllButton);
        Controls.Add(_refreshButton);
        Controls.Add(_statusLabel);

        ((System.ComponentModel.ISupportInitialize)_windowGrid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
