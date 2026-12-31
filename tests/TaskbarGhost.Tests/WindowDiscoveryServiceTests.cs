using TaskbarGhost.Core;
using Xunit;

namespace TaskbarGhost.Tests;

public class WindowDiscoveryServiceTests
{
    [Fact]
    public void DiscoverWindows_ReturnsVisibleWindowsWithProcessIdentity()
    {
        var windows = new WindowDiscoveryService().DiscoverWindows();

        Assert.NotEmpty(windows);
        Assert.All(windows, window =>
        {
            Assert.NotEqual(nint.Zero, window.Handle);
            Assert.NotEqual((uint)0, window.ProcessId);
            Assert.False(string.IsNullOrWhiteSpace(window.Title));
            Assert.False(string.IsNullOrWhiteSpace(window.ProcessName));
        });
        Assert.DoesNotContain(windows, window => window.ProcessId == (uint)Environment.ProcessId);
    }
}
