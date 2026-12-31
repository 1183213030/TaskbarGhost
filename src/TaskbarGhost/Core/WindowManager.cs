using TaskbarGhost.Models;

namespace TaskbarGhost.Core;

public sealed class WindowManager : IDisposable
{
    private readonly WindowDiscoveryService _discoveryService;
    private readonly WindowStateStore _stateStore;
    private readonly TaskbarManager _taskbarManager;
    private readonly WindowVisibilityManager _visibilityManager;
    private bool _disposed;

    public WindowManager()
        : this(new WindowDiscoveryService(), new WindowStateStore())
    {
    }

    private WindowManager(WindowDiscoveryService discoveryService, WindowStateStore stateStore)
        : this(
            discoveryService,
            stateStore,
            new TaskbarManager(stateStore),
            new WindowVisibilityManager(stateStore))
    {
    }

    internal WindowManager(
        WindowDiscoveryService discoveryService,
        WindowStateStore stateStore,
        TaskbarManager taskbarManager,
        WindowVisibilityManager visibilityManager)
    {
        _discoveryService = discoveryService ?? throw new ArgumentNullException(nameof(discoveryService));
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _taskbarManager = taskbarManager ?? throw new ArgumentNullException(nameof(taskbarManager));
        _visibilityManager = visibilityManager ?? throw new ArgumentNullException(nameof(visibilityManager));
    }

    public int HiddenWindowCount => _stateStore.HiddenWindowCount;

    public int HiddenTaskbarOnlyCount => _stateStore.GetAll()
        .Count(static state => state.Mode == WindowDisplayMode.TaskbarOnly && state.IsTaskbarButtonHidden);

    public int TotalManagedCount => _stateStore.Count;

    public IReadOnlyList<WindowState> GetHiddenWindows() => _visibilityManager.GetHiddenWindows();

    public IReadOnlyList<WindowListItem> GetCurrentWindows()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _taskbarManager.PruneInvalidWindows();
        var visibleWindows = _discoveryService.DiscoverWindows();
        var items = new Dictionary<nint, WindowListItem>();

        foreach (var window in visibleWindows)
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
        return _taskbarManager.HideTaskbarButton(window);
    }

    public WindowOperationResult RestoreTaskbarButton(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _taskbarManager.RestoreTaskbarButton(windowHandle);
    }

    public WindowOperationResult HideWindow(WindowInfo window)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _visibilityManager.HideWindow(window);
    }

    public WindowOperationResult RestoreWindow(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var visibilityResult = _visibilityManager.RestoreWindow(windowHandle);
        if (!visibilityResult.IsSuccess)
        {
            return visibilityResult;
        }

        if (_stateStore.TryGet(windowHandle, out var remaining) && remaining.IsTaskbarButtonHidden)
        {
            var taskbarResult = _taskbarManager.RestoreTaskbarButton(windowHandle);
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

    public IReadOnlyList<WindowOperationResult> RestoreAllManagedWindows()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var results = new List<WindowOperationResult>();
        results.AddRange(_visibilityManager.RestoreAllHiddenWindows());
        results.AddRange(_taskbarManager.RestoreAllTaskbarButtons());
        return results;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _taskbarManager.Dispose();
    }
}
