using System.Diagnostics;
using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Services;

namespace TaskbarGhost.UI;

public partial class MainForm : Form
{
    private enum NavPage
    {
        Windows,
        Rules,
        Hidden,
        Settings
    }

    private enum WindowListFilter
    {
        All,
        TaskbarOnly,
        HiddenOnly
    }

    private readonly ConfigurationService _configurationService;
    private readonly WindowManager _windowManager = new();
    private readonly RuleEngine _ruleEngine;
    private readonly BindingSource _windowBindingSource = new();
    private readonly BindingSource _rulesBindingSource = new();
    private readonly BindingSource _hiddenBindingSource = new();
    private readonly TrayContextMenu _trayContextMenu;
    private readonly System.Windows.Forms.Timer _scanTimer = new();

    private AppSettings _settings;
    private List<WindowListItem> _allCurrentWindows = new();
    private WindowListFilter _currentFilter = WindowListFilter.All;
    private bool _syncingToggle;
    private bool _isScanInFlight;
    private bool _isClosing;

    public MainForm()
        : this(new ConfigurationService())
    {
    }

    internal MainForm(ConfigurationService configurationService)
    {
        _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
        _settings = _configurationService.Load();
        _ruleEngine = new RuleEngine(_settings.Rules, _settings.AutoRulesEnabled);

        InitializeComponent();
        Icon = TrayContextMenu.CreateAppIcon();

        _trayContextMenu = new TrayContextMenu(() => _windowManager.GetHiddenWindows());
        _trayContextMenu.OpenMainWindowRequested += TrayContextMenu_OpenMainWindowRequested;
        _trayContextMenu.RestoreWindowRequested += TrayContextMenu_RestoreWindowRequested;
        _trayContextMenu.RestoreAllRequested += TrayContextMenu_RestoreAllRequested;
        _trayContextMenu.ToggleAutoRulesRequested += TrayContextMenu_ToggleAutoRulesRequested;
        _trayContextMenu.OpenSettingsRequested += TrayContextMenu_OpenSettingsRequested;
        _trayContextMenu.ExitRequested += TrayContextMenu_ExitRequested;

        _windowGrid.DataSource = _windowBindingSource;
        _windowGrid.SelectionChanged += (_, _) => UpdateActionButtonStates();
        _rulesGrid.DataSource = _rulesBindingSource;
        _hiddenGrid.DataSource = _hiddenBindingSource;

        _configPathValueLabel.Text = $"配置文件位置：{_configurationService.ConfigFilePath}";
        SyncSettingsControls();
        RefreshRulesView();
        RefreshWindowsSync();

        _scanTimer.Interval = _settings.ScanIntervalMs;
        _scanTimer.Tick += ScanTimer_Tick;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _trayContextMenu.Visible = true;
        _scanTimer.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _isClosing = true;
        _scanTimer.Stop();
        PersistSettings();
        _ruleEngine.AutoRulesEnabled = false;
        _windowManager.RestoreAllManagedWindows();
        _trayContextMenu.Visible = false;
        base.OnFormClosing(e);
    }

    private void SwitchPage(NavPage page)
    {
        _windowsPage.Visible = page == NavPage.Windows;
        _rulesPage.Visible = page == NavPage.Rules;
        _hiddenPage.Visible = page == NavPage.Hidden;
        _settingsPage.Visible = page == NavPage.Settings;

        _navWindowsButton.IsActive = page == NavPage.Windows;
        _navRulesButton.IsActive = page == NavPage.Rules;
        _navHiddenButton.IsActive = page == NavPage.Hidden;
        _navSettingsButton.IsActive = page == NavPage.Settings;

        _pageTitleLabel.Text = page switch
        {
            NavPage.Rules => "自动规则",
            NavPage.Hidden => "已隐藏窗口",
            NavPage.Settings => "设置",
            _ => "窗口管理"
        };

        if (page == NavPage.Rules)
        {
            RefreshRulesView();
        }
        else if (page == NavPage.Hidden)
        {
            RefreshHiddenView();
        }
    }

    private void SetWindowFilter(WindowListFilter filter)
    {
        _currentFilter = filter;
        _filterAllButton.Variant = filter == WindowListFilter.All ? PillButtonVariant.Primary : PillButtonVariant.Ghost;
        _filterTaskbarButton.Variant = filter == WindowListFilter.TaskbarOnly ? PillButtonVariant.Primary : PillButtonVariant.Ghost;
        _filterHiddenButton.Variant = filter == WindowListFilter.HiddenOnly ? PillButtonVariant.Primary : PillButtonVariant.Ghost;
        ApplyWindowFilterToGrid();
    }

    private async void ScanTimer_Tick(object? sender, EventArgs e)
    {
        if (_isClosing || _isScanInFlight)
        {
            return;
        }

        _isScanInFlight = true;
        try
        {
            var discovered = await Task.Run(() => _windowManager.DiscoverVisibleWindows());
            if (_isClosing || IsDisposed)
            {
                return;
            }

            var autoResults = _windowManager.ApplyAutoRules(discovered, _ruleEngine);
            string? message = null;
            var appliedCount = autoResults.Count(static r => r.ChangedState);
            if (appliedCount > 0)
            {
                message = $"自动规则已处理 {appliedCount} 个新匹配窗口。";
            }

            ApplyDiscoveredWindows(discovered, preferredSelectionHandle: null, actionMessage: message);
        }
        finally
        {
            _isScanInFlight = false;
        }
    }

    private void RefreshButton_Click(object? sender, EventArgs e) => RefreshWindowsSync(actionMessage: "窗口列表已刷新。");

    private void HideTaskbarButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            SetStatus("请先在列表中选择一个窗口。");
            return;
        }

        _ruleEngine.ClearUserOverride(selected.Handle);
        var result = _windowManager.HideTaskbarButton(selected.Window);
        RefreshWindowsSync(selected.Handle, result.Message);
    }

    private void HideWindowButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            SetStatus("请先在列表中选择一个窗口。");
            return;
        }

        _ruleEngine.ClearUserOverride(selected.Handle);
        var result = _windowManager.HideWindow(selected.Window);
        RefreshWindowsSync(selected.Handle, result.Message);
    }

    private void RestoreSelectedButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            SetStatus("请先在列表中选择一个窗口。");
            return;
        }

        _ruleEngine.MarkUserOverride(selected.Handle);
        var result = _windowManager.RestoreManagedWindow(selected.Handle);
        RefreshWindowsSync(selected.Handle, result.Message);
    }

    private void BatchHideTaskbarButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        var visibleWindows = _allCurrentWindows.Select(static item => item.Window).ToList();
        foreach (var w in visibleWindows.Where(w => w.ProcessId == selected.ProcessId))
        {
            _ruleEngine.ClearUserOverride(w.Handle);
        }

        var results = _windowManager.HideProcessTaskbarButtons(selected.ProcessId, visibleWindows);
        var changed = results.Count(static r => r.ChangedState);
        RefreshWindowsSync(selected.Handle, $"进程 {selected.ProcessName} 批量隐藏任务栏按钮完成（变更 {changed} / {results.Count} 个窗口）。");
    }

    private void BatchHideWindowButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        var visibleWindows = _allCurrentWindows.Select(static item => item.Window).ToList();
        foreach (var w in visibleWindows.Where(w => w.ProcessId == selected.ProcessId))
        {
            _ruleEngine.ClearUserOverride(w.Handle);
        }

        var results = _windowManager.HideProcessWindows(selected.ProcessId, visibleWindows);
        var changed = results.Count(static r => r.ChangedState);
        RefreshWindowsSync(selected.Handle, $"进程 {selected.ProcessName} 批量隐藏窗口完成（变更 {changed} / {results.Count} 个窗口）。");
    }

    private void BatchRestoreButton_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        foreach (var item in _allCurrentWindows.Where(i => i.ProcessId == selected.ProcessId))
        {
            _ruleEngine.MarkUserOverride(item.Handle);
        }

        var results = _windowManager.RestoreProcessWindows(selected.ProcessId);
        var changed = results.Count(static r => r.ChangedState);
        RefreshWindowsSync(selected.Handle, $"进程 {selected.ProcessName} 批量恢复完成（恢复 {changed} 个窗口）。");
    }

    private void CreateRuleFromSelectedWindow_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        var existingRule = _ruleEngine.FindRuleByWindow(selected.Window);
        var seedRule = existingRule ?? new WindowRule
        {
            ProcessName = selected.ProcessName,
            ExecutablePath = selected.ExecutablePath,
            Mode = selected.DisplayMode == WindowDisplayMode.Normal ? WindowDisplayMode.TaskbarOnly : selected.DisplayMode,
            Enabled = true,
            AutoApply = !string.IsNullOrWhiteSpace(selected.ExecutablePath)
        };

        using var editor = new RuleEditorForm(_allCurrentWindows.Select(static i => i.Window).ToList(), seedRule);
        if (editor.ShowDialog(this) != DialogResult.OK || editor.ResultRule is null)
        {
            return;
        }

        if (existingRule is not null)
        {
            _ruleEngine.UpdateRule(editor.ResultRule);
        }
        else
        {
            _ruleEngine.AddRule(editor.ResultRule);
        }

        PersistSettings();
        RefreshRulesView();
        UpdateOverviewAndTray();
        SetStatus($"已保存 {editor.ResultRule.ProcessName} 的规则（{editor.ResultRule.ModeDisplayText}）。");
    }

    private void AddRuleButton_Click(object? sender, EventArgs e)
    {
        using var editor = new RuleEditorForm(_allCurrentWindows.Select(static i => i.Window).ToList());
        if (editor.ShowDialog(this) != DialogResult.OK || editor.ResultRule is null)
        {
            return;
        }

        _ruleEngine.AddRule(editor.ResultRule);
        PersistSettings();
        RefreshRulesView();
        UpdateOverviewAndTray();
        SetStatus($"已新增规则：{editor.ResultRule.ProcessName}（{editor.ResultRule.ModeDisplayText}）。");
    }

    private void EditRuleButton_Click(object? sender, EventArgs e)
    {
        var selectedRule = GetSelectedRule();
        if (selectedRule is null)
        {
            return;
        }

        using var editor = new RuleEditorForm(_allCurrentWindows.Select(static i => i.Window).ToList(), selectedRule);
        if (editor.ShowDialog(this) != DialogResult.OK || editor.ResultRule is null)
        {
            return;
        }

        _ruleEngine.UpdateRule(editor.ResultRule);
        PersistSettings();
        RefreshRulesView();
        UpdateOverviewAndTray();
        SetStatus($"已更新规则：{editor.ResultRule.ProcessName}。");
    }

    private void ToggleRuleEnabledButton_Click(object? sender, EventArgs e)
    {
        var selectedRule = GetSelectedRule();
        if (selectedRule is null)
        {
            return;
        }

        var nextEnabled = !selectedRule.Enabled;
        _ruleEngine.SetRuleEnabled(selectedRule.Id, nextEnabled);
        PersistSettings();
        RefreshRulesView();
        UpdateOverviewAndTray();
        SetStatus($"规则“{selectedRule.ProcessName}”已{(nextEnabled ? "启用" : "禁用")}。");
    }

    private void ApplyRuleNowButton_Click(object? sender, EventArgs e)
    {
        var selectedRule = GetSelectedRule();
        if (selectedRule is null)
        {
            return;
        }

        RefreshWindowsSync();
        var results = _windowManager.ApplyRuleManually(selectedRule, _allCurrentWindows, _ruleEngine);
        var changed = results.Count(static r => r.ChangedState);
        var msg = results.Count == 0
            ? $"当前没有匹配规则“{selectedRule.ProcessName}”的运行窗口。"
            : $"已手动应用规则“{selectedRule.ProcessName}”（匹配 {results.Count} 个窗口，变更 {changed} 项）。";
        RefreshWindowsSync(actionMessage: msg);
    }

    private void DeleteRuleButton_Click(object? sender, EventArgs e)
    {
        var selectedRule = GetSelectedRule();
        if (selectedRule is null)
        {
            return;
        }

        _ruleEngine.DeleteRule(selectedRule.Id);
        PersistSettings();
        RefreshRulesView();
        UpdateOverviewAndTray();
        SetStatus($"已删除规则：{selectedRule.ProcessName}。");
    }

    private void HiddenPageRestoreButton_Click(object? sender, EventArgs e)
    {
        if (_hiddenGrid.CurrentRow?.DataBoundItem is not WindowListItem item)
        {
            return;
        }

        _ruleEngine.MarkUserOverride(item.Handle);
        var result = _windowManager.RestoreManagedWindow(item.Handle);
        RefreshWindowsSync(actionMessage: result.Message);
    }

    private void RestoreAllButton_Click(object? sender, EventArgs e) => RestoreAllManagedWindows();

    private void AutoRulesToggle_CheckedChanged(object? sender, EventArgs e) => SetAutoRulesEnabled(_autoRulesToggle.Checked);

    private void SettingsAutoRulesToggle_CheckedChanged(object? sender, EventArgs e) => SetAutoRulesEnabled(_settingsAutoRulesToggle.Checked);

    private void SaveSettingsButton_Click(object? sender, EventArgs e)
    {
        _settings.ScanIntervalMs = (int)_scanIntervalInput.Value;
        _settings.AutoRulesEnabled = _ruleEngine.AutoRulesEnabled;
        _scanTimer.Interval = _settings.ScanIntervalMs;
        PersistSettings();
        UpdateOverviewAndTray();
        SetStatus($"设置已保存（定时扫描间隔：{_settings.ScanIntervalMs} ms）。");
    }

    private void OpenConfigFolderButton_Click(object? sender, EventArgs e)
    {
        var dir = Path.GetDirectoryName(_configurationService.ConfigFilePath);
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }

        Directory.CreateDirectory(dir);
        Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
    }

    private void ResetConfigButton_Click(object? sender, EventArgs e)
    {
        var confirm = MessageBox.Show(
            this,
            "将备份当前配置文件并重置为默认设置与空规则列表，确定继续吗？",
            "重置配置",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        _settings = _configurationService.Reset();
        _ruleEngine.ReplaceRules(_settings.Rules);
        _ruleEngine.AutoRulesEnabled = _settings.AutoRulesEnabled;
        _ruleEngine.ClearAllUserOverrides();
        _scanTimer.Interval = _settings.ScanIntervalMs;

        SyncSettingsControls();
        RefreshRulesView();
        UpdateOverviewAndTray();
        SetStatus("已备份旧配置并重置为默认配置。");
    }

    private void OpenWindowsTaskbarSettingsButton_Click(object? sender, EventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetStatus($"无法打开 Windows 任务栏设置：{ex.Message}");
        }
    }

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
        RefreshWindowsSync();
    }

    private void TrayContextMenu_RestoreWindowRequested(object? sender, nint windowHandle)
    {
        _ruleEngine.MarkUserOverride(windowHandle);
        var result = _windowManager.RestoreWindow(windowHandle);
        RefreshWindowsSync(windowHandle, result.Message);
    }

    private void TrayContextMenu_RestoreAllRequested(object? sender, EventArgs e) => RestoreAllManagedWindows();

    private void TrayContextMenu_ToggleAutoRulesRequested(object? sender, EventArgs e) => SetAutoRulesEnabled(!_ruleEngine.AutoRulesEnabled);

    private void TrayContextMenu_OpenSettingsRequested(object? sender, EventArgs e)
    {
        TrayContextMenu_OpenMainWindowRequested(sender, e);
        SwitchPage(NavPage.Settings);
    }

    private void TrayContextMenu_ExitRequested(object? sender, EventArgs e) => Close();

    private void WindowGrid_CellMouseDown(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.RowIndex < _windowGrid.Rows.Count)
        {
            _windowGrid.ClearSelection();
            _windowGrid.Rows[e.RowIndex].Selected = true;
            _windowGrid.CurrentCell = _windowGrid.Rows[e.RowIndex].Cells[0];
        }
    }

    private void WindowGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _windowGrid.Rows.Count)
        {
            return;
        }

        if (_windowGrid.Rows[e.RowIndex].DataBoundItem is not WindowListItem item)
        {
            return;
        }

        var colName = _windowGrid.Columns[e.ColumnIndex].Name;
        if (colName == "ColWindowStatus")
        {
            e.CellStyle!.ForeColor = item.DisplayMode == WindowDisplayMode.HideWindow
                ? UiTheme.WarningAmber
                : Color.FromArgb(21, 128, 61);
        }
        else if (colName == "ColTaskbarStatus")
        {
            e.CellStyle!.ForeColor = item.DisplayMode switch
            {
                WindowDisplayMode.TaskbarOnly => UiTheme.AccentBlue,
                WindowDisplayMode.HideWindow => UiTheme.WarningAmber,
                _ => UiTheme.TextSecondary
            };
        }
    }

    private void SetAutoRulesEnabled(bool enabled)
    {
        if (_syncingToggle)
        {
            return;
        }

        _ruleEngine.AutoRulesEnabled = enabled;
        _settings.AutoRulesEnabled = enabled;
        SyncSettingsControls();
        PersistSettings();
        UpdateOverviewAndTray();
        SetStatus(enabled ? "已启用自动规则引擎。" : "已暂停自动规则引擎。");
    }

    private void SyncSettingsControls()
    {
        _syncingToggle = true;
        try
        {
            _autoRulesToggle.Checked = _ruleEngine.AutoRulesEnabled;
            _settingsAutoRulesToggle.Checked = _ruleEngine.AutoRulesEnabled;
            _scanIntervalInput.Value = Math.Clamp(_settings.ScanIntervalMs, AppSettings.MinScanIntervalMs, AppSettings.MaxScanIntervalMs);
        }
        finally
        {
            _syncingToggle = false;
        }
    }

    private void RestoreAllManagedWindows()
    {
        foreach (var state in _windowManager.GetManagedStates())
        {
            _ruleEngine.MarkUserOverride(state.Handle);
        }

        var results = _windowManager.RestoreAllManagedWindows();
        var succeeded = results.Count(static r => r.Status == WindowOperationStatus.Succeeded);
        var failed = results.Count(static r => !r.IsSuccess && r.Status != WindowOperationStatus.WindowNotFound);
        var message = results.Count == 0
            ? "当前没有需要恢复的受控窗口。"
            : failed == 0
                ? $"已恢复全部受控窗口与任务栏按钮（成功 {succeeded} 项）。"
                : $"已尝试恢复全部受控窗口（成功 {succeeded} 项，失败 {failed} 项，失败项已保留状态记录）。";

        RefreshWindowsSync(GetSelectedWindowItem()?.Handle, message);
    }

    private void RefreshWindowsSync(nint? preferredSelectionHandle = null, string? actionMessage = null)
    {
        var discovered = _windowManager.DiscoverVisibleWindows();
        ApplyDiscoveredWindows(discovered, preferredSelectionHandle, actionMessage);
    }

    private void ApplyDiscoveredWindows(
        IReadOnlyList<WindowInfo> discoveredVisibleWindows,
        nint? preferredSelectionHandle,
        string? actionMessage)
    {
        var handleToSelect = preferredSelectionHandle ?? GetSelectedWindowItem()?.Handle;
        var scrollIndex = _windowGrid.FirstDisplayedScrollingRowIndex;

        _allCurrentWindows = _windowManager.BuildCurrentWindowList(discoveredVisibleWindows).ToList();
        ApplyWindowFilterToGrid(handleToSelect, scrollIndex);
        RefreshHiddenView();
        UpdateOverviewAndTray();

        if (!string.IsNullOrWhiteSpace(actionMessage))
        {
            SetStatus(actionMessage);
        }
        else if (_statusLabel.Text.StartsWith("正在初始化", StringComparison.Ordinal))
        {
            SetStatus($"已发现 {_allCurrentWindows.Count} 个窗口。");
        }
    }

    private void ApplyWindowFilterToGrid(nint? preferredHandle = null, int previousScrollIndex = -1)
    {
        var handleToSelect = preferredHandle ?? GetSelectedWindowItem()?.Handle;
        var query = _searchBox.Text.Trim();
        var scopeIndex = _searchScopeCombo.SelectedIndex;

        IEnumerable<WindowListItem> filtered = _allCurrentWindows;

        filtered = _currentFilter switch
        {
            WindowListFilter.TaskbarOnly => filtered.Where(static i => i.DisplayMode == WindowDisplayMode.TaskbarOnly),
            WindowListFilter.HiddenOnly => filtered.Where(static i => i.DisplayMode == WindowDisplayMode.HideWindow),
            _ => filtered
        };

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = scopeIndex switch
            {
                1 => filtered.Where(i => i.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ExecutablePath.Contains(query, StringComparison.OrdinalIgnoreCase)),
                2 => filtered.Where(i => i.Title.Contains(query, StringComparison.OrdinalIgnoreCase)),
                _ => filtered.Where(i => i.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ExecutablePath.Contains(query, StringComparison.OrdinalIgnoreCase))
            };
        }

        var list = filtered.ToList();
        _windowBindingSource.DataSource = list;

        if (handleToSelect.HasValue && handleToSelect.Value != nint.Zero)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].Handle == handleToSelect.Value)
                {
                    _windowGrid.ClearSelection();
                    _windowGrid.Rows[i].Selected = true;
                    _windowGrid.CurrentCell = _windowGrid.Rows[i].Cells[0];
                    break;
                }
            }
        }

        if (previousScrollIndex >= 0 && previousScrollIndex < _windowGrid.RowCount)
        {
            try
            {
                _windowGrid.FirstDisplayedScrollingRowIndex = previousScrollIndex;
            }
            catch (InvalidOperationException)
            {
            }
        }

        UpdateActionButtonStates();
    }

    private void RefreshRulesView()
    {
        var selectedId = GetSelectedRule()?.Id;
        var rules = _ruleEngine.GetRules().ToList();
        _rulesBindingSource.DataSource = rules;

        if (!string.IsNullOrEmpty(selectedId))
        {
            for (var i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].Id, selectedId, StringComparison.OrdinalIgnoreCase))
                {
                    _rulesGrid.ClearSelection();
                    _rulesGrid.Rows[i].Selected = true;
                    _rulesGrid.CurrentCell = _rulesGrid.Rows[i].Cells[0];
                    break;
                }
            }
        }

        UpdateRuleActionButtonStates();
    }

    private void RefreshHiddenView()
    {
        var managedItems = _allCurrentWindows
            .Where(static i => i.DisplayMode != WindowDisplayMode.Normal)
            .ToList();
        _hiddenBindingSource.DataSource = managedItems;
        UpdateHiddenPageButtonStates();
    }

    private void UpdateOverviewAndTray()
    {
        _statTotalValueLabel.Text = _allCurrentWindows.Count.ToString();
        _statTaskbarValueLabel.Text = _windowManager.HiddenTaskbarOnlyCount.ToString();
        _statHiddenValueLabel.Text = _windowManager.HiddenWindowCount.ToString();
        _statRulesSubLabel.Text = $"已启用 {_ruleEngine.EnabledRuleCount} / {_ruleEngine.RuleCount} 条 · {_settings.ScanIntervalMs / 1000.0:0.#}s 扫描";

        if (_ruleEngine.AutoRulesEnabled)
        {
            _autoRulesStatusBadge.Text = "自动规则运行中";
            _autoRulesStatusBadge.ForeColor = Color.FromArgb(21, 128, 61);
            _autoRulesStatusBadge.BackColor = UiTheme.SuccessSoftGreen;
        }
        else
        {
            _autoRulesStatusBadge.Text = "自动规则已暂停";
            _autoRulesStatusBadge.ForeColor = Color.FromArgb(180, 83, 9);
            _autoRulesStatusBadge.BackColor = UiTheme.WarningSoftAmber;
        }

        _headerRestoreAllButton.Enabled = _windowManager.TotalManagedCount > 0;
        _trayContextMenu.RefreshMenu(
            _windowManager.HiddenWindowCount,
            _windowManager.HiddenTaskbarOnlyCount,
            _ruleEngine.AutoRulesEnabled);
    }

    private void UpdateActionButtonStates()
    {
        var selected = GetSelectedWindowItem();
        _hideTaskbarButton.Enabled = selected is not null && selected.DisplayMode == WindowDisplayMode.Normal;
        _hideWindowButton.Enabled = selected is not null && selected.DisplayMode != WindowDisplayMode.HideWindow;
        _restoreSelectedButton.Enabled = selected is not null && selected.DisplayMode != WindowDisplayMode.Normal;
        _batchHideTaskbarButton.Enabled = selected is not null;
        _batchHideWindowButton.Enabled = selected is not null;
        _batchRestoreButton.Enabled = selected is not null;
        _createRuleFromWindowButton.Enabled = selected is not null;
    }

    private void UpdateRuleActionButtonStates()
    {
        var hasSelection = GetSelectedRule() is not null;
        _editRuleButton.Enabled = hasSelection;
        _toggleRuleEnabledButton.Enabled = hasSelection;
        _applyRuleNowButton.Enabled = hasSelection;
        _deleteRuleButton.Enabled = hasSelection;
    }

    private void UpdateHiddenPageButtonStates()
    {
        _hiddenPageRestoreButton.Enabled = _hiddenGrid.CurrentRow?.DataBoundItem is WindowListItem;
        _hiddenPageRestoreAllButton.Enabled = _windowManager.TotalManagedCount > 0;
    }

    private WindowListItem? GetSelectedWindowItem() =>
        _windowGrid.CurrentRow?.DataBoundItem as WindowListItem;

    private WindowRule? GetSelectedRule() =>
        _rulesGrid.CurrentRow?.DataBoundItem as WindowRule;

    private void PersistSettings()
    {
        _settings.AutoRulesEnabled = _ruleEngine.AutoRulesEnabled;
        _settings.Rules = _ruleEngine.GetRules().ToList();
        _configurationService.Save(_settings);
    }

    private void SetStatus(string message)
    {
        _statusLabel.Text = $"{DateTime.Now:HH:mm:ss}  {message}";
    }
}
