using System.Diagnostics;
using RDPManager.Core.Models;

namespace RDPManager.Core.Launching;

/// <summary>Linux: starts FreeRDP (sdl-freerdp3, xfreerdp3 or xfreerdp) found on PATH.</summary>
public sealed class FreeRdpLauncher : IRdpLauncher
{
    // sdl-freerdp3 first because it asks for the password in a GUI dialog;
    // xfreerdp asks on the terminal, which an app started from a menu doesn't have.
    public static readonly string[] CandidateClients = ["sdl-freerdp3", "xfreerdp3", "xfreerdp"];

    private readonly string? _clientPath;

    public FreeRdpLauncher(Func<string, string?>? findOnPath = null)
    {
        findOnPath ??= FindOnPath;
        _clientPath = CandidateClients.Select(findOnPath).FirstOrDefault(p => p is not null);
    }

    public string ClientName => _clientPath is null ? "FreeRDP" : Path.GetFileName(_clientPath);

    public bool IsAvailable => _clientPath is not null;

    public string? ClientPath => _clientPath;

    public RdpSession Launch(RdpConnection connection, Action<RdpSession>? subscribe = null)
    {
        if (_clientPath is null)
            throw new InvalidOperationException(
                "Nie znaleziono klienta FreeRDP. Zainstaluj pakiet freerdp3-sdl, freerdp3-x11 albo freerdp2-x11.");

        // FreeRDP logs to the console; capture it for the Logi tab.
        var psi = new ProcessStartInfo(_clientPath)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in BuildArguments(connection))
            psi.ArgumentList.Add(arg);
        return RdpSession.Start(connection, psi, subscribe);
    }

    public static IReadOnlyList<string> BuildArguments(RdpConnection c)
    {
        var args = new List<string> { $"/v:{c.Address}" };
        if (!string.IsNullOrWhiteSpace(c.Username))
            args.Add($"/u:{c.Username}");
        if (!string.IsNullOrWhiteSpace(c.Domain))
            args.Add($"/d:{c.Domain}");

        if (c.FullScreen)
            args.Add("/f");
        else
            args.Add($"/size:{c.Width}x{c.Height}");

        if (c.MultiMonitor)
            args.Add("/multimon");
        args.Add(c.RedirectClipboard ? "+clipboard" : "-clipboard");
        args.Add("/dynamic-resolution");
        return args;
    }

    private static string? FindOnPath(string exe)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        return path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(dir => Path.Combine(dir, exe))
            .FirstOrDefault(File.Exists);
    }
}
