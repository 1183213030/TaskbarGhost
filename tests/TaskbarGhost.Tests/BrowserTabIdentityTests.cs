using TaskbarGhost.Core;
using TaskbarGhost.Models;
using TaskbarGhost.Native;
using Xunit;
using Xunit.Abstractions;

namespace TaskbarGhost.Tests;

public class BrowserTabIdentityTests
{
    private readonly ITestOutputHelper _output;

    public BrowserTabIdentityTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void WindowPropertyStore_ExtractsFriendlyProfileNames()
    {
        Assert.Equal("xi", WindowPropertyStore.ExtractFriendlyProfileName("xi - Chrome", "Chrome.UserData.Profile4"));
        Assert.Equal("lin (用户1)", WindowPropertyStore.ExtractFriendlyProfileName("lin (用户1) - Chrome", "Chrome.UserData.Profile2"));
        Assert.Equal("Profile4", WindowPropertyStore.ExtractFriendlyProfileName(string.Empty, "Chrome.UserData.Profile4"));
    }

    [Fact]
    public void RuleEngine_MatchesBrowserProfileAndBackgroundTabsWithSpecificityPriority()
    {
        const string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";

        var engine = new RuleEngine();
        engine.AddRule(new WindowRule
        {
            ProcessName = "chrome",
            ExecutablePath = chromePath,
            Mode = WindowDisplayMode.Normal,
            Enabled = true,
            AutoApply = true
        });
        engine.AddRule(new WindowRule
        {
            ProcessName = "chrome",
            ExecutablePath = chromePath,
            ProfileFilter = "lin",
            TitleOrTabKeyword = "豆包",
            Mode = WindowDisplayMode.HideWindow,
            Enabled = true,
            AutoApply = true
        });
        engine.AddRule(new WindowRule
        {
            ProcessName = "chrome",
            ExecutablePath = chromePath,
            ProfileFilter = "xi",
            Mode = WindowDisplayMode.TaskbarOnly,
            Enabled = true,
            AutoApply = true
        });

        var windowXi = new WindowInfo(
            0x2079A,
            23348,
            "chrome",
            chromePath,
            "浙艺智慧财务 - Google Chrome",
            "Chrome_WidgetWin_1",
            new BrowserWindowDetails("Chrome.UserData.Profile4", "xi", "localhost:8090/#/aspt", new[] { "浙艺智慧财务" }));

        var windowLinWithBackgroundTab = new WindowInfo(
            0xE0FBC,
            23348,
            "chrome",
            chromePath,
            "浙艺智慧财务 - Google Chrome",
            "Chrome_WidgetWin_1",
            new BrowserWindowDetails("Chrome.UserData.Profile2", "lin (用户1)", "localhost:8090/grp#/", new[] { "浙艺智慧财务", "pc 版豆包免费领麦当劳" }));

        var windowLinOther = new WindowInfo(
            0x6080C,
            23348,
            "chrome",
            chromePath,
            "高校内控综合管理平台 - Google Chrome",
            "Chrome_WidgetWin_1",
            new BrowserWindowDetails("Chrome.UserData.Profile2", "lin (用户1)", "localhost:8084/Login#/", new[] { "高校内控综合管理平台", "浙艺智慧财务" }));

        Assert.Equal(WindowDisplayMode.TaskbarOnly, engine.MatchAutoApplyRule(windowXi)?.Mode);
        Assert.Equal(WindowDisplayMode.HideWindow, engine.MatchAutoApplyRule(windowLinWithBackgroundTab)?.Mode);
        Assert.Equal(WindowDisplayMode.Normal, engine.MatchAutoApplyRule(windowLinOther)?.Mode);

        // Same PID, different browser profiles must NOT be grouped together!
        Assert.False(WindowManager.IsSameProfileGroup(windowXi, windowLinWithBackgroundTab));
        Assert.True(WindowManager.IsSameProfileGroup(windowLinWithBackgroundTab, windowLinOther));
    }

    [Fact]
    public void LiveDiscovery_EnrichesRunningBrowserWindowsWithProfileAndTabs()
    {
        var service = new WindowDiscoveryService();
        var windows = service.DiscoverWindows(forceRefreshBrowserTabs: true);
        var chromeWindows = windows.Where(static w => w.ProcessName.Equals("chrome", StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var w in chromeWindows)
        {
            _output.WriteLine($"{w.HandleHex} | Title='{w.Title}' | Profile='{w.ProfileName}' | AUMID='{w.AppUserModelId}' | URL='{w.ActiveUrl}' | Tabs({w.BrowserTabs.Count})=[{string.Join(" | ", w.BrowserTabs)}]");
        }

        if (chromeWindows.Count > 0)
        {
            Assert.Contains(chromeWindows, static w => w.HasBrowserDetails && (w.BrowserTabs.Count > 0 || !string.IsNullOrWhiteSpace(w.ProfileName)));
        }
    }
}
