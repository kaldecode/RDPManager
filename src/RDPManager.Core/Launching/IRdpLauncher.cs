using RDPManager.Core.Models;

namespace RDPManager.Core.Launching;

/// <summary>Starts an RDP session for a saved connection using the platform's RDP client.</summary>
public interface IRdpLauncher
{
    /// <summary>Human-readable name of the client used, e.g. "mstsc" or "xfreerdp3".</summary>
    string ClientName { get; }

    /// <summary>False when the client was not found on this machine.</summary>
    bool IsAvailable { get; }

    /// <summary>Full path of the client, or null when it was not found.</summary>
    string? ClientPath { get; }

    /// <summary>
    /// Starts the client. <paramref name="subscribe"/> runs before the process output is read,
    /// so handlers attached there see every line and the exit.
    /// </summary>
    RdpSession Launch(RdpConnection connection, Action<RdpSession>? subscribe = null);
}
