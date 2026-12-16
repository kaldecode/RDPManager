using System.Text.Json;
using RDPManager.Core.Models;

namespace RDPManager.Core.Storage;

/// <summary>
/// Keeps saved connections in a JSON file in the user's config folder:
/// %APPDATA%\RDPManager on Windows, ~/.config/RDPManager on Linux.
/// </summary>
public sealed class ConnectionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public ConnectionStore(string filePath) => FilePath = filePath;

    public string FilePath { get; }

    public static string DefaultFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RDPManager",
        "connections.json");

    public static ConnectionStore CreateDefault() => new(DefaultFilePath);

    public IReadOnlyList<RdpConnection> Load()
    {
        if (!File.Exists(FilePath))
            return [];

        using var stream = File.OpenRead(FilePath);
        var file = JsonSerializer.Deserialize<StoreFile>(stream, JsonOptions);
        return file?.Connections ?? [];
    }

    public void Save(IEnumerable<RdpConnection> connections)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);

        // Write to a temp file first so a crash mid-write can't wipe the list.
        var tempPath = FilePath + ".tmp";
        using (var stream = File.Create(tempPath))
        {
            JsonSerializer.Serialize(stream, new StoreFile { Connections = connections.ToList() }, JsonOptions);
        }
        File.Move(tempPath, FilePath, overwrite: true);
    }

    private sealed class StoreFile
    {
        public int Version { get; set; } = 1;
        public List<RdpConnection> Connections { get; set; } = [];
    }
}
