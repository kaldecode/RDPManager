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
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DisplayName))] public partial string Host { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DisplayName))] public partial decimal? Port { get; set; }
    [ObservableProperty] public partial string? Username { get; set; }
    [ObservableProperty] public partial string? Domain { get; set; }
    [ObservableProperty] public partial string? Group { get; set; }
    [ObservableProperty] public partial bool FullScreen { get; set; }
    [ObservableProperty] public partial decimal? Width { get; set; }
    [ObservableProperty] public partial decimal? Height { get; set; }
    [ObservableProperty] public partial bool MultiMonitor { get; set; }
    [ObservableProperty] public partial bool RedirectClipboard { get; set; }

    public string DisplayName => ToModel().DisplayName is { Length: > 0 } n ? n : "(nowe połączenie)";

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
