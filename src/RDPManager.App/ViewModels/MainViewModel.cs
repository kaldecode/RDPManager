using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RDPManager.Core.Launching;
using RDPManager.Core.Models;
using RDPManager.Core.Storage;

namespace RDPManager.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ConnectionStore _store;
    private readonly IRdpLauncher _launcher;

    public MainViewModel(ConnectionStore store, IRdpLauncher launcher)
    {
        _store = store;
        _launcher = launcher;

        try
        {
            var library = _store.LoadLibrary();
            foreach (var c in library.Connections)
                Connections.Add(new ConnectionViewModel(c));
            _groups.AddRange(library.Groups);
            RebuildTree();
            Status = _launcher.IsAvailable
                ? $"Klient RDP: {_launcher.ClientName}"
                : $"Nie znaleziono klienta RDP ({_launcher.ClientName}).";
        }
        catch (Exception ex)
        {
            Status = $"Nie udało się wczytać połączeń: {ex.Message}";
        }
    }

    /// <summary>Set by the main window; opens the edit and confirmation windows.</summary>
    public IDialogService? Dialogs { get; set; }

    public ObservableCollection<ConnectionViewModel> Connections { get; } = [];

    // Group names, including empty groups. Groups used by connections are merged in on save.
    private readonly List<string> _groups = [];

    /// <summary>All group names, sorted.</summary>
    public IReadOnlyList<string> Groups => ConnectionGroups.Collect(_groups, Connections.Select(c => c.ToModel()));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection), nameof(HasNothingSelected))]
    [NotifyCanExecuteChangedFor(nameof(ConnectCommand), nameof(EditCommand), nameof(RemoveCommand))]
    public partial ConnectionViewModel? Selected { get; set; }

    [ObservableProperty] public partial string Status { get; set; } = "";

    /// <summary>Groups (sorted) followed by ungrouped connections, filtered by <see cref="SearchText"/>.</summary>
    public ObservableCollection<object> Tree { get; } = [];

    /// <summary>The node selected in the tree: a connection or a group header.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedGroup), nameof(HasGroupSelection))]
    [NotifyCanExecuteChangedFor(nameof(RenameGroupCommand), nameof(RemoveGroupCommand))]
    public partial object? SelectedNode { get; set; }

    public ConnectionGroupViewModel? SelectedGroup => SelectedNode as ConnectionGroupViewModel;
    public bool HasGroupSelection => SelectedGroup is not null;
    public bool HasNothingSelected => !HasSelection && !HasGroupSelection;

    [ObservableProperty] public partial string SearchText { get; set; } = "";

    [ObservableProperty] public partial bool IsSidebarOpen { get; set; } = true;

    public bool HasSelection => Selected is not null;
    public bool HasConnections => Connections.Count > 0;
    public bool IsTreeEmpty => Tree.Count == 0;

    partial void OnSelectedNodeChanged(object? value)
    {
        OnPropertyChanged(nameof(HasNothingSelected));
        // While the tree is rebuilt the node is briefly null; keep the selection then.
        if (value is not null || !_rebuilding)
            Selected = value as ConnectionViewModel;
    }

    partial void OnSearchTextChanged(string value) => RebuildTree();

    private bool _rebuilding;

    /// <summary>Rebuilds the grouped list after add, edit, remove or a search change.</summary>
    public void RebuildTree()
    {
        var filter = SearchText.Trim();
        var visible = Connections
            .Where(c => filter.Length == 0
                || Contains(c.DisplayName, filter) || Contains(c.Host, filter) || Contains(c.Group, filter))
            .OrderBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var selected = Selected;
        var selectedGroup = SelectedGroup?.Name;
        _rebuilding = true;
        Tree.Clear();
        ConnectionGroupViewModel? groupNode = null;
        foreach (var name in Groups)
        {
            var items = visible.Where(c => ConnectionGroups.Comparer.Equals(c.Group?.Trim(), name)).ToList();
            // While searching, show a group only if something in it (or its name) matches.
            if (filter.Length > 0 && items.Count == 0 && !Contains(name, filter))
                continue;
            var node = new ConnectionGroupViewModel(name, items);
            if (ConnectionGroups.Comparer.Equals(name, selectedGroup))
                groupNode = node;
            Tree.Add(node);
        }
        foreach (var c in visible.Where(c => string.IsNullOrWhiteSpace(c.Group)))
            Tree.Add(c);
        _rebuilding = false;

        if (groupNode is not null && selected is null)
        {
            SelectedNode = groupNode;
        }
        else
        {
            SelectedNode = selected;
            Selected = selected;
        }
        OnPropertyChanged(nameof(HasConnections));
        OnPropertyChanged(nameof(IsTreeEmpty));
    }

    private static bool Contains(string? text, string filter)
        => text?.Contains(filter, StringComparison.CurrentCultureIgnoreCase) == true;

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarOpen = !IsSidebarOpen;

    [RelayCommand]
    private async Task Add()
    {
        if (Dialogs is null) return;

        // New connections land in the group that is currently selected, if any.
        var group = SelectedNode switch
        {
            ConnectionGroupViewModel g => g.Name,
            ConnectionViewModel c => c.Group,
            _ => null,
        };
        var draft = new ConnectionViewModel(new RdpConnection { Group = group });
        if (!await Dialogs.EditConnectionAsync(draft, isNew: true, Groups))
            return;

        Connections.Add(draft);
        SearchText = "";
        Selected = draft;
        Save();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task Edit()
    {
        if (Selected is not { } target || Dialogs is null) return;

        var draft = target.CreateDraft();
        if (!await Dialogs.EditConnectionAsync(draft, isNew: false, Groups))
            return;

        target.ApplyFrom(draft);
        Save();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task Remove()
    {
        if (Selected is not { } target) return;
        if (Dialogs is not null && !await Dialogs.ConfirmAsync(
                "Usuń połączenie", $"Usunąć połączenie „{target.DisplayName}”?", "Usuń"))
            return;

        Connections.Remove(target);
        Selected = null;
        SelectedNode = null;
        Save();
    }

    [RelayCommand]
    private async Task AddGroup()
    {
        if (Dialogs is null) return;
        var name = await Dialogs.AskGroupNameAsync("Nowa grupa", null, Groups);
        if (name is null) return;

        _groups.Add(name);
        SearchText = "";
        Selected = null;
        SelectedNode = null;
        Save();
        SelectedNode = Tree.OfType<ConnectionGroupViewModel>().FirstOrDefault(g => g.Name == name);
        Status = $"Utworzono grupę „{name}”.";
    }

    private bool CanEditGroup(ConnectionGroupViewModel? group) => (group ?? SelectedGroup) is not null;

    [RelayCommand(CanExecute = nameof(CanEditGroup))]
    private async Task RenameGroup(ConnectionGroupViewModel? group)
    {
        group ??= SelectedGroup;
        if (group is null || Dialogs is null) return;
        var name = await Dialogs.AskGroupNameAsync("Zmień nazwę grupy", group.Name, Groups);
        if (name is null || name == group.Name) return;

        _groups.RemoveAll(g => ConnectionGroups.Comparer.Equals(g, group.Name));
        _groups.Add(name);
        foreach (var c in Connections.Where(c => ConnectionGroups.Comparer.Equals(c.Group?.Trim(), group.Name)))
            c.Group = name;
        Selected = null;
        SelectedNode = null;
        Save();
        SelectedNode = Tree.OfType<ConnectionGroupViewModel>().FirstOrDefault(g => g.Name == name);
        Status = $"Zmieniono nazwę grupy na „{name}”.";
    }

    [RelayCommand(CanExecute = nameof(CanEditGroup))]
    private async Task RemoveGroup(ConnectionGroupViewModel? group)
    {
        group ??= SelectedGroup;
        if (group is null) return;
        var members = Connections.Where(c => ConnectionGroups.Comparer.Equals(c.Group?.Trim(), group.Name)).ToList();
        var message = members.Count == 0
            ? $"Usunąć pustą grupę „{group.Name}”?"
            : $"Usunąć grupę „{group.Name}”? Połączenia z tej grupy ({members.Count}) nie zostaną usunięte, trafią na listę bez grupy.";
        if (Dialogs is not null && !await Dialogs.ConfirmAsync("Usuń grupę", message, "Usuń grupę"))
            return;

        _groups.RemoveAll(g => ConnectionGroups.Comparer.Equals(g, group.Name));
        foreach (var c in members)
            c.Group = null;
        Selected = null;
        SelectedNode = null;
        Save();
        Status = $"Usunięto grupę „{group.Name}”.";
    }

    /// <summary>Moves a connection to <paramref name="group"/>, or out of any group when it is null.</summary>
    public void MoveToGroup(ConnectionViewModel connection, string? group)
    {
        connection.Group = group;
        Selected = connection;
        Save();
        Status = group is null
            ? $"„{connection.DisplayName}” jest teraz bez grupy."
            : $"Przeniesiono „{connection.DisplayName}” do grupy „{group}”.";
    }

    private void Save()
    {
        try
        {
            _store.Save(Connections.Select(c => c.ToModel()), _groups);
            Status = $"Zapisano połączenia ({Connections.Count}).";
        }
        catch (Exception ex)
        {
            Status = $"Błąd zapisu: {ex.Message}";
        }
        RebuildTree();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Connect()
    {
        if (Selected is null) return;
        var connection = Selected.ToModel();
        if (string.IsNullOrWhiteSpace(connection.Host))
        {
            Status = "Podaj adres hosta.";
            return;
        }

        try
        {
            _launcher.Launch(connection);
            Status = $"Łączenie z {connection.DisplayName}…";
        }
        catch (Exception ex)
        {
            Status = $"Nie udało się połączyć: {ex.Message}";
        }
    }
}
