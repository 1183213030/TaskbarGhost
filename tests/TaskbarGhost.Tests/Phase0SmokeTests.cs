using System.Runtime.InteropServices;
using TaskbarGhost.UI;
using Xunit;

namespace TaskbarGhost.Tests;

public class Phase0SmokeTests
{
    [Fact]
    public void RuntimeEnvironment_IsWindowsX64()
    {
        Assert.True(OperatingSystem.IsWindows());
        Assert.Equal(Architecture.X64, RuntimeInformation.ProcessArchitecture);
    }

    [Fact]
    public void MainForm_CanBeInstantiated_WithExpectedDefaults()
    {
        Exception? threadException = null;
        string? title = null;
        Size? minimumSize = null;

        var staThread = new Thread(() =>
        {
            try
            {
                using var form = new MainForm();
                title = form.Text;
                minimumSize = form.MinimumSize;
            }
            catch (Exception ex)
            {
                threadException = ex;
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join();

        Assert.Null(threadException);
        Assert.Equal("TaskbarGhost", title);
        Assert.Equal(new Size(800, 520), minimumSize);
    }
}
