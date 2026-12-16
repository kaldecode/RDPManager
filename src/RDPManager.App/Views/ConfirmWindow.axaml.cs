using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace RDPManager.App.Views;

/// <summary>Small yes/no dialog. Closes with true for yes.</summary>
public partial class ConfirmWindow : Window
{
    public ConfirmWindow() => InitializeComponent();

    public ConfirmWindow(string title, string message, string confirmText) : this()
    {
        Title = title;
        MessageText.Text = message;
        YesButton.Content = confirmText;
    }

    private void OnYes(object? sender, RoutedEventArgs e) => Close(true);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close(false);
    }

    private void OnNo(object? sender, RoutedEventArgs e) => Close(false);
}
