using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using MonitoringPC365.Collector;

namespace MonitoringPC365;

// Only included in the opt-in integration build. Never log file names or other processes.
internal static class EtwCheck
{
    private const int Size = 64 * 1024;

    private static async Task<int> Main(string[] args)
    {
        if (args is not ["--check-etw"])
            return 2;

        try
        {
            return await RunAsync();
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 1223)
        {
            Console.WriteLine("UAC cancelled.");
            return 3;
        }
        catch (CollectorException error)
        {
            Console.WriteLine($"Collector exit code: 0x{error.ExitCode:X8}.");
            return 7;
        }
        catch (Exception error)
        {
            Console.WriteLine($"ETW check failed: {error.GetType().Name} ({error.HResult:X8}).");
            return 4;
        }
    }

    private static async Task<int> RunAsync()
    {
        using var stop = new CancellationTokenSource();
        var journal = new DiskJournal();
        Console.WriteLine("Waiting for collector via Windows UAC.");
        var reader = EtwReader.RunAsync(journal, stop.Token);
        try
        {
            while (!journal.Active && !reader.IsCompleted)
                await Task.Delay(50);
            if (!journal.Active)
                return 5;

            Console.WriteLine("ETW connected.");
            await Task.Delay(1500);
            long created = ProcessQuery.CreationTime(Environment.ProcessId) ?? throw new InvalidOperationException();
            var process = new ProcessRow("MonitoringPC365", Environment.ProcessId, 0, null, null, null, Created: created);
            string file = $"MonitoringPC365-{Guid.NewGuid():N}.bin";
            var start = DateTimeOffset.UtcNow.AddSeconds(-1);
            using var stream = new FileStream(Path.Combine(Path.GetTempPath(), file), FileMode.CreateNew,
                FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose | FileOptions.WriteThrough);
            byte[] pattern = System.Security.Cryptography.RandomNumberGenerator.GetBytes(Size);
            stream.Write(pattern);
            stream.Flush(true);
            stream.Position = 0;
            byte[] copy = new byte[Size];
            stream.ReadExactly(copy);
            if (!copy.AsSpan().SequenceEqual(pattern))
                throw new InvalidDataException();

            var wait = Stopwatch.StartNew();
            long read = 0, written = 0, physical = 0;
            while (!reader.IsCompleted && wait.Elapsed < TimeSpan.FromSeconds(10))
            {
                await Task.Delay(250);
                var report = journal.Report(start, DateTimeOffset.UtcNow, DiskStats.All, process);
                bool Matches(DiskActivity item) => item.Confirmed &&
                    string.Equals(Path.GetFileName(item.Path), file, StringComparison.OrdinalIgnoreCase);
                var matched = report.Logical.Where(Matches).ToArray();
                written = matched.Sum(item => item.Written);
                read = matched.Sum(item => item.Read);
                physical = report.Physical.Where(Matches).Sum(item => item.Written);
                if (read == Size && written == Size && wait.Elapsed >= TimeSpan.FromSeconds(2))
                    break;
            }
            Console.WriteLine($"FileIO bytes: write={written}, read={read}, expected={Size} each. DiskIO write={physical}.");
            var statistics = journal.Statistics;
            Console.WriteLine($"Events={statistics.Count}, lost={statistics.Lost}.");
            return !reader.IsCompleted && written == Size && read == Size ? 0 : 6;
        }
        finally
        {
            stop.Cancel();
            try { await reader; }
            catch (OperationCanceledException error) when (error.CancellationToken == stop.Token) { }
            Console.WriteLine("Collector exited.");
        }
    }
}
