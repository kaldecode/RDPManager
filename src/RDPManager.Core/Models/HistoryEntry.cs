namespace RDPManager.Core.Models;

/// <summary>One started RDP session in the connection history.</summary>
public sealed class HistoryEntry
{
    public DateTimeOffset StartedAt { get; set; }
    public Guid ConnectionId { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string? Username { get; set; }
    public string Client { get; set; } = "";

    /// <summary>Null while the session runs, or when the app closed before it ended.</summary>
    public DateTimeOffset? EndedAt { get; set; }
    public int? ExitCode { get; set; }

    /// <summary>Set when the client could not be started at all.</summary>
    public string? Error { get; set; }

    public TimeSpan? Duration => EndedAt - StartedAt;
}
