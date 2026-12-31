using TaskbarGhost.Core;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

public partial class MainForm : Form
{
    private readonly WindowDiscoveryService _windowDiscoveryService = new();
    private readonly TaskbarManager _taskbarManager = new();
    private readonly BindingSource _windowBindingSource = new();

    public MainForm()
    {
        InitializeComponent();
        _windowGrid.DataSource = _windowBindingSource;
        _windowGrid.SelectionChanged += WindowGrid_SelectionChanged;
        RefreshWindows();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _taskbarManager.RestoreAllTaskbarButtons();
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

        var result = _taskbarManager.HideTaskbarButton(selected.Window);
        RefreshWindows(selected.Handle, result.Message);
    }

    private void RestoreTaskbarButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            _statusLabel.Text = "请先在列表中选择一个窗口。";
            return;
        }

        var result = _taskbarManager.RestoreTaskbarButton(selected.Handle);
        RefreshWindows(selected.Handle, result.Message);
    }

    private void RestoreAllButton_Click(object? sender, EventArgs e)
    {
        var results = _taskbarManager.RestoreAllTaskbarButtons();
        var succeeded = results.Count(static r => r.Status == WindowOperationStatus.Succeeded);
        var failed = results.Count(static r => !r.IsSuccess && r.Status != WindowOperationStatus.WindowNotFound);
        var message = results.Count == 0
            ? "当前没有已隐藏任务栏按钮的窗口。"
            : failed == 0
                ? $"已恢复全部受控任务栏按钮（成功 {succeeded} 项）。"
                : $"已尝试恢复全部任务栏按钮（成功 {succeeded} 项，失败 {failed} 项，失败项已保留状态记录）。";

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
        _taskbarManager.PruneInvalidWindows();

        var discovered = _windowDiscoveryService.DiscoverWindows();
        var items = discovered
            .Select(window => new WindowListItem(
                window,
                _taskbarManager.GetDisplayMode(window.Handle, window.ProcessId)))
            .ToList();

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

        var summary = $"发现 {items.Count} 个可见顶层窗口 | 已隐藏任务栏按钮：{_taskbarManager.HiddenTaskbarCount}";
        _statusLabel.Text = string.IsNullOrWhiteSpace(actionMessage)
            ? summary
            : $"{summary} | {actionMessage}";
    }

    private void UpdateActionButtonStates()
    {
        var selected = GetSelectedWindowItem();
        _hideTaskbarButton.Enabled = selected is not null && selected.DisplayMode != WindowDisplayMode.TaskbarOnly;
        _restoreTaskbarButton.Enabled = selected is not null && selected.DisplayMode == WindowDisplayMode.TaskbarOnly;
        _restoreAllButton.Enabled = _taskbarManager.HiddenTaskbarCount > 0;
    }
}
