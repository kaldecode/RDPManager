namespace RDPManager.Core.Launching;

public static class RdpLauncherFactory
{
    /// <summary>Picks the RDP client for the current operating system.</summary>
    public static IRdpLauncher CreateForCurrentPlatform() =>
        OperatingSystem.IsWindows() ? new MstscLauncher() : new FreeRdpLauncher();
}
