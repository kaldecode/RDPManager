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
                Track(new ConnectionViewModel(c));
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

    public ObservableCollection<ConnectionViewModel> Connections { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(ConnectCommand), nameof(RemoveCommand))]
    public partial ConnectionViewModel? Selected { get; set; }

    [ObservableProperty] public partial string Status { get; set; } = "";

    /// <summary>Groups (sorted) followed by ungrouped connections, filtered by <see cref="SearchText"/>.</summary>
    public ObservableCollection<object> Tree { get; } = [];

    /// <summary>The node selected in the tree: a connection or a group header.</summary>
    [ObservableProperty] public partial object? SelectedNode { get; set; }

    [ObservableProperty] public partial string SearchText { get; set; } = "";

    public bool HasSelection => Selected is not null;
    public bool HasConnections => Connections.Count > 0;
    public bool IsTreeEmpty => Tree.Count == 0;

    partial void OnSelectedNodeChanged(object? value)
    {
        if (value is ConnectionViewModel c)
            Selected = c;
    }

    partial void OnSelectedChanged(ConnectionViewModel? value)
    {
        if (!ReferenceEquals(SelectedNode, value) && value is not null)
            SelectedNode = value;
    }

    partial void OnSearchTextChanged(string value) => RebuildTree();

    /// <summary>Rebuilds the grouped list. Called after add, remove, save and when a group name is committed.</summary>
    public void RebuildTree()
    {
        var filter = SearchText.Trim();
        var visible = Connections
            .Where(c => filter.Length == 0
                || Contains(c.DisplayName, filter) || Contains(c.Host, filter) || Contains(c.Group, filter))
            .OrderBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var selected = Selected;
        Tree.Clear();
        foreach (var g in visible
                     .Where(c => !string.IsNullOrWhiteSpace(c.Group))
                     .GroupBy(c => c.Group!.Trim(), StringComparer.CurrentCultureIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
            Tree.Add(new ConnectionGroupViewModel(g.First().Group!.Trim(), g.ToList()));
        foreach (var c in visible.Where(c => string.IsNullOrWhiteSpace(c.Group)))
            Tree.Add(c);

        SelectedNode = selected;
        OnPropertyChanged(nameof(HasConnections));
        OnPropertyChanged(nameof(IsTreeEmpty));
    }

    private ConnectionViewModel Track(ConnectionViewModel vm)
    {
        vm.PropertyChanged += OnConnectionPropertyChanged;
        Connections.Add(vm);
        return vm;
    }

    // The Group box commits on focus loss, so the list regroups once per edit, not per keystroke.
    private void OnConnectionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConnectionViewModel.Group))
            RebuildTree();
    }

    private static bool Contains(string? text, string filter)
        => text?.Contains(filter, StringComparison.CurrentCultureIgnoreCase) == true;

    [RelayCommand]
    private void Add()
    {
        // New connections land in the group that is currently selected, if any.
        var group = SelectedNode switch
        {
            ConnectionGroupViewModel g => g.Name,
            ConnectionViewModel c => c.Group,
            _ => null,
        };
        var vm = Track(new ConnectionViewModel(new RdpConnection { Group = group }));
        SearchText = "";
        Selected = vm;
        RebuildTree();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Remove()
    {
        if (Selected is null) return;
        Selected.PropertyChanged -= OnConnectionPropertyChanged;
        Connections.Remove(Selected);
        Selected = null;
        SelectedNode = null;
        Save();
    }

    [RelayCommand]
    private void Save()
    {
        try
        {
            _store.Save(Connections.Select(c => c.ToModel()));
            Status = $"Zapisano połączenia ({Connections.Count}).";
            RebuildTree();
        }
        catch (Exception ex)
        {
            Status = $"Błąd zapisu: {ex.Message}";
        }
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
