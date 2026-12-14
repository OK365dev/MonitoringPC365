using Microsoft.Win32.SafeHandles;

namespace MonitoringPC365.Collector;

internal readonly record struct ProcessIdentity(long Created, string Name)
{
    internal static readonly ProcessIdentity Unknown = new(0, "");
}

internal sealed class ProcessIdentities
{
    private const int Capacity = 8192;
    private readonly Dictionary<int, ProcessIdentity> entries = new();

    internal void Remove(int pid) => entries.Remove(pid);

    internal ProcessIdentity Resolve(int pid, long timestamp)
    {
        if (pid <= 0)
            return ProcessIdentity.Unknown;

        // Start/stop events may be lost. Always verify creation on the current handle.
        using var handle = ProcessQuery.Open(pid);
        if (handle.IsInvalid || !ProcessQuery.GetProcessTimes(handle, out long created, out _, out _, out _))
            return ProcessIdentity.Unknown;

        return Identify(pid, timestamp, created, handle);
    }

    internal ProcessIdentity Identify(int pid, long timestamp, long created, SafeProcessHandle handle)
    {
        if (created <= 0 || created > timestamp)
            return ProcessIdentity.Unknown;

        if (entries.TryGetValue(pid, out var cached) && cached.Created == created)
            return cached;

        string? name = Path.GetFileNameWithoutExtension(ProcessQuery.ImagePath(handle));
        var identity = new ProcessIdentity(created, name is { Length: <= TraceProtocol.MaxNameLength } ? name : "");
        if (entries.Count >= Capacity)
            entries.Clear();
        entries[pid] = identity;
        return identity;
    }
}
