using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace MonitoringPC365.Collector;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 2 || !Guid.TryParseExact(args[0], "N", out var id) ||
            !int.TryParse(args[1], out int pid) || pid <= 0)
            return 2;

        bool connected = false;
        try
        {
            using var monitor = Process.GetProcessById(pid);
            var expected = Path.Combine(AppContext.BaseDirectory, "MonitoringPC365.exe");
            if (!string.Equals(monitor.MainModule?.FileName, expected, StringComparison.OrdinalIgnoreCase))
                return 3;
            using var pipe = TracePipe.CreateClient(id);
            await pipe.ConnectAsync(5000);
            if (!TracePipe.IsOwnedByCurrentUser(pipe))
                return 8;
            if (!TraceProtocol.IsMonitor(pipe, pid) || monitor.HasExited)
                return 9;

            connected = true;
            using var stopped = new CancellationTokenSource();
            monitor.Exited += (_, _) => stopped.Cancel();
            monitor.EnableRaisingEvents = true;
            await KernelCapture.RunAsync(pipe, stopped.Token);
            return 0;
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or TimeoutException)
        {
            return connected ? 0 : 5;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or Win32Exception { NativeErrorCode: 5 })
        {
            return connected ? 6 : 7;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException
            or ArgumentException or COMException or NotSupportedException)
        {
            return connected ? ex.HResult : 4;
        }
    }
}
