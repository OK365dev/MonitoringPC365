namespace MonitoringPC365;

internal readonly record struct ProcessKey(int Pid, long Created);
internal readonly record struct ProcessCounters(string Name, long MemoryBytes, long CpuTicks,
    ulong? Read, ulong? Written, string? ImagePath = null);

internal readonly record struct ProcessRow(string Name, int Pid, long MemoryBytes, double? Cpu,
    double? Read, double? Written, string? ImagePath = null, long Created = 0)
{
    public double? Total => Read + Written;
    public string MemoryText => $"{MemoryBytes / 1048576d:N1} MiB";
    public string CpuText => Cpu is double value ? $"{value:N1} %" : "—";
    public string ReadText => Display.Rate(Read);
    public string WrittenText => Display.Rate(Written);
    public string TotalText => Display.Rate(Total);

    public static ProcessRow Calculate(ProcessKey key, ProcessCounters current,
        IReadOnlyDictionary<ProcessKey, ProcessCounters> previous, double seconds, int cores)
    {
        double? cpu = null;
        double? read = null;
        double? written = null;
        if (previous.TryGetValue(key, out var last) && seconds > 0)
        {
            if (current.CpuTicks >= last.CpuTicks)
                cpu = Math.Min(100, 100d * (current.CpuTicks - last.CpuTicks)
                    / TimeSpan.TicksPerSecond / seconds / cores);
            if (current.Read >= last.Read)
                read = (current.Read - last.Read) / seconds;
            if (current.Written >= last.Written)
                written = (current.Written - last.Written) / seconds;
        }
        return new(current.Name, key.Pid, current.MemoryBytes, cpu, read, written, current.ImagePath, key.Created);
    }
}

internal enum ProcessSort { Io, Cpu, Ram, Name, Pid, Read, Write }
internal enum ActivityFilter { All, Io, Reading, Writing, Cpu }

internal sealed class ProcessView
{
    public ProcessSort Sort { get; private set; } = ProcessSort.Io;
    public bool Descending { get; private set; } = true;
    private string search = "";
    private int? pid;
    public ActivityFilter Filter { get; set; }

    public void SetSearch(string input)
    {
        search = input.Trim();
        pid = int.TryParse(search, out int number) ? number : null;
        if (search.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && search.Length > 4)
            search = search[..^4];
    }

    public void OrderBy(ProcessSort column)
    {
        Descending = column == Sort ? !Descending : column is not (ProcessSort.Name or ProcessSort.Pid);
        Sort = column;
    }

    public ProcessRow[] Apply(ProcessRow[] rows)
    {
        var matches = rows.Where(Matches);
        var ordered = Sort switch
        {
            ProcessSort.Name => Descending
                ? matches.OrderByDescending(row => row.Name, StringComparer.OrdinalIgnoreCase)
                : matches.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            ProcessSort.Pid => Descending ? matches.OrderByDescending(row => row.Pid) : matches.OrderBy(row => row.Pid),
            ProcessSort.Ram => Descending ? matches.OrderByDescending(row => row.MemoryBytes) : matches.OrderBy(row => row.MemoryBytes),
            ProcessSort.Cpu => OrderMetric(matches, row => row.Cpu),
            ProcessSort.Read => OrderMetric(matches, row => row.Read),
            ProcessSort.Write => OrderMetric(matches, row => row.Written),
            _ => OrderMetric(matches, row => row.Total)
        };
        return ordered.ThenBy(row => row.Pid).ToArray();
    }

    private IOrderedEnumerable<ProcessRow> OrderMetric(IEnumerable<ProcessRow> rows, Func<ProcessRow, double?> value)
    {
        // Unknown rates stay at the bottom in either direction.
        return Descending ? rows.OrderByDescending(value) : rows.OrderBy(row => value(row) ?? double.PositiveInfinity);
    }

    private bool Matches(ProcessRow row)
    {
        if (pid.HasValue ? row.Pid != pid.Value : !row.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            return false;
        return Filter switch
        {
            ActivityFilter.Io => row.Total > 0,
            ActivityFilter.Reading => row.Read > 0,
            ActivityFilter.Writing => row.Written > 0,
            ActivityFilter.Cpu => row.Cpu > 0,
            _ => true
        };
    }
}

internal static class Display
{
    public static string GiB(long? bytes) => bytes is long value ? $"{value / 1073741824d:N2} GiB" : "—";

    public static string Bytes(long bytes) => bytes switch
    {
        < 1024 => $"{bytes:N0} B",
        < 1048576 => $"{bytes / 1024d:N1} KiB",
        _ => $"{bytes / 1048576d:N2} MiB"
    };

    public static string Rate(double? rate) => rate switch
    {
        null => "—",
        < 1024 => $"{rate:N0} B/s",
        < 1048576 => $"{rate / 1024:N1} KiB/s",
        _ => $"{rate / 1048576:N2} MiB/s"
    };
}

internal readonly record struct MemoryStats(long? Total, long? Available, long? Committed, long? CommitLimit)
{
    public long? Used => Total - Available;
    public double? Percent => 100d * Used / Total;

    public static MemoryStats FromPages(ulong pageSize, ulong total, ulong available, ulong committed, ulong limit)
    {
        if (pageSize == 0)
            return default;

        long? Bytes(ulong pages) => pages <= long.MaxValue / pageSize ? (long)(pages * pageSize) : null;

        // Validate each pair separately so a faulty counter cannot hide unrelated values.
        bool physical = total > 0 && available <= total && Bytes(total).HasValue;
        bool commit = limit > 0 && committed <= limit && Bytes(limit).HasValue;
        return new(physical ? Bytes(total) : null, physical ? Bytes(available) : null,
            commit ? Bytes(committed) : null, commit ? Bytes(limit) : null);
    }
}

internal readonly record struct CacheStats(long? Resident, long? Standby)
{
    public static CacheStats FromCounters(long? resident, long? reserve, long? normal, long? core)
    {
        // All priority groups are required. The resident system cache is a separate gauge.
        long? standby = null;
        if (reserve is >= 0 && normal is >= 0 && core is >= 0
            && reserve <= long.MaxValue - normal - core)
            standby = reserve + normal + core;
        return new(resident is >= 0 ? resident : null, standby);
    }
}

internal sealed record Sample(DateTimeOffset Time, long Tick, IReadOnlyDictionary<string, DiskStats> Disks,
    double? Cpu, MemoryStats Memory, ProcessRow[] Rows, int Skipped)
{
    public CacheStats Cache { get; init; }
    public double? Ram => Memory.Percent;
    public ProcessRow[] LargestWorkingSets() => Rows.OrderByDescending(row => row.MemoryBytes)
        .ThenBy(row => row.Pid).Take(10).ToArray();

    public DiskStats Disk(string name) => Disks.GetValueOrDefault(name);
}

internal sealed class History
{
    private readonly Queue<Sample> samples = new();
    private int rowCount;
    public IEnumerable<Sample> Samples => samples;
    public long OldestTick => samples.Peek().Tick;
    public Sample? Latest { get; private set; }

    public bool Expire(long now)
    {
        int count = samples.Count;
        while (samples.TryPeek(out var oldest) && now - oldest.Tick >= 3_600_000)
            rowCount -= samples.Dequeue().Rows.Length;
        if (samples.Count == 0)
            Latest = null;
        return count != samples.Count;
    }

    public void Add(Sample sample)
    {
        Expire(sample.Tick);
        while (samples.Count > 0 && (samples.Count >= 3600 || rowCount + sample.Rows.Length > 2_000_000))
            rowCount -= samples.Dequeue().Rows.Length;
        samples.Enqueue(sample);
        rowCount += sample.Rows.Length;
        Latest = sample;
    }
}
