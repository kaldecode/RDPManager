using Avalonia.Controls;
using Avalonia.Input;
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
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is MainViewModel vm)
            vm.Dialogs = this;
    }

    public async Task<bool> EditConnectionAsync(ConnectionViewModel draft, bool isNew)
        => await new ConnectionEditorWindow(draft, isNew).ShowDialog<bool>(this);

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
        => await new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(this);

    private void OnConnectionDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel { SelectedNode: ConnectionViewModel } vm && vm.ConnectCommand.CanExecute(null))
            vm.ConnectCommand.Execute(null);
    }

    // Right-click selects the row under the pointer first, so the context menu acts on it.
    private void OnTreePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsRightButtonPressed || DataContext is not MainViewModel vm)
            return;
        if (e.Source is Control { DataContext: var node } && node is ConnectionViewModel or ConnectionGroupViewModel)
            vm.SelectedNode = node;
    }
}
