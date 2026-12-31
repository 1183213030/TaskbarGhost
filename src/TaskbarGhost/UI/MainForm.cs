using TaskbarGhost.Core;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

public partial class MainForm : Form
{
    private readonly WindowManager _windowManager = new();
    private readonly BindingSource _windowBindingSource = new();
    private readonly TrayContextMenu _trayContextMenu;

    public MainForm()
    {
        InitializeComponent();

        _trayContextMenu = new TrayContextMenu(() => _windowManager.GetHiddenWindows());
        _trayContextMenu.OpenMainWindowRequested += TrayContextMenu_OpenMainWindowRequested;
        _trayContextMenu.RestoreWindowRequested += TrayContextMenu_RestoreWindowRequested;
        _trayContextMenu.RestoreAllRequested += TrayContextMenu_RestoreAllRequested;
        _trayContextMenu.ExitRequested += TrayContextMenu_ExitRequested;

        _windowGrid.DataSource = _windowBindingSource;
        _windowGrid.SelectionChanged += WindowGrid_SelectionChanged;
        RefreshWindows();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _trayContextMenu.Visible = true;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _windowManager.RestoreAllManagedWindows();
        _trayContextMenu.Visible = false;
        base.OnFormClosing(e);
    }

    private void RefreshButton_Click(object? sender, EventArgs e) => RefreshWindows();

    private void HideTaskbarButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            _statusLabel.Text = "请先在列表中选择一个窗口。";
            return;
        }

        var result = _windowManager.HideTaskbarButton(selected.Window);
        RefreshWindows(selected.Handle, result.Message);
    }

    private void HideWindowButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            _statusLabel.Text = "请先在列表中选择一个窗口。";
            return;
        }

        var result = _windowManager.HideWindow(selected.Window);
        RefreshWindows(selected.Handle, result.Message);
    }

    private void RestoreSelectedButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            _statusLabel.Text = "请先在列表中选择一个窗口。";
            return;
        }

        var result = _windowManager.RestoreManagedWindow(selected.Handle);
        RefreshWindows(selected.Handle, result.Message);
    }

    private void RestoreAllButton_Click(object? sender, EventArgs e) => RestoreAllManagedWindows();

    private void TrayContextMenu_OpenMainWindowRequested(object? sender, EventArgs e)
    {
        if (!Visible)
        {
            Show();
        }

        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Activate();
        RefreshWindows();
    }

    private void TrayContextMenu_RestoreWindowRequested(object? sender, nint windowHandle)
    {
        var result = _windowManager.RestoreWindow(windowHandle);
        RefreshWindows(windowHandle, result.Message);
    }

    private void TrayContextMenu_RestoreAllRequested(object? sender, EventArgs e) => RestoreAllManagedWindows();

    private void TrayContextMenu_ExitRequested(object? sender, EventArgs e) => Close();

    private void RestoreAllManagedWindows()
    {
        var results = _windowManager.RestoreAllManagedWindows();
        var succeeded = results.Count(static r => r.Status == WindowOperationStatus.Succeeded);
        var failed = results.Count(static r => !r.IsSuccess && r.Status != WindowOperationStatus.WindowNotFound);
        var message = results.Count == 0
            ? "当前没有需要恢复的受控窗口。"
            : failed == 0
                ? $"已恢复全部受控窗口与任务栏按钮（成功 {succeeded} 项）。"
                : $"已尝试恢复全部受控窗口（成功 {succeeded} 项，失败 {failed} 项，失败项已保留状态记录）。";

        RefreshWindows(GetSelectedWindowItem()?.Handle, message);
    }

    private void WindowGrid_SelectionChanged(object? sender, EventArgs e) => UpdateActionButtonStates();

    private WindowListItem? GetSelectedWindowItem()
    {
        if (_windowGrid.CurrentRow?.DataBoundItem is WindowListItem item)
        {
            return item;
        }

        return null;
    }

    private void RefreshWindows(nint? preferredSelectionHandle = null, string? actionMessage = null)
    {
        var handleToSelect = preferredSelectionHandle ?? GetSelectedWindowItem()?.Handle;
        var items = _windowManager.GetCurrentWindows().ToList();

        _windowBindingSource.DataSource = items;

        if (handleToSelect.HasValue && handleToSelect.Value != nint.Zero)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Handle == handleToSelect.Value)
                {
                    _windowGrid.ClearSelection();
                    _windowGrid.Rows[i].Selected = true;
                    _windowGrid.CurrentCell = _windowGrid.Rows[i].Cells[0];
                    break;
                }
            }
        }

        UpdateActionButtonStates();
        _trayContextMenu.RefreshMenu(_windowManager.HiddenWindowCount, _windowManager.HiddenTaskbarOnlyCount);

        var summary = $"共 {items.Count} 个窗口 | 已隐藏窗口：{_windowManager.HiddenWindowCount} | 仅隐藏任务栏：{_windowManager.HiddenTaskbarOnlyCount}";
        _statusLabel.Text = string.IsNullOrWhiteSpace(actionMessage)
            ? summary
            : $"{summary} | {actionMessage}";
    }

    private void UpdateActionButtonStates()
    {
        var selected = GetSelectedWindowItem();
        _hideTaskbarButton.Enabled = selected is not null && selected.DisplayMode == WindowDisplayMode.Normal;
        _hideWindowButton.Enabled = selected is not null && selected.DisplayMode != WindowDisplayMode.HideWindow;
        _restoreSelectedButton.Enabled = selected is not null && selected.DisplayMode != WindowDisplayMode.Normal;
        _restoreAllButton.Enabled = _windowManager.TotalManagedCount > 0;
    }
}
