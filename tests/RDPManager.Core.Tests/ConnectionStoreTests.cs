using RDPManager.Core.Models;
using RDPManager.Core.Storage;

namespace RDPManager.Core.Tests;

public sealed class ConnectionStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rdpmanager-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Load_ReturnsEmpty_WhenFileMissing()
    {
        var store = new ConnectionStore(Path.Combine(_dir, "connections.json"));

        Assert.Empty(store.Load());
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var store = new ConnectionStore(Path.Combine(_dir, "sub", "connections.json"));
        var original = new RdpConnection { Name = "Serwer", Host = "srv01", Port = 3390, Username = "jan", Group = "Biuro", FullScreen = true };

        store.Save([original]);
        var loaded = Assert.Single(store.Load());

        Assert.Equal(original.Id, loaded.Id);
        Assert.Equal("Serwer", loaded.Name);
        Assert.Equal("srv01:3390", loaded.Address);
        Assert.Equal("jan", loaded.Username);
        Assert.Equal("Biuro", loaded.Group);
        Assert.True(loaded.FullScreen);
        Assert.False(File.Exists(store.FilePath + ".tmp"));
    }

    [Fact]
    public void SaveThenLoadLibrary_KeepsEmptyGroups()
    {
        var store = new ConnectionStore(Path.Combine(_dir, "connections.json"));

        store.Save([new RdpConnection { Host = "a", Group = "biuro" }], ["Dom", "Biuro"]);
        var library = store.LoadLibrary();

        Assert.Equal(["Biuro", "Dom"], library.Groups);
        Assert.Single(library.Connections);
    }

    [Fact]
    public void LoadLibrary_ReadsFilesWithoutGroupList()
    {
        var path = Path.Combine(_dir, "connections.json");
        Directory.CreateDirectory(_dir);
        File.WriteAllText(path, """{"Connections":[{"Host":"a","Group":"Biuro"}]}""");

        Assert.Equal(["Biuro"], new ConnectionStore(path).LoadLibrary().Groups);
    }
}
