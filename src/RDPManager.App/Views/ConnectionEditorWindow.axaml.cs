using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using RDPManager.App.ViewModels;

namespace RDPManager.App.Views;

/// <summary>Create/edit window for one connection. Closes with true when the user saves.</summary>
public partial class ConnectionEditorWindow : Window
{
    public ConnectionEditorWindow() => InitializeComponent();

    private const string NoGroup = "(bez grupy)";
    private readonly List<string> _groups = [];

    public ConnectionEditorWindow(ConnectionViewModel draft, bool isNew, IReadOnlyList<string> groups) : this()
    {
        DataContext = draft;
        _groups.AddRange(groups);
        FillGroups(draft.Group);
        Title = isNew ? "Nowe połączenie" : $"Edycja: {draft.DisplayName}";
        HeaderText.Text = isNew ? "Nowe połączenie" : "Edycja połączenia";
        Opened += (_, _) => NameBox.Focus();
    }

    private void FillGroups(string? selected)
    {
        var items = new List<string> { NoGroup };
        items.AddRange(_groups);
        GroupBox.ItemsSource = items;
        var index = _groups.FindIndex(g => RDPManager.Core.Models.ConnectionGroups.Comparer.Equals(g, selected?.Trim()));
        GroupBox.SelectedIndex = index + 1; // -1 + 1 = "(bez grupy)"
    }

    private async void OnNewGroup(object? sender, RoutedEventArgs e)
    {
        var name = await new GroupNameWindow("Nowa grupa", null, _groups).ShowDialog<string?>(this);
        if (name is null) return;
        _groups.Add(name);
        _groups.Sort(RDPManager.Core.Models.ConnectionGroups.Comparer);
        FillGroups(name);
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ConnectionViewModel draft) return;
        if (string.IsNullOrWhiteSpace(draft.Host))
        {
            ErrorText.Text = "Podaj host (nazwę lub adres IP).";
            ErrorText.IsVisible = true;
            return;
        }
        draft.Group = GroupBox.SelectedIndex > 0 ? (string)GroupBox.SelectedItem! : null;
        Close(true);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape) Close(false);
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
