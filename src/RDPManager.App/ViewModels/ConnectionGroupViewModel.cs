namespace RDPManager.App.ViewModels;

/// <summary>A group header in the connection tree.</summary>
public sealed class ConnectionGroupViewModel(string name, IReadOnlyList<ConnectionViewModel> items)
{
    public string Name { get; } = name;
    public IReadOnlyList<ConnectionViewModel> Items { get; } = items;
    public string CountText => Items.Count.ToString();
}
