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

    public IReadOnlyList<RdpConnection> Load() => LoadLibrary().Connections;

    /// <summary>Connections plus the group list, which also keeps groups that have no connections yet.</summary>
    public ConnectionLibrary LoadLibrary()
    {
        if (!File.Exists(FilePath))
            return new([], []);

        using var stream = File.OpenRead(FilePath);
        var file = JsonSerializer.Deserialize<StoreFile>(stream, JsonOptions);
        var connections = file?.Connections ?? [];
        return new(connections, ConnectionGroups.Collect(file?.Groups ?? [], connections));
    }

    public void Save(IEnumerable<RdpConnection> connections, IEnumerable<string>? groups = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);

        // Write to a temp file first so a crash mid-write can't wipe the list.
        var list = connections.ToList();
        var tempPath = FilePath + ".tmp";
        using (var stream = File.Create(tempPath))
        {
            JsonSerializer.Serialize(stream, new StoreFile
            {
                Groups = ConnectionGroups.Collect(groups ?? [], list).ToList(),
                Connections = list,
            }, JsonOptions);
        }
        File.Move(tempPath, FilePath, overwrite: true);
    }

    private sealed class StoreFile
    {
        public int Version { get; set; } = 1;
        public List<string> Groups { get; set; } = [];
        public List<RdpConnection> Connections { get; set; } = [];
    }
}
