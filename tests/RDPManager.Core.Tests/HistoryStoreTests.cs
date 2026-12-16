using RDPManager.Core.Models;
using RDPManager.Core.Storage;

namespace RDPManager.Core.Tests;

public sealed class HistoryStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rdpmanager-history-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Load_ReturnsEmpty_WhenFileMissing()
        => Assert.Empty(new HistoryStore(Path.Combine(_dir, "history.json")).Load());

    [Fact]
    public void Save_KeepsNewestFirst_AndCapsTheList()
    {
        var store = new HistoryStore(Path.Combine(_dir, "history.json"));
        var start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        var entries = Enumerable.Range(0, HistoryStore.MaxEntries + 5)
            .Select(i => new HistoryEntry { StartedAt = start.AddMinutes(i), Name = $"s{i}" });

        store.Save(entries);
        var loaded = store.Load();

        Assert.Equal(HistoryStore.MaxEntries, loaded.Count);
        Assert.Equal($"s{HistoryStore.MaxEntries + 4}", loaded[0].Name);
    }

    [Fact]
    public void Duration_IsSetOnlyAfterTheSessionEnds()
    {
        var entry = new HistoryEntry { StartedAt = DateTimeOffset.Now };
        Assert.Null(entry.Duration);

        entry.EndedAt = entry.StartedAt.AddMinutes(90);
        Assert.Equal(TimeSpan.FromMinutes(90), entry.Duration);
    }
}
