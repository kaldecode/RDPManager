namespace RDPManager.Core.Models;

/// <summary>
/// Group rules. A group is identified by its name (case-insensitive); a connection
/// belongs to it through <see cref="RdpConnection.Group"/>.
/// </summary>
public static class ConnectionGroups
{
    public static readonly StringComparer Comparer = StringComparer.CurrentCultureIgnoreCase;

    /// <summary>Known groups plus any group used by a connection, trimmed, de-duplicated and sorted.</summary>
    public static IReadOnlyList<string> Collect(IEnumerable<string> groups, IEnumerable<RdpConnection> connections)
        => groups
            .Concat(connections.Select(c => c.Group ?? ""))
            .Select(g => g.Trim())
            .Where(g => g.Length > 0)
            .Distinct(Comparer)
            .Order(Comparer)
            .ToList();

    /// <summary>Returns an error message, or null when <paramref name="name"/> can be used.</summary>
    public static string? Validate(string? name, IEnumerable<string> existing, string? current = null)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
            return "Podaj nazwę grupy.";
        if (existing.Any(g => Comparer.Equals(g, trimmed) && !Comparer.Equals(g, current)))
            return $"Grupa „{trimmed}” już istnieje.";
        return null;
    }

    /// <summary>Moves every connection in <paramref name="oldName"/> to <paramref name="newName"/>.</summary>
    public static int Rename(IEnumerable<RdpConnection> connections, string oldName, string newName)
    {
        var moved = 0;
        foreach (var c in connections.Where(c => Comparer.Equals(c.Group?.Trim(), oldName)))
        {
            c.Group = newName.Trim();
            moved++;
        }
        return moved;
    }
}
