using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace MonitoringPC365.Collector;

public static class ProcessQuery
{
    private const uint QueryLimitedInformation = 0x1000;

    public static SafeProcessHandle Open(int pid) => OpenProcess(QueryLimitedInformation, false, pid);

    public static long? CreationTime(int pid)
    {
        using var handle = Open(pid);
        if (handle.IsInvalid || !GetProcessTimes(handle, out long start, out _, out _, out _))
            return null;
        return start;
    }

    public static string? ImagePath(SafeProcessHandle handle)
    {
        int size = 512;
        var path = new StringBuilder(size);
        if (QueryFullProcessImageNameW(handle, 0, path, ref size))
            return path.ToString();
        const int insufficientBuffer = 122;
        if (Marshal.GetLastWin32Error() != insufficientBuffer)
            return null;
        size = 32768;
        path.EnsureCapacity(size);
        return QueryFullProcessImageNameW(handle, 0, path, ref size) ? path.ToString() : null;
    }

    [DllImport("kernel32.dll")]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, uint flags,
        StringBuilder path, ref int size);

    [DllImport("kernel32.dll")]
    public static extern bool GetProcessTimes(SafeProcessHandle process, out long created,
        out long exited, out long kernel, out long user);
}
