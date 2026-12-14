using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using MonitoringPC365.Collector;

namespace MonitoringPC365;

internal static class ProcessTree
{
    // Resolve only live ancestors of the measured instance. A parent created later
    // than its child means Windows has already reassigned that PID.
    public static string[] Parents(ProcessRow row)
    {
        if (row.Created == 0)
            return [];
        const uint snapshotProcesses = 0x02;
        using var snapshot = CreateToolhelp32Snapshot(snapshotProcesses, 0);
        if (snapshot.IsInvalid || ProcessQuery.CreationTime(row.Pid) != row.Created)
            return [];

        var entries = new Dictionary<int, (int Parent, string Name)>();
        var entry = new ProcessEntry { Size = Marshal.SizeOf<ProcessEntry>() };
        if (!Process32FirstW(snapshot, ref entry))
            return [];
        do
        {
            entries[entry.Pid] = (entry.ParentPid, entry.Name);
        } while (Process32NextW(snapshot, ref entry));

        var parents = new List<string>();
        var visited = new HashSet<int> { row.Pid };
        var current = new ProcessKey(row.Pid, row.Created);
        while (parents.Count < 8 && entries.TryGetValue(current.Pid, out var child)
            && child.Parent > 0 && visited.Add(child.Parent)
            && entries.TryGetValue(child.Parent, out var parent))
        {
            var created = ProcessQuery.CreationTime(child.Parent);
            if (created == null || created > current.Created)
                break;
            parents.Add(parent.Name);
            current = new ProcessKey(child.Parent, created.Value);
        }
        parents.Reverse();
        return parents.ToArray();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public int Size, Usage, Pid;
        public nuint DefaultHeap;
        public int ModuleId, Threads, ParentPid, BasePriority, Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string Name;
    }

    [DllImport("kernel32.dll")]
    private static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint pid);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern bool Process32FirstW(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern bool Process32NextW(SafeFileHandle snapshot, ref ProcessEntry entry);
}
