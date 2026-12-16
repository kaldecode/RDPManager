using CommunityToolkit.Mvvm.ComponentModel;
using RDPManager.Core.Models;

namespace RDPManager.App.ViewModels;

/// <summary>Editable wrapper around <see cref="RdpConnection"/> for the form.</summary>
public partial class ConnectionViewModel : ObservableObject
{
    public ConnectionViewModel(RdpConnection model)
    {
        Model = model;
        Name = model.Name;
        Host = model.Host;
        Port = model.Port;
        Username = model.Username;
        Domain = model.Domain;
        Group = model.Group;
        FullScreen = model.FullScreen;
        Width = model.Width;
        Height = model.Height;
        MultiMonitor = model.MultiMonitor;
        RedirectClipboard = model.RedirectClipboard;
    }

    public RdpConnection Model { get; }

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DisplayName))] public partial string Name { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DisplayName), nameof(Subtitle))] public partial string Host { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DisplayName), nameof(Subtitle))] public partial decimal? Port { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Subtitle))] public partial string? Username { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Subtitle))] public partial string? Domain { get; set; }
    [ObservableProperty] public partial string? Group { get; set; }
    [ObservableProperty] public partial bool FullScreen { get; set; }
    [ObservableProperty] public partial decimal? Width { get; set; }
    [ObservableProperty] public partial decimal? Height { get; set; }
    [ObservableProperty] public partial bool MultiMonitor { get; set; }
    [ObservableProperty] public partial bool RedirectClipboard { get; set; }

    public string DisplayName => ToModel().DisplayName is { Length: > 0 } n ? n : "(nowe połączenie)";

    /// <summary>Second line in the list and editor header: "DOMENA\user @ host:port".</summary>
    public string Subtitle
    {
        get
        {
            var host = Host.Trim();
            if (host.Length == 0) return "brak adresu";
            var port = (int)(Port ?? RdpConnection.DefaultPort);
            var address = port == RdpConnection.DefaultPort ? host : $"{host}:{port}";
            var user = Username?.Trim();
            if (string.IsNullOrEmpty(user)) return address;
            var domain = Domain?.Trim();
            return string.IsNullOrEmpty(domain) ? $"{user} @ {address}" : $"{domain}\\{user} @ {address}";
        }
    }

    /// <summary>One or two letters shown in the list avatar.</summary>
    public string Initials
    {
        get
        {
            var words = ToModel().DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length switch
            {
                0 => "+",
                1 => words[0][..1].ToUpperInvariant(),
                _ => $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[^1][0])}",
            };
        }
    }

    partial void OnNameChanged(string value) => OnPropertyChanged(nameof(Initials));
    partial void OnHostChanged(string value) => OnPropertyChanged(nameof(Initials));

    public string ScreenText => FullScreen ? "Pełny ekran" : $"Okno {(int)(Width ?? 1600)} × {(int)(Height ?? 900)}";
    public string MonitorsText => MultiMonitor ? "Wszystkie" : "Jeden";
    public string ClipboardText => RedirectClipboard ? "Wspólny" : "Wyłączony";
    public string PortText => ((int)(Port ?? RdpConnection.DefaultPort)).ToString();
    public string UsernameText => string.IsNullOrWhiteSpace(Username) ? "—" : Username.Trim();
    public string DomainText => string.IsNullOrWhiteSpace(Domain) ? "—" : Domain.Trim();
    public string GroupText => string.IsNullOrWhiteSpace(Group) ? "—" : Group.Trim();

    /// <summary>An independent copy for the edit window; changes reach this object only through <see cref="ApplyFrom"/>.</summary>
    public ConnectionViewModel CreateDraft() => new(ToModel().Clone());

    /// <summary>Takes the values confirmed in the edit window.</summary>
    public void ApplyFrom(ConnectionViewModel draft)
    {
        Name = draft.Name;
        Host = draft.Host;
        Port = draft.Port;
        Username = draft.Username;
        Domain = draft.Domain;
        Group = draft.Group;
        FullScreen = draft.FullScreen;
        Width = draft.Width;
        Height = draft.Height;
        MultiMonitor = draft.MultiMonitor;
        RedirectClipboard = draft.RedirectClipboard;
        OnPropertyChanged(string.Empty); // refresh every derived text
    }

    /// <summary>Copies the form values back into the model and returns it.</summary>
    public RdpConnection ToModel()
    {
        Model.Name = Name.Trim();
        Model.Host = Host.Trim();
        Model.Port = (int)(Port ?? RdpConnection.DefaultPort);
        Model.Username = Blank(Username);
        Model.Domain = Blank(Domain);
        Model.Group = Blank(Group);
        Model.FullScreen = FullScreen;
        Model.Width = (int)(Width ?? 1600);
        Model.Height = (int)(Height ?? 900);
        Model.MultiMonitor = MultiMonitor;
        Model.RedirectClipboard = RedirectClipboard;
        return Model;
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
