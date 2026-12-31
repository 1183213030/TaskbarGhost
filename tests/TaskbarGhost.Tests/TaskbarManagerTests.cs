using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
using Xunit;

namespace TaskbarGhost.Tests;

public class TaskbarManagerTests
{
    private sealed class FakeTaskbarListClient : ITaskbarListClient
    {
        public int InitResult { get; set; }
        public int DeleteResult { get; set; }
        public int AddResult { get; set; }
        public List<nint> DeletedHandles { get; } = new();
        public List<nint> AddedHandles { get; } = new();
        public int InitCalls { get; private set; }
        public int ReinitCalls { get; private set; }
        public bool Disposed { get; private set; }

        public int EnsureInitialized()
        {
            InitCalls++;
            return InitResult;
        }

        public int Reinitialize()
        {
            ReinitCalls++;
            return InitResult;
        }

        public int DeleteTab(nint windowHandle)
        {
            DeletedHandles.Add(windowHandle);
            return DeleteResult;
        }

        public int AddTab(nint windowHandle)
        {
            AddedHandles.Add(windowHandle);
            return AddResult;
        }

        public void Dispose() => Disposed = true;
    }

    private sealed class FakeWindowInspector : IWindowInspector
    {
        public Dictionary<nint, (bool Visible, uint Pid)> Windows { get; } = new();

        public bool IsWindow(nint windowHandle) => Windows.ContainsKey(windowHandle);

        public bool IsWindowVisible(nint windowHandle) =>
            Windows.TryGetValue(windowHandle, out var info) && info.Visible;

        public bool TryGetProcessId(nint windowHandle, out uint processId)
        {
            if (Windows.TryGetValue(windowHandle, out var info))
            {
                processId = info.Pid;
                return info.Pid != 0;
            }

            processId = 0;
            return false;
        }
    }

    private static WindowInfo CreateWindowInfo(nint handle, uint pid, string title = "Google Chrome") =>
        new(handle, pid, "chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", title, "Chrome_WidgetWin_1");

    [Fact]
    public void HideAndRestoreTaskbarButton_TracksStateAndProtectsAgainstDuplicates()
    {
        var client = new FakeTaskbarListClient();
        var inspector = new FakeWindowInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x12345;
        inspector.Windows[hwnd] = (true, 4200);
        var window = CreateWindowInfo(hwnd, 4200);

        using var manager = new TaskbarManager(client, inspector, store);

        var firstHide = manager.HideTaskbarButton(window);
        Assert.Equal(WindowOperationStatus.Succeeded, firstHide.Status);
        Assert.True(firstHide.ChangedState);
        Assert.Single(client.DeletedHandles, hwnd);
        Assert.Equal(WindowDisplayMode.TaskbarOnly, manager.GetDisplayMode(hwnd, 4200));
        Assert.Equal(1, manager.HiddenTaskbarCount);

        var duplicateHide = manager.HideTaskbarButton(window);
        Assert.Equal(WindowOperationStatus.AlreadyInTargetState, duplicateHide.Status);
        Assert.False(duplicateHide.ChangedState);
        Assert.Single(client.DeletedHandles);

        var firstRestore = manager.RestoreTaskbarButton(hwnd);
        Assert.Equal(WindowOperationStatus.Succeeded, firstRestore.Status);
        Assert.Single(client.AddedHandles, hwnd);
        Assert.Equal(WindowDisplayMode.Normal, manager.GetDisplayMode(hwnd, 4200));
        Assert.Equal(0, manager.HiddenTaskbarCount);

        var duplicateRestore = manager.RestoreTaskbarButton(hwnd);
        Assert.Equal(WindowOperationStatus.AlreadyInTargetState, duplicateRestore.Status);
        Assert.Single(client.AddedHandles);
    }

    [Fact]
    public void MultiWindowSameProcess_AreManagedIndependently()
    {
        var client = new FakeTaskbarListClient();
        var inspector = new FakeWindowInspector();
        var store = new WindowStateStore();
        var hwndA = (nint)0x20001;
        var hwndB = (nint)0x20002;
        inspector.Windows[hwndA] = (true, 9001);
        inspector.Windows[hwndB] = (true, 9001);

        using var manager = new TaskbarManager(client, inspector, store);

        var hideA = manager.HideTaskbarButton(CreateWindowInfo(hwndA, 9001, "Chrome - Main"));
        Assert.Equal(WindowOperationStatus.Succeeded, hideA.Status);
        Assert.Equal(WindowDisplayMode.TaskbarOnly, manager.GetDisplayMode(hwndA, 9001));
        Assert.Equal(WindowDisplayMode.Normal, manager.GetDisplayMode(hwndB, 9001));

        var hideB = manager.HideTaskbarButton(CreateWindowInfo(hwndB, 9001, "Chrome - DevTools"));
        Assert.Equal(WindowOperationStatus.Succeeded, hideB.Status);
        Assert.Equal(2, manager.HiddenTaskbarCount);

        var restoreA = manager.RestoreTaskbarButton(hwndA);
        Assert.Equal(WindowOperationStatus.Succeeded, restoreA.Status);
        Assert.Equal(WindowDisplayMode.Normal, manager.GetDisplayMode(hwndA, 9001));
        Assert.Equal(WindowDisplayMode.TaskbarOnly, manager.GetDisplayMode(hwndB, 9001));

        var restoreAll = manager.RestoreAllTaskbarButtons();
        Assert.Single(restoreAll);
        Assert.Equal(WindowOperationStatus.Succeeded, restoreAll[0].Status);
        Assert.Equal(0, manager.HiddenTaskbarCount);
    }

    [Fact]
    public void HideAndRestore_RejectsProcessMismatchToPreventHwndReuse()
    {
        var client = new FakeTaskbarListClient();
        var inspector = new FakeWindowInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x30001;
        inspector.Windows[hwnd] = (true, 1111);

        using var manager = new TaskbarManager(client, inspector, store);

        var mismatchHide = manager.HideTaskbarButton(CreateWindowInfo(hwnd, 2222));
        Assert.Equal(WindowOperationStatus.ProcessMismatch, mismatchHide.Status);
        Assert.Empty(client.DeletedHandles);

        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(CreateWindowInfo(hwnd, 1111)).Status);

        // Simulate HWND reuse by a new process
        inspector.Windows[hwnd] = (true, 3333);

        var mismatchRestore = manager.RestoreTaskbarButton(hwnd);
        Assert.Equal(WindowOperationStatus.ProcessMismatch, mismatchRestore.Status);
        Assert.Empty(client.AddedHandles);
        Assert.Equal(0, manager.HiddenTaskbarCount);
    }

    [Fact]
    public void RestoreTaskbarButton_PreservesStateRecordWhenAddTabFails()
    {
        var client = new FakeTaskbarListClient();
        var inspector = new FakeWindowInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x40001;
        inspector.Windows[hwnd] = (true, 5555);

        using var manager = new TaskbarManager(client, inspector, store);
        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(CreateWindowInfo(hwnd, 5555)).Status);

        client.AddResult = unchecked((int)0x80004005);
        var failedRestore = manager.RestoreTaskbarButton(hwnd);

        Assert.Equal(WindowOperationStatus.ApiFailed, failedRestore.Status);
        Assert.Equal(1, manager.HiddenTaskbarCount);
        Assert.Equal(WindowDisplayMode.TaskbarOnly, manager.GetDisplayMode(hwnd, 5555));
    }

    [Fact]
    public void HideTaskbarButton_ReturnsComInitializationFailedWhenHrInitFails()
    {
        var client = new FakeTaskbarListClient { InitResult = unchecked((int)0x80040154) };
        var inspector = new FakeWindowInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x50001;
        inspector.Windows[hwnd] = (true, 6666);

        using var manager = new TaskbarManager(client, inspector, store);
        var result = manager.HideTaskbarButton(CreateWindowInfo(hwnd, 6666));

        Assert.Equal(WindowOperationStatus.ComInitializationFailed, result.Status);
        Assert.Empty(client.DeletedHandles);
        Assert.Equal(0, manager.HiddenTaskbarCount);
    }

    [Fact]
    public void PruneInvalidWindows_RemovesClosedAndPidMismatchedEntriesOnly()
    {
        var client = new FakeTaskbarListClient();
        var inspector = new FakeWindowInspector();
        var store = new WindowStateStore();
        var aliveHwnd = (nint)0x60001;
        var closedHwnd = (nint)0x60002;
        var reusedHwnd = (nint)0x60003;
        inspector.Windows[aliveHwnd] = (true, 7001);
        inspector.Windows[closedHwnd] = (true, 7002);
        inspector.Windows[reusedHwnd] = (true, 7003);

        using var manager = new TaskbarManager(client, inspector, store);
        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(CreateWindowInfo(aliveHwnd, 7001)).Status);
        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(CreateWindowInfo(closedHwnd, 7002)).Status);
        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(CreateWindowInfo(reusedHwnd, 7003)).Status);

        inspector.Windows.Remove(closedHwnd);
        inspector.Windows[reusedHwnd] = (true, 9999);

        var pruned = manager.PruneInvalidWindows();
        Assert.Equal(2, pruned);
        Assert.Equal(1, manager.HiddenTaskbarCount);
        Assert.Equal(WindowDisplayMode.TaskbarOnly, manager.GetDisplayMode(aliveHwnd, 7001));
    }

    [Fact]
    public void RealTaskbarManager_HidesAndRestoresLiveWinFormsWindowWithoutToolWindowMutation()
    {
        Exception? staException = null;
        WindowOperationResult? hideResult = null;
        WindowOperationResult? duplicateHideResult = null;
        WindowOperationResult? restoreResult = null;
        bool visibleAfterHide = false;
        long exStyleBefore = 0;
        long exStyleAfterHide = 0;
        long exStyleAfterRestore = 0;

        var staThread = new Thread(() =>
        {
            try
            {
                using var testForm = new Form
                {
                    Text = "TaskbarGhost Phase2 Live Test Window",
                    ShowInTaskbar = true,
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-2000, -2000),
                    Size = new Size(320, 200)
                };
                testForm.Show();
                Application.DoEvents();

                var hwnd = testForm.Handle;
                var pid = (uint)Environment.ProcessId;
                var windowInfo = new WindowInfo(
                    hwnd,
                    pid,
                    "testhost",
                    Environment.ProcessPath ?? string.Empty,
                    testForm.Text,
                    "WindowsForms10");

                exStyleBefore = NativeMethods.GetWindowLongPtr(hwnd, NativeConstants.GwlExStyle).ToInt64();

                using var manager = new TaskbarManager();
                hideResult = manager.HideTaskbarButton(windowInfo);
                Application.DoEvents();

                visibleAfterHide = NativeMethods.IsWindowVisible(hwnd);
                exStyleAfterHide = NativeMethods.GetWindowLongPtr(hwnd, NativeConstants.GwlExStyle).ToInt64();
                duplicateHideResult = manager.HideTaskbarButton(windowInfo);

                restoreResult = manager.RestoreTaskbarButton(hwnd);
                Application.DoEvents();
                exStyleAfterRestore = NativeMethods.GetWindowLongPtr(hwnd, NativeConstants.GwlExStyle).ToInt64();
            }
            catch (Exception ex)
            {
                staException = ex;
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join();

        Assert.Null(staException);
        Assert.NotNull(hideResult);
        Assert.Equal(WindowOperationStatus.Succeeded, hideResult!.Status);
        Assert.True(visibleAfterHide);
        Assert.Equal(0, exStyleBefore & NativeConstants.WsExToolWindow);
        Assert.Equal(exStyleBefore, exStyleAfterHide);
        Assert.Equal(exStyleBefore, exStyleAfterRestore);
        Assert.NotNull(duplicateHideResult);
        Assert.Equal(WindowOperationStatus.AlreadyInTargetState, duplicateHideResult!.Status);
        Assert.NotNull(restoreResult);
        Assert.Equal(WindowOperationStatus.Succeeded, restoreResult!.Status);
    }
}
