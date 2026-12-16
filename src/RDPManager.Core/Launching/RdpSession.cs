using System.Diagnostics;
using RDPManager.Core.Models;

namespace RDPManager.Core.Launching;

/// <summary>
/// A running RDP client process. Forwards its console output line by line and reports
/// when it exits. Events are raised on a background thread.
/// </summary>
public sealed class RdpSession
{
    private readonly Process _process;

    private RdpSession(RdpConnection connection, Process process, bool readsOutput)
    {
        Connection = connection;
        _process = process;
        StartedAt = DateTimeOffset.Now;
        ProcessId = process.Id;
        if (readsOutput)
        {
            process.OutputDataReceived += (_, e) => { if (e.Data is { Length: > 0 } line) Output?.Invoke(this, line, false); };
            process.ErrorDataReceived += (_, e) => { if (e.Data is { Length: > 0 } line) Output?.Invoke(this, line, true); };
        }
        process.Exited += (_, _) => Exited?.Invoke(this, SafeExitCode());
    }

    public RdpConnection Connection { get; }
    public DateTimeOffset StartedAt { get; }
    public int ProcessId { get; }

    /// <summary>One line of the client's output; the flag is true for standard error.</summary>
    public event Action<RdpSession, string, bool>? Output;

    /// <summary>The client exited; the argument is its exit code (null if unknown).</summary>
    public event Action<RdpSession, int?>? Exited;

    /// <summary>
    /// Starts <paramref name="psi"/>. Subscribe to the events in <paramref name="subscribe"/>,
    /// which runs before output is read, so no line or exit is missed.
    /// </summary>
    public static RdpSession Start(RdpConnection connection, ProcessStartInfo psi, Action<RdpSession>? subscribe = null)
    {
        var readsOutput = psi.RedirectStandardOutput && psi.RedirectStandardError;
        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        if (!process.Start())
            throw new InvalidOperationException($"Nie udało się uruchomić {psi.FileName}.");

        var session = new RdpSession(connection, process, readsOutput);
        subscribe?.Invoke(session);
        if (readsOutput)
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        if (process.HasExited) // exited before Exited was wired
            session.Exited?.Invoke(session, session.SafeExitCode());
        return session;
    }

    private int? SafeExitCode()
    {
        try { return _process.ExitCode; }
        catch (InvalidOperationException) { return null; }
    }
}
