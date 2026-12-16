using RDPManager.Core.Models;

namespace RDPManager.Core.Tests;

public sealed class ConnectionGroupsTests
{
    [Fact]
    public void Collect_MergesTrimsAndSorts()
    {
        var groups = ConnectionGroups.Collect([" Serwery ", "", "dom"],
            [new RdpConnection { Group = "Biuro" }, new RdpConnection { Group = "serwery" }, new RdpConnection()]);

        Assert.Equal(["Biuro", "dom", "Serwery"], groups);
    }

    [Theory]
    [InlineData("", null, "Podaj nazwę grupy.")]
    [InlineData("biuro", null, "Grupa „biuro” już istnieje.")]
    [InlineData("BIURO", "Biuro", null)]
    [InlineData("Dom", null, null)]
    public void Validate(string name, string? current, string? expected)
        => Assert.Equal(expected, ConnectionGroups.Validate(name, ["Biuro"], current));

    [Fact]
    public void Rename_MovesOnlyMatchingConnections()
    {
        var a = new RdpConnection { Group = "biuro" };
        var b = new RdpConnection { Group = "Dom" };

        Assert.Equal(1, ConnectionGroups.Rename([a, b], "Biuro", "Firma"));
        Assert.Equal("Firma", a.Group);
        Assert.Equal("Dom", b.Group);
    }
}
