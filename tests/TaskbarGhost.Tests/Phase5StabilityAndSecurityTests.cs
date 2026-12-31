using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
using TaskbarGhost.Services;
using Xunit;

namespace TaskbarGhost.Tests;

public class Phase5StabilityAndSecurityTests
{
    private sealed class FakeTaskbarClient : ITaskbarListClient
    {
        public int ReinitCalls { get; private set; }
        public int AddResult { get; set; }
        public List<nint> Deleted { get; } = new();
        public List<nint> Added { get; } = new();
        public int EnsureInitialized() => 0;
        public int Reinitialize() { ReinitCalls++; return 0; }
        public int DeleteTab(nint windowHandle) { Deleted.Add(windowHandle); return 0; }
        public int AddTab(nint windowHandle) { Added.Add(windowHandle); return AddResult; }
        public void Dispose() { }
    }

    private sealed class FakeVisibilityClient : IWindowVisibilityClient
    {
        public Dictionary<nint, bool> Visible { get; } = new();
        public bool FailRestore { get; set; }
        public bool TryGetWindowPlacement(nint windowHandle, out WindowPlacementSnapshot? placement)
        {
            placement = new WindowPlacementSnapshot(0, NativeConstants.SwShowNormal, 0, 0, 0, 0, 100, 100, 800, 600);
            return true;
        }
        public bool SetWindowPlacement(nint windowHandle, WindowPlacementSnapshot placement, int? overrideShowCmd = null)
        {
            if (FailRestore) return false;
            Visible[windowHandle] = true;
            return true;
        }
        public bool ShowWindow(nint windowHandle, int commandShow, out int lastWin32Error)
        {
            lastWin32Error = 0;
            if (commandShow == NativeConstants.SwHide)
            {
                Visible[windowHandle] = false;
                return true;
            }
            if (FailRestore)
            {
                lastWin32Error = NativeConstants.ErrorAccessDenied;
                return false;
            }
            Visible[windowHandle] = true;
            return true;
        }
        public bool SetForegroundWindow(nint windowHandle) => true;
        public bool IsWindowVisible(nint windowHandle) => Visible.TryGetValue(windowHandle, out var v) && v;
        public bool IsIconic(nint windowHandle) => false;
    }

    private sealed class FakeInspector : IWindowInspector
    {
        public Dictionary<nint, uint> Pids { get; } = new();
        public bool IsWindow(nint windowHandle) => Pids.ContainsKey(windowHandle);
        public bool IsWindowVisible(nint windowHandle) => true;
        public bool TryGetProcessId(nint windowHandle, out uint processId) =>
            Pids.TryGetValue(windowHandle, out processId) && processId != 0;
    }

    private sealed class FakeHotKeyRegistrar : IHotKeyRegistrar
    {
        public HashSet<(uint Modifiers, uint Key)> OccupiedCombos { get; } = new();
        public List<int> RegisteredIds { get; } = new();
        public List<int> UnregisteredIds { get; } = new();

        public bool RegisterHotKey(nint windowHandle, int id, uint modifiers, uint virtualKey, out int lastError)
        {
            var baseMods = modifiers & ~NativeConstants.ModNoRepeat;
            if (OccupiedCombos.Contains((baseMods, virtualKey)))
            {
                lastError = NativeConstants.ErrorHotKeyAlreadyRegistered;
                return false;
            }
            RegisteredIds.Add(id);
            lastError = 0;
            return true;
        }

        public bool UnregisterHotKey(nint windowHandle, int id)
        {
            UnregisteredIds.Add(id);
            return true;
        }
    }

    private sealed class InMemoryStartupRegistry : IStartupRegistryAdapter
    {
        public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? ReadValue(string valueName) => Values.TryGetValue(valueName, out var v) ? v : null;
        public void WriteValue(string valueName, string value) => Values[valueName] = value;
        public void DeleteValue(string valueName) => Values.Remove(valueName);
    }

    [Fact]
    public void RecoveryService_PersistsSkipsReusedPidPreservesFailuresAndRecoversLiveWindowAfterCrash()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"TaskbarGhost_RecoveryTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var recoveryPath = Path.Combine(tempDir, "recovery-state.json");
            var logger = new LoggingService(Path.Combine(tempDir, "logs"));
            var recoveryService = new RecoveryService(recoveryPath, logger);

            // Part 1: Mocked PID reuse & failure retention
            var inspector = new FakeInspector();
            var visibility = new FakeVisibilityClient();
            var taskbar = new FakeTaskbarClient();

            inspector.Pids[(nint)0x9001] = 2001; // Alive, will fail restore -> must stay on disk
            inspector.Pids[(nint)0x9002] = 9999; // Reused by different PID -> must clean without touching
            visibility.FailRestore = true;

            recoveryService.SaveRecords(new[]
            {
                new PersistedWindowRecord(0x9001, 2001, "chrome", @"C:\chrome.exe", "Chrome", "Chrome_WidgetWin_1", false, true, DateTimeOffset.UtcNow, null),
                new PersistedWindowRecord(0x9002, 2002, "oldapp", @"C:\old.exe", "Old", "OldClass", false, true, DateTimeOffset.UtcNow, null)
            });

            var report = recoveryService.RecoverPersistedWindows(inspector, visibility, taskbar);
            Assert.Equal(2, report.TotalFound);
            Assert.Equal(0, report.RestoredCount);
            Assert.Equal(1, report.StaleCleanedCount);
            Assert.Equal(1, report.FailedCount);
            Assert.Single(recoveryService.LoadRecords()); // Failed record preserved!

            // Part 2: Real Windows 10 STA simulated crash recovery
            Exception? staException = null;
            bool visibleBeforeCrashRecovery = true;
            bool visibleAfterCrashRecovery = false;
            Rectangle boundsBefore = Rectangle.Empty;
            Rectangle boundsAfter = Rectangle.Empty;
            RecoveryReport? liveReport = null;

            var liveRecoveryPath = Path.Combine(tempDir, "live-recovery.json");
            var liveRecovery = new RecoveryService(liveRecoveryPath, logger);

            var staThread = new Thread(() =>
            {
                try
                {
                    using var testForm = new Form
                    {
                        Text = "TaskbarGhost Crash Recovery Live Test",
                        ShowInTaskbar = true,
                        StartPosition = FormStartPosition.Manual,
                        Location = new Point(260, 210),
                        Size = new Size(380, 240)
                    };
                    testForm.Show();
                    Application.DoEvents();
                    boundsBefore = testForm.Bounds;

                    var info = new WindowInfo(
                        testForm.Handle,
                        (uint)Environment.ProcessId,
                        "testhost",
                        Environment.ProcessPath ?? string.Empty,
                        testForm.Text,
                        "WindowsForms10");

                    // Hide window via WindowManager (writes recovery file), then dispose WITHOUT calling RestoreAll (simulating crash)
                    using (var crashedManager = new WindowManager(liveRecovery, logger))
                    {
                        var hideRes = crashedManager.HideWindow(info);
                        Assert.Equal(WindowOperationStatus.Succeeded, hideRes.Status);
                    }

                    Application.DoEvents();
                    visibleBeforeCrashRecovery = NativeMethods.IsWindowVisible(testForm.Handle);
                    Assert.True(File.Exists(liveRecoveryPath));

                    // Fresh WindowManager instance recovers persisted hidden window on startup
                    using var restartedManager = new WindowManager(liveRecovery, logger);
                    liveReport = restartedManager.RunStartupRecovery();
                    Application.DoEvents();

                    visibleAfterCrashRecovery = NativeMethods.IsWindowVisible(testForm.Handle);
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
            Assert.False(visibleBeforeCrashRecovery);
            Assert.NotNull(liveReport);
            Assert.Equal(1, liveReport!.RestoredCount);
            Assert.Equal(0, liveReport.FailedCount);
            Assert.True(visibleAfterCrashRecovery);
            Assert.Equal(boundsBefore, boundsAfter);
            Assert.False(File.Exists(liveRecoveryPath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void WindowManager_HandleExplorerRestart_ReinitializesComAndReappliesTaskbarOnlyWindows()
    {
        var taskbarClient = new FakeTaskbarClient();
        var visibilityClient = new FakeVisibilityClient();
        var inspector = new FakeInspector();
        var store = new WindowStateStore();

        var hwndTaskbarOnly = (nint)0xA1001;
        var hwndHidden = (nint)0xA1002;
        inspector.Pids[hwndTaskbarOnly] = 3001;
        inspector.Pids[hwndHidden] = 3002;
        visibilityClient.Visible[hwndTaskbarOnly] = true;
        visibilityClient.Visible[hwndHidden] = true;

        var taskbarManager = new TaskbarManager(taskbarClient, inspector, store);
        var visibilityManager = new WindowVisibilityManager(visibilityClient, inspector, store);
        using var manager = new WindowManager(new WindowDiscoveryService(), store, taskbarManager, visibilityManager);

        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideTaskbarButton(new WindowInfo(hwndTaskbarOnly, 3001, "chrome", @"C:\chrome.exe", "Chrome", "Chrome_WidgetWin_1")).Status);
        Assert.Equal(WindowOperationStatus.Succeeded, manager.HideWindow(new WindowInfo(hwndHidden, 3002, "notepad", @"C:\notepad.exe", "Notepad", "Notepad")).Status);

        taskbarClient.Deleted.Clear();
        var results = manager.HandleExplorerRestart();

        Assert.Equal(1, taskbarClient.ReinitCalls);
        Assert.Single(results);
        Assert.Equal(WindowOperationStatus.Succeeded, results[0].Status);
        Assert.Single(taskbarClient.Deleted, hwndTaskbarOnly);
        Assert.NotEqual(0u, HotKeyManager.RegisterTaskbarCreatedMessage());
    }

    [Fact]
    public void HotKeyManager_ParsesHandlesConflictsAndRegistersRealWin32HotKey()
    {
        Assert.True(HotKeyManager.TryParseShortcut("ctrl + alt + shift + r", out var mods, out var vk, out var normalized, out _));
        Assert.Equal("Ctrl+Alt+Shift+R", normalized);
        Assert.Equal((uint)'R', vk);
        Assert.Equal(NativeConstants.ModControl | NativeConstants.ModAlt | NativeConstants.ModShift, mods);

        Assert.False(HotKeyManager.TryParseShortcut("H", out _, out _, out _, out _));

        // Conflict handling via fake registrar
        var fakeRegistrar = new FakeHotKeyRegistrar();
        fakeRegistrar.OccupiedCombos.Add((NativeConstants.ModControl | NativeConstants.ModAlt, (uint)'H'));

        using (var mgr = new HotKeyManager(fakeRegistrar))
        {
            var res = mgr.RegisterAll((nint)0x1234, new Dictionary<HotKeyAction, string>
            {
                [HotKeyAction.HideActiveWindow] = "Ctrl+Alt+H",
                [HotKeyAction.OpenRestoreList] = "Ctrl+Alt+R",
                [HotKeyAction.RestoreAll] = "Ctrl+Alt+R" // Duplicate within app
            });

            Assert.False(res.Single(r => r.Action == HotKeyAction.HideActiveWindow).Succeeded);
            Assert.Equal(NativeConstants.ErrorHotKeyAlreadyRegistered, res.Single(r => r.Action == HotKeyAction.HideActiveWindow).Win32Error);
            Assert.True(res.Single(r => r.Action == HotKeyAction.OpenRestoreList).Succeeded);
            Assert.False(res.Single(r => r.Action == HotKeyAction.RestoreAll).Succeeded);
        }

        Assert.Single(fakeRegistrar.UnregisteredIds);

        // Live Windows 10 STA RegisterHotKey + real OS conflict check
        Exception? staException = null;
        bool firstRegistered = false;
        bool secondDetectedConflict = false;

        var staThread = new Thread(() =>
        {
            try
            {
                using var form1 = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) };
                using var form2 = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) };
                _ = form1.Handle;
                _ = form2.Handle;

                using var hk1 = new HotKeyManager();
                using var hk2 = new HotKeyManager();

                var r1 = hk1.RegisterAll(form1.Handle, new Dictionary<HotKeyAction, string>
                {
                    [HotKeyAction.RestoreAll] = "Ctrl+Alt+Shift+F9"
                });
                firstRegistered = r1[0].Succeeded;

                var r2 = hk2.RegisterAll(form2.Handle, new Dictionary<HotKeyAction, string>
                {
                    [HotKeyAction.RestoreAll] = "Ctrl+Alt+Shift+F9"
                });
                secondDetectedConflict = !r2[0].Succeeded && r2[0].Win32Error == NativeConstants.ErrorHotKeyAlreadyRegistered;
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
        Assert.True(firstRegistered);
        Assert.True(secondDetectedConflict);
    }

    [Fact]
    public void LoggingServiceAndStartupService_WorkWithoutSideEffects()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"TaskbarGhost_LogTest_{Guid.NewGuid():N}");
        try
        {
            var logger = new LoggingService(tempDir);
            logger.Info("Phase 5 info test");
            logger.Warn("Phase 5 warn test");
            logger.Error("Phase 5 error test", new InvalidOperationException("sample"));

            Assert.True(File.Exists(logger.CurrentLogFilePath));
            var content = File.ReadAllText(logger.CurrentLogFilePath);
            Assert.Contains("[INFO] Phase 5 info test", content);
            Assert.Contains("[WARN] Phase 5 warn test", content);
            Assert.Contains("[ERROR] Phase 5 error test | InvalidOperationException: sample", content);

            var registry = new InMemoryStartupRegistry();
            var startup = new StartupService(registry, () => @"D:\Tools\TaskbarGhost\TaskbarGhost.exe");
            Assert.False(startup.IsEnabled());
            Assert.True(startup.SetEnabled(true, out _));
            Assert.True(startup.IsEnabled());
            Assert.Equal("\"D:\\Tools\\TaskbarGhost\\TaskbarGhost.exe\"", registry.Values["TaskbarGhost"]);
            Assert.True(startup.SetEnabled(false, out _));
            Assert.False(startup.IsEnabled());
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
