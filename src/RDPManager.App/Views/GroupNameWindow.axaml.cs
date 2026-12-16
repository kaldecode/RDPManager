using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using RDPManager.Core.Models;

namespace RDPManager.App.Views;

/// <summary>Asks for a new or changed group name. Closes with the trimmed name, or null.</summary>
public partial class GroupNameWindow : Window
{
    private readonly IReadOnlyList<string> _existing = [];
    private readonly string? _current;

    public GroupNameWindow() => InitializeComponent();

    public GroupNameWindow(string title, string? current, IReadOnlyList<string> existing) : this()
    {
        _existing = existing;
        _current = current;
        Title = title;
        HeaderText.Text = title;
        NameBox.Text = current;
        Opened += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close(null);
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        var error = ConnectionGroups.Validate(NameBox.Text, _existing, _current);
        if (error is not null)
        {
            ErrorText.Text = error;
            ErrorText.IsVisible = true;
            return;
        }
        Close(NameBox.Text!.Trim());
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
