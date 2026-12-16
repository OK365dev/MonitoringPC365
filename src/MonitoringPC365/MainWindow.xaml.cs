using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace MonitoringPC365;

public partial class MainWindow : Window
{
    private readonly CancellationTokenSource stop = new();
    private readonly DispatcherTimer maintenance = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly History history = new();
    private readonly DiskJournal journal = new();
    private CancellationTokenSource? tracing;
    private readonly ProcessView processes = new();
    private readonly Dictionary<Button, string> headerLabels = new();
    private Sample? selected;
    private Sample? intervalStart;
    private Sample? pausedAt;
    private Sample? displayed;
    private long firstVisibleTick;
    private int minutes = 1;
    private bool failed;

    public MainWindow()
    {
        InitializeComponent();
        Cpu.Metric = Metric.Cpu;
        Ram.Metric = Metric.Ram;
        MemoryHistory.Metric = Metric.MemoryHistory;
        MemoryHistory.Picked += SelectSample;
        MemoryHistory.IntervalPicked += SelectInterval;
        CacheHistory.Metric = Metric.CacheHistory;
        CacheHistory.Picked += SelectSample;
        CacheHistory.IntervalPicked += SelectInterval;
        Disk.Picked += SelectSample;
        Disk.IntervalPicked += SelectInterval;
        DiskPicker.Items.Add(new DiskOption(DiskStats.All, UiText.Get("Main.AllDisks")));
        DiskPicker.SelectedIndex = 0;
        foreach (var header in Headers.Children.OfType<Button>())
            headerLabels.Add(header, (string)header.Content);
        ShowSortDirection();
        maintenance.Tick += (_, _) => MaintainHistory(Environment.TickCount64, DateTime.UtcNow.ToFileTimeUtc());
        Loaded += Start;
        Closed += (_, _) =>
        {
            maintenance.Stop();
            tracing?.Cancel();
            stop.Cancel();
            stop.Dispose();
        };
    }

    private async void Start(object sender, RoutedEventArgs e)
    {
        Loaded -= Start;
        maintenance.Start();
        var token = stop.Token;
        try
        {
            await Task.Run(() => CollectAsync(token), token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception
            or InvalidOperationException or UnauthorizedAccessException)
        {
            failed = true;
            Status.Text = UiText.Get("Main.CollectionFailed");
        }
    }

    private async Task CollectAsync(CancellationToken token)
    {
        using var sampler = new WindowsSampler();
        sampler.Capture(); // Establish baselines for cumulative counters.
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(token))
        {
            var sample = sampler.Capture();
            await Dispatcher.InvokeAsync(() => Present(sample),
                System.Windows.Threading.DispatcherPriority.Background, token);
        }
    }

    internal void Present(Sample sample)
    {
        history.Add(sample);
        OpenFiles.IsEnabled = true;
        Pause.IsEnabled = true;
        RefreshHistory();
    }

    internal void MaintainHistory(long tick, long fileTime)
    {
        journal.Expire(fileTime);
        if (tracing != null && !tracing.IsCancellationRequested)
            Etw.Content = journal.Active ? journal.Status : UiText.Get("Main.CancelEtw");
        if (!history.Expire(tick))
            return;
        if (history.Latest == null)
            ClearExpiredView();
        else
            RefreshHistory();
    }

    private void ClearExpiredView()
    {
        displayed = null;
        Resume();
        Pause.IsEnabled = OpenFiles.IsEnabled = false;
        Live.Visibility = NoMatches.Visibility = Visibility.Collapsed;
        Rows.ItemsSource = null;
        ShowMemory(null);
        foreach (var chart in new[] { Disk, Cpu, Ram, MemoryHistory, CacheHistory })
            chart.Update([], null, null);
        DiskTime.Text = ProcessTime.Text = Coverage.Text = "";
        Reads.Text = Writes.Text = CpuText.Text = RamText.Text = "—";
        Activity.Text = UiText.Get("Main.ActivityEmpty");
        Operations.Text = UiText.Get("Main.OperationsEmpty");
        Latency.Text = UiText.Get("Main.LatencyEmpty");
        if (!failed)
            Status.Text = UiText.Get("Main.Waiting");
    }

    private void RefreshHistory()
    {
        if (pausedAt != null && history.OldestTick <= firstVisibleTick)
            return;
        if (pausedAt != null && history.OldestTick > pausedAt.Tick)
            Resume();
        else
            Refresh();
    }

    private void ShowAbout(object sender, RoutedEventArgs e) =>
        new AboutWindow { Owner = this }.ShowDialog();

    private void ShowClipboard(object sender, RoutedEventArgs e) =>
        new ClipboardPreviewWindow { Owner = this }.ShowDialog();

    private async void ToggleEtw(object sender, RoutedEventArgs e)
    {
        if (tracing != null)
        {
            tracing.Cancel();
            Etw.IsEnabled = false;
            return;
        }

        using var session = new CancellationTokenSource();
        tracing = session;
        Etw.Content = UiText.Get("Main.CancelEtw");
        Etw.ToolTip = null;
        string? failure = null;
        try
        {
            await Task.Run(() => EtwReader.RunAsync(journal, session.Token));
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            failure = UiText.Get("Main.EtwCancelled");
        }
        catch (OperationCanceledException) when (session.IsCancellationRequested) { }
        catch (Exception ex) when (ex is CollectorException or TimeoutException)
        {
            failure = UiText.Format("Main.EtwFailure", ex.Message);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException
            or UnauthorizedAccessException or System.IO.IOException or System.IO.InvalidDataException
            or OperationCanceledException or System.Text.Json.JsonException)
        {
            failure = UiText.Get("Main.EtwUnavailable");
        }
        finally
        {
            tracing = null;
            Etw.IsEnabled = true;
            Etw.Content = UiText.Get("Main.StartEtw");
            Etw.ToolTip = UiText.Get("Main.StartEtwHint");
        }
        if (failure != null && IsVisible)
            MessageBox.Show(this, failure, UiText.Get("Main.Title"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private Func<DiskReport> FileSelection(ProcessRow? process)
    {
        var end = displayed!.Time;
        var start = intervalStart?.Time ?? end.AddSeconds(-10);
        string disk = Disk.DiskName;
        return () => journal.Report(start, end, disk, process);
    }

    private void ShowFiles(object sender, RoutedEventArgs e)
    {
        if (displayed != null)
            new FileActivityWindow(FileSelection(null), null) { Owner = this }.ShowDialog();
    }

    private void TogglePause(object sender, RoutedEventArgs e)
    {
        if (pausedAt != null)
        {
            Resume();
            return;
        }
        pausedAt = history.Latest;
        Pause.Content = UiText.Get("Main.Resume");
        Pause.ToolTip = UiText.Get("Main.ResumeHint");
        Refresh();
    }

    private void Resume()
    {
        pausedAt = null;
        Pause.Content = UiText.Get("Main.Pause");
        Pause.ToolTip = UiText.Get("Main.PauseHint");
        selected = null;
        intervalStart = null;
        Refresh();
    }

    private void DiskChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DiskPicker.SelectedItem is DiskOption option)
            Disk.DiskName = option.Name;
        Refresh();
    }

    private void RangeChanged(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is RadioButton { Tag: string value })
            minutes = int.Parse(value);
        Refresh();
    }

    private void SortChanged(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not Button { Tag: string value })
            return;
        processes.OrderBy(Enum.Parse<ProcessSort>(value));
        ShowSortDirection();
        ShowRows();
    }

    private void ShowSortDirection()
    {
        foreach (var (header, label) in headerLabels)
        {
            bool active = header.Tag.ToString() == processes.Sort.ToString();
            string arrow = processes.Descending ? " ↓" : " ↑";
            header.Content = active ? label + arrow : label;
        }
    }

    private void FiltersChanged(object sender, RoutedEventArgs e)
    {
        if (Search == null || Filter?.SelectedItem is not ComboBoxItem { Tag: string activity })
            return;
        processes.SetSearch(Search.Text);
        processes.Filter = Enum.Parse<ActivityFilter>(activity);
        ShowRows();
    }

    private void ClearFilters(object sender, RoutedEventArgs e)
    {
        Search.Clear();
        Filter.SelectedIndex = 0;
    }

    private void ShowRows()
    {
        if (displayed == null)
            return;
        var matches = processes.Apply(displayed.Rows);
        Rows.ItemsSource = matches;
        NoMatches.Visibility = matches.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Coverage.Text = UiText.Format("Main.Coverage", matches.Length, displayed.Rows.Length, displayed.Skipped);
    }

    private void BackToLive(object sender, RoutedEventArgs e) => Resume();

    private void ProcessClicked(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBoxItem { DataContext: ProcessRow row })
            return;
        e.Handled = true;
        Rows.SelectedItem = row;
        OpenDetails(row);
    }

    private void ProcessKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Rows.SelectedItem is not ProcessRow row)
            return;
        e.Handled = true;
        OpenDetails(row);
    }

    private void OpenDetails(ProcessRow row)
    {
        if (displayed != null)
            new ProcessDetailsWindow(row, displayed.Time, FileSelection(row)) { Owner = this }.ShowDialog();
    }

    internal void SelectInterval(Sample start, Sample end)
    {
        intervalStart = start;
        selected = end;
        Refresh();
    }

    internal void SelectSample(Sample? sample)
    {
        if (sample == null && pausedAt != null)
        {
            Resume();
            return;
        }
        intervalStart = null;
        selected = sample;
        Refresh();
    }

    private void Refresh()
    {
        var latest = pausedAt ?? history.Latest;
        if (latest == null)
            return;

        var visible = history.Samples.Where(s => s.Tick <= latest.Tick && latest.Tick - s.Tick < minutes * 60_000L).ToArray();
        firstVisibleTick = visible[0].Tick;
        if (selected?.Tick < firstVisibleTick)
            selected = null;
        if (intervalStart?.Tick < firstVisibleTick)
            intervalStart = null;
        var current = selected ?? latest;
        foreach (var name in current.Disks.Keys.Order())
        {
            if (!DiskPicker.Items.Cast<DiskOption>().Any(item => item.Name == name))
                DiskPicker.Items.Add(new DiskOption(name, UiText.Format("Main.Disk", name)));
        }
        Disk.Update(visible, selected, intervalStart);
        Cpu.Update(visible, selected, intervalStart);
        Ram.Update(visible, selected, intervalStart);
        MemoryHistory.Update(visible, selected, intervalStart);
        CacheHistory.Update(visible, selected, intervalStart);
        ShowDisk(visible, current);
        CpuText.Text = Percent(current.Cpu);
        RamText.Text = Percent(current.Ram);
        Live.Visibility = selected != null && pausedAt == null ? Visibility.Visible : Visibility.Collapsed;
        if (!ReferenceEquals(current, displayed))
        {
            displayed = current;
            ProcessTime.Text = current.Time.ToString("HH:mm:ss");
            ShowMemory(current);
            ShowRows();
        }
    }

    private void ShowMemory(Sample? current)
    {
        var memory = current?.Memory ?? default;
        UsedMemory.Text = Display.GiB(memory.Used);
        AvailableMemory.Text = Display.GiB(memory.Available);
        TotalMemory.Text = Display.GiB(memory.Total);
        ResidentCache.Text = current?.Cache.Resident is long resident ? Display.Bytes(resident) : "—";
        StandbyMemory.Text = current?.Cache.Standby is long standby ? Display.Bytes(standby) : "—";
        CommitMemory.Text = $"{Display.GiB(memory.Committed)} / {Display.GiB(memory.CommitLimit)}";
        WorkingSets.ItemsSource = current?.LargestWorkingSets();
        MemoryCoverage.Text = current == null ? "" :
            UiText.Format("Main.Coverage", WorkingSets.Items.Count, current.Rows.Length, current.Skipped);
    }

    private void ShowDisk(Sample[] visible, Sample current)
    {
        var stats = intervalStart == null ? current.Disk(Disk.DiskName)
            : DiskStats.Average(visible, Disk.DiskName, intervalStart, current);
        DiskTime.Text = intervalStart == null ? current.Time.ToString("HH:mm:ss")
            : UiText.Format("Main.Average", intervalStart.Time, current.Time);
        Reads.Text = Display.Rate(stats.Read);
        Writes.Text = Display.Rate(stats.Written);
        Activity.Text = UiText.Format("Main.Activity", Percent(stats.Busy));
        Operations.Text = stats.Iops is double iops ? UiText.Format("Main.Operations", iops) : UiText.Get("Main.OperationsEmpty");
        Latency.Text = stats.LatencyMs is double ms ? UiText.Format("Main.Latency", ms) : UiText.Get("Main.LatencyEmpty");
        if (failed)
            return;
        string mode = pausedAt != null ? UiText.Get("Main.Paused") : selected == null ? UiText.Get("Main.Live") : UiText.Get("Main.History");
        Status.Text = stats.Read == null || stats.Written == null
            ? UiText.Format("Main.NoDiskData", mode) : UiText.Format("Main.Status", mode, current.Time);
    }

    private sealed record DiskOption(string Name, string Label);
    private static string Percent(double? value) => value.HasValue ? $"{value:N1} %" : "—";
}
