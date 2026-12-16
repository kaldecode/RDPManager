using Avalonia.Controls;
using Avalonia.Input;
using RDPManager.App.ViewModels;

namespace RDPManager.App.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OnConnectionDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel { SelectedNode: ConnectionViewModel } vm && vm.ConnectCommand.CanExecute(null))
            vm.ConnectCommand.Execute(null);
    }
}
