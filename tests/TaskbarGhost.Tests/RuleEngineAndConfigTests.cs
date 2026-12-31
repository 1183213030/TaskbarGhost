using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
using TaskbarGhost.Services;
using Xunit;

namespace TaskbarGhost.Tests;

public class RuleEngineAndConfigTests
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
        public Dictionary<nint, bool> Visible { get; } = new();
        public bool TryGetWindowPlacement(nint windowHandle, out WindowPlacementSnapshot? placement)
        {
            placement = new WindowPlacementSnapshot(0, NativeConstants.SwShowNormal, 0, 0, 0, 0, 100, 100, 900, 700);
            return true;
        }
        public bool SetWindowPlacement(nint windowHandle, WindowPlacementSnapshot placement, int? overrideShowCmd = null)
        {
            Visible[windowHandle] = true;
            return true;
        }
        public bool ShowWindow(nint windowHandle, int commandShow, out int lastWin32Error)
        {
            lastWin32Error = 0;
            Visible[windowHandle] = commandShow != NativeConstants.SwHide;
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

    [Fact]
    public void RuleEngine_AutoApplyRequiresExactFullExecutablePath()
    {
        const string officialChrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        const string fakeChrome = @"D:\OtherApps\chrome.exe";

        var engine = new RuleEngine();
        engine.AddRule(new WindowRule
        {
            ProcessName = "chrome",
            ExecutablePath = officialChrome,
            Mode = WindowDisplayMode.TaskbarOnly,
            Enabled = true,
            AutoApply = true
        });
        engine.AddRule(new WindowRule
        {
            ProcessName = "WeChat",
            ExecutablePath = string.Empty,
            Mode = WindowDisplayMode.HideWindow,
            Enabled = true,
            AutoApply = true // Should NOT auto-apply without full path
        });

        var chromeWindow = new WindowInfo(0x1001, 100, "chrome", officialChrome.ToLowerInvariant(), "Chrome", "Chrome_WidgetWin_1");
        var impostorWindow = new WindowInfo(0x1002, 200, "chrome", fakeChrome, "Fake Chrome", "Chrome_WidgetWin_1");
        var wechatWindow = new WindowInfo(0x1003, 300, "WeChat", @"D:\Tools\WeChat\WeChat.exe", "微信", "WeChatMainWndForPC");

        var matchedOfficial = engine.MatchAutoApplyRule(chromeWindow);
        Assert.NotNull(matchedOfficial);
        Assert.Equal(WindowDisplayMode.TaskbarOnly, matchedOfficial!.Mode);

        Assert.Null(engine.MatchAutoApplyRule(impostorWindow));
        Assert.Null(engine.MatchAutoApplyRule(wechatWindow));
    }

    [Fact]
    public void RuleEngine_SupportsCrudAndUserOverrideProtection()
    {
        const string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        var engine = new RuleEngine();
        var added = engine.AddRule(new WindowRule
        {
            ProcessName = "chrome.exe",
            ExecutablePath = chromePath,
            Mode = WindowDisplayMode.TaskbarOnly,
            Enabled = true,
            AutoApply = true
        });

        Assert.Equal("chrome", added.ProcessName);
        Assert.Equal(1, engine.RuleCount);

        var window = new WindowInfo(0x2001, 500, "chrome", chromePath, "Chrome", "Chrome_WidgetWin_1");
        Assert.NotNull(engine.MatchAutoApplyRule(window));

        engine.MarkUserOverride(window.Handle);
        Assert.Null(engine.MatchAutoApplyRule(window));

        engine.ClearUserOverride(window.Handle);
        Assert.NotNull(engine.MatchAutoApplyRule(window));

        Assert.True(engine.SetRuleEnabled(added.Id, false));
        Assert.Null(engine.MatchAutoApplyRule(window));

        Assert.True(engine.UpdateRule(added with { Enabled = true, Mode = WindowDisplayMode.HideWindow }));
        Assert.Equal(WindowDisplayMode.HideWindow, engine.MatchAutoApplyRule(window)?.Mode);

        Assert.True(engine.DeleteRule(added.Id));
        Assert.Equal(0, engine.RuleCount);
    }

    [Fact]
    public void WindowManager_ApplyAutoRulesAndProcessBatchOperationsWorkCorrectly()
    {
        const string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        const string otherPath = @"C:\Windows\notepad.exe";

        var taskbarClient = new FakeTaskbarClient();
        var visibilityClient = new FakeVisibilityClient();
        var inspector = new FakeInspector();
        var store = new WindowStateStore();

        var chrome1 = new WindowInfo(0x3001, 1000, "chrome", chromePath, "Chrome 1", "Chrome_WidgetWin_1");
        var chrome2 = new WindowInfo(0x3002, 1000, "chrome", chromePath, "Chrome 2", "Chrome_WidgetWin_1");
        var notepad = new WindowInfo(0x3003, 2000, "notepad", otherPath, "Notepad", "Notepad");

        inspector.Pids[chrome1.Handle] = chrome1.ProcessId;
        inspector.Pids[chrome2.Handle] = chrome2.ProcessId;
        inspector.Pids[notepad.Handle] = notepad.ProcessId;
        visibilityClient.Visible[chrome1.Handle] = true;
        visibilityClient.Visible[chrome2.Handle] = true;
        visibilityClient.Visible[notepad.Handle] = true;

        var taskbarManager = new TaskbarManager(taskbarClient, inspector, store);
        var visibilityManager = new WindowVisibilityManager(visibilityClient, inspector, store);
        using var windowManager = new WindowManager(new WindowDiscoveryService(), store, taskbarManager, visibilityManager);

        var engine = new RuleEngine();
        engine.AddRule(new WindowRule
        {
            ProcessName = "chrome",
            ExecutablePath = chromePath,
            Mode = WindowDisplayMode.TaskbarOnly,
            Enabled = true,
            AutoApply = true
        });

        var autoResults = windowManager.ApplyAutoRules(new[] { chrome1, chrome2, notepad }, engine);
        Assert.Equal(2, autoResults.Count);
        Assert.Equal(2, taskbarClient.Deleted.Count);
        Assert.DoesNotContain(notepad.Handle, taskbarClient.Deleted);

        var batchHideResults = windowManager.HideProcessWindows(chrome1.ProcessId, new[] { chrome1, chrome2, notepad });
        Assert.Equal(2, batchHideResults.Count);
        Assert.Equal(2, windowManager.HiddenWindowCount);
        Assert.True(visibilityClient.IsWindowVisible(notepad.Handle));

        var batchRestoreResults = windowManager.RestoreProcessWindows(chrome1.ProcessId);
        Assert.Equal(2, batchRestoreResults.Count);
        Assert.Equal(0, windowManager.TotalManagedCount);
    }

    [Fact]
    public void ConfigurationService_PersistsLoadsBacksUpCorruptAndResetsCleanly()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"TaskbarGhost_ConfigTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var configPath = Path.Combine(tempDir, "config.json");
            var service = new ConfigurationService(configPath);

            var initial = service.Load();
            Assert.True(initial.AutoRulesEnabled);
            Assert.Equal(AppSettings.DefaultScanIntervalMs, initial.ScanIntervalMs);
            Assert.Empty(initial.Rules);

            initial.AutoRulesEnabled = false;
            initial.ScanIntervalMs = 1500;
            initial.Rules.Add(new WindowRule
            {
                ProcessName = "chrome",
                ExecutablePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                Mode = WindowDisplayMode.TaskbarOnly,
                Enabled = true,
                AutoApply = true
            });
            service.Save(initial);

            var rawJson = File.ReadAllText(configPath);
            Assert.Contains("\"TaskbarOnly\"", rawJson);

            var loaded = service.Load();
            Assert.False(loaded.AutoRulesEnabled);
            Assert.Equal(1500, loaded.ScanIntervalMs);
            Assert.Single(loaded.Rules);
            Assert.Equal(WindowDisplayMode.TaskbarOnly, loaded.Rules[0].Mode);

            var reset = service.Reset();
            Assert.True(reset.AutoRulesEnabled);
            Assert.Empty(reset.Rules);
            Assert.NotEmpty(Directory.GetFiles(tempDir, "config.json.backup.*"));

            File.WriteAllText(configPath, "{ invalid json");
            var recovered = service.Load();
            Assert.True(recovered.AutoRulesEnabled);
            Assert.NotEmpty(Directory.GetFiles(tempDir, "config.json.corrupt.*"));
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
    public void MainForm_ClosingPreservesAutoRulesEnabledPreferenceInConfig()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"TaskbarGhost_MainFormCloseTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        Exception? staException = null;
        try
        {
            var configPath = Path.Combine(tempDir, "config.json");
            var configService = new ConfigurationService(configPath);
            configService.Save(new AppSettings { AutoRulesEnabled = true, ScanIntervalMs = 1000 });

            var staThread = new Thread(() =>
            {
                try
                {
                    using var form = new TaskbarGhost.UI.MainForm(configService);
                    form.Show();
                    Application.DoEvents();
                    form.ExitApplication();
                    Application.DoEvents();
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
            var reloaded = configService.Load();
            Assert.True(reloaded.AutoRulesEnabled);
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
    public void MainForm_SupportsSelfHideToTrayHideSelfTaskbarAndEmbeddedAppIcon()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"TaskbarGhost_SelfHideTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        Exception? staException = null;
        bool hiddenAfterCloseToTray = false;
        bool showInTaskbarWhileHidden = true;
        bool visibleAfterShowFromTray = false;
        bool showInTaskbarWhenSelfHidden = true;
        Size iconSize = Size.Empty;

        try
        {
            var configService = new ConfigurationService(Path.Combine(tempDir, "config.json"));
            configService.Save(new AppSettings
            {
                CloseToTray = true,
                MinimizeToTray = true,
                HideSelfFromTaskbar = true
            });

            var staThread = new Thread(() =>
            {
                try
                {
                    using var form = new TaskbarGhost.UI.MainForm(configService);
                    iconSize = form.Icon?.Size ?? Size.Empty;
                    form.Show();
                    Application.DoEvents();
                    showInTaskbarWhenSelfHidden = form.ShowInTaskbar;

                    // UserClosing hides to tray instead of exiting
                    form.Close();
                    Application.DoEvents();
                    hiddenAfterCloseToTray = !form.Visible && !form.IsDisposed;
                    showInTaskbarWhileHidden = form.ShowInTaskbar;

                    form.ShowFromTray();
                    Application.DoEvents();
                    visibleAfterShowFromTray = form.Visible;

                    form.ExitApplication();
                    Application.DoEvents();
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
            Assert.True(iconSize.Width >= 16 && iconSize.Height >= 16);
            Assert.False(showInTaskbarWhenSelfHidden);
            Assert.True(hiddenAfterCloseToTray);
            Assert.False(showInTaskbarWhileHidden);
            Assert.True(visibleAfterShowFromTray);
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
