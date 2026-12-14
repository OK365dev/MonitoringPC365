using System.Threading.Channels;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;
using Keywords = Microsoft.Diagnostics.Tracing.Parsers.KernelTraceEventParser.Keywords;

namespace MonitoringPC365.Collector;

internal sealed class KernelCapture
{
    private readonly ProcessIdentities identities = new();
    private readonly Channel<Transfer> pending = Channel.CreateBounded<Transfer>(
        new BoundedChannelOptions(16384) { SingleReader = true, SingleWriter = true });
    private long dropped;

    internal static async Task RunAsync(Stream output, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var session = new TraceEventSession($"MonitoringPC365-{Guid.NewGuid():N}",
            TraceEventSessionOptions.NoRestartOnCreate);
        session.EnableKernelProvider(Keywords.Process | Keywords.Thread | Keywords.DiskIO |
            Keywords.DiskIOInit | Keywords.DiskFileIO | Keywords.FileIO | Keywords.FileIOInit);
        var capture = new KernelCapture();
        var source = session.Source;
        capture.Subscribe(source.Kernel);
        var reader = Task.Run(() => source.Process());
        try
        {
            await capture.PumpAsync(output, session, reader, token);
        }
        finally
        {
            session.Stop(true);
            source.StopProcessing();
            await reader;
        }
    }

    private void Subscribe(KernelTraceEventParser kernel)
    {
        kernel.ProcessStart += e => identities.Remove(e.ProcessID);
        kernel.ProcessStop += e => identities.Remove(e.ProcessID);
        kernel.DiskIORead += e => Record(e, e.DiskNumber, e.FileName, false, e.TransferSize);
        kernel.DiskIOWrite += e => Record(e, e.DiskNumber, e.FileName, true, e.TransferSize);
        kernel.FileIORead += e =>
        {
            if (IsNonPaging(e.IoFlags))
                Record(e, null, e.FileName, false, e.IoSize);
        };
        kernel.FileIOWrite += e =>
        {
            if (IsNonPaging(e.IoFlags))
                Record(e, null, e.FileName, true, e.IoSize);
        };
    }

    // IRP_PAGING_IO (wdm.h). A cache flush can cause a second FileIO event
    // for the original write. All actual DiskIO transfers stay visible.
    internal static bool IsNonPaging(int ioFlags) => (ioFlags & 0x00000002) == 0;

    private void Record(TraceEvent e, int? disk, string? path, bool write, int size)
    {
        if (size <= 0 ||
            path?.StartsWith(@"\Device\NamedPipe\", StringComparison.OrdinalIgnoreCase) == true)
            return;

        long timestamp = e.TimeStamp.ToFileTimeUtc();
        int pid = e.ProcessID;
        if (pid == -1)
            pid = ThreadOwner.Resolve(e.ThreadID, timestamp);
        if (pid == Environment.ProcessId)
            return;
        var identity = identities.Resolve(pid, timestamp);
        if (string.IsNullOrEmpty(path) || path.Length > TraceProtocol.MaxPathLength)
            path = "";
        var transfer = new Transfer(timestamp, pid, identity.Created, identity.Name,
            disk, path, write, size);
        if (!pending.Writer.TryWrite(transfer))
            Interlocked.Increment(ref dropped);
    }

    private async Task PumpAsync(Stream output, TraceEventSession session, Task reader, CancellationToken token)
    {
        long started = DateTime.UtcNow.ToFileTimeUtc();
        long lost = 0;
        long lastUpdate = 0;
        var batch = new List<Transfer>(TraceProtocol.BatchLimit);
        while (!reader.IsCompleted)
        {
            token.ThrowIfCancellationRequested();
            if (Environment.TickCount64 - lastUpdate >= 1000)
            {
                lost = session.EventsLost;
                lastUpdate = Environment.TickCount64;
            }
            batch.Clear();
            while (batch.Count < TraceProtocol.BatchLimit && pending.Reader.TryRead(out var transfer))
                batch.Add(transfer);

            // Empty frames detect a disconnected UI even while the machine is idle.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await TraceProtocol.SendAsync(output, new TraceBatch(started, lost + Interlocked.Read(ref dropped),
                batch.ToArray()), timeout.Token);
            if (batch.Count < TraceProtocol.BatchLimit)
            {
                // Wake immediately on a new burst, retaining a heartbeat during idle periods.
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
                idle.CancelAfter(TimeSpan.FromMilliseconds(500));
                try
                {
                    if (await pending.Reader.WaitToReadAsync(idle.Token))
                        await Task.Delay(5, token);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            }
        }
    }
}
