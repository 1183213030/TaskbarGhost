using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
using TaskbarGhost.UI;
using Xunit;

namespace TaskbarGhost.Tests;

public class WindowVisibilityManagerTests
{
    private sealed class FakeVisibilityClient : IWindowVisibilityClient
    {
        public Dictionary<nint, bool> Visibility { get; } = new();
        public Dictionary<nint, bool> Iconic { get; } = new();
        public Dictionary<nint, WindowPlacementSnapshot> Placements { get; } = new();
        public List<(nint Handle, WindowPlacementSnapshot Placement, int? ShowCmd)> RestoredPlacements { get; } = new();
        public List<(nint Handle, int ShowCmd)> ShowWindowCalls { get; } = new();
        public List<nint> ForegroundCalls { get; } = new();
        public bool DenyHide { get; set; }
        public bool FailRestore { get; set; }

        public bool TryGetWindowPlacement(nint windowHandle, out WindowPlacementSnapshot? placement) =>
            Placements.TryGetValue(windowHandle, out placement);

        public bool SetWindowPlacement(nint windowHandle, WindowPlacementSnapshot placement, int? overrideShowCmd = null)
        {
            RestoredPlacements.Add((windowHandle, placement, overrideShowCmd));
            if (FailRestore)
            {
                return false;
            }

            Visibility[windowHandle] = true;
            return true;
        }

        public bool ShowWindow(nint windowHandle, int commandShow, out int lastWin32Error)
        {
            ShowWindowCalls.Add((windowHandle, commandShow));
            if (commandShow == NativeConstants.SwHide)
            {
                if (DenyHide)
                {
                    lastWin32Error = NativeConstants.ErrorAccessDenied;
                    return false;
                }

                lastWin32Error = 0;
                var wasVisible = Visibility.TryGetValue(windowHandle, out var v) && v;
                Visibility[windowHandle] = false;
                return wasVisible;
            }

            if (FailRestore)
            {
                lastWin32Error = NativeConstants.ErrorAccessDenied;
                return false;
            }

            lastWin32Error = 0;
            Visibility[windowHandle] = true;
            return true;
        }

        public bool SetForegroundWindow(nint windowHandle)
        {
            ForegroundCalls.Add(windowHandle);
            return true;
        }

        public bool IsWindowVisible(nint windowHandle) =>
            Visibility.TryGetValue(windowHandle, out var visible) && visible;

        public bool IsIconic(nint windowHandle) =>
            Iconic.TryGetValue(windowHandle, out var iconic) && iconic;
    }

    private sealed class FakeInspector : IWindowInspector
    {
        public Dictionary<nint, uint> Pids { get; } = new();

        public bool IsWindow(nint windowHandle) => Pids.ContainsKey(windowHandle);

        public bool IsWindowVisible(nint windowHandle) => true;

        public bool TryGetProcessId(nint windowHandle, out uint processId) =>
            Pids.TryGetValue(windowHandle, out processId) && processId != 0;
    }

    private sealed class FakeTaskbarClient : ITaskbarListClient
    {
        public List<nint> Deleted { get; } = new();
        public List<nint> Added { get; } = new();
        public int EnsureInitialized() => 0;
        public int Reinitialize() => 0;
        public int DeleteTab(nint windowHandle) { Deleted.Add(windowHandle); return 0; }
        public int AddTab(nint windowHandle) { Added.Add(windowHandle); return 0; }
        public void Dispose() { }
    }

    private static WindowInfo CreateChromeWindow(nint hwnd, uint pid, string title = "Chrome") =>
        new(hwnd, pid, "chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", title, "Chrome_WidgetWin_1");

    [Fact]
    public void HideAndRestoreWindow_SavesAndRestoresPlacementAndProtectsDuplicates()
    {
        var client = new FakeVisibilityClient();
        var inspector = new FakeInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x81001;
        var placement = new WindowPlacementSnapshot(0, NativeConstants.SwShowMaximized, -1, -1, -8, -8, 120, 80, 1120, 780);

        inspector.Pids[hwnd] = 4100;
        client.Visibility[hwnd] = true;
        client.Placements[hwnd] = placement;

        var manager = new WindowVisibilityManager(client, inspector, store);
        var window = CreateChromeWindow(hwnd, 4100);

        var hideResult = manager.HideWindow(window);
        Assert.Equal(WindowOperationStatus.Succeeded, hideResult.Status);
        Assert.False(client.IsWindowVisible(hwnd));
        Assert.Equal(1, manager.HiddenWindowCount);
        Assert.True(store.TryGet(hwnd, out var savedState));
        Assert.Equal(WindowDisplayMode.HideWindow, savedState.Mode);
        Assert.Equal(placement, savedState.OriginalPlacement);

        var duplicateHide = manager.HideWindow(window);
        Assert.Equal(WindowOperationStatus.AlreadyInTargetState, duplicateHide.Status);
        Assert.Single(client.ShowWindowCalls);

        var restoreResult = manager.RestoreWindow(hwnd);
        Assert.Equal(WindowOperationStatus.Succeeded, restoreResult.Status);
        Assert.True(client.IsWindowVisible(hwnd));
        Assert.Single(client.RestoredPlacements);
        Assert.Equal(placement, client.RestoredPlacements[0].Placement);
        Assert.Equal(NativeConstants.SwShowMaximized, client.RestoredPlacements[0].ShowCmd);
        Assert.Contains(hwnd, client.ForegroundCalls);
        Assert.Equal(0, manager.HiddenWindowCount);
        Assert.Equal(0, store.Count);

        var duplicateRestore = manager.RestoreWindow(hwnd);
        Assert.Equal(WindowOperationStatus.AlreadyInTargetState, duplicateRestore.Status);
    }

    [Fact]
    public void HideWindow_ReturnsAccessDeniedWhenElevatedWindowRefusesHide()
    {
        var client = new FakeVisibilityClient { DenyHide = true };
        var inspector = new FakeInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x82001;
        inspector.Pids[hwnd] = 5100;
        client.Visibility[hwnd] = true;

        var manager = new WindowVisibilityManager(client, inspector, store);
        var result = manager.HideWindow(CreateChromeWindow(hwnd, 5100, "Admin App"));

        Assert.Equal(WindowOperationStatus.AccessDenied, result.Status);
        Assert.Equal(0, store.Count);
    }

    [Fact]
    public void RestoreWindow_RejectsProcessMismatchAndPreservesStateOnFailure()
    {
        var client = new FakeVisibilityClient();
        var inspector = new FakeInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x83001;
        inspector.Pids[hwnd] = 6100;
        client.Visibility[hwnd] = true;

        var manager = new WindowVisibilityManager(client, inspector, store);
        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideWindow(CreateChromeWindow(hwnd, 6100)).Status);

        // Failure retains state
        client.FailRestore = true;
        var failed = manager.RestoreWindow(hwnd);
        Assert.Equal(WindowOperationStatus.AccessDenied, failed.Status);
        Assert.Equal(1, manager.HiddenWindowCount);

        // Reused HWND cleans stale record without touching new process window
        client.FailRestore = false;
        inspector.Pids[hwnd] = 9999;
        var mismatch = manager.RestoreWindow(hwnd);
        Assert.Equal(WindowOperationStatus.ProcessMismatch, mismatch.Status);
        Assert.Equal(0, manager.HiddenWindowCount);
    }

    [Fact]
    public void WindowManager_RestoresBothWindowVisibilityAndTaskbarTabAfterModeTransition()
    {
        var taskbarClient = new FakeTaskbarClient();
        var visibilityClient = new FakeVisibilityClient();
        var inspector = new FakeInspector();
        var store = new WindowStateStore();
        var hwnd = (nint)0x84001;
        inspector.Pids[hwnd] = 7100;
        visibilityClient.Visibility[hwnd] = true;

        var taskbarManager = new TaskbarManager(taskbarClient, inspector, store);
        var visibilityManager = new WindowVisibilityManager(visibilityClient, inspector, store);
        using var windowManager = new WindowManager(new WindowDiscoveryService(), store, taskbarManager, visibilityManager);
        var window = CreateChromeWindow(hwnd, 7100);

        Assert.Equal(WindowOperationStatus.Succeeded, windowManager.HideTaskbarButton(window).Status);
        Assert.Equal(WindowOperationStatus.Succeeded, windowManager.HideWindow(window).Status);
        Assert.Equal(1, windowManager.HiddenWindowCount);

        var restoreResult = windowManager.RestoreWindow(hwnd);
        Assert.Equal(WindowOperationStatus.Succeeded, restoreResult.Status);
        Assert.True(visibilityClient.IsWindowVisible(hwnd));
        Assert.Single(taskbarClient.Added, hwnd);
        Assert.Equal(0, windowManager.TotalManagedCount);
    }

    [Fact]
    public void TrayContextMenu_RebuildsHiddenWindowsMenuAndRaisesRestoreEvent()
    {
        Exception? staException = null;
        nint requestedHandle = nint.Zero;
        int itemCountWithHidden = 0;
        string? firstItemText = null;
        int itemCountEmpty = 0;

        var staThread = new Thread(() =>
        {
            try
            {
                var hidden = new List<WindowState>
                {
                    new(
                        0x91001,
                        8800,
                        "chrome",
                        @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                        "TaskbarGhost Repo - Google Chrome",
                        "Chrome_WidgetWin_1",
                        WindowDisplayMode.HideWindow,
                        false,
                        true,
                        DateTimeOffset.UtcNow)
                };

                using var tray = new TrayContextMenu(() => hidden);
                tray.RestoreWindowRequested += (_, handle) => requestedHandle = handle;

                tray.RefreshMenu(hidden.Count, 0);
                itemCountWithHidden = tray.HiddenWindowsMenuItem.DropDownItems.Count;
                firstItemText = tray.HiddenWindowsMenuItem.DropDownItems[0].Text;
                tray.HiddenWindowsMenuItem.DropDownItems[0].PerformClick();

                hidden.Clear();
                tray.RefreshMenu(0, 0);
                itemCountEmpty = tray.HiddenWindowsMenuItem.DropDownItems.Count;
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
        Assert.Equal(1, itemCountWithHidden);
        Assert.Contains("chrome", firstItemText);
        Assert.Equal((nint)0x91001, requestedHandle);
        Assert.Equal(1, itemCountEmpty);
    }

    [Fact]
    public void RealWindowVisibilityManager_HidesAndRestoresLiveWinFormsWindowPreservingPositionAndState()
    {
        Exception? staException = null;
        WindowOperationResult? hideResult = null;
        WindowOperationResult? restoreResult = null;
        bool visibleWhileHidden = true;
        bool visibleAfterRestore = false;
        Rectangle boundsBefore = Rectangle.Empty;
        Rectangle boundsAfter = Rectangle.Empty;

        var staThread = new Thread(() =>
        {
            try
            {
                using var testForm = new Form
                {
                    Text = "TaskbarGhost Phase3 Live Hide Test",
                    ShowInTaskbar = true,
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(220, 180),
                    Size = new Size(420, 260)
                };
                testForm.Show();
                Application.DoEvents();

                var hwnd = testForm.Handle;
                var pid = (uint)Environment.ProcessId;
                boundsBefore = testForm.Bounds;

                var windowInfo = new WindowInfo(
                    hwnd,
                    pid,
                    "testhost",
                    Environment.ProcessPath ?? string.Empty,
                    testForm.Text,
                    "WindowsForms10");

                var manager = new WindowVisibilityManager();
                hideResult = manager.HideWindow(windowInfo);
                Application.DoEvents();
                visibleWhileHidden = NativeMethods.IsWindowVisible(hwnd);

                restoreResult = manager.RestoreWindow(hwnd);
                Application.DoEvents();
                visibleAfterRestore = NativeMethods.IsWindowVisible(hwnd);
                boundsAfter = testForm.Bounds;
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
        Assert.False(visibleWhileHidden);
        Assert.NotNull(restoreResult);
        Assert.Equal(WindowOperationStatus.Succeeded, restoreResult!.Status);
        Assert.True(visibleAfterRestore);
        Assert.Equal(boundsBefore, boundsAfter);
    }
}
