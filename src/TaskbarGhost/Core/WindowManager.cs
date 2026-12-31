using TaskbarGhost.Models;
using TaskbarGhost.Services;

namespace TaskbarGhost.Core;

public sealed class WindowManager : IDisposable
{
    private readonly WindowDiscoveryService _discoveryService;
    private readonly WindowStateStore _stateStore;
    private readonly TaskbarManager _taskbarManager;
    private readonly WindowVisibilityManager _visibilityManager;
    private readonly RecoveryService? _recoveryService;
    private readonly LoggingService? _logger;
    private bool _disposed;

    public WindowManager(RecoveryService? recoveryService = null, LoggingService? logger = null)
        : this(
            new WindowDiscoveryService(),
            new WindowStateStore(),
            recoveryService,
            logger)
    {
    }

    private WindowManager(
        WindowDiscoveryService discoveryService,
        WindowStateStore stateStore,
        RecoveryService? recoveryService,
        LoggingService? logger)
        : this(
            discoveryService,
            stateStore,
            new TaskbarManager(stateStore),
            new WindowVisibilityManager(stateStore),
            recoveryService,
            logger)
    {
    }

    internal WindowManager(
        WindowDiscoveryService discoveryService,
        WindowStateStore stateStore,
        TaskbarManager taskbarManager,
        WindowVisibilityManager visibilityManager,
        RecoveryService? recoveryService = null,
        LoggingService? logger = null)
    {
        _discoveryService = discoveryService ?? throw new ArgumentNullException(nameof(discoveryService));
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _taskbarManager = taskbarManager ?? throw new ArgumentNullException(nameof(taskbarManager));
        _visibilityManager = visibilityManager ?? throw new ArgumentNullException(nameof(visibilityManager));
        _recoveryService = recoveryService;
        _logger = logger;

        if (_recoveryService is not null)
        {
            _stateStore.StateChanged += OnStateStoreChanged;
        }
    }

    public int HiddenWindowCount => _stateStore.HiddenWindowCount;

    public int HiddenTaskbarOnlyCount => _stateStore.GetAll()
        .Count(static state => state.Mode == WindowDisplayMode.TaskbarOnly && state.IsTaskbarButtonHidden);

    public int TotalManagedCount => _stateStore.Count;

    public RecoveryReport RunStartupRecovery()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_recoveryService is null)
        {
            return new RecoveryReport(0, 0, 0, 0, Array.Empty<string>());
        }

        return _recoveryService.RecoverPersistedWindows(
            _taskbarManager.WindowInspector,
            _visibilityManager.VisibilityClient,
            _taskbarManager.TaskbarListClient);
    }

    public IReadOnlyList<WindowInfo> DiscoverVisibleWindows(bool forceRefreshBrowserTabs = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _discoveryService.DiscoverWindows(forceRefreshBrowserTabs);
    }

    public IReadOnlyList<WindowState> GetHiddenWindows() => _visibilityManager.GetHiddenWindows();

    public IReadOnlyList<WindowState> GetTaskbarOnlyWindows() => _stateStore.GetAll()
        .Where(static state => state.Mode == WindowDisplayMode.TaskbarOnly && state.IsTaskbarButtonHidden && !state.IsWindowHidden)
        .OrderBy(static state => state.ProcessName, StringComparer.OrdinalIgnoreCase)
        .ThenBy(static state => state.Title, StringComparer.OrdinalIgnoreCase)
        .ThenBy(static state => state.Handle)
        .ToList();

    public IReadOnlyList<WindowState> GetManagedStates() => _stateStore.GetAll();

    public IReadOnlyList<WindowListItem> GetCurrentWindows()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return BuildCurrentWindowList(_discoveryService.DiscoverWindows());
    }

    public IReadOnlyList<WindowListItem> BuildCurrentWindowList(IReadOnlyList<WindowInfo> discoveredVisibleWindows)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(discoveredVisibleWindows);

        _taskbarManager.PruneInvalidWindows();
        var items = new Dictionary<nint, WindowListItem>();

        foreach (var window in discoveredVisibleWindows)
        {
            var mode = _taskbarManager.GetDisplayMode(window.Handle, window.ProcessId);
            items[window.Handle] = new WindowListItem(window, mode);
        }

        foreach (var hiddenState in _stateStore.GetHiddenWindows())
        {
            if (items.ContainsKey(hiddenState.Handle))
            {
                continue;
            }

            var windowInfo = new WindowInfo(
                hiddenState.Handle,
                hiddenState.ProcessId,
                hiddenState.ProcessName,
                hiddenState.ExecutablePath,
                hiddenState.Title,
                hiddenState.ClassName);

            items[hiddenState.Handle] = new WindowListItem(windowInfo, WindowDisplayMode.HideWindow);
        }

        return items.Values
            .OrderBy(static item => item.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static item => item.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static item => item.Handle)
            .ToList();
    }

    public WindowOperationResult HideTaskbarButton(WindowInfo window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var result = _taskbarManager.HideTaskbarButton(window);
        LogOperation("HideTaskbarButton", result);
        return result;
    }

    public WindowOperationResult RestoreTaskbarButton(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var result = _taskbarManager.RestoreTaskbarButton(windowHandle);
        LogOperation("RestoreTaskbarButton", result);
        return result;
    }

    public WindowOperationResult HideWindow(WindowInfo window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var result = _visibilityManager.HideWindow(window);
        LogOperation("HideWindow", result);
        return result;
    }

    public WindowOperationResult HideActiveForegroundWindow(WindowDisplayMode mode = WindowDisplayMode.TaskbarOnly)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var active = _discoveryService.TryGetForegroundWindow();
        if (active is null)
        {
            return new WindowOperationResult(
                nint.Zero,
                WindowOperationStatus.WindowNotFound,
                0,
                "当前活动窗口不可操作（可能是桌面、系统组件或 TaskbarGhost 自身）。");
        }

        return mode == WindowDisplayMode.HideWindow
            ? HideWindow(active)
            : HideTaskbarButton(active);
    }

    public bool SetSelfTaskbarButtonHidden(nint selfHandle, bool hide)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (selfHandle == nint.Zero)
        {
            return false;
        }

        var initHr = _taskbarManager.TaskbarListClient.EnsureInitialized();
        if (initHr < 0)
        {
            return false;
        }

        var hr = hide
            ? _taskbarManager.TaskbarListClient.DeleteTab(selfHandle)
            : _taskbarManager.TaskbarListClient.AddTab(selfHandle);
        return hr >= 0;
    }

    public bool BringWindowToFrontPreservingTaskbarState(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (windowHandle == nint.Zero || !_taskbarManager.WindowInspector.IsWindow(windowHandle))
        {
            return false;
        }

        var isTracked = _stateStore.TryGet(windowHandle, out var state);
        if (isTracked && state.IsWindowHidden)
        {
            var restored = _visibilityManager.RestoreWindow(windowHandle);
            if (!restored.IsSuccess)
            {
                return false;
            }
        }
        else if (_visibilityManager.VisibilityClient.IsIconic(windowHandle))
        {
            _visibilityManager.VisibilityClient.ShowWindow(windowHandle, TaskbarGhost.Native.NativeConstants.SwRestore, out _);
        }

        var focused = _visibilityManager.VisibilityClient.SetForegroundWindow(windowHandle);

        // Keep taskbar button hidden when activating/unminimizing a TaskbarOnly window.
        if (isTracked && state.IsTaskbarButtonHidden)
        {
            if (_taskbarManager.TaskbarListClient.EnsureInitialized() >= 0)
            {
                _taskbarManager.TaskbarListClient.DeleteTab(windowHandle);
            }
        }

        return focused;
    }

    public WindowOperationResult RestoreWindow(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var visibilityResult = _visibilityManager.RestoreWindow(windowHandle);
        LogOperation("RestoreWindow", visibilityResult);
        if (!visibilityResult.IsSuccess)
        {
            return visibilityResult;
        }

        if (_stateStore.TryGet(windowHandle, out var remaining) && remaining.IsTaskbarButtonHidden)
        {
            var taskbarResult = _taskbarManager.RestoreTaskbarButton(windowHandle);
            LogOperation("RestoreTaskbarButtonAfterShow", taskbarResult);
            if (!taskbarResult.IsSuccess)
            {
                return taskbarResult;
            }
        }

        return visibilityResult;
    }

    public WindowOperationResult RestoreManagedWindow(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!_stateStore.TryGet(windowHandle, out var state))
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.AlreadyInTargetState,
                0,
                "该窗口当前处于正常显示状态，无需恢复。");
        }

        if (state.IsWindowHidden)
        {
            return RestoreWindow(windowHandle);
        }

        if (state.IsTaskbarButtonHidden)
        {
            return RestoreTaskbarButton(windowHandle);
        }

        return new WindowOperationResult(
            windowHandle,
            WindowOperationStatus.AlreadyInTargetState,
            0,
            "该窗口当前处于正常显示状态，无需恢复。");
    }

    public IReadOnlyList<WindowOperationResult> HideProcessTaskbarButtons(uint processId, IEnumerable<WindowInfo> windows)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(windows);

        var results = new List<WindowOperationResult>();
        foreach (var window in windows.Where(w => w.ProcessId == processId))
        {
            results.Add(HideTaskbarButton(window));
        }

        return results;
    }

    public IReadOnlyList<WindowOperationResult> HideProcessWindows(uint processId, IEnumerable<WindowInfo> windows)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(windows);

        var results = new List<WindowOperationResult>();
        foreach (var window in windows.Where(w => w.ProcessId == processId))
        {
            results.Add(HideWindow(window));
        }

        return results;
    }

    public bool FocusWindow(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (windowHandle == nint.Zero || !_taskbarManager.WindowInspector.IsWindow(windowHandle))
        {
            return false;
        }

        if (!_visibilityManager.VisibilityClient.IsWindowVisible(windowHandle))
        {
            var restored = RestoreWindow(windowHandle);
            if (!restored.IsSuccess)
            {
                return false;
            }
        }
        else if (_visibilityManager.VisibilityClient.IsIconic(windowHandle))
        {
            _visibilityManager.VisibilityClient.ShowWindow(windowHandle, TaskbarGhost.Native.NativeConstants.SwRestore, out _);
        }

        return _visibilityManager.VisibilityClient.SetForegroundWindow(windowHandle);
    }

    public IReadOnlyList<WindowOperationResult> HideProfileTaskbarButtons(WindowInfo anchor, IEnumerable<WindowInfo> windows)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(windows);

        var results = new List<WindowOperationResult>();
        foreach (var window in windows.Where(w => IsSameProfileGroup(anchor, w)))
        {
            results.Add(HideTaskbarButton(window));
        }

        return results;
    }

    public IReadOnlyList<WindowOperationResult> HideProfileWindows(WindowInfo anchor, IEnumerable<WindowInfo> windows)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(windows);

        var results = new List<WindowOperationResult>();
        foreach (var window in windows.Where(w => IsSameProfileGroup(anchor, w)))
        {
            results.Add(HideWindow(window));
        }

        return results;
    }

    public IReadOnlyList<WindowOperationResult> RestoreProfileWindows(WindowInfo anchor, IEnumerable<WindowInfo> currentWindows)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(currentWindows);

        var matchingHandles = new HashSet<nint>(currentWindows.Where(w => IsSameProfileGroup(anchor, w)).Select(static w => w.Handle));
        var results = new List<WindowOperationResult>();
        foreach (var state in _stateStore.GetAll().Where(s => matchingHandles.Contains(s.Handle)))
        {
            results.Add(RestoreManagedWindow(state.Handle));
        }

        return results;
    }

    internal static bool IsSameProfileGroup(WindowInfo anchor, WindowInfo candidate)
    {
        if (anchor.ProcessId != candidate.ProcessId)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(anchor.AppUserModelId))
        {
            return string.Equals(anchor.AppUserModelId, candidate.AppUserModelId, StringComparison.OrdinalIgnoreCase);
        }

        if (!string.IsNullOrWhiteSpace(anchor.ProfileName))
        {
            return string.Equals(anchor.ProfileName, candidate.ProfileName, StringComparison.OrdinalIgnoreCase);
        }

        return true;
    }

    public IReadOnlyList<WindowOperationResult> RestoreProcessWindows(uint processId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var results = new List<WindowOperationResult>();
        foreach (var state in _stateStore.GetAll().Where(s => s.ProcessId == processId))
        {
            results.Add(RestoreManagedWindow(state.Handle));
        }

        return results;
    }

    public WindowOperationResult ApplyModeToWindow(WindowInfo window, WindowDisplayMode targetMode)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(window);

        return targetMode switch
        {
            WindowDisplayMode.TaskbarOnly => ApplyTaskbarOnlyMode(window),
            WindowDisplayMode.HideWindow => HideWindow(window),
            _ => RestoreManagedWindow(window.Handle)
        };
    }

    public IReadOnlyList<WindowOperationResult> ApplyAutoRules(
        IReadOnlyList<WindowInfo> discoveredVisibleWindows,
        RuleEngine ruleEngine)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(discoveredVisibleWindows);
        ArgumentNullException.ThrowIfNull(ruleEngine);

        var activeHandles = new HashSet<nint>(discoveredVisibleWindows.Select(static w => w.Handle));
        foreach (var state in _stateStore.GetAll())
        {
            activeHandles.Add(state.Handle);
        }
        ruleEngine.PruneUserOverrides(activeHandles);

        if (!ruleEngine.AutoRulesEnabled)
        {
            return Array.Empty<WindowOperationResult>();
        }

        var results = new List<WindowOperationResult>();
        foreach (var window in discoveredVisibleWindows)
        {
            var matchedRule = ruleEngine.MatchAutoApplyRule(window);
            if (matchedRule is null || matchedRule.Mode == WindowDisplayMode.Normal)
            {
                continue;
            }

            var currentMode = _taskbarManager.GetDisplayMode(window.Handle, window.ProcessId);
            if (currentMode == matchedRule.Mode)
            {
                continue;
            }

            var result = ApplyModeToWindow(window, matchedRule.Mode);
            if (result.ChangedState || !result.IsSuccess)
            {
                results.Add(result);
            }
        }

        return results;
    }

    public IReadOnlyList<WindowOperationResult> ApplyRuleManually(
        WindowRule rule,
        IReadOnlyList<WindowListItem> currentWindows,
        RuleEngine ruleEngine)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(currentWindows);
        ArgumentNullException.ThrowIfNull(ruleEngine);

        var results = new List<WindowOperationResult>();
        foreach (var item in currentWindows)
        {
            if (!RuleEngine.DoesRuleMatchWindow(rule, item.Window, forAutoApply: false))
            {
                continue;
            }

            ruleEngine.ClearUserOverride(item.Handle);
            results.Add(ApplyModeToWindow(item.Window, rule.Mode));
        }

        return results;
    }

    public IReadOnlyList<WindowOperationResult> HandleExplorerRestart()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _logger?.Info("检测到 Explorer 重启（TaskbarCreated），正在重建 ITaskbarList 并重新应用任务栏隐藏状态。");

        var results = _taskbarManager.ReapplyHiddenTaskbarButtonsAfterExplorerRestart();
        foreach (var result in results)
        {
            LogOperation("ExplorerRestartReapply", result);
        }

        return results;
    }

    public IReadOnlyList<WindowOperationResult> RestoreAllManagedWindows()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var results = new List<WindowOperationResult>();
        results.AddRange(_visibilityManager.RestoreAllHiddenWindows());
        results.AddRange(_taskbarManager.RestoreAllTaskbarButtons());

        foreach (var result in results)
        {
            LogOperation("RestoreAll", result);
        }

        return results;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_recoveryService is not null)
        {
            _stateStore.StateChanged -= OnStateStoreChanged;
        }

        _taskbarManager.Dispose();
    }

    private WindowOperationResult ApplyTaskbarOnlyMode(WindowInfo window)
    {
        if (_stateStore.TryGet(window.Handle, out var state) && state.IsWindowHidden)
        {
            var restoreResult = _visibilityManager.RestoreWindow(window.Handle);
            if (!restoreResult.IsSuccess)
            {
                return restoreResult;
            }
        }

        return HideTaskbarButton(window);
    }

    private void OnStateStoreChanged(IReadOnlyList<WindowState> states)
    {
        _recoveryService?.SaveStates(states);
    }

    private void LogOperation(string action, WindowOperationResult result)
    {
        if (!result.IsSuccess)
        {
            _logger?.Warn($"{action} [0x{result.Handle:X}] -> {result.Status}: {result.Message}");
        }
        else if (result.ChangedState)
        {
            _logger?.Info($"{action} [0x{result.Handle:X}] -> {result.Message}");
        }
    }
}
