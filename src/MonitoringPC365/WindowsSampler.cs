using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MonitoringPC365.Collector;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace MonitoringPC365;

internal sealed class WindowsSampler : IDisposable
{
    private readonly nint query;
    private readonly nint readCounter;
    private readonly nint writeCounter;
    private readonly nint idleCounter;
    private readonly nint transfersCounter;
    private readonly nint latencyCounter;
    private readonly nint cpuCounter;
    private readonly nint residentCacheCounter;
    private readonly nint standbyReserveCounter;
    private readonly nint standbyNormalCounter;
    private readonly nint standbyCoreCounter;
    private Dictionary<ProcessKey, ProcessCounters> previous = new();
    private long previousTick;

    public WindowsSampler()
    {
        if (PdhOpenQueryW(null, 0, out var opened) != 0)
            return;
        query = opened;
        readCounter = AddCounter(@"\PhysicalDisk(*)\Disk Read Bytes/sec");
        writeCounter = AddCounter(@"\PhysicalDisk(*)\Disk Write Bytes/sec");
        idleCounter = AddCounter(@"\PhysicalDisk(*)\% Idle Time");
        transfersCounter = AddCounter(@"\PhysicalDisk(*)\Disk Transfers/sec");
        latencyCounter = AddCounter(@"\PhysicalDisk(*)\Avg. Disk sec/Transfer");
        cpuCounter = AddCounter(@"\Processor(_Total)\% Processor Time");
        residentCacheCounter = AddCounter(@"\Memory\System Cache Resident Bytes");
        standbyReserveCounter = AddCounter(@"\Memory\Standby Cache Reserve Bytes");
        standbyNormalCounter = AddCounter(@"\Memory\Standby Cache Normal Priority Bytes");
        standbyCoreCounter = AddCounter(@"\Memory\Standby Cache Core Bytes");
    }

    private nint AddCounter(string path) =>
        PdhAddEnglishCounterW(query, path, 0, out var counter) == 0 ? counter : 0;

    private static double? Value(nint counter)
    {
        const uint formatDouble = 0x200;
        if (counter == 0 ||
            PdhGetFormattedCounterValue(counter, formatDouble, 0, out var result) != 0 ||
            result.Status > 1 || !double.IsFinite(result.Value))
            return null;
        return Math.Max(0, result.Value);
    }

    private static long? ByteValue(nint counter)
    {
        // PDH_FMT_LARGE | PDH_FMT_NOSCALE keeps byte gauges in unscaled 64-bit units.
        const uint formatBytes = 0x400 | 0x1000;
        return counter != 0 && PdhGetFormattedCounterValue(counter, formatBytes, 0, out var result) == 0
            && result.Status <= 1 ? result.Bytes : null;
    }

    public Sample Capture()
    {
        bool valid = query != 0 && PdhCollectQueryData(query) == 0;
        var time = DateTimeOffset.Now;
        long tick = Environment.TickCount64;
        var (rows, skipped) = CaptureProcesses(tick);
        return new(time, tick, valid ? CaptureDisks() : new Dictionary<string, DiskStats>(),
            valid ? Value(cpuCounter) : null, CaptureMemory(), rows, skipped)
        {
            Cache = valid ? CacheStats.FromCounters(ByteValue(residentCacheCounter),
                ByteValue(standbyReserveCounter), ByteValue(standbyNormalCounter), ByteValue(standbyCoreCounter)) : default
        };
    }

    private Dictionary<string, DiskStats> CaptureDisks()
    {
        var reads = ReadInstances(readCounter);
        var writes = ReadInstances(writeCounter);
        var idle = ReadInstances(idleCounter);
        var transfers = ReadInstances(transfersCounter);
        var latency = ReadInstances(latencyCounter);
        var disks = new Dictionary<string, DiskStats>();
        var names = reads.Keys.Union(writes.Keys).Union(idle.Keys).Union(transfers.Keys).Union(latency.Keys);
        foreach (string name in names)
        {
            double? idlePercent = idle.GetValueOrDefault(name);
            double? iops = transfers.GetValueOrDefault(name);
            disks[name] = new(reads.GetValueOrDefault(name), writes.GetValueOrDefault(name),
                idlePercent.HasValue ? Math.Clamp(100 - idlePercent.Value, 0, 100) : null,
                iops, iops > 0 ? latency.GetValueOrDefault(name) * 1000 : null);
        }
        return disks;
    }

    private static Dictionary<string, double?> ReadInstances(nint counter)
    {
        const uint moreData = 0x800007D2;
        const uint formatDouble = 0x200;
        var result = new Dictionary<string, double?>();
        uint bytes = 0;
        if (counter == 0 || PdhGetFormattedCounterArrayW(counter, formatDouble, ref bytes, out _, 0) != moreData
            || bytes is 0 or > 1_048_576)
            return result;

        int stride = Marshal.SizeOf<CounterItem>();
        int capacity = (int)bytes;
        nint buffer = Marshal.AllocHGlobal(capacity);
        try
        {
            if (PdhGetFormattedCounterArrayW(counter, formatDouble, ref bytes, out uint count, buffer) != 0
                || count > capacity / stride)
                return result;

            for (int i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<CounterItem>(buffer + i * stride);
                string? name = Marshal.PtrToStringUni(item.Name);
                if (!string.IsNullOrEmpty(name))
                    result[name] = item.Counter.Status <= 1 && double.IsFinite(item.Counter.Value)
                        ? Math.Max(0, item.Counter.Value) : null;
            }
            return result;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static MemoryStats CaptureMemory()
    {
        return K32GetPerformanceInfo(out var info, (uint)Marshal.SizeOf<PerformanceInformation>())
            ? MemoryStats.FromPages(info.PageSize, info.PhysicalTotal, info.PhysicalAvailable,
                info.CommitTotal, info.CommitLimit)
            : default;
    }

    private (ProcessRow[] Rows, int Skipped) CaptureProcesses(long tick)
    {
        double seconds = (tick - previousTick) / 1000d;
        var current = new Dictionary<ProcessKey, ProcessCounters>();
        var rows = new List<ProcessRow>();
        int skipped = 0;
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id == 0)
                    continue;
                if (!TryReadProcess(process, out var key, out var counters))
                {
                    skipped++;
                    continue;
                }
                current.Add(key, counters);
                rows.Add(ProcessRow.Calculate(key, counters, previous, seconds, Environment.ProcessorCount));
            }
        }
        previous = current;
        previousTick = tick;

        return (rows.ToArray(), skipped);
    }

    private bool TryReadProcess(Process process, out ProcessKey key, out ProcessCounters counters)
    {
        key = default;
        counters = default;
        using var handle = ProcessQuery.Open(process.Id);
        if (handle.IsInvalid ||
            !ProcessQuery.GetProcessTimes(handle, out long start, out _, out long kernel, out long user))
            return false;

        key = new ProcessKey(process.Id, start);
        bool hasIo = GetProcessIoCounters(handle, out var io);
        try
        {
            // Capture the path on the same handle as the creation time. A historical PID may be reused.
            bool known = previous.TryGetValue(key, out var last);
            counters = new ProcessCounters(known ? last.Name : process.ProcessName, process.WorkingSet64,
                kernel + user, hasIo ? io.ReadBytes : null, hasIo ? io.WriteBytes : null,
                known ? last.ImagePath : ProcessQuery.ImagePath(handle));
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The process may exit between enumeration and reading its details.
            return false;
        }
    }

    public void Dispose()
    {
        if (query != 0)
            PdhCloseQuery(query);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterItem
    {
        public nint Name;
        public CounterValue Counter;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct CounterValue
    {
        [FieldOffset(0)] public uint Status;
        [FieldOffset(8)] public double Value;
        [FieldOffset(8)] public long Bytes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PerformanceInformation
    {
        public uint Size;
        public nuint CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable;
        public nuint SystemCache, KernelTotal, KernelPaged, KernelNonpaged, PageSize;
        public uint HandleCount, ProcessCount, ThreadCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong Reads, Writes, Other, ReadBytes, WriteBytes, OtherBytes;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhOpenQueryW(string? dataSource, nuint context, out nint query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhAddEnglishCounterW(nint query, string path, nuint context, out nint counter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(nint query);

    [DllImport("pdh.dll")]
    private static extern uint PdhGetFormattedCounterValue(nint counter, uint format, nint type, out CounterValue value);

    [DllImport("pdh.dll")]
    private static extern uint PdhGetFormattedCounterArrayW(nint counter, uint format,
        ref uint bytes, out uint count, nint buffer);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(nint query);

    [DllImport("kernel32.dll")]
    private static extern bool K32GetPerformanceInfo(out PerformanceInformation info, uint size);

    [DllImport("kernel32.dll")]
    private static extern bool GetProcessIoCounters(SafeProcessHandle process, out IoCounters counters);
}
