using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using MonitoringPC365.Collector;

namespace MonitoringPC365;

internal static class EtwReader
{
    internal static async Task RunAsync(DiskJournal journal, CancellationToken token)
    {
        Guid id = Guid.NewGuid();
        using var pipe = TracePipe.CreateServer(id);
        var launch = new ProcessStartInfo
        {
            FileName = Path.Combine(AppContext.BaseDirectory, "MonitoringPC365.Collector.exe"),
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = true,
            Verb = "runas",
            Arguments = $"{id:N} {Environment.ProcessId}"
        };
        token.ThrowIfCancellationRequested();
        using var collector = Process.Start(launch) ?? throw new InvalidOperationException();
        try
        {
            await ReadAsync(pipe, collector.Id, journal, token);
        }
        finally
        {
            pipe.Dispose();
            await WaitForCollectorExitAsync(collector);
        }
    }

    private static async Task WaitForCollectorExitAsync(Process collector)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try
        {
            await collector.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw new TimeoutException(UiText.Get("Main.ExitTimeout"));
        }
        if (collector.ExitCode != 0)
            throw new CollectorException(collector.ExitCode);
    }

    internal static async Task ReadAsync(NamedPipeServerStream pipe, int expectedPid, DiskJournal journal,
        CancellationToken token, TimeSpan? idleTimeout = null)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            await pipe.WaitForConnectionAsync(deadline.Token);
            if (!TraceProtocol.IsCollector(pipe, expectedPid))
                throw new UnauthorizedAccessException();

            journal.Start(await TraceProtocol.ReceiveAsync(pipe, deadline.Token));
            while (!token.IsCancellationRequested)
            {
                // Idle collectors send a heartbeat every 500 ms.
                deadline.CancelAfter(idleTimeout ?? TimeSpan.FromSeconds(6));
                journal.Append(await TraceProtocol.ReceiveAsync(pipe, deadline.Token));
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            throw new TimeoutException(journal.Active
                ? UiText.Get("Main.DataTimeout")
                : UiText.Get("Main.ConnectTimeout"));
        }
        finally
        {
            journal.Stop();
        }
    }
}

internal sealed class CollectorException(int code) : IOException(code switch
{
    3 => UiText.Get("Main.PathMismatch"),
    5 => UiText.Get("Main.ConnectFailed"),
    6 => UiText.Get("Main.EtwDenied"),
    7 => UiText.Get("Main.AccessDenied"),
    8 => UiText.Get("Main.AccountMismatch"),
    9 => UiText.Get("Main.ProcessMismatch"),
    _ => UiText.Format("Main.ExitCode", code)
})
{
    internal int ExitCode => code;
}
