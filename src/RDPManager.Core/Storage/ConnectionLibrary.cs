using RDPManager.Core.Models;

namespace RDPManager.Core.Storage;

/// <summary>Everything kept in the connections file.</summary>
public sealed record ConnectionLibrary(IReadOnlyList<RdpConnection> Connections, IReadOnlyList<string> Groups);
