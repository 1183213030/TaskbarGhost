using TaskbarGhost.Models;
using TaskbarGhost.Native;

namespace TaskbarGhost.Core;

public sealed class WindowVisibilityManager
{
    private readonly IWindowVisibilityClient _visibilityClient;
    private readonly IWindowInspector _windowInspector;
    private readonly WindowStateStore _stateStore;
    private readonly Func<DateTimeOffset> _utcNow;

    public WindowVisibilityManager(WindowStateStore? stateStore = null)
        : this(
            new Win32WindowVisibilityClient(),
            new Win32WindowInspector(),
            stateStore ?? new WindowStateStore(),
            static () => DateTimeOffset.UtcNow)
    {
    }

    internal WindowVisibilityManager(
        IWindowVisibilityClient visibilityClient,
        IWindowInspector windowInspector,
        WindowStateStore stateStore,
        Func<DateTimeOffset>? utcNow = null)
    {
        _visibilityClient = visibilityClient ?? throw new ArgumentNullException(nameof(visibilityClient));
        _windowInspector = windowInspector ?? throw new ArgumentNullException(nameof(windowInspector));
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _utcNow = utcNow ?? (static () => DateTimeOffset.UtcNow);
    }

    public int HiddenWindowCount => _stateStore.HiddenWindowCount;

    internal IWindowVisibilityClient VisibilityClient => _visibilityClient;

    public IReadOnlyList<WindowState> GetHiddenWindows() => _stateStore.GetHiddenWindows();

    public WindowOperationResult HideWindow(WindowInfo window)
    {
        ArgumentNullException.ThrowIfNull(window);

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
                if (tracked.IsWindowHidden)
                {
                    return new WindowOperationResult(
                        window.Handle,
                        WindowOperationStatus.AlreadyInTargetState,
                        0,
                        $"窗口“{window.Title}”已隐藏到后台，未重复执行。");
                }
            }
            else
            {
                _stateStore.Remove(window.Handle);
            }
        }

        _visibilityClient.TryGetWindowPlacement(window.Handle, out var originalPlacement);
        _visibilityClient.ShowWindow(window.Handle, NativeConstants.SwHide, out var lastError);

        if (_visibilityClient.IsWindowVisible(window.Handle))
        {
            if (lastError == NativeConstants.ErrorAccessDenied)
            {
                return new WindowOperationResult(
                    window.Handle,
                    WindowOperationStatus.AccessDenied,
                    lastError,
                    $"权限不足，无法隐藏高权限窗口“{window.Title}”（TaskbarGhost 不自动提权）。");
            }

            return new WindowOperationResult(
                window.Handle,
                WindowOperationStatus.ApiFailed,
                lastError,
                $"隐藏窗口“{window.Title}”失败（Win32Error={lastError}），窗口仍处于可见状态。");
        }

        _stateStore.Upsert(new WindowState(
            window.Handle,
            window.ProcessId,
            window.ProcessName,
            window.ExecutablePath,
            window.Title,
            window.ClassName,
            WindowDisplayMode.HideWindow,
            IsTaskbarButtonHidden: existing?.IsTaskbarButtonHidden ?? false,
            IsWindowHidden: true,
            LastUpdatedUtc: _utcNow(),
            OriginalPlacement: originalPlacement));

        return new WindowOperationResult(
            window.Handle,
            WindowOperationStatus.Succeeded,
            0,
            $"已将窗口“{window.Title}”隐藏到后台（进程保持运行，可通过托盘菜单随时恢复）。");
    }

    public WindowOperationResult RestoreWindow(nint windowHandle)
    {
        if (windowHandle == nint.Zero)
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.WindowNotFound,
                0,
                "目标窗口句柄无效。");
        }

        if (!_stateStore.TryGet(windowHandle, out var existing) || !existing.IsWindowHidden)
        {
            return new WindowOperationResult(
                windowHandle,
                WindowOperationStatus.AlreadyInTargetState,
                0,
                "该窗口当前未处于隐藏状态，无需恢复。");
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

        var lastError = 0;
        if (existing.OriginalPlacement is not null)
        {
            var restoreShowCmd = existing.OriginalPlacement.ShowCmd == NativeConstants.SwHide
                ? NativeConstants.SwShowNormal
                : existing.OriginalPlacement.ShowCmd;
            _visibilityClient.SetWindowPlacement(windowHandle, existing.OriginalPlacement, restoreShowCmd);
        }

        if (!_visibilityClient.IsWindowVisible(windowHandle))
        {
            _visibilityClient.ShowWindow(windowHandle, NativeConstants.SwShow, out lastError);
        }

        if (!_visibilityClient.IsWindowVisible(windowHandle))
        {
            return new WindowOperationResult(
                windowHandle,
                lastError == NativeConstants.ErrorAccessDenied
                    ? WindowOperationStatus.AccessDenied
                    : WindowOperationStatus.ApiFailed,
                lastError,
                $"恢复窗口“{existing.Title}”失败（Win32Error={lastError}），已保留状态记录。");
        }

        if (!_visibilityClient.IsIconic(windowHandle))
        {
            _visibilityClient.SetForegroundWindow(windowHandle);
        }

        if (existing.IsTaskbarButtonHidden)
        {
            _stateStore.Upsert(existing with
            {
                Mode = WindowDisplayMode.TaskbarOnly,
                IsWindowHidden = false,
                OriginalPlacement = null,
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
            0,
            $"已恢复窗口“{existing.Title}”。");
    }

    public IReadOnlyList<WindowOperationResult> RestoreAllHiddenWindows()
    {
        var hiddenWindows = _stateStore.GetHiddenWindows();
        var results = new List<WindowOperationResult>(hiddenWindows.Count);
        foreach (var state in hiddenWindows)
        {
            results.Add(RestoreWindow(state.Handle));
        }

        return results;
    }
}
