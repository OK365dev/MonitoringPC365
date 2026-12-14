using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MonitoringPC365.Collector;

internal static class ThreadOwner
{
    // ETW may have missed the start of a thread already running when capture began.
    // Ask only about a live thread which existed when the event occurred.
    internal static int Resolve(int threadId, long eventTime)
    {
        if (threadId <= 0)
            return 0;
        const uint queryLimitedInformation = 0x0800;
        using var thread = OpenThread(queryLimitedInformation, false, threadId);
        if (thread.IsInvalid || !GetThreadTimes(thread, out long created, out _, out _, out _)
            || created <= 0 || created > eventTime)
            return 0;

        return GetProcessIdOfThread(thread);
    }

    [DllImport("kernel32.dll")]
    private static extern SafeFileHandle OpenThread(uint access, bool inherit, int threadId);

    [DllImport("kernel32.dll")]
    private static extern int GetProcessIdOfThread(SafeFileHandle thread);

    [DllImport("kernel32.dll")]
    private static extern bool GetThreadTimes(SafeFileHandle thread, out long created, out long exited,
        out long kernel, out long user);
}
