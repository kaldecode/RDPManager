using System.Text.Json;
using RDPManager.Core.Models;

namespace RDPManager.Core.Storage;

/// <summary>Keeps the connection history in history.json next to connections.json, newest first.</summary>
public sealed class HistoryStore
{
    public const int MaxEntries = 500;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public HistoryStore(string filePath) => FilePath = filePath;

    public string FilePath { get; }

    public static string DefaultFilePath => Path.Combine(
        Path.GetDirectoryName(ConnectionStore.DefaultFilePath)!, "history.json");

    public static HistoryStore CreateDefault() => new(DefaultFilePath);

    public IReadOnlyList<HistoryEntry> Load()
    {
        if (!File.Exists(FilePath))
            return [];
        using var stream = File.OpenRead(FilePath);
        return JsonSerializer.Deserialize<List<HistoryEntry>>(stream, JsonOptions) ?? [];
    }

    /// <summary>Writes the newest <see cref="MaxEntries"/> entries.</summary>
    public void Save(IEnumerable<HistoryEntry> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
        var list = entries.OrderByDescending(e => e.StartedAt).Take(MaxEntries).ToList();
        var tempPath = FilePath + ".tmp";
        using (var stream = File.Create(tempPath))
        {
            JsonSerializer.Serialize(stream, list, JsonOptions);
        }
        File.Move(tempPath, FilePath, overwrite: true);
    }
}
