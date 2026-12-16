using RDPManager.Core.Launching;
using RDPManager.Core.Models;

namespace RDPManager.Core.Tests;

public class RdpFileBuilderTests
{
    [Fact]
    public void WindowedConnection_WritesAddressUserAndSize()
    {
        var c = new RdpConnection { Host = "srv01", Port = 3390, Username = "jan", Domain = "FIRMA", Width = 1280, Height = 720 };

        var lines = RdpFileBuilder.Build(c).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("full address:s:srv01:3390", lines);
        Assert.Contains(@"username:s:FIRMA\jan", lines);
        Assert.Contains("screen mode id:i:1", lines);
        Assert.Contains("desktopwidth:i:1280", lines);
        Assert.Contains("desktopheight:i:720", lines);
    }

    [Fact]
    public void FullScreen_OmitsSizeAndUsesDefaultPort()
    {
        var c = new RdpConnection { Host = "10.0.0.5", FullScreen = true };

        var text = RdpFileBuilder.Build(c);

        Assert.Contains("full address:s:10.0.0.5\r\n", text);
        Assert.Contains("screen mode id:i:2", text);
        Assert.DoesNotContain("desktopwidth", text);
        Assert.DoesNotContain("username", text);
    }
}
