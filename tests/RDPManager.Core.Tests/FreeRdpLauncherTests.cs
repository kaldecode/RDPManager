using RDPManager.Core.Launching;
using RDPManager.Core.Models;

namespace RDPManager.Core.Tests;

public class FreeRdpLauncherTests
{
    [Fact]
    public void BuildArguments_MapsAllOptions()
    {
        var c = new RdpConnection
        {
            Host = "srv01", Port = 3390, Username = "jan", Domain = "FIRMA",
            Width = 1280, Height = 720, MultiMonitor = true, RedirectClipboard = false,
        };

        var args = FreeRdpLauncher.BuildArguments(c);

        Assert.Equal(["/v:srv01:3390", "/u:jan", "/d:FIRMA", "/size:1280x720", "/multimon", "-clipboard", "/dynamic-resolution"], args);
    }

    [Fact]
    public void BuildArguments_FullScreenWithoutUser()
    {
        var args = FreeRdpLauncher.BuildArguments(new RdpConnection { Host = "srv01", FullScreen = true });

        Assert.Equal(["/v:srv01", "/f", "+clipboard", "/dynamic-resolution"], args);
    }

    [Fact]
    public void PrefersSdlClient_WhenSeveralAreInstalled()
    {
        var launcher = new FreeRdpLauncher(exe => exe is "xfreerdp" or "sdl-freerdp3" ? "/usr/bin/" + exe : null);

        Assert.True(launcher.IsAvailable);
        Assert.Equal("sdl-freerdp3", launcher.ClientName);
    }

    [Fact]
    public void NotAvailable_WhenNoClientInstalled()
    {
        var launcher = new FreeRdpLauncher(_ => null);

        Assert.False(launcher.IsAvailable);
        Assert.Throws<InvalidOperationException>(() => launcher.Launch(new RdpConnection { Host = "x" }));
    }
}
