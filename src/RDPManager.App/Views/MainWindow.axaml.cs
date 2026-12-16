using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using RDPManager.App.ViewModels;

namespace RDPManager.App.Views;

public partial class MainWindow : Window, IDialogService
{
    public MainWindow()
    {
        InitializeComponent();
        // Tunnel so we see the right click before the tree item handles it.
        ConnectionTree.AddHandler(PointerPressedEvent, OnTreePointerPressed, RoutingStrategies.Tunnel);
        ConnectionTree.ContextRequested += OnTreeContextRequested;
    }

    private const double DefaultPanelHeight = 240;
    private double _panelHeight = DefaultPanelHeight;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is MainViewModel vm)
        {
            vm.Dialogs = this;
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(MainViewModel.IsBottomPanelOpen))
                    UpdateBottomPanel(vm.IsBottomPanelOpen);
            };
        }
    }

    // The panel row is sized here (not bound) so the splitter can resize it and we remember the height.
    private void UpdateBottomPanel(bool open)
    {
        var row = BodyGrid.RowDefinitions[2];
        if (open)
        {
            var max = Math.Max(120, BodyGrid.Bounds.Height - 160);
            row.Height = new GridLength(Math.Min(_panelHeight, max), GridUnitType.Pixel);
        }
        else
        {
            if (row.ActualHeight > 60) _panelHeight = row.ActualHeight;
            row.Height = new GridLength(0, GridUnitType.Pixel);
        }
    }

    private async void OnCopyLogs(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && Clipboard is { } clipboard)
            await clipboard.SetTextAsync(vm.Activity.LogsAsText());
    }

    private void OnHistoryDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm && (e.Source as Control)?.DataContext is HistoryItemViewModel item)
            vm.Reconnect(item);
    }

    public async Task<bool> EditConnectionAsync(ConnectionViewModel draft, bool isNew, IReadOnlyList<string> groups)
        => await new ConnectionEditorWindow(draft, isNew, groups).ShowDialog<bool>(this);

    public async Task<string?> AskGroupNameAsync(string title, string? current, IReadOnlyList<string> existing)
        => await new GroupNameWindow(title, current, existing).ShowDialog<string?>(this);

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
        => await new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(this);

    private void OnConnectionDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel { SelectedNode: ConnectionViewModel } vm && vm.ConnectCommand.CanExecute(null))
            vm.ConnectCommand.Execute(null);
    }

    private object? _contextTarget;
    private bool _rightClicked;

    // Right-click selects the row under the pointer first, so the context menu acts on it.
    private void OnTreePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsRightButtonPressed || DataContext is not MainViewModel vm)
            return;
        _contextTarget = (e.Source as Control)?.DataContext is var node && node is ConnectionViewModel or ConnectionGroupViewModel
            ? node
            : null;
        _rightClicked = true;
        if (_contextTarget is not null)
            vm.SelectedNode = _contextTarget;
    }

    // The menu depends on what was clicked: a connection, a group or empty space.
    private void OnTreeContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        // A right click on empty space offers only "new" items; the menu key acts on the selection.
        var target = _rightClicked ? _contextTarget : vm.SelectedNode;
        _rightClicked = false;

        var items = new List<Control>();
        switch (target)
        {
            case ConnectionViewModel connection:
                items.Add(Item("Połącz", vm.ConnectCommand));
                items.Add(Item("Edytuj…", vm.EditCommand, "Ctrl+E"));
                items.Add(MoveMenu(vm, connection));
                items.Add(new Separator());
                items.Add(Item("Usuń połączenie", vm.RemoveCommand, "Delete"));
                items.Add(new Separator());
                break;
            case ConnectionGroupViewModel group:
                items.Add(Item("Nowe połączenie w tej grupie…", vm.AddCommand));
                items.Add(Item("Zmień nazwę grupy…", vm.RenameGroupCommand, parameter: group));
                items.Add(Item("Usuń grupę", vm.RemoveGroupCommand, parameter: group));
                items.Add(new Separator());
                break;
        }
        items.Add(Item("Nowe połączenie…", vm.AddCommand, "Ctrl+N"));
        items.Add(Item("Nowa grupa…", vm.AddGroupCommand, "Ctrl+G"));

        var menu = new ContextMenu { ItemsSource = items };
        menu.Open(ConnectionTree);
        e.Handled = true;
    }

    private static MenuItem MoveMenu(MainViewModel vm, ConnectionViewModel connection)
    {
        var current = connection.Group?.Trim();
        var targets = new List<Control>();
        if (!string.IsNullOrEmpty(current))
        {
            targets.Add(Item("(bez grupy)", onClick: () => vm.MoveToGroup(connection, null)));
            targets.Add(new Separator());
        }
        foreach (var name in vm.Groups.Where(g => !RDPManager.Core.Models.ConnectionGroups.Comparer.Equals(g, current)))
            targets.Add(Item(name, onClick: () => vm.MoveToGroup(connection, name)));
        if (targets.Count > 0 && targets[^1] is not Separator)
            targets.Add(new Separator());
        targets.Add(Item("Nowa grupa…", onClick: async () =>
        {
            if (vm.Dialogs is null) return;
            var name = await vm.Dialogs.AskGroupNameAsync("Nowa grupa", null, vm.Groups);
            if (name is not null) vm.MoveToGroup(connection, name);
        }));
        return new MenuItem { Header = "Przenieś do grupy", ItemsSource = targets };
    }

    private static MenuItem Item(string header, System.Windows.Input.ICommand? command = null, string? gesture = null,
        object? parameter = null, Action? onClick = null)
    {
        var item = new MenuItem
        {
            Header = header,
            Command = command,
            CommandParameter = parameter,
            InputGesture = gesture is null ? null : KeyGesture.Parse(gesture),
        };
        if (onClick is not null)
            item.Click += (_, _) => onClick();
        return item;
    }
}
