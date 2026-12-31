using TaskbarGhost.Models;
using TaskbarGhost.Services;
using TaskbarGhost.UI;
using Xunit;

namespace TaskbarGhost.Tests;

public class QuickRestoreAndShortcutTests
{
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
