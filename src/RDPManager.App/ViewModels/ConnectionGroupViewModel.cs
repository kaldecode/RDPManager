namespace RDPManager.App.ViewModels;

/// <summary>A group header in the connection tree.</summary>
public sealed class ConnectionGroupViewModel(string name, IReadOnlyList<ConnectionViewModel> items)
{
    public string Name { get; } = name;
    public IReadOnlyList<ConnectionViewModel> Items { get; } = items;
    public string CountText => Items.Count.ToString();

    public string Summary => Items.Count switch
    {
        0 => "Pusta grupa",
        1 => "1 połączenie",
        var n when n % 10 is >= 2 and <= 4 && n % 100 is < 12 or > 14 => $"{n} połączenia",
        var n => $"{n} połączeń",
    };
}
