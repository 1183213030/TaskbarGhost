using TaskbarGhost.Models;
using TaskbarGhost.Native;

namespace TaskbarGhost.Core;

public sealed class TaskbarManager : IDisposable
{
    private readonly ITaskbarListClient _taskbarListClient;
    private readonly IWindowInspector _windowInspector;
    private readonly WindowStateStore _stateStore;
    private readonly Func<DateTimeOffset> _utcNow;
    private readonly bool _ownsClient;
    private bool _disposed;

    public TaskbarManager(WindowStateStore? stateStore = null)
        : this(
            new TaskbarListClient(),
            new Win32WindowInspector(),
            stateStore ?? new WindowStateStore(),
            static () => DateTimeOffset.UtcNow,
            ownsClient: true)
    {
    }

    internal TaskbarManager(
        ITaskbarListClient taskbarListClient,
        IWindowInspector windowInspector,
        WindowStateStore stateStore,
        Func<DateTimeOffset>? utcNow = null,
        bool ownsClient = false)
    {
        _taskbarListClient = taskbarListClient ?? throw new ArgumentNullException(nameof(taskbarListClient));
        _windowInspector = windowInspector ?? throw new ArgumentNullException(nameof(windowInspector));
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _utcNow = utcNow ?? (static () => DateTimeOffset.UtcNow);
        _ownsClient = ownsClient;
    }

    public int HiddenTaskbarCount => _stateStore.TaskbarHiddenCount;

    public IReadOnlyList<WindowState> GetManagedStates() => _stateStore.GetAll();

    public WindowDisplayMode GetDisplayMode(nint windowHandle, uint processId)
    {
        if (_stateStore.TryGet(windowHandle, out var state) && state.ProcessId == processId)
        {
            return state.Mode;
        }

        return WindowDisplayMode.Normal;
    }

    public WindowOperationResult HideTaskbarButton(WindowInfo window)
    {
        ArgumentNullException.ThrowIfNull(window);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (window.Handle == nint.Zero || !_windowInspector.IsWindow(window.Handle))
        {
            _stateStore.Remove(window.Handle);
            return new WindowOperationResult(
                window.Handle,
                WindowOperationStatus.WindowNotFound,
                0,
                "目标窗口已关闭或句柄无效。");
        }

        if (!_windowInspector.TryGetProcessId(window.Handle, out var liveProcessId))
        {
            _stateStore.Remove(window.Handle);
            return new WindowOperationResult(
                window.Handle,
                WindowOperationStatus.WindowNotFound,
                0,
                "无法读取目标窗口所属进程，窗口可能已关闭。");
        }

        if (liveProcessId != window.ProcessId)
        {
            if (_stateStore.TryGet(window.Handle, out var staleState) && staleState.ProcessId == window.ProcessId)
            {
                _stateStore.Remove(window.Handle);
            }

            return new WindowOperationResult(
                window.Handle,
                WindowOperationStatus.ProcessMismatch,
                0,
                $"目标窗口句柄对应的进程已变化（期望 PID {window.ProcessId}，实际 PID {liveProcessId}），已中止操作。");
        }

        WindowState? existing = null;
        if (_stateStore.TryGet(window.Handle, out var tracked))
        {
            if (tracked.ProcessId == window.ProcessId)
            {
                existing = tracked;
                if (tracked.IsTaskbarButtonHidden)
                {
                    return new WindowOperationResult(
                        window.Handle,
                        WindowOperationStatus.AlreadyInTargetState,
                        0,
                        $"窗口“{window.Title}”的任务栏按钮已处于隐藏状态，未重复执行。");
                }
            }
            else
            {
                _stateStore.Remove(window.Handle);
            }
        }

        var initHr = _taskbarListClient.EnsureInitialized();
        if (initHr < 0)
        {
            return new WindowOperationResult(
                window.Handle,
                WindowOperationStatus.ComInitializationFailed,
                initHr,
                $"ITaskbarList COM 初始化失败 (HRESULT=0x{initHr:X8})。");
        }

        var deleteHr = _taskbarListClient.DeleteTab(window.Handle);
        if (deleteHr < 0)
        {
            return new WindowOperationResult(
                window.Handle,
                WindowOperationStatus.ApiFailed,
                deleteHr,
                $"隐藏任务栏按钮失败 (DeleteTab HRESULT=0x{deleteHr:X8})。");
        }

        var isWindowHidden = existing?.IsWindowHidden ?? false;
        var mode = isWindowHidden ? WindowDisplayMode.HideWindow : WindowDisplayMode.TaskbarOnly;

        _stateStore.Upsert(new WindowState(
            window.Handle,
            window.ProcessId,
            window.ProcessName,
            window.ExecutablePath,
            window.Title,
            window.ClassName,
            mode,
            IsTaskbarButtonHidden: true,
            IsWindowHidden: isWindowHidden,
            LastUpdatedUtc: _utcNow()));

        return new WindowOperationResult(
            window.Handle,
            WindowOperationStatus.Succeeded,
            deleteHr,
            $"已隐藏窗口“{window.Title}”的任务栏按钮（窗口保持显示）。");
    }

    public WindowOperationResult RestoreTaskbarButton(WindowInfo window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return RestoreTaskbarButton(window.Handle);
    }

    public WindowOperationResult RestoreTaskbarButton(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (windowHandle == nint.Zero)
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.WindowNotFound,
                0,
                "目标窗口句柄无效。");
        }

        if (!_stateStore.TryGet(windowHandle, out var existing) || !existing.IsTaskbarButtonHidden)
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.AlreadyInTargetState,
                0,
                "该窗口当前未处于任务栏隐藏状态，无需恢复。");
        }

        if (!_windowInspector.IsWindow(windowHandle))
        {
            _stateStore.Remove(windowHandle);
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.WindowNotFound,
                0,
                $"窗口“{existing.Title}”已关闭，已清理失效状态记录。");
        }

        if (!_windowInspector.TryGetProcessId(windowHandle, out var liveProcessId) || liveProcessId != existing.ProcessId)
        {
            _stateStore.Remove(windowHandle);
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.ProcessMismatch,
                0,
                $"窗口句柄 {existing.HandleHex} 已被其他进程复用（原 PID {existing.ProcessId}，现 PID {liveProcessId}），已清理失效记录并跳过恢复。");
        }

        var initHr = _taskbarListClient.EnsureInitialized();
        if (initHr < 0)
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.ComInitializationFailed,
                initHr,
                $"ITaskbarList COM 初始化失败 (HRESULT=0x{initHr:X8})，已保留状态记录。");
        }

        var addHr = _taskbarListClient.AddTab(windowHandle);
        if (addHr < 0)
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.ApiFailed,
                addHr,
                $"恢复任务栏按钮失败 (AddTab HRESULT=0x{addHr:X8})，已保留状态记录。");
        }

        if (existing.IsWindowHidden)
        {
            _stateStore.Upsert(existing with
            {
                IsTaskbarButtonHidden = false,
                LastUpdatedUtc = _utcNow()
            });
        }
        else
        {
            _stateStore.Remove(windowHandle);
        }

        return new WindowOperationResult(
            windowHandle,
            WindowOperationStatus.Succeeded,
            addHr,
            $"已恢复窗口“{existing.Title}”的任务栏按钮。");
    }

    public IReadOnlyList<WindowOperationResult> RestoreAllTaskbarButtons()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var hiddenWindows = _stateStore.GetTaskbarHiddenWindows();
        var results = new List<WindowOperationResult>(hiddenWindows.Count);
        foreach (var state in hiddenWindows)
        {
            results.Add(RestoreTaskbarButton(state.Handle));
        }

        return results;
    }

    public int PruneInvalidWindows()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var removedCount = 0;
        foreach (var state in _stateStore.GetAll())
        {
            var isValid = _windowInspector.IsWindow(state.Handle) &&
                          _windowInspector.TryGetProcessId(state.Handle, out var livePid) &&
                          livePid == state.ProcessId;

            if (!isValid && _stateStore.Remove(state.Handle))
            {
                removedCount++;
            }
        }

        return removedCount;
    }

    public int Reinitialize()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _taskbarListClient.Reinitialize();
    }

    public IReadOnlyList<WindowOperationResult> ReapplyHiddenTaskbarButtonsAfterExplorerRestart()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        PruneInvalidWindows();
        var reinitHr = _taskbarListClient.Reinitialize();
        var hiddenTabs = _stateStore.GetTaskbarHiddenWindows()
            .Where(static s => !s.IsWindowHidden)
            .ToList();

        if (reinitHr < 0)
        {
            return hiddenTabs
                .Select(s => new WindowOperationResult(
                    s.Handle,
                    WindowOperationStatus.ComInitializationFailed,
                    reinitHr,
                    $"Explorer 重启后重新初始化 ITaskbarList 失败 (HRESULT=0x{reinitHr:X8})。"))
                .ToList();
        }

        var results = new List<WindowOperationResult>(hiddenTabs.Count);
        foreach (var state in hiddenTabs)
        {
            if (!_windowInspector.IsWindow(state.Handle) ||
                !_windowInspector.TryGetProcessId(state.Handle, out var livePid) ||
                livePid != state.ProcessId)
            {
                _stateStore.Remove(state.Handle);
                continue;
            }

            var hr = _taskbarListClient.DeleteTab(state.Handle);
            if (hr < 0)
            {
                results.Add(new WindowOperationResult(
                    state.Handle,
                    WindowOperationStatus.ApiFailed,
                    hr,
                    $"Explorer 重启后重新应用任务栏隐藏失败：{state.Title} (HRESULT=0x{hr:X8})。"));
            }
            else
            {
                results.Add(new WindowOperationResult(
                    state.Handle,
                    WindowOperationStatus.Succeeded,
                    hr,
                    $"Explorer 重启后已重新隐藏任务栏按钮：{state.Title}。"));
            }
        }

        return results;
    }

    internal ITaskbarListClient TaskbarListClient => _taskbarListClient;
    internal IWindowInspector WindowInspector => _windowInspector;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_ownsClient)
        {
            _taskbarListClient.Dispose();
        }
    }
}
