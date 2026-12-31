using System.Diagnostics;
using Microsoft.Win32;
using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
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
    private readonly LoggingService _logger;
    private readonly StartupService _startupService;
    private readonly ShortcutService _shortcutService;
    private readonly WindowManager _windowManager;
    private readonly RuleEngine _ruleEngine;
    private readonly HotKeyManager _hotKeyManager = new();
    private readonly BindingSource _windowBindingSource = new();
    private readonly BindingSource _rulesBindingSource = new();
    private readonly BindingSource _hiddenBindingSource = new();
    private readonly TrayContextMenu _trayContextMenu;
    private readonly QuickRestoreForm _quickRestoreForm;
    private readonly System.Windows.Forms.Timer _scanTimer = new();
    private readonly uint _taskbarCreatedMessage;

    private AppSettings _settings;
    private List<WindowListItem> _allCurrentWindows = new();
    private WindowListFilter _currentFilter = WindowListFilter.All;
    private bool _syncingToggle;
    private bool _isScanInFlight;
    private bool _isClosing;
    private bool _explicitExitRequested;
    private bool _powerEventsHooked;

    public MainForm()
        : this(new ConfigurationService(), null, null, null, null)
    {
    }

    internal MainForm(
        ConfigurationService configurationService,
        RecoveryService? recoveryService = null,
        LoggingService? logger = null,
        StartupService? startupService = null,
        ShortcutService? shortcutService = null)
    {
        _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
        _logger = logger ?? new LoggingService();
        _startupService = startupService ?? new StartupService();
        _shortcutService = shortcutService ?? new ShortcutService();
        _windowManager = new WindowManager(recoveryService, _logger);
        _taskbarCreatedMessage = HotKeyManager.RegisterTaskbarCreatedMessage();

        _settings = _configurationService.Load();
        _ruleEngine = new RuleEngine(_settings.Rules, _settings.AutoRulesEnabled);

        InitializeComponent();
        Icon = TrayContextMenu.CreateAppIcon();

        _quickRestoreForm = new QuickRestoreForm(
            () => _allCurrentWindows.Where(static i => i.DisplayMode != WindowDisplayMode.Normal).ToList(),
            OpenOrFocusWindowPreservingTaskbar,
            RestoreManagedWindowAndFocus,
            RestoreAllManagedWindows,
            ShowFromTray);

        _trayContextMenu = new TrayContextMenu(
            () => _windowManager.GetHiddenWindows(),
            () => _windowManager.GetTaskbarOnlyWindows());
        _trayContextMenu.QuickRestoreRequested += (_, _) => OpenQuickRestorePopup();
        _trayContextMenu.ToggleMainWindowRequested += TrayContextMenu_ToggleMainWindowRequested;
        _trayContextMenu.FocusTaskbarOnlyWindowRequested += (_, handle) => OpenOrFocusWindowPreservingTaskbar(handle);
        _trayContextMenu.RestoreWindowRequested += TrayContextMenu_RestoreWindowRequested;
        _trayContextMenu.RestoreAllRequested += TrayContextMenu_RestoreAllRequested;
        _trayContextMenu.ToggleAutoRulesRequested += TrayContextMenu_ToggleAutoRulesRequested;
        _trayContextMenu.OpenSettingsRequested += TrayContextMenu_OpenSettingsRequested;
        _trayContextMenu.ExitRequested += TrayContextMenu_ExitRequested;

        _windowGrid.DataSource = _windowBindingSource;
        _windowGrid.SelectionChanged += (_, _) => UpdateActionButtonStates();
        _rulesGrid.DataSource = _rulesBindingSource;
        _hiddenGrid.DataSource = _hiddenBindingSource;

        _configPathValueLabel.Text = $"配置文件：{_configurationService.ConfigFilePath}  |  日志目录：{_logger.LogDirectory}";
        SyncSettingsControls();
        RefreshRulesView();
        RefreshWindowsSync();

        _scanTimer.Interval = _settings.ScanIntervalMs;
        _scanTimer.Tick += ScanTimer_Tick;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!_isClosing && _settings is not null && Visible)
        {
            RegisterConfiguredHotKeys(showConflictInStatus: false);
            ApplySelfTaskbarVisibility();
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _trayContextMenu.Visible = true;
        _trayContextMenu.UpdateMainWindowVisibility(true);

        var recoveryReport = _windowManager.RunStartupRecovery();
        if (recoveryReport.TotalFound > 0)
        {
            var msg = recoveryReport.FailedCount == 0
                ? $"已从上次异常状态恢复 {recoveryReport.RestoredCount} 个窗口（清理失效记录 {recoveryReport.StaleCleanedCount} 条）。"
                : $"启动恢复：成功 {recoveryReport.RestoredCount} 个，失败 {recoveryReport.FailedCount} 个（已保留未恢复记录，详见日志）。";
            RefreshWindowsSync(actionMessage: msg);
        }

        ApplySelfTaskbarVisibility();
        RegisterConfiguredHotKeys(showConflictInStatus: true);
        HookSystemEvents();
        _scanTimer.Start();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_isClosing && _settings.MinimizeToTray && WindowState == FormWindowState.Minimized && Visible)
        {
            HideToTray();
        }
    }

    public void HideToTray()
    {
        if (_isClosing || IsDisposed)
        {
            return;
        }

        _trayContextMenu.Visible = true;
        Hide();
        _trayContextMenu.UpdateMainWindowVisibility(false);
        _logger.Info("TaskbarGhost 主界面已隐藏到系统托盘。");
    }

    public void ShowFromTray()
    {
        if (_isClosing || IsDisposed)
        {
            return;
        }

        if (!Visible)
        {
            Show();
        }

        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Activate();
        ApplySelfTaskbarVisibility();
        _trayContextMenu.UpdateMainWindowVisibility(true);
        RefreshWindowsSync();
    }

    private void ApplySelfTaskbarVisibility()
    {
        if (IsHandleCreated && Visible)
        {
            _windowManager.SetSelfTaskbarButtonHidden(Handle, _settings.HideSelfFromTaskbar);
        }

        UpdateSelfTaskbarButtonText();
    }

    private void UpdateSelfTaskbarButtonText()
    {
        _headerToggleSelfTaskbarButton.Text = _settings.HideSelfFromTaskbar ? "显示自身任务栏" : "隐藏自身任务栏";
        _headerToggleSelfTaskbarButton.Variant = _settings.HideSelfFromTaskbar
            ? PillButtonVariant.Primary
            : PillButtonVariant.Secondary;
    }

    private void HeaderToggleSelfTaskbarButton_Click(object? sender, EventArgs e)
    {
        _settings.HideSelfFromTaskbar = !_settings.HideSelfFromTaskbar;
        SyncSettingsControls();
        ApplySelfTaskbarVisibility();
        PersistSettings();
        SetStatus(_settings.HideSelfFromTaskbar
            ? "已隐藏 TaskbarGhost 自身的任务栏图标（主窗口保持显示，Alt+Tab 仍可切换）。"
            : "已恢复显示 TaskbarGhost 自身的任务栏图标。");
    }

    public void ExitApplication()
    {
        _explicitExitRequested = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_explicitExitRequested &&
            e.CloseReason == CloseReason.UserClosing &&
            _settings.CloseToTray)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        _isClosing = true;
        _quickRestoreForm.Hide();
        _scanTimer.Stop();
        PersistSettings();
        _ruleEngine.AutoRulesEnabled = false;
        _hotKeyManager.UnregisterAll();

        var restoreResults = _windowManager.RestoreAllManagedWindows();
        var failedRestores = restoreResults
            .Where(static r => !r.IsSuccess && r.Status != WindowOperationStatus.WindowNotFound && r.Status != WindowOperationStatus.ProcessMismatch)
            .ToList();

        if (failedRestores.Count > 0)
        {
            var detailText = string.Join(Environment.NewLine, failedRestores.Select(static r => $"- [0x{r.Handle:X}] {r.Message}"));
            _logger.Error($"退出恢复存在 {failedRestores.Count} 项失败，已保留持久化恢复记录：{detailText}");

            if (e.CloseReason != CloseReason.WindowsShutDown)
            {
                MessageBox.Show(
                    this,
                    $"以下受控窗口未能完成恢复，状态记录已保留，下次启动 TaskbarGhost 将自动重试恢复：\n\n{detailText}",
                    "窗口恢复告警",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        _trayContextMenu.Visible = false;
        CleanupSystemHooks();
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (HotKeyManager.IsHotKeyMessage(m.Msg))
        {
            if (_hotKeyManager.TryResolveAction(m.WParam.ToInt32(), out var action))
            {
                HandleHotKeyAction(action);
                return;
            }
        }
        else if (_taskbarCreatedMessage != 0 && m.Msg == (int)_taskbarCreatedMessage)
        {
            HandleExplorerRestartMessage();
        }

        base.WndProc(ref m);
    }

    private void HookSystemEvents()
    {
        if (_powerEventsHooked)
        {
            return;
        }

        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        _powerEventsHooked = true;
    }

    private void CleanupSystemHooks()
    {
        if (!_powerEventsHooked)
        {
            return;
        }

        SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        _powerEventsHooked = false;
    }

    private void SystemEvents_PowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.Resume || _isClosing || IsDisposed)
        {
            return;
        }

        _logger.Info("检测到系统从休眠/睡眠恢复，正在重新校验受控窗口与任务栏状态。");
        if (InvokeRequired)
        {
            BeginInvoke(HandleExplorerRestartMessage);
        }
        else
        {
            HandleExplorerRestartMessage();
        }
    }

    private void HandleExplorerRestartMessage()
    {
        if (_isClosing || IsDisposed)
        {
            return;
        }

        var results = _windowManager.HandleExplorerRestart();
        ApplySelfTaskbarVisibility();
        _trayContextMenu.Visible = false;
        _trayContextMenu.Visible = true;

        var succeeded = results.Count(static r => r.Status == WindowOperationStatus.Succeeded);
        var failed = results.Count(static r => !r.IsSuccess);
        var msg = results.Count == 0
            ? "检测到 Explorer 重启，已重新初始化 ITaskbarList。"
            : $"检测到 Explorer 重启，已重新应用任务栏状态（成功 {succeeded} 项，失败 {failed} 项）。";
        RefreshWindowsSync(actionMessage: msg);
    }

    private void HandleHotKeyAction(HotKeyAction action)
    {
        switch (action)
        {
            case HotKeyAction.HideActiveWindow:
                var hideResult = _windowManager.HideActiveForegroundWindow(_settings.HotKeyHideActiveMode);
                RefreshWindowsSync(hideResult.Handle == nint.Zero ? null : hideResult.Handle, hideResult.Message);
                break;

            case HotKeyAction.OpenRestoreList:
                OpenQuickRestorePopup();
                break;

            case HotKeyAction.RestoreAll:
                RestoreAllManagedWindows();
                break;

            case HotKeyAction.ToggleMainWindow:
                TrayContextMenu_ToggleMainWindowRequested(this, EventArgs.Empty);
                break;
        }
    }

    public void OpenQuickRestorePopup()
    {
        if (_isClosing || IsDisposed)
        {
            return;
        }

        RefreshWindowsSync();
        _quickRestoreForm.ShowAndRefresh();
    }

    private void OpenOrFocusWindowPreservingTaskbar(nint windowHandle)
    {
        var ok = _windowManager.BringWindowToFrontPreservingTaskbarState(windowHandle);
        RefreshWindowsSync(windowHandle, ok
            ? "已置前打开窗口（无任务栏模式保持隐藏任务栏图标）。"
            : "无法定位或打开目标窗口，可能已关闭。");
    }

    private void RestoreManagedWindowAndFocus(nint windowHandle)
    {
        _ruleEngine.MarkUserOverride(windowHandle);
        var result = _windowManager.RestoreManagedWindow(windowHandle);
        _windowManager.FocusWindow(windowHandle);
        RefreshWindowsSync(windowHandle, result.Message);
    }

    private void RegisterConfiguredHotKeys(bool showConflictInStatus)
    {
        if (!IsHandleCreated)
        {
            return;
        }

        var bindings = new Dictionary<HotKeyAction, string>
        {
            [HotKeyAction.HideActiveWindow] = _settings.HotKeyHideActive,
            [HotKeyAction.OpenRestoreList] = _settings.HotKeyOpenRestoreList,
            [HotKeyAction.RestoreAll] = _settings.HotKeyRestoreAll,
            [HotKeyAction.ToggleMainWindow] = _settings.HotKeyToggleMainWindow
        };

        var results = _hotKeyManager.RegisterAll(Handle, bindings);
        var conflicts = results.Where(static r => !r.Succeeded).ToList();

        if (conflicts.Count == 0)
        {
            _hotKeyStatusLabel.ForeColor = Color.FromArgb(21, 128, 61);
            _hotKeyStatusLabel.Text = $"全局快捷键已生效：隐藏({_settings.HotKeyHideActive}) · 快速打开({_settings.HotKeyOpenRestoreList}) · 全恢复({_settings.HotKeyRestoreAll}) · 显隐主界面({_settings.HotKeyToggleMainWindow})";
            _logger.Info("全局快捷键注册成功。");
        }
        else
        {
            var conflictSummary = string.Join("；", conflicts.Select(static c => c.Message));
            _hotKeyStatusLabel.ForeColor = UiTheme.DangerRed;
            _hotKeyStatusLabel.Text = conflictSummary;
            _logger.Warn($"全局快捷键存在冲突或格式错误：{conflictSummary}");
            if (showConflictInStatus)
            {
                SetStatus($"快捷键提示：{conflictSummary}");
            }
        }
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
            NavPage.Hidden => "无任务栏 / 已隐藏窗口",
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

    private void RefreshButton_Click(object? sender, EventArgs e) =>
        RefreshWindowsSync(actionMessage: "窗口列表与浏览器标签页已刷新。", forceRefreshBrowserTabs: true);

    private void FocusSelectedWindow_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        OpenOrFocusWindowPreservingTaskbar(selected.Handle);
    }

    private void WindowGrid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0)
        {
            FocusSelectedWindow_Click(sender, EventArgs.Empty);
        }
    }

    private void BatchProfileHideTaskbar_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        var visibleWindows = _allCurrentWindows.Select(static item => item.Window).ToList();
        foreach (var w in visibleWindows.Where(w => WindowManager.IsSameProfileGroup(selected.Window, w)))
        {
            _ruleEngine.ClearUserOverride(w.Handle);
        }

        var results = _windowManager.HideProfileTaskbarButtons(selected.Window, visibleWindows);
        var changed = results.Count(static r => r.ChangedState);
        var groupName = string.IsNullOrWhiteSpace(selected.ProfileName) ? selected.ProcessName : $"{selected.ProcessName} [{selected.ProfileName}]";
        RefreshWindowsSync(selected.Handle, $"配置分组 {groupName} 批量隐藏任务栏完成（变更 {changed} / {results.Count} 个窗口）。");
    }

    private void BatchProfileHideWindow_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        var visibleWindows = _allCurrentWindows.Select(static item => item.Window).ToList();
        foreach (var w in visibleWindows.Where(w => WindowManager.IsSameProfileGroup(selected.Window, w)))
        {
            _ruleEngine.ClearUserOverride(w.Handle);
        }

        var results = _windowManager.HideProfileWindows(selected.Window, visibleWindows);
        var changed = results.Count(static r => r.ChangedState);
        var groupName = string.IsNullOrWhiteSpace(selected.ProfileName) ? selected.ProcessName : $"{selected.ProcessName} [{selected.ProfileName}]";
        RefreshWindowsSync(selected.Handle, $"配置分组 {groupName} 批量隐藏窗口完成（变更 {changed} / {results.Count} 个窗口）。");
    }

    private void BatchProfileRestore_Click(object? sender, EventArgs e)
    {
        var selected = GetSelectedWindowItem();
        if (selected is null)
        {
            return;
        }

        var allWindows = _allCurrentWindows.Select(static item => item.Window).ToList();
        foreach (var w in allWindows.Where(w => WindowManager.IsSameProfileGroup(selected.Window, w)))
        {
            _ruleEngine.MarkUserOverride(w.Handle);
        }

        var results = _windowManager.RestoreProfileWindows(selected.Window, allWindows);
        var changed = results.Count(static r => r.ChangedState);
        var groupName = string.IsNullOrWhiteSpace(selected.ProfileName) ? selected.ProcessName : $"{selected.ProcessName} [{selected.ProfileName}]";
        RefreshWindowsSync(selected.Handle, $"配置分组 {groupName} 批量恢复完成（恢复 {changed} 个窗口）。");
    }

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
            ProfileFilter = selected.ProfileName,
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

    private void HiddenPageFocusButton_Click(object? sender, EventArgs e)
    {
        if (_hiddenGrid.CurrentRow?.DataBoundItem is not WindowListItem item)
        {
            return;
        }

        OpenOrFocusWindowPreservingTaskbar(item.Handle);
    }

    private void HiddenPageRestoreButton_Click(object? sender, EventArgs e)
    {
        if (_hiddenGrid.CurrentRow?.DataBoundItem is not WindowListItem item)
        {
            return;
        }

        RestoreManagedWindowAndFocus(item.Handle);
    }

    private void RestoreAllButton_Click(object? sender, EventArgs e) => RestoreAllManagedWindows();

    private void AutoRulesToggle_CheckedChanged(object? sender, EventArgs e) => SetAutoRulesEnabled(_autoRulesToggle.Checked);

    private void SettingsAutoRulesToggle_CheckedChanged(object? sender, EventArgs e) => SetAutoRulesEnabled(_settingsAutoRulesToggle.Checked);

    private void StartupToggle_CheckedChanged(object? sender, EventArgs e)
    {
        if (_syncingToggle)
        {
            return;
        }

        var ok = _startupService.SetEnabled(_startupToggle.Checked, out var message);
        if (!ok)
        {
            SyncSettingsControls();
            _logger.Warn(message);
        }
        else
        {
            _logger.Info(message);
        }

        SetStatus(message);
    }

    private void SelfTraySettingToggle_CheckedChanged(object? sender, EventArgs e)
    {
        if (_syncingToggle)
        {
            return;
        }

        _settings.CloseToTray = _closeToTrayToggle.Checked;
        _settings.MinimizeToTray = _minimizeToTrayToggle.Checked;
        _settings.HideSelfFromTaskbar = _hideSelfTaskbarToggle.Checked;
        ApplySelfTaskbarVisibility();

        PersistSettings();
        SetStatus("已更新 TaskbarGhost 自身隐藏与托盘行为设置。");
    }

    private void SaveHotKeysButton_Click(object? sender, EventArgs e)
    {
        _settings.HotKeyHideActive = _hotKeyHideActiveBox.Text.Trim();
        _settings.HotKeyHideActiveMode = _hotKeyHideModeCombo.SelectedIndex == 1
            ? WindowDisplayMode.HideWindow
            : WindowDisplayMode.TaskbarOnly;
        _settings.HotKeyOpenRestoreList = _hotKeyOpenRestoreBox.Text.Trim();
        _settings.HotKeyRestoreAll = _hotKeyRestoreAllBox.Text.Trim();
        _settings.HotKeyToggleMainWindow = _hotKeyToggleMainBox.Text.Trim();
        PersistSettings();
        RegisterConfiguredHotKeys(showConflictInStatus: true);
    }

    private void DesktopShortcutButton_Click(object? sender, EventArgs e)
    {
        var hasShortcut = _shortcutService.HasDesktopShortcut();
        var ok = hasShortcut
            ? _shortcutService.RemoveDesktopShortcut(out var msg)
            : _shortcutService.CreateDesktopShortcut(out msg);
        if (ok) _logger.Info(msg); else _logger.Warn(msg);
        UpdateShortcutControls();
        SetStatus(msg);
    }

    private void StartMenuShortcutButton_Click(object? sender, EventArgs e)
    {
        var hasShortcut = _shortcutService.HasStartMenuShortcut();
        var ok = hasShortcut
            ? _shortcutService.RemoveStartMenuShortcut(out var msg)
            : _shortcutService.CreateStartMenuShortcut(out msg);
        if (ok) _logger.Info(msg); else _logger.Warn(msg);
        UpdateShortcutControls();
        SetStatus(msg);
    }

    private void UpdateShortcutControls()
    {
        var hasDesktop = _shortcutService.HasDesktopShortcut();
        var hasStartMenu = _shortcutService.HasStartMenuShortcut();

        _desktopShortcutButton.Text = hasDesktop ? "移除桌面快捷方式" : "创建桌面快捷方式";
        _desktopShortcutButton.Variant = hasDesktop ? PillButtonVariant.Secondary : PillButtonVariant.Primary;

        _startMenuShortcutButton.Text = hasStartMenu ? "移除开始菜单快捷方式" : "创建开始菜单快捷方式";
        _shortcutStatusLabel.Text = $"桌面快捷方式：{(hasDesktop ? "已创建" : "未创建")}   |   开始菜单快捷方式：{(hasStartMenu ? "已创建" : "未创建")}";
    }

    private void OpenLogsFolderButton_Click(object? sender, EventArgs e)
    {
        Directory.CreateDirectory(_logger.LogDirectory);
        Process.Start(new ProcessStartInfo("explorer.exe", _logger.LogDirectory) { UseShellExecute = true });
    }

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
        RegisterConfiguredHotKeys(showConflictInStatus: false);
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

    private void TrayContextMenu_ToggleMainWindowRequested(object? sender, EventArgs e)
    {
        if (Visible && WindowState != FormWindowState.Minimized)
        {
            HideToTray();
        }
        else
        {
            ShowFromTray();
        }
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
        ShowFromTray();
        SwitchPage(NavPage.Settings);
    }

    private void TrayContextMenu_ExitRequested(object? sender, EventArgs e) => ExitApplication();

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
            _startupToggle.Checked = _startupService.IsEnabled();
            _closeToTrayToggle.Checked = _settings.CloseToTray;
            _minimizeToTrayToggle.Checked = _settings.MinimizeToTray;
            _hideSelfTaskbarToggle.Checked = _settings.HideSelfFromTaskbar;
            _scanIntervalInput.Value = Math.Clamp(_settings.ScanIntervalMs, AppSettings.MinScanIntervalMs, AppSettings.MaxScanIntervalMs);
            _hotKeyHideActiveBox.Text = _settings.HotKeyHideActive;
            _hotKeyHideModeCombo.SelectedIndex = _settings.HotKeyHideActiveMode == WindowDisplayMode.HideWindow ? 1 : 0;
            _hotKeyOpenRestoreBox.Text = _settings.HotKeyOpenRestoreList;
            _hotKeyRestoreAllBox.Text = _settings.HotKeyRestoreAll;
            _hotKeyToggleMainBox.Text = _settings.HotKeyToggleMainWindow;
            UpdateSelfTaskbarButtonText();
            UpdateShortcutControls();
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

    private void RefreshWindowsSync(
        nint? preferredSelectionHandle = null,
        string? actionMessage = null,
        bool forceRefreshBrowserTabs = false)
    {
        var discovered = _windowManager.DiscoverVisibleWindows(forceRefreshBrowserTabs);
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
                3 => filtered.Where(i => i.ProfileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.AppUserModelId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ActiveUrl.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.BrowserTabs.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase))),
                _ => filtered.Where(i => i.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ExecutablePath.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ProfileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.AppUserModelId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.ActiveUrl.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                         i.BrowserTabs.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)))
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
        _focusWindowButton.Enabled = selected is not null;
        _focusWindowButton.Text = selected?.DisplayMode == WindowDisplayMode.HideWindow ? "恢复并打开" : "定位窗口";

        UpdateSelectedWindowDetailPanel(selected);
    }

    private void UpdateSelectedWindowDetailPanel(WindowListItem? selected)
    {
        if (selected is null)
        {
            _browserDetailHeaderLabel.Text = "选中任意窗口以查看详细信息；浏览器窗口将自动展示用户配置分组、当前地址与独立标签页列表。";
            _browserDetailTabsLabel.Text = string.Empty;
            return;
        }

        if (selected.HasBrowserDetails)
        {
            var profilePart = string.IsNullOrWhiteSpace(selected.ProfileName)
                ? "未识别配置"
                : string.IsNullOrWhiteSpace(selected.AppUserModelId)
                    ? selected.ProfileName
                    : $"{selected.ProfileName} ({selected.AppUserModelId})";
            var urlPart = string.IsNullOrWhiteSpace(selected.ActiveUrl) ? "无地址栏 URL" : selected.ActiveUrl;
            _browserDetailHeaderLabel.Text = $"浏览器配置：{profilePart}   |   当前地址：{urlPart}";

            if (selected.BrowserTabs.Count > 0)
            {
                var numberedTabs = selected.BrowserTabs.Select((tab, idx) => $"{idx + 1}. {tab}");
                _browserDetailTabsLabel.Text = $"窗口内独立标签页（{selected.BrowserTabs.Count} 个）：{string.Join("   |   ", numberedTabs)}";
            }
            else
            {
                _browserDetailTabsLabel.Text = $"窗口句柄：{selected.HandleHex}   |   当前窗口无标准标签栏（如独立应用窗口或 DevTools）";
            }
        }
        else
        {
            _browserDetailHeaderLabel.Text = $"{selected.ProcessName}  ({selected.HandleHex} · PID {selected.ProcessId})  -  {selected.Title}";
            _browserDetailTabsLabel.Text = string.IsNullOrWhiteSpace(selected.ExecutablePath)
                ? $"窗口类名：{selected.ClassName}（受保护或高权限进程，路径不可读）"
                : $"路径：{selected.ExecutablePath}   |   类名：{selected.ClassName}";
        }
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
        var hasSelection = _hiddenGrid.CurrentRow?.DataBoundItem is WindowListItem;
        _hiddenPageFocusButton.Enabled = hasSelection;
        _hiddenPageRestoreButton.Enabled = hasSelection;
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
