using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
using TaskbarGhost.Services;
using TaskbarGhost.UI;
using Xunit;

namespace TaskbarGhost.Tests;

public class QuickRestoreAndShortcutTests
{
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

    private sealed class FakeVisibilityClient : IWindowVisibilityClient
    {
        public bool Visible { get; set; } = true;
        public bool Iconic { get; set; } = true;
        public List<int> ShowCommands { get; } = new();
        public List<nint> ForegroundCalls { get; } = new();

        public bool TryGetWindowPlacement(nint windowHandle, out WindowPlacementSnapshot? placement)
        {
            placement = null;
            return false;
        }
        public bool SetWindowPlacement(nint windowHandle, WindowPlacementSnapshot placement, int? overrideShowCmd = null) => true;
        public bool ShowWindow(nint windowHandle, int commandShow, out int lastWin32Error)
        {
            lastWin32Error = 0;
            ShowCommands.Add(commandShow);
            if (commandShow == NativeConstants.SwRestore) Iconic = false;
            return true;
        }
        public bool SetForegroundWindow(nint windowHandle) { ForegroundCalls.Add(windowHandle); return true; }
        public bool IsWindowVisible(nint windowHandle) => Visible;
        public bool IsIconic(nint windowHandle) => Iconic;
    }

    private sealed class FakeInspector : IWindowInspector
    {
        public uint Pid { get; set; } = 23348;
        public bool IsWindow(nint windowHandle) => windowHandle != nint.Zero;
        public bool IsWindowVisible(nint windowHandle) => true;
        public bool TryGetProcessId(nint windowHandle, out uint processId) { processId = Pid; return true; }
    }

    [Fact]
    public void BringWindowToFrontPreservingTaskbarState_UnminimizesAndFocusesWithoutRestoringTaskbarIcon()
    {
        var taskbarClient = new FakeTaskbarClient();
        var visibilityClient = new FakeVisibilityClient();
        var inspector = new FakeInspector();
        var store = new WindowStateStore();

        var hwnd = (nint)0x2079A;
        var window = new WindowInfo(hwnd, 23348, "chrome", @"C:\Program Files\Google\Chrome\Application\chrome.exe", "Chrome", "Chrome_WidgetWin_1");

        var taskbarManager = new TaskbarManager(taskbarClient, inspector, store);
        var visibilityManager = new WindowVisibilityManager(visibilityClient, inspector, store);
        using var manager = new WindowManager(new WindowDiscoveryService(), store, taskbarManager, visibilityManager);

        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(window).Status);
        taskbarClient.Deleted.Clear();

        var ok = manager.BringWindowToFrontPreservingTaskbarState(hwnd);

        Assert.True(ok);
        Assert.Contains(NativeConstants.SwRestore, visibilityClient.ShowCommands);
        Assert.Contains(hwnd, visibilityClient.ForegroundCalls);
        Assert.Empty(taskbarClient.Added); // Taskbar icon MUST remain hidden!
        Assert.Contains(hwnd, taskbarClient.Deleted); // Re-enforced DeleteTab after restore!
        Assert.Equal(1, manager.HiddenTaskbarOnlyCount);
    }

    [Fact]
    public void ShortcutService_CreatesAndRemovesRealLnkFilesInIsolatedTempDirectories()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"TaskbarGhost_ShortcutTest_{Guid.NewGuid():N}");
        var fakeDesktop = Path.Combine(tempRoot, "Desktop");
        var fakeStartMenu = Path.Combine(tempRoot, "StartMenu");
        var fakeExe = Path.Combine(tempRoot, "TaskbarGhost.exe");

        Directory.CreateDirectory(tempRoot);
        File.WriteAllText(fakeExe, "placeholder");

        try
        {
            var service = new ShortcutService(
                new WindowsShellShortcutWriter(),
                () => fakeExe,
                fakeDesktop,
                fakeStartMenu);

            Assert.False(service.HasDesktopShortcut());
            Assert.False(service.HasStartMenuShortcut());

            Assert.True(service.CreateDesktopShortcut(out var msg1), msg1);
            Assert.True(service.HasDesktopShortcut());
            Assert.True(File.Exists(service.DesktopShortcutPath));

            Assert.True(service.CreateStartMenuShortcut(out var msg2), msg2);
            Assert.True(service.HasStartMenuShortcut());
            Assert.True(File.Exists(service.StartMenuShortcutPath));

            Assert.True(service.RemoveDesktopShortcut(out _));
            Assert.False(service.HasDesktopShortcut());

            Assert.True(service.RemoveStartMenuShortcut(out _));
            Assert.False(service.HasStartMenuShortcut());
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void QuickRestoreForm_DisplaysHiddenItemsCleanlyOnStaThread()
    {
        Exception? staException = null;
        int displayedCount = 0;

        var staThread = new Thread(() =>
        {
            try
            {
                var sampleItems = new List<WindowListItem>
                {
                    new(
                        new WindowInfo(
                            0xE0FBC,
                            23348,
                            "chrome",
                            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                            "浙艺智慧财务 - Google Chrome",
                            "Chrome_WidgetWin_1",
                            new BrowserWindowDetails("Chrome.UserData.Profile2", "lin (用户1)", "localhost:8090/grp#/", new[] { "浙艺智慧财务", "豆包" })),
                        WindowDisplayMode.HideWindow)
                };

                using var popup = new QuickRestoreForm(
                    () => sampleItems,
                    _ => { },
                    _ => { },
                    () => { },
                    () => { });

                popup.ShowAndRefresh();
                Application.DoEvents();
                displayedCount = popup.DisplayedItemCount;
                popup.Hide();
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
        Assert.Equal(1, displayedCount);
    }
}
