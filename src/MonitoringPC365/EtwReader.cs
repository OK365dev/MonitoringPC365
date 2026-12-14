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
            throw new TimeoutException("Ukončení pomocníka ETW se nepodařilo potvrdit.");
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
                ? "Pomocník ETW přestal posílat data."
                : "Připojení pomocníka ETW překročilo časový limit.");
        }
        finally
        {
            journal.Stop();
        }
    }
}

internal sealed class CollectorException(int code) : IOException(code switch
{
    3 => "Cesta k monitoru nesouhlasí. Spusťte oba programy ze stejného sestavení.",
    5 => "Pomocník se nedokázal připojit k monitoru.",
    6 => "Windows nepovolil sběr ETW.",
    7 => "Windows odepřel přístup při připojení pomocníka. Ověřte oprávnění účtu.",
    8 => "Monitor a pomocník mají různé účty Windows. Vyberte při potvrzení stejný účet.",
    9 => "Připojený proces neodpovídá spuštěnému monitoru.",
    _ => $"Pomocník ETW skončil s kódem 0x{code:X8}."
})
{
    internal int ExitCode => code;
}
