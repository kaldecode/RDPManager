using System.Collections.Concurrent;
using System.Diagnostics;
using RDPManager.Core.Launching;
using RDPManager.Core.Models;

namespace RDPManager.Core.Tests;

public sealed class RdpSessionTests
{
    [Fact]
    public async Task ForwardsOutputAndExitCode()
    {
        var psi = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", "/c \"echo hello & echo oops 1>&2 & exit /b 3\"")
            : new ProcessStartInfo("/bin/sh", ["-c", "echo hello; echo oops >&2; exit 3"]);
        psi.UseShellExecute = false;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;

        var lines = new ConcurrentQueue<(string Line, bool IsError)>();
        var exited = new TaskCompletionSource<int?>();
        RdpSession.Start(new RdpConnection { Host = "x" }, psi, s =>
        {
            s.Output += (_, line, isError) => lines.Enqueue((line.Trim(), isError));
            s.Exited += (_, code) => exited.TrySetResult(code);
        });

        Assert.Equal(3, await exited.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        // Output can trail the exit event slightly.
        for (var i = 0; i < 50 && lines.Count < 2; i++)
            await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.Contains(("hello", false), lines);
        Assert.Contains(("oops", true), lines);
    }
}
