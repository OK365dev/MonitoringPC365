using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MonitoringPC365;
using MonitoringPC365.Collector;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Windows.Interop;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        UiText.Initialize(UiText.ResolveLanguage(args, null));
        if (args is ["--article"])
            return ArticleScreens.Run();
        if (args is ["--article-m5", "--language", "cs" or "en"])
            return ArticleScreens.Run(m5: true);
        if (args is ["--clipboard-sandbox"] or ["--clipboard-sandbox", "--language", "cs" or "en"])
            return ClipboardSandbox.Run();
        if (args.Contains("--article-m5") || args.Contains("--clipboard-sandbox"))
            return 2;
        LocalizationChecks.Run();
        ClipboardChecks.Run();
        CheckRates();
        CheckMemory();
        CheckCache();
        CheckProcessView();
        CheckDisks();
        CheckHistory();
        CheckProcessDetails();
        CheckJournal();
        TraceLifetimeChecks.RunAsync().GetAwaiter().GetResult();
        Require(KernelCapture.IsNonPaging(0) && KernelCapture.IsNonPaging(0x01)
            && !KernelCapture.IsNonPaging(0x02) && !KernelCapture.IsNonPaging(0x43), "Paging I/O flag");
        int tid = GetCurrentThreadId();
        Require(ThreadOwner.Resolve(tid, DateTime.UtcNow.ToFileTimeUtc()) == Environment.ProcessId &&
            ThreadOwner.Resolve(tid, 1) == 0 && ThreadOwner.Resolve(-1, 1) == 0,
            "Thread owner or creation time validation");
        CheckTransferProtocol().GetAwaiter().GetResult();
        CheckLocalPipe().GetAwaiter().GetResult();
        CheckReaderShutdown().GetAwaiter().GetResult();
        Console.WriteLine("OK: process, memory and disk measurements, history bounds, ETW selection, IPC and Archify.");
        if (args.Contains("--live"))
            CheckWindows();
        if (args.Contains("--ui"))
            return CheckWindow();
        return 0;
    }

    internal static void Require(bool passed, string message)
    {
        if (!passed)
            throw new InvalidOperationException(message);
    }

    private static void CheckCache()
    {
        Require(CacheStats.FromCounters(0, 0, 0, 0) == new CacheStats(0, 0), "Valid zero cache counters");
        Require(CacheStats.FromCounters(null, 1, 2, 4L << 30) == new CacheStats(null, (4L << 30) + 3)
            && CacheStats.FromCounters(-1, 1, 2, 3) == new CacheStats(null, 6), "Independent cache values");
        var partial = new CacheStats(42, null);
        foreach (long? invalid in new long?[] { null, -1 })
            Require(CacheStats.FromCounters(42, invalid, 2, 3) == partial
                && CacheStats.FromCounters(42, 1, invalid, 3) == partial
                && CacheStats.FromCounters(42, 1, 2, invalid) == partial, "Incomplete standby groups");
        Require(CacheStats.FromCounters(42, long.MaxValue, 0, 1) == partial
            && CacheStats.FromCounters(42, long.MaxValue, long.MaxValue, long.MaxValue) == partial
            && CacheStats.FromCounters(42, long.MaxValue - 3, 1, 2).Standby == long.MaxValue, "Standby overflow");
    }

    private static void CheckMemory()
    {
        var stats = MemoryStats.FromPages(8192, 8, 2, 10, 12);
        Require(stats.Total == 65536 && stats.Available == 16384 && stats.Used == 49152
            && stats.Percent == 75 && stats.Committed == 81920 && stats.CommitLimit == 98304,
            "Physical and committed pages have distinct totals");
        var idle = MemoryStats.FromPages(4096, 8, 8, 0, 12);
        Require(idle.Percent == 0 && idle.Used == 0 && idle.Committed == 0 && Display.GiB(idle.Used) != "—",
            "Zero memory is a measurement");
        var full = MemoryStats.FromPages(4096, 8, 0, 12, 12);
        Require(full.Percent == 100 && full.Available == 0 && full.Committed == full.CommitLimit,
            "Fully utilized memory");
        var missing = MemoryStats.FromPages(0, 8, 2, 10, 12);
        Require(missing == default && missing.Percent == null && Display.GiB(missing.Used) == "—",
            "Invalid page size and unavailable memory");
        Require(MemoryStats.FromPages(4096, 8, 9, 10, 12) is { Used: null, Committed: 40960 }
            && MemoryStats.FromPages(4096, 8, 2, 13, 12) is { Percent: 75, Committed: null }
            && MemoryStats.FromPages(4096, 0, 0, 0, 0) == default
            && MemoryStats.FromPages(4096, ulong.MaxValue, 0, 0, 1UL << 51) == default,
            "Inconsistent counters and byte overflow");
        var sample = Empty(0) with
        {
            Rows = Enumerable.Range(1, 12).Reverse()
                .Select(pid => new ProcessRow("test", pid, pid / 2, null, null, null)).ToArray()
        };
        Require(sample.LargestWorkingSets().Select(row => row.Pid).SequenceEqual([12, 10, 11, 8, 9, 6, 7, 4, 5, 2]),
            "Ten largest working sets, ties broken by PID, no rate baseline required");
    }

    private static void CheckRates()
    {
        var key = new ProcessKey(12, 100);
        var baseline = new ProcessCounters("test", 12000, 0, 100, 100);
        var previous = new Dictionary<ProcessKey, ProcessCounters> { [key] = baseline };
        var current = baseline with { CpuTicks = TimeSpan.TicksPerSecond, Read = 1100, Written = 100 };
        var row = ProcessRow.Calculate(key, current, previous, 2, 4);
        Require(row.Read == 500 && row.Written == 0 && row.Cpu == 12.5, "Incorrect rates");
        var reused = ProcessRow.Calculate(new ProcessKey(12, 200), current, previous, 2, 4);
        Require(reused.Cpu == null && reused.Read == null && reused.Written == null, "Reused PID");
        var reset = ProcessRow.Calculate(key, current with { Read = 0, Written = null }, previous, 2, 4);
        Require(reset.Read == null && reset.Written == null && reset.Total == null, "Counters reset");
        Require(Display.Rate(null) == "—" && Display.Rate(0) != "—", "Missing rate");
    }

    private static void CheckJournal()
    {
        var journal = new DiskJournal();
        var end = DateTimeOffset.UtcNow;
        var from = end.AddSeconds(-10);
        long start = from.ToFileTime();
        var row = new ProcessRow("Writer", 7, 100, 1, 0, 100, Created: start - 100);
        var write = new Transfer(start + 100, 7, row.Created, row.Name, 1, "test.bin", true, 1024);
        journal.Start(new TraceBatch(start, 2, [write, write with { Write = false, Bytes = 200 },
            write with { Disk = null }, write with { Disk = 2 }, write with { Created = start - 1 },
            write with { Pid = 8 }, write with { FileTime = start }]));
        var report = journal.Report(from, end, "1 D:", row);
        Require(report.Physical.Single().Written == 1024 && report.Physical.Single().Read == 200,
            "Physical disk, range and process isolation");
        Require(report.Logical.Single().Written == 1024 && report.Summary().Contains("test.bin"),
            "Logical operations and file name");
        Require(report.Coverage.Contains(UiText.LanguageCode == "en" ? "lost events 2" : "ztráty 2"), "Lost events");
        Require(report.PhysicalWritten == 1024 && report.LogicalWritten == 1024 &&
            report.LargestKnownWrite()?.FirstWrite == write.FileTime, "Write totals and time");
        journal.Append(new TraceBatch(start, 2, [write with { FileTime = start + 40 },
            write with { FileTime = start + 120, Write = false, Path = "input.txt" }]));
        var updated = journal.Report(from, end, "1 D:", row);
        Require(updated.PhysicalWritten == 2048 && updated.Physical[0].FirstWrite == start + 40 &&
            updated.Physical[0].LastWrite == write.FileTime && updated.Physical[1].FirstWriteText == "—",
            "Out-of-order writes or read-only file");
        var trace = new ProcessTrace(row, end, [], report);
        Require(trace.Render().Contains("test.bin"), "ETW in Archify");
        journal.Stop();
        Require(!journal.Active && journal.Report(from, end, DiskStats.All, row).Physical.Length == 3,
            "Stopped journal preserves history");
        journal.Expire(end.AddHours(1).ToFileTime());
        Require(journal.Report(from, end, DiskStats.All).Physical.Length == 0, "Expired transfers");
    }

    private static async Task CheckTransferProtocol()
    {
        using var buffer = new MemoryStream();
        var transfer = new Transfer(3, 5, 1, "test", 0, "Zkouška.bin", false, 32);
        await TraceProtocol.SendAsync(buffer, new TraceBatch(1, 0, [transfer]), default);
        buffer.Position = 0;
        Require((await TraceProtocol.ReceiveAsync(buffer, default)).Transfers.Single() == transfer,
            "ETW frame round trip");
        using var oversized = new MemoryStream(BitConverter.GetBytes(int.MaxValue));
        try
        {
            await TraceProtocol.ReceiveAsync(oversized, default);
            throw new InvalidOperationException("Accepted oversized ETW frame");
        }
        catch (InvalidDataException) { }
    }

    private static async Task CheckLocalPipe()
    {
        Guid id = Guid.NewGuid();
        using var server = TracePipe.CreateServer(id);
        using var client = TracePipe.CreateClient(id);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var waiting = server.WaitForConnectionAsync(timeout.Token);
        await client.ConnectAsync(timeout.Token);
        await waiting;
        using var identity = WindowsIdentity.GetCurrent();
        var acl = server.GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));
        Require(acl.Count == 1 && acl[0]?.IdentityReference == identity.User &&
            TracePipe.IsOwnedByCurrentUser(client), "ETW account and pipe owner");
        Require(TraceProtocol.IsMonitor(client, Environment.ProcessId) &&
            TraceProtocol.IsCollector(server, Environment.ProcessId) &&
            !TraceProtocol.IsCollector(server, -1), "ETW peer validation");
        var receiving = TraceProtocol.ReceiveAsync(server, timeout.Token);
        await TraceProtocol.SendAsync(client, new TraceBatch(1, 0, []), timeout.Token);
        Require((await receiving).Transfers.Length == 0, "Heartbeat");
    }

    private static async Task CheckReaderShutdown()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        foreach (bool cancel in new[] { true, false })
        {
            Guid id = Guid.NewGuid();
            using var server = TracePipe.CreateServer(id);
            using var client = TracePipe.CreateClient(id);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(limit.Token);
            var journal = new DiskJournal();
            var reader = EtwReader.ReadAsync(server, Environment.ProcessId, journal, stop.Token);
            await client.ConnectAsync(limit.Token);
            await TraceProtocol.SendAsync(client, new TraceBatch(DateTime.UtcNow.ToFileTimeUtc(), 0, []), limit.Token);
            while (!journal.Active)
                await Task.Delay(10, limit.Token);
            if (cancel)
                stop.Cancel();
            else
                client.Dispose();
            try
            {
                await reader.WaitAsync(limit.Token);
                Require(cancel, "Unexpected end of ETW stream");
            }
            catch (OperationCanceledException) when (cancel && !limit.IsCancellationRequested) { }
            catch (IOException) when (!cancel) { }
        }
        Console.WriteLine("OK: ETW cancellation and collector disconnect.");
    }

    private static Sample Empty(long tick) =>
        new(DateTimeOffset.UnixEpoch.AddMilliseconds(tick), tick, new Dictionary<string, DiskStats>(), null, default, [], 0);

    private static void CheckProcessView()
    {
        ProcessRow[] rows = [new("Zero", 12, 100, 0, 0, 0), new("Writer", 123, 80, 5, 0, 350),
            new("Reader", 99, 500, 2, 100, 0), new("New", 4, 33, null, null, null)];
        var view = new ProcessView();
        Require(view.Apply(rows)[0].Pid == 123, "Default I/O ranking");
        view.OrderBy(ProcessSort.Io);
        Require(view.Apply(rows)[0].Pid == 12 && view.Apply(rows)[^1].Pid == 4, "Unknown last");
        view.SetSearch("12");
        Require(view.Apply(rows).Single().Pid == 12, "Exact PID for idle process");
        view.SetSearch(" reader.EXE ");
        Require(view.Apply(rows).Single().Pid == 99, "Process executable name");
        view.SetSearch("ER");
        view.Filter = ActivityFilter.Writing;
        Require(view.Apply(rows).Single().Pid == 123, "Name search and filter");
        view.Filter = ActivityFilter.Reading;
        Require(view.Apply(rows).Single().Pid == 99, "Reading filter");
        view.Filter = ActivityFilter.Cpu;
        view.OrderBy(ProcessSort.Ram);
        Require(view.Apply(rows).First().Pid == 99, "RAM leader");
        view.OrderBy(ProcessSort.Cpu);
        Require(view.Apply(rows).First().Pid == 123, "CPU leader");
    }

    private static Sample WithDisks(long tick, double read, double iops, double latency) =>
        Empty(tick) with { Disks = new Dictionary<string, DiskStats>
        {
            [DiskStats.All] = new(read + 1024, 0, 45, iops, latency),
            ["0"] = new(read, 0, 50, iops, latency),
            ["1"] = new(1024, 0, 40, 0, null)
        }};

    private static void CheckDisks()
    {
        Sample[] samples = [Empty(0), WithDisks(1000, 100, 2, 5), WithDisks(3000, 400, 4, 10), Empty(4000)];
        var stats = DiskStats.Average(samples, "0", samples[0], samples[^1]);
        Require(stats.Read == 300 && stats.LatencyMs == 9, "Weighted disk average");
        Require(DiskStats.Average(samples, "1", samples[0], samples[^1]).Read == 1024, "Disk isolation");
        Require(DiskStats.Average(samples, "2", samples[0], samples[^1]).Read == null, "Missing disk");
    }

    private static void CheckHistory()
    {
        var history = new History();
        for (int i = 0; i <= 3600; i++)
            history.Add(Empty(i * 500));
        Require(history.Samples.Count() == 3600 && history.Samples.First().Tick == 500, "Sample cap");
        history.Add(Empty(3_600_500));
        Require(history.Samples.First().Tick == 1000, "Expired sample");
        history.Add(Empty(8_000_000));
        Require(history.Samples.Count() == 1, "Sleep and resume");
        var many = Empty(9_000_000) with { Rows = new ProcessRow[1000] };
        for (int i = 0; i <= 2000; i++)
            history.Add(many with { Tick = many.Tick + i });
        Require(history.Samples.Count() == 2000, "Process history budget");
        Require(history.Expire(many.Tick + 3_602_000) && history.Latest == null &&
            !history.Samples.Any(), "Expiry while sampler is unavailable");
    }

    private static void CheckWindows()
    {
        using var sampler = new WindowsSampler();
        sampler.Capture();
        Thread.Sleep(1200);
        var sample = sampler.Capture();
        var disk = sample.Disk(DiskStats.All);
        Console.WriteLine($"PDH read={disk.Read}, write={disk.Written}, busy={disk.Busy}, IOPS={disk.Iops}, ms={disk.LatencyMs}, instances={sample.Disks.Count}, rows={sample.Rows.Length}");
        Require(sample.Ram is >= 0 and <= 100 && sample.Cpu is >= 0 and <= 100, "CPU/RAM missing");
        Console.WriteLine($"PDH resident bytes={sample.Cache.Resident}, standby bytes={sample.Cache.Standby}");
        Require(sample.Cache.Resident >= 0 && sample.Cache.Resident <= sample.Memory.Total
            && sample.Cache.Standby >= 0 && sample.Cache.Standby <= sample.Memory.Total, "Cache counters missing or inconsistent");
        Require(sample.Memory is { Total: > 0, Available: >= 0, Committed: > 0, CommitLimit: > 0 }
            && sample.Memory.Used + sample.Memory.Available == sample.Memory.Total
            && sample.Memory.Committed <= sample.Memory.CommitLimit, "System memory missing or inconsistent");
        Require(disk.Read >= 0 && disk.Written >= 0 && disk.Iops >= 0 && disk.Busy is >= 0 and <= 100, "Disk counters missing");
        Require(sample.Disks.Any(pair => pair.Key != DiskStats.All && pair.Value.Read >= 0), "No disk instance");
        Require(sample.Rows.Any(row => row.Total.HasValue),
            "No process I/O samples");
        var ownRow = sample.Rows.Single(row => row.Pid == Environment.ProcessId);
        Require(ownRow.ImagePath == Environment.ProcessPath, "Image path captured for the wrong process");
        var agent = sample.Rows.FirstOrDefault(row => row.Name == "AWCC.UCSubAgent");
        if (agent.ImagePath != null)
        {
            var detail = ProcessDetails.Read(agent);
            Console.WriteLine($"AWCC product={detail.Product}, signer={detail.Signature.Signer}, status={detail.Signature.Status}");
        }
    }

    private static void CheckProcessDetails()
    {
        var row = new ProcessRow("AWCC.UCSubAgent", 12, 1000, 0, 312, 0);
        var signature = new FileSignature(true, "Dell Technologies Inc.", "OK");
        var product = "Alienware Command Center";
        string cooling = UiText.LanguageCode == "en" ? "cooling" : "chlazení";
        Require(ProcessDetails.Explain(row.Name, product, row.Name, signature).Contains(cooling), "AWCC description");
        Require(!ProcessDetails.Explain(row.Name, product, row.Name, signature with { Verified = false }).Contains(cooling),
            "Unverified file treated as identified");
        Require(!ProcessDetails.Read(row).Signature.Verified, "Missing path");
        Require(ProcessDetails.ExplainIo(row).Contains(UiText.Get("Dialogs.NoWrites")), "Interpretation of zero writes");
        var query = ProcessDetails.SearchUri(row with { ImagePath = @"C:\Private Folder\test & #1.exe" });
        Require(query.AbsoluteUri == "https://www.google.com/search?q=test%20%26%20%231.exe", "Search escaping or privacy");
        Require(ProcessDetails.SearchName(row) == row.Name, "Search without image path");
        var diagram = new ProcessTrace(row with { Name = "<script>unsafe" }, DateTimeOffset.Now, ["worker.exe"]).Render();
        Require(!diagram.Contains("<script>unsafe") && !diagram.Contains("MPC_PROCESS_NAME_00000")
            && diagram.Contains("worker.exe") && diagram.Contains("312 B/s"), "Trace data isolation");
    }

    private static void CheckCacheGaps()
    {
        var chart = new TrendChart { Metric = Metric.CacheHistory };
        chart.Update([
            Empty(0), Empty(1000) with { Cache = new(4096, null) }, Empty(2000),
            Empty(3000) with { Cache = new(0, null) },
            Empty(7000) with { Cache = new(2048, null) }
        ], null, null);
        chart.Measure(new Size(400, 120));
        chart.Arrange(new Rect(0, 0, 400, 120));
        var dots = VisualTreeHelper.GetDrawing(chart).Children.OfType<GeometryDrawing>()
            .Select(d => d.Geometry).OfType<EllipseGeometry>().OrderBy(e => e.Center.X).ToArray();
        Require(dots.Length == 3 && dots[0].Center.Y < dots[2].Center.Y && dots[2].Center.Y < dots[1].Center.Y,
            "Isolated cache values including zero must remain visible across missing samples and long gaps");
    }

    private static int CheckWindow()
    {
        var app = new Application();
        CheckCacheGaps();
        var window = new MainWindow();
        var old = Empty(Environment.TickCount64 - 3_700_000) with
        {
            Cache = new(0, 6L << 20),
            Memory = MemoryStats.FromPages(4096, 1048576, 262144, 1310720, 1572864)
        };
        window.Present(old);
        window.Present(WithDisks(old.Tick + 500, 0, 0, 0));
        window.SelectSample(old);
        window.MemoryTab.IsChecked = true;
        Require(window.ResidentCache.Text == Display.Bytes(0) && window.StandbyMemory.Text == Display.Bytes(6L << 20),
            "Historical cache snapshot");
        Require(window.UsedMemory.Text == Display.GiB(3L << 30) && window.TotalMemory.Text == Display.GiB(4L << 30)
            && window.AvailableMemory.Text == Display.GiB(1L << 30)
            && window.CommitMemory.Text == $"{Display.GiB(5L << 30)} / {Display.GiB(6L << 30)}",
            "Historical memory snapshot");
        Require(window.Live.Visibility == Visibility.Visible
            && window.Reads.Text == "—", "History selection");
        window.Live.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Require(window.UsedMemory.Text == "—" && window.CommitMemory.Text == "— / —", "Missing memory after resume");
        Require(window.ResidentCache.Text == "—" && window.StandbyMemory.Text == "—", "Missing cache after resume");
        window.OverviewTab.IsChecked = true;
        Require(window.Live.Visibility == Visibility.Collapsed && window.Reads.Text.Contains("KiB/s"),
            "Back to live");
        window.SelectSample(old);
        window.Present(Empty(old.Tick + 60_000));
        Require(window.Live.Visibility == Visibility.Collapsed, "Selection expired");
        window.Pause.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        window.Present(Empty(old.Tick + 3_660_000));
        Require(window.Pause.Content.Equals(UiText.Get("Main.Pause")), "Expired paused snapshot");
        CheckPause(window);
        window.MaintainHistory(Environment.TickCount64 + 7_200_000, DateTime.UtcNow.AddHours(2).ToFileTimeUtc());
        Require(window.WorkingSets.ItemsSource == null && window.UsedMemory.Text == "—"
            && window.ResidentCache.Text == "—" && window.StandbyMemory.Text == "—"
            && window.Rows.ItemsSource == null && !window.Pause.IsEnabled && !window.OpenFiles.IsEnabled
            && window.Reads.Text == "—" && window.Live.Visibility == Visibility.Collapsed, "Stale UI after timeout");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            bool measured = window.Rows.Items.Count > 0 && window.Reads.Text != "—"
                && window.CpuText.Text != "—" && window.RamText.Text != "—";
            Console.WriteLine($"Window: {window.Rows.Items.Count} rows, live metrics={measured}");
            if (measured)
            {
                window.MemoryTab.IsChecked = true;
                window.UpdateLayout();
                var chartPeer = UIElementAutomationPeer.CreatePeerForElement(window.MemoryHistory);
                var cachePeer = UIElementAutomationPeer.CreatePeerForElement(window.CacheHistory);
                Require(cachePeer != null && cachePeer.IsKeyboardFocusable()
                    && cachePeer.GetName() == UiText.Get("Main.CacheChart")
                    && window.CacheHistory.ActualHeight > 70 && window.ResidentCache.Text != "—"
                    && window.StandbyMemory.Text != "—", "Live cache view");
                Require(chartPeer != null && chartPeer.IsKeyboardFocusable()
                    && chartPeer.GetName() == UiText.Get("Main.MemoryChart"),
                    "Accessible memory chart name and focus");
                Require(window.MemoryHistory.IsVisible && !window.Disk.IsVisible && window.UsedMemory.Text != "—"
                    && window.CommitMemory.Text != "— / —" && window.WorkingSets.Items.Count > 0,
                    "Live memory view");
                window.OverviewTab.IsChecked = true;
                window.UpdateLayout();
                CheckAboutWindow(window);
                ClipboardChecks.CheckWindow(window);
                CheckDetailWindow(window);
                CheckFileWindow(window);
            }
            app.Shutdown(measured ? 0 : 1);
        };
        timer.Start();
        return app.Run(window);
    }

    private static void CheckAboutWindow(MainWindow window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        const uint getIcon = 0x007F; // WM_GETICON, small and large icons for the actual HWND.
        Require(SendMessageW(handle, getIcon, 0, 0) != 0 && SendMessageW(handle, getIcon, 1, 0) != 0,
            "Missing native window icon");
        bool verified = false;
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            var about = window.OwnedWindows.OfType<AboutWindow>().Single();
            var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(MainWindow).Assembly.Location);
            about.LanguageChoice.SelectedValue = Equals(about.LanguageChoice.SelectedValue, "en") ? "cs" : "en";
            verified = about.IsVisible && about.Icon != null && window.Icon != null
                && about.Title == UiText.Get("Dialogs.About")
                && about.LanguageStatus.Text == UiText.Get("Dialogs.NextLaunch")
                && about.AuthorText.Text == "Radek Vlach & Codex"
                && info.ProductVersion != null && about.VersionText.Text == UiText.Format("Dialogs.AppVersion", info.ProductVersion.Split('+')[0])
                && about.AuthorText.ActualWidth >= about.AuthorText.DesiredSize.Width;
            about.Close();
        });
        window.About.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(verified, "About window metadata or icons missing");
        Console.WriteLine("OK: About dialog, version, authors and icons.");
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SendMessageW(nint window, uint message, nint parameter, nint data);

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetCurrentThreadId();

    private static void CheckFileWindow(MainWindow window)
    {
        var physical = new DiskActivity("test", 42, 0, "file.bin", 512, 0, 1, true);
        var logical = physical with { Disk = null, Written = 1024 };
        var report = new DiskReport("test", [physical], [logical]);
        var view = new FileActivityWindow(() => report, null) { Owner = window };
        view.Show();
        Require(view.Title == UiText.Get("Dialogs.EtwFiles"), "ETW window language");
        view.UpdateLayout();
        Require(view.Files.Items.Count == 1 && physical.Equals(view.Files.Items[0]), "Physical view");
        view.Logical.IsChecked = true;
        Require(view.Files.Items.Count == 1 && logical.Equals(view.Files.Items[0]), "Logical view");
        view.Close();
        Console.WriteLine("OK: ETW physical and logical tables.");
    }

    private static void CheckDetailWindow(MainWindow window)
    {
        window.Pause.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var rows = window.Rows.Items.Cast<ProcessRow>();
        var target = rows.FirstOrDefault(row => row.Name == "AWCC.UCSubAgent" && row.ImagePath != null);
        if (target.ImagePath == null)
            target = rows.First(row => row.Pid == Environment.ProcessId);
        window.Search.Text = target.Pid.ToString();
        window.UpdateLayout();
        var item = (ListBoxItem)window.Rows.ItemContainerGenerator.ContainerFromIndex(0);
        bool loaded = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        int attempts = 0;
        timer.Tick += (_, _) =>
        {
            var dialog = window.OwnedWindows.OfType<ProcessDetailsWindow>().Single();
            if (dialog.DataContext is not ProcessDetails && ++attempts < 80)
                return;
            timer.Stop();
            loaded = dialog.Title == UiText.Get("Dialogs.ProcessDetails")
                && dialog.ProcessTitle.Text == target.Name && dialog.ImagePath.Text == target.ImagePath
                && dialog.DataContext is ProcessDetails && dialog.WebSearch.IsEnabled && dialog.ShowTrace.IsEnabled;
            if (loaded)
                loaded = CheckTraceWindow(dialog, target);
            dialog.Close();
        };
        timer.Start();
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent });
        timer.Stop();
        Require(loaded, "Click did not open the correct details");
        Console.WriteLine("OK: process detail opened from a row and loaded file information.");
    }

    private static bool CheckTraceWindow(ProcessDetailsWindow dialog, ProcessRow target)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        bool rendered = false;
        int attempts = 0;
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            var trace = dialog.OwnedWindows.OfType<TraceWindow>().Single();
            if (trace.Viewer.CoreWebView2 is { } browser)
            {
                string text = await browser.ExecuteScriptAsync("document.getElementById('node-process')?.textContent");
                rendered = text.Contains(target.Name.Split('.')[0], StringComparison.OrdinalIgnoreCase)
                    && text.Contains(target.Pid.ToString());
                if (rendered)
                {
                    string language = await browser.ExecuteScriptAsync("document.documentElement.lang");
                    Require(language == $"\"{UiText.LanguageCode}\"", "Archify language");
                    Require(browser.Profile.IsInPrivateModeEnabled && !browser.Settings.AreHostObjectsAllowed
                        && !browser.Settings.IsWebMessageEnabled && !browser.Settings.AreDevToolsEnabled,
                        "Unexpected WebView2 profile or host integration");
                    Console.WriteLine("OK: private WebView2 profile and disabled host integration.");
                }
            }
            else if (trace.Content is TextBlock error)
            {
                Console.WriteLine(error.Text);
                attempts = 39;
            }
            if (rendered || ++attempts == 40)
            {
                Console.WriteLine($"Embedded Archify diagram rendered={rendered}");
                trace.Close();
            }
            else
                timer.Start();
        };
        timer.Start();
        dialog.ShowTrace.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        timer.Stop();
        return rendered;
    }

    private static void CheckPause(MainWindow window)
    {
        long start = Environment.TickCount64 - 600;
        var first = WithDisks(start, 2048, 2, 10) with
        {
            Cache = new(4096, null),
            Memory = MemoryStats.FromPages(4096, 1048576, 262144, 1310720, 1572864),
            Rows = [new("Reader", 2, 20, 2, 15, 0), new("Writer", 1, 12, 1, 0, 30)]
        };
        window.Present(first);
        window.Pause.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        var frozen = window.Rows.ItemsSource;
        var last = WithDisks(start + 300, 8192, 4, 20);
        window.Present(last);
        Require(ReferenceEquals(frozen, window.Rows.ItemsSource) && window.Reads.Text == Display.Rate(3072), "Freeze");
        Require(window.ResidentCache.Text == Display.Bytes(4096) && window.StandbyMemory.Text == "—", "Frozen partial cache");
        window.Search.Text = "reader";
        Require(window.Rows.Items.Count == 1, "Search while paused");
        window.Filter.SelectedIndex = 3;
        Require(window.Rows.Items.Count == 0, "Filter while paused");
        Require(window.UsedMemory.Text == Display.GiB(3L << 30) && window.WorkingSets.Items.Count == 2
            && ((ProcessRow)window.WorkingSets.Items[0]).Pid == 2, "Frozen system ranking ignores overview filter");
        window.Search.Clear();
        window.Filter.SelectedIndex = 0;
        var cpu = (System.Windows.Controls.Button)window.Headers.Children[2];
        cpu.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Require(((ProcessRow)window.Rows.Items[0]).Pid == 2, "Sort while paused");
        window.DiskPicker.SelectedValue = "0";
        Require(window.Reads.Text == Display.Rate(2048), "Disk selection");
        window.Pause.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Require(window.Reads.Text == Display.Rate(8192) && window.Rows.Items.Count == 0, "Resume to latest");
        window.SelectInterval(first, last);
        Require(window.ResidentCache.Text == "—" && window.StandbyMemory.Text == "—", "Cache at interval end");
        Require(window.WorkingSets.Items.Count == 0 && window.UsedMemory.Text == "—", "Memory at interval end");
        Require(window.DiskTime.Text.Contains(UiText.LanguageCode == "en" ? "Average" : "Průměr")
            && window.Reads.Text == Display.Rate(8192), "Interval display");
        window.SelectSample(null);
        window.DiskPicker.SelectedIndex = 0;
    }
}
