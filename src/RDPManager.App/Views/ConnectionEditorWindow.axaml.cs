using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using RDPManager.App.ViewModels;

namespace RDPManager.App.Views;

/// <summary>Create/edit window for one connection. Closes with true when the user saves.</summary>
public partial class ConnectionEditorWindow : Window
{
    public ConnectionEditorWindow() => InitializeComponent();

    public ConnectionEditorWindow(ConnectionViewModel draft, bool isNew) : this()
    {
        DataContext = draft;
        Title = isNew ? "Nowe połączenie" : $"Edycja: {draft.DisplayName}";
        HeaderText.Text = isNew ? "Nowe połączenie" : "Edycja połączenia";
        Opened += (_, _) => NameBox.Focus();
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ConnectionViewModel { Host: var host } && string.IsNullOrWhiteSpace(host))
        {
            ErrorText.Text = "Podaj host (nazwę lub adres IP).";
            ErrorText.IsVisible = true;
            return;
        }
        Close(true);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close(false);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
