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

    public bool HasSelection => Selected is not null;

    [RelayCommand]
    private void Add()
    {
        var vm = new ConnectionViewModel(new RdpConnection());
        Connections.Add(vm);
        Selected = vm;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Remove()
    {
        if (Selected is null) return;
        Connections.Remove(Selected);
        Selected = null;
        Save();
    }

    [RelayCommand]
    private void Save()
    {
        try
        {
            _store.Save(Connections.Select(c => c.ToModel()));
            Status = $"Zapisano {Connections.Count} połączeń.";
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
