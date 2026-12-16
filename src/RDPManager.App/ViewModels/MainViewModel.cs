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
            foreach (var c in _store.Load())
                Connections.Add(new ConnectionViewModel(c));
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(ConnectCommand), nameof(EditCommand), nameof(RemoveCommand))]
    public partial ConnectionViewModel? Selected { get; set; }

    [ObservableProperty] public partial string Status { get; set; } = "";

    /// <summary>Groups (sorted) followed by ungrouped connections, filtered by <see cref="SearchText"/>.</summary>
    public ObservableCollection<object> Tree { get; } = [];

    /// <summary>The node selected in the tree: a connection or a group header.</summary>
    [ObservableProperty] public partial object? SelectedNode { get; set; }

    [ObservableProperty] public partial string SearchText { get; set; } = "";

    [ObservableProperty] public partial bool IsSidebarOpen { get; set; } = true;

    public bool HasSelection => Selected is not null;
    public bool HasConnections => Connections.Count > 0;
    public bool IsTreeEmpty => Tree.Count == 0;

    partial void OnSelectedNodeChanged(object? value)
    {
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
        _rebuilding = true;
        Tree.Clear();
        foreach (var g in visible
                     .Where(c => !string.IsNullOrWhiteSpace(c.Group))
                     .GroupBy(c => c.Group!.Trim(), StringComparer.CurrentCultureIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
            Tree.Add(new ConnectionGroupViewModel(g.First().Group!.Trim(), g.ToList()));
        foreach (var c in visible.Where(c => string.IsNullOrWhiteSpace(c.Group)))
            Tree.Add(c);
        _rebuilding = false;

        SelectedNode = selected;
        Selected = selected;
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
        if (!await Dialogs.EditConnectionAsync(draft, isNew: true))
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
        if (!await Dialogs.EditConnectionAsync(draft, isNew: false))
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

    private void Save()
    {
        try
        {
            _store.Save(Connections.Select(c => c.ToModel()));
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
