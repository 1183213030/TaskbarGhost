using System.ComponentModel;
using TaskbarGhost.Core;
using TaskbarGhost.Native;
using Xunit;
using Xunit.Abstractions;

namespace TaskbarGhost.Tests;

public class WindowDiscoveryServiceTests
{
    private readonly ITestOutputHelper _output;

    public WindowDiscoveryServiceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void DiscoverWindows_ReturnsVisibleTopLevelAppWindowsWithoutShellNoise()
    {
        var windows = new WindowDiscoveryService().DiscoverWindows();

        Assert.NotEmpty(windows);
        foreach (var window in windows)
        {
            _output.WriteLine($"{window.HandleHex} | PID={window.ProcessId} | {window.ProcessName} | {window.ClassName} | {window.Title} | {window.ExecutablePath}");
        }

        Assert.All(windows, window =>
        {
            Assert.NotEqual(nint.Zero, window.Handle);
            Assert.StartsWith("0x", window.HandleHex);
            Assert.NotEqual((uint)0, window.ProcessId);
            Assert.False(string.IsNullOrWhiteSpace(window.Title));
            Assert.False(string.IsNullOrWhiteSpace(window.ProcessName));
            Assert.DoesNotContain(window.ClassName, new[] { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" });
        });
        Assert.DoesNotContain(windows, window => window.ProcessId == (uint)Environment.ProcessId);
    }

    [Fact]
    public void ShouldIncludeWindow_FiltersShellCloakedToolOwnedAndSelfWindows()
    {
        const uint currentPid = 1000;
        const uint otherPid = 2000;
        const nint shellHwnd = 0x10124;

        Assert.True(WindowDiscoveryService.ShouldIncludeWindow(
            0x6080C, shellHwnd, otherPid, currentPid, "Google Chrome", "Chrome_WidgetWin_1", 0, nint.Zero, false));

        Assert.False(WindowDiscoveryService.ShouldIncludeWindow(
            shellHwnd, shellHwnd, otherPid, currentPid, "Program Manager", "Progman", 0, nint.Zero, false));

        Assert.False(WindowDiscoveryService.ShouldIncludeWindow(
            0x20026, shellHwnd, otherPid, currentPid, "Microsoft Text Input Application", "Windows.UI.Core.CoreWindow", 0, nint.Zero, true));

        Assert.False(WindowDiscoveryService.ShouldIncludeWindow(
            0x310CE6, shellHwnd, otherPid, currentPid, "Overlay", "OverlayClass", NativeConstants.WsExToolWindow, nint.Zero, false));

        Assert.True(WindowDiscoveryService.ShouldIncludeWindow(
            0x310CE7, shellHwnd, otherPid, currentPid, "AppTool", "AppToolClass", NativeConstants.WsExToolWindow | NativeConstants.WsExAppWindow, nint.Zero, false));

        Assert.False(WindowDiscoveryService.ShouldIncludeWindow(
            0x40001, shellHwnd, otherPid, currentPid, "Owned Dialog", "#32770", 0, 0x6080C, false));

        Assert.True(WindowDiscoveryService.ShouldIncludeWindow(
            0x40002, shellHwnd, otherPid, currentPid, "Owned App Window", "CustomClass", NativeConstants.WsExAppWindow, 0x6080C, false));

        Assert.False(WindowDiscoveryService.ShouldIncludeWindow(
            0x50001, shellHwnd, currentPid, currentPid, "TaskbarGhost", "WindowsForms10", 0, nint.Zero, false));

        Assert.False(WindowDiscoveryService.ShouldIncludeWindow(
            0x50002, shellHwnd, otherPid, currentPid, "   ", "Chrome_WidgetWin_1", 0, nint.Zero, false));
    }

    [Fact]
    public void ResolveProcessIdentity_KeepsProcessNameWhenExecutablePathIsInaccessible()
    {
        var result = WindowDiscoveryService.ResolveProcessIdentity(
            () => "ElevatedApp",
            () => throw new Win32Exception(5, "Access is denied."));

        Assert.NotNull(result);
        Assert.Equal("ElevatedApp", result.Value.ProcessName);
        Assert.Equal(string.Empty, result.Value.ExecutablePath);
    }

    [Fact]
    public void ResolveProcessIdentity_ReturnsNullWhenProcessExited()
    {
        var result = WindowDiscoveryService.ResolveProcessIdentity(
            () => throw new ArgumentException("Process is not running."),
            () => @"C:\Windows\notepad.exe");

        Assert.Null(result);
    }
}
