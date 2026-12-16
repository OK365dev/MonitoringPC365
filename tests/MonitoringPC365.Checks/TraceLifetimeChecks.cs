using MonitoringPC365;
using MonitoringPC365.Collector;
using static Program;

internal static class TraceLifetimeChecks
{
    public static async Task RunAsync()
    {
        CheckRetention();
        CheckIdentityLifetime();
        await CheckIdleCollector();
        Console.WriteLine("OK: delayed transfers, identity refresh, expiry and ETW heartbeat timeout.");
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static void CheckRetention()
    {
        var now = DateTimeOffset.UtcNow;
        long start = now.AddHours(-2).ToFileTime();
        long cutoff = now.AddHours(-1).ToFileTime();
        var journal = new DiskJournal(new FixedClock(now));
        var current = new Transfer(now.ToFileTime(), 1, start, "writer", 0, "file.bin", true, 1);
        journal.Start(new TraceBatch(start, 0,
            [current, current with { FileTime = cutoff + 1 }, current with { FileTime = cutoff }]));
        Require(journal.Statistics.Count == 2, "Discard arrivals already an hour old");
        journal.Expire(now.ToFileTime() + 1);
        Require(journal.Statistics.Count == 1, "Expired transfer was behind a newer transfer");
        Require(journal.Report(now.AddHours(-2), now, DiskStats.All).PhysicalWritten == 1,
            "Expired transfer included in report");

        var block = Enumerable.Repeat(current, 64).ToArray();
        for (int i = 0; i < 512; i++)
            journal.Append(new TraceBatch(start, 0, block));
        journal.Append(new TraceBatch(start, 0, [current with { FileTime = cutoff + 20, Bytes = 100 }]));
        Require(journal.Statistics.Count == 32768 &&
            journal.Report(now.AddMinutes(-1), now, DiskStats.All).PhysicalWritten == 32768,
            "A late transfer displaced a newer event at capacity");

        journal.Start(new TraceBatch(now.ToFileTime(), 0, []));
        Require(journal.Statistics.Count == 0, "Old data survived a new session");
    }

    private static void CheckIdentityLifetime()
    {
        var cache = new ProcessIdentities();
        int pid = Environment.ProcessId;
        using var handle = ProcessQuery.Open(pid);
        Require(cache.Identify(pid, 11, 10, handle).Created == 10, "Initial process lookup");
        Require(cache.Identify(pid, 21, 20, handle).Created == 20, "New PID instance without a lifecycle event");
        Require(cache.Identify(pid, 19, 20, handle) == ProcessIdentity.Unknown, "Delayed event after PID reuse");
        Require(cache.Identify(pid, 21, 0, handle) == ProcessIdentity.Unknown, "Unknown creation time");
        var current = cache.Resolve(pid, DateTime.UtcNow.ToFileTimeUtc());
        Require(current.Created == ProcessQuery.CreationTime(pid) &&
            current.Name == System.IO.Path.GetFileNameWithoutExtension(Environment.ProcessPath),
            "Current process identity from Windows");
        Require(cache.Resolve(pid, current.Created - 1) == ProcessIdentity.Unknown, "Event before process creation");
    }

    private static async Task CheckIdleCollector()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        Guid id = Guid.NewGuid();
        using var server = TracePipe.CreateServer(id);
        using var client = TracePipe.CreateClient(id);
        var journal = new DiskJournal();
        var reader = EtwReader.ReadAsync(server, Environment.ProcessId, journal, limit.Token,
            TimeSpan.FromMilliseconds(300));
        await client.ConnectAsync(limit.Token);
        await TraceProtocol.SendAsync(client, new TraceBatch(DateTime.UtcNow.ToFileTimeUtc(), 0, []), limit.Token);
        try
        {
            await reader;
            throw new InvalidOperationException("Silent collector did not time out");
        }
        catch (TimeoutException) when (!limit.IsCancellationRequested)
        {
            Require(!journal.Active && journal.Status == UiText.Get("Dialogs.StartEtw"), "Stale ETW status");
        }
    }
}
