using System.Diagnostics;
using RDPManager.Core.Models;

namespace RDPManager.Core.Launching;

/// <summary>Windows: writes a temporary .rdp file and opens it with the built-in mstsc.exe.</summary>
public sealed class MstscLauncher : IRdpLauncher
{
    private static string MstscPath => Path.Combine(Environment.SystemDirectory, "mstsc.exe");

    public string ClientName => "mstsc";

    public string? ClientPath => IsAvailable ? MstscPath : null;

    public bool IsAvailable => OperatingSystem.IsWindows() && File.Exists(MstscPath);

    public RdpSession Launch(RdpConnection connection, Action<RdpSession>? subscribe = null)
    {
        var dir = Path.Combine(Path.GetTempPath(), "RDPManager");
        Directory.CreateDirectory(dir);
        var rdpFile = Path.Combine(dir, $"{connection.Id:N}.rdp");
        File.WriteAllText(rdpFile, RdpFileBuilder.Build(connection));

        var psi = new ProcessStartInfo(MstscPath) { UseShellExecute = false };
        psi.ArgumentList.Add(rdpFile);
        return RdpSession.Start(connection, psi, subscribe);
    }
}
