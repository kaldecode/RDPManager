namespace RDPManager.Core.Models;

/// <summary>
/// A saved RDP connection. Passwords are deliberately not stored here;
/// see README ("Hasła") for the plan.
/// </summary>
public sealed class RdpConnection
{
    public const int DefaultPort = 3389;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = DefaultPort;
    public string? Username { get; set; }
    public string? Domain { get; set; }
    public string? Group { get; set; }

    public bool FullScreen { get; set; }
    public int Width { get; set; } = 1600;
    public int Height { get; set; } = 900;
    public bool MultiMonitor { get; set; }
    public bool RedirectClipboard { get; set; } = true;

    /// <summary>"host" or "host:port" when the port is not the default.</summary>
    public string Address => Port == DefaultPort ? Host : $"{Host}:{Port}";

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Address : Name;

    /// <summary>A copy with the same <see cref="Id"/>, used as a draft in the edit window.</summary>
    public RdpConnection Clone() => (RdpConnection)MemberwiseClone();
}
