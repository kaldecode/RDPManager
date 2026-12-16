using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using RDPManager.Core.Launching;
using RDPManager.Core.Models;
using RDPManager.Core.Storage;

namespace RDPManager.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ConnectionStore _store;
    private readonly IRdpLauncher _launcher;

    public MainViewModel(ConnectionStore store, IRdpLauncher launcher, HistoryStore history)
    {
        _store = store;
        _launcher = launcher;
        Activity = new ActivityViewModel(history);

        try
        {
            var library = _store.LoadLibrary();
            foreach (var c in library.Connections)
                Connections.Add(new ConnectionViewModel(c));
            _groups.AddRange(library.Groups);
            RebuildTree();
            Report($"Wczytano połączenia: {Connections.Count}, grupy: {Groups.Count}.");
            if (_launcher.IsAvailable)
                Report($"Klient RDP: {_launcher.ClientName} ({_launcher.ClientPath})");
            else
                Report($"Nie znaleziono klienta RDP ({_launcher.ClientName}). {ClientPathText}", LogLevel.Warning);
        }
        catch (Exception ex)
        {
            Report($"Nie udało się wczytać połączeń: {ex.Message}", LogLevel.Error);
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
    [ObservableProperty] public partial bool StatusIsError { get; set; }

    public ActivityViewModel Activity { get; }

    [ObservableProperty] public partial bool IsBottomPanelOpen { get; set; }

    /// <summary>0 = Logi, 1 = Historia połączeń, 2 = Status.</summary>
    [ObservableProperty] public partial int BottomTabIndex { get; set; }

    partial void OnIsBottomPanelOpenChanged(bool value)
    {
        if (value && BottomTabIndex == 0) Activity.UnreadErrors = 0;
    }

    partial void OnBottomTabIndexChanged(int value)
    {
        if (value == 0 && IsBottomPanelOpen) Activity.UnreadErrors = 0;
    }

    [RelayCommand]
    private void ToggleBottomPanel() => IsBottomPanelOpen = !IsBottomPanelOpen;

    [RelayCommand]
    private void ShowBottomTab(int index)
    {
        BottomTabIndex = index;
        IsBottomPanelOpen = true;
    }

    /// <summary>Shows <paramref name="message"/> in the status bar and adds it to the log.</summary>
    private void Report(string message, LogLevel level = LogLevel.Info, string source = "Aplikacja")
    {
        Status = message;
        StatusIsError = level == LogLevel.Error;
        Activity.Log(level, source, message);
    }

    // ---- Status tab ----
    public string ClientText => _launcher.IsAvailable ? _launcher.ClientName : $"{_launcher.ClientName} – nie znaleziono";
    public string ClientPathText => _launcher.ClientPath ?? (OperatingSystem.IsWindows()
        ? "Brak mstsc.exe w katalogu systemowym."
        : "Zainstaluj freerdp3-sdl (zalecane), freerdp3-x11 albo freerdp2-x11.");
    public bool IsClientAvailable => _launcher.IsAvailable;
    public string SystemText => System.Runtime.InteropServices.RuntimeInformation.OSDescription;
    public string AppVersionText => $"{typeof(MainViewModel).Assembly.GetName().Version?.ToString(3)} (.NET {Environment.Version})";
    public string ConnectionsFileText => _store.FilePath;
    public string HistoryFileText => Activity.HistoryFilePath;
    public string CountsText => $"Połączenia: {Connections.Count}, grupy: {Groups.Count}";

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
        Report($"Utworzono grupę „{name}”.");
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
        Report($"Zmieniono nazwę grupy na „{name}”.");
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
        Report($"Usunięto grupę „{group.Name}”.");
    }

    /// <summary>Moves a connection to <paramref name="group"/>, or out of any group when it is null.</summary>
    public void MoveToGroup(ConnectionViewModel connection, string? group)
    {
        connection.Group = group;
        Selected = connection;
        Save();
        Report(group is null
            ? $"„{connection.DisplayName}” jest teraz bez grupy."
            : $"Przeniesiono „{connection.DisplayName}” do grupy „{group}”.");
    }

    private void Save()
    {
        try
        {
            _store.Save(Connections.Select(c => c.ToModel()), _groups);
            Report($"Zapisano połączenia ({Connections.Count}).");
            OnPropertyChanged(nameof(CountsText));
        }
        catch (Exception ex)
        {
            Report($"Błąd zapisu: {ex.Message}", LogLevel.Error);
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
            Report("Podaj adres hosta.", LogLevel.Warning);
            return;
        }

        var entry = new HistoryEntry
        {
            StartedAt = DateTimeOffset.Now,
            ConnectionId = connection.Id,
            Name = connection.DisplayName,
            Address = connection.Address,
            Username = string.IsNullOrWhiteSpace(connection.Domain) || string.IsNullOrWhiteSpace(connection.Username)
                ? connection.Username
                : $"{connection.Domain}\\{connection.Username}",
            Client = _launcher.ClientName,
        };
        var source = connection.DisplayName;
        try
        {
            var session = _launcher.Launch(connection, s =>
            {
                // Process events come on a background thread.
                s.Output += (_, line, isError) => Dispatcher.UIThread.Post(() =>
                    Activity.Log(ClassifyClientLine(line, isError), source, line));
                s.Exited += (_, code) => Dispatcher.UIThread.Post(() =>
                {
                    Activity.SessionEnded(s, code);
                    if (code is null or 0)
                        Report($"Sesja z {source} zakończona.", source: source);
                    else
                        Report($"Sesja z {source} zakończona z kodem {code}. Szczegóły w zakładce Logi.", LogLevel.Error, source);
                });
            });
            Activity.SessionStarted(session, Activity.AddHistory(entry, running: true));
            Report($"Łączenie z {source} ({_launcher.ClientName}, PID {session.ProcessId})…", source: source);
        }
        catch (Exception ex)
        {
            entry.EndedAt = entry.StartedAt;
            entry.Error = ex.Message;
            Activity.AddHistory(entry, running: false);
            Report($"Nie udało się połączyć z {source}: {ex.Message}", LogLevel.Error, source);
        }
    }

    // FreeRDP prefixes its log lines with [INFO], [WARN] or [ERROR].
    private static LogLevel ClassifyClientLine(string line, bool isError)
        => line.Contains("[ERROR]") || line.Contains("[FATAL]") ? LogLevel.Error
            : line.Contains("[WARN]") ? LogLevel.Warning
            : line.Contains("[INFO]") || line.Contains("[DEBUG]") || !isError ? LogLevel.Info
            : LogLevel.Warning;

    /// <summary>Connects again to the connection a history row points at.</summary>
    public void Reconnect(HistoryItemViewModel item)
    {
        var target = Connections.FirstOrDefault(c => c.Model.Id == item.Entry.ConnectionId);
        if (target is null)
        {
            Report($"Połączenie „{item.Name}” już nie istnieje.", LogLevel.Warning);
            return;
        }
        Selected = target;
        SelectedNode = target;
        Connect();
    }
}
