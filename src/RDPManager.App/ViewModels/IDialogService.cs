namespace RDPManager.App.ViewModels;

/// <summary>Windows the main view model opens; implemented by the main window.</summary>
public interface IDialogService
{
    /// <summary>Shows the edit window for <paramref name="draft"/>. Returns true when the user saved.</summary>
    Task<bool> EditConnectionAsync(ConnectionViewModel draft, bool isNew, IReadOnlyList<string> groups);

    /// <summary>Asks for a group name. Returns the trimmed name, or null when cancelled.</summary>
    Task<string?> AskGroupNameAsync(string title, string? current, IReadOnlyList<string> existing);

    /// <summary>Asks a yes/no question. Returns true for yes.</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText);
}
