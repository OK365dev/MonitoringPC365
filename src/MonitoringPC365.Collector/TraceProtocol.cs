using System.Buffers.Binary;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace MonitoringPC365.Collector;

public sealed record Transfer(long FileTime, int Pid, long Created, string ProcessName,
    int? Disk, string Path, bool Write, int Bytes);

public sealed record TraceBatch(long Started, long Lost, Transfer[] Transfers);

public static class TraceProtocol
{
    private const int MaxFrame = 1024 * 1024;
    internal const int MaxNameLength = 128;
    internal const int MaxPathLength = 1024;
    public const int BatchLimit = 96;
    public static string PipeName(Guid id) => $"MonitoringPC365-{id:N}";

    public static async Task SendAsync(Stream stream, TraceBatch batch, CancellationToken token)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(batch);
        if (bytes.Length > MaxFrame)
            throw new InvalidDataException();
        await stream.WriteAsync(BitConverter.GetBytes(bytes.Length), token);
        await stream.WriteAsync(bytes, token);
    }

    public static async Task<TraceBatch> ReceiveAsync(Stream stream, CancellationToken token)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        int length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is <= 0 or > MaxFrame)
            throw new InvalidDataException();
        byte[] buffer = new byte[length];
        await stream.ReadExactlyAsync(buffer, token);
        var batch = JsonSerializer.Deserialize<TraceBatch>(buffer);
        if (batch?.Transfers == null || batch.Transfers.Length > BatchLimit || batch.Lost < 0 ||
            batch.Started <= 0 || batch.Started > DateTime.MaxValue.ToFileTimeUtc() ||
            batch.Transfers.Any(t => t == null || t.Path == null ||
                t.FileTime <= 0 || t.FileTime > DateTime.MaxValue.ToFileTimeUtc() ||
                t.ProcessName == null || t.Bytes < 0 || t.Path.Length > MaxPathLength ||
                t.ProcessName.Length > MaxNameLength))
            throw new InvalidDataException();
        return batch;
    }

    public static bool IsCollector(NamedPipeServerStream pipe, int expectedPid) =>
        GetNamedPipeClientProcessId(pipe.SafePipeHandle, out int pid) && pid == expectedPid;

    internal static bool IsMonitor(NamedPipeClientStream pipe, int expectedPid) =>
        GetNamedPipeServerProcessId(pipe.SafePipeHandle, out int pid) && pid == expectedPid;

    [DllImport("kernel32.dll")]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out int pid);

    [DllImport("kernel32.dll")]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out int pid);
}
