using MonitoringPC365.Collector;

namespace MonitoringPC365;

internal sealed record DiskActivity(string Process, int Pid, int? Disk, string Path, long Read,
    long Written, int Count, bool Confirmed, long? FirstWrite = null, long? LastWrite = null)
{
    public string FirstWriteText => FormatTime(FirstWrite);
    public string LastWriteText => FormatTime(LastWrite);

    private static string FormatTime(long? value) =>
        value is long time ? DateTime.FromFileTime(time).ToString("HH:mm:ss.fff") : "—";
    public string DiskText => Disk is int number ? UiText.Format("Dialogs.Disk", number) : UiText.Get("Dialogs.FileIo");
    public string Name => string.IsNullOrEmpty(Process) ? UiText.Get("Dialogs.UnknownProcess") : Process;
    public string PidText => Pid > 0 ? Pid.ToString() : "—";
    public string File => string.IsNullOrWhiteSpace(Path) ? UiText.Get("Dialogs.UnknownPath") : Path;
    public string ReadText => Display.Bytes(Read);
    public string WrittenText => Display.Bytes(Written);
}

internal sealed record DiskReport(string Coverage, DiskActivity[] Physical, DiskActivity[] Logical,
    long PhysicalWritten = 0, long LogicalWritten = 0)
{
    public DiskActivity? LargestKnownWrite() =>
        Largest(Physical) ?? Largest(Logical);

    private static DiskActivity? Largest(DiskActivity[] rows) =>
        rows.Where(e => e.Confirmed && e.Path.Length > 0 && e.Written > 0).MaxBy(e => e.Written);

    public string Summary()
    {
        var item = Physical.FirstOrDefault(e => e.Confirmed && e.Path.Length > 0)
            ?? Logical.FirstOrDefault(e => e.Confirmed && e.Path.Length > 0);
        if (item == null)
            return UiText.Get("Dialogs.NoConfirmedPath");
        return UiText.Format("Dialogs.Summary", item.DiskText, System.IO.Path.GetFileName(item.Path),
            item.ReadText, item.WrittenText);
    }
}

internal sealed class DiskJournal(TimeProvider? clock = null)
{
    private const int Capacity = 32768;
    // Delivery order can differ from event time, even within a single batch.
    private readonly PriorityQueue<Transfer, long> transfers = new();
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    private readonly object gate = new();
    private long started;
    private long lost;
    private long evictedThrough;
    private long lastBatch;

    private volatile bool active;
    public bool Active => active;

    public void Start(TraceBatch first)
    {
        lock (gate)
        {
            transfers.Clear();
            evictedThrough = 0;
            started = first.Started;
            AppendBatch(first);
            active = true;
        }
    }

    public void Stop()
    {
        lock (gate)
            active = false;
    }

    public void Append(TraceBatch batch)
    {
        lock (gate)
            AppendBatch(batch);
    }

    private void AppendBatch(TraceBatch batch)
    {
        lastBatch = time.GetUtcNow().ToFileTime();
        lost = batch.Lost;
        ExpireBefore(lastBatch - TimeSpan.TicksPerHour);
        foreach (var transfer in batch.Transfers)
        {
            if (transfer.FileTime < started || transfer.FileTime <= lastBatch - TimeSpan.TicksPerHour)
                continue;
            if (transfers.Count < Capacity)
            {
                transfers.Enqueue(transfer, transfer.FileTime);
                continue;
            }
            var removed = transfers.EnqueueDequeue(transfer, transfer.FileTime);
            evictedThrough = Math.Max(evictedThrough, removed.FileTime);
        }
    }

    public void Expire(long now)
    {
        lock (gate)
            ExpireBefore(now - TimeSpan.TicksPerHour);
    }

    private void ExpireBefore(long cutoff)
    {
        while (transfers.TryPeek(out _, out long timestamp) && timestamp <= cutoff)
            transfers.Dequeue();
        evictedThrough = Math.Max(evictedThrough, cutoff);
    }

    internal (int Count, long Lost) Statistics
    {
        get { lock (gate) return (transfers.Count, lost); }
    }

    public string Status
    {
        get
        {
            lock (gate)
            {
                if (!active)
                    return UiText.Get("Dialogs.StartEtw");
                return lost > 0 ? UiText.Format("Dialogs.StopEtwLoss", lost) : UiText.Get("Dialogs.StopEtw");
            }
        }
    }

    public DiskReport Report(DateTimeOffset from, DateTimeOffset to, string disk, ProcessRow? process = null)
    {
        long left = from.ToFileTime();
        long right = to.ToFileTime();
        Transfer[] events;
        string coverage;
        lock (gate)
        {
            if (started == 0)
                return new(UiText.Get("Dialogs.StartHint"), [], []);
            long first = Math.Max(started, evictedThrough);
            bool partial = left < first || right > lastBatch + TimeSpan.TicksPerSecond;
            string detail = partial ? UiText.Get("Dialogs.Partial") : "";
            coverage = UiText.Format("Dialogs.Coverage", from, to, DateTime.FromFileTime(first), lost, detail);
            events = transfers.UnorderedItems.Select(pair => pair.Element)
                .Where(e => e.FileTime > left && e.FileTime <= right &&
                (process == null || (e.Pid == process.Value.Pid && e.Created > 0 && e.Created == process.Value.Created)))
                .ToArray();
        }

        bool all = disk == DiskStats.All;
        bool valid = int.TryParse(disk.Split(' ')[0], out int number);
        var physical = events.Where(e => e.Disk.HasValue && (all || valid && e.Disk == number)).ToArray();
        var logical = events.Where(e => !e.Disk.HasValue).ToArray();
        return new(coverage, Group(physical), Group(logical),
            physical.Sum(e => e.Write ? (long)e.Bytes : 0L), logical.Sum(e => e.Write ? (long)e.Bytes : 0L));
    }

    private static DiskActivity[] Group(IEnumerable<Transfer> events) =>
        events.GroupBy(e => new { e.ProcessName, e.Pid, e.Created, e.Disk, e.Path })
            .Select(g => new DiskActivity(g.Key.ProcessName, g.Key.Pid, g.Key.Disk, g.Key.Path,
                g.Sum(e => e.Write ? 0L : e.Bytes), g.Sum(e => e.Write ? (long)e.Bytes : 0L),
                g.Count(), g.Key.Created > 0,
                g.Min(e => e.Write ? (long?)e.FileTime : null), g.Max(e => e.Write ? (long?)e.FileTime : null)))
            .OrderByDescending(item => item.Read + item.Written).Take(100).ToArray();
}
