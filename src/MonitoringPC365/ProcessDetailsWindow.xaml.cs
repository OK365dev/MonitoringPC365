using System.ComponentModel;
using System.Diagnostics;
using System.Windows;

namespace MonitoringPC365;

public partial class ProcessDetailsWindow : Window
{
    private readonly ProcessRow row;
    private readonly DateTimeOffset time;
    private ProcessTrace? trace;
    private readonly Func<DiskReport> getReport;

    internal ProcessDetailsWindow(ProcessRow row, DateTimeOffset time, Func<DiskReport> report)
    {
        InitializeComponent();
        this.row = row;
        this.time = time;
        getReport = report;
        EtwInfo.Text = getReport().Summary();
        ProcessTitle.Text = row.Name;
        Snapshot.Text = UiText.Format("Dialogs.Snapshot", row.Pid, time);
        Read.Text = row.ReadText;
        Write.Text = row.WrittenText;
        Cpu.Text = row.CpuText;
        Ram.Text = row.MemoryText;
        ImagePath.Text = row.ImagePath ?? UiText.Get("Dialogs.NoPath");
        WebSearch.ToolTip = UiText.Format("Dialogs.Google", ProcessDetails.SearchName(row));
        Interpretation.Text = ProcessDetails.ExplainIo(row);
        Loaded += LoadFile;
    }

    private void SearchOnline(object sender, RoutedEventArgs e)
    {
        try
        {
            SearchError.Visibility = Visibility.Collapsed;
            using var browser = Process.Start(new ProcessStartInfo(ProcessDetails.SearchUri(row).AbsoluteUri)
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            SearchError.Visibility = Visibility.Visible;
        }
    }

    private void OpenTrace(object sender, RoutedEventArgs e)
    {
        if (trace != null)
            new TraceWindow(trace with { Report = getReport() }) { Owner = this }.ShowDialog();
    }

    private void OpenFiles(object sender, RoutedEventArgs e)
    {
        new FileActivityWindow(getReport, row) { Owner = this }.ShowDialog();
        EtwInfo.Text = getReport().Summary();
    }

    private async void LoadFile(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadFile;
        var (details, parents) = await Task.Run(() => (ProcessDetails.Read(row), ProcessTree.Parents(row)));
        if (!IsVisible)
            return;
        PresentDetails(details, parents);
    }

    internal void PresentDetails(ProcessDetails details, string[] parents)
    {
        DataContext = details;
        trace = new ProcessTrace(row, time, parents);
        ChainText.Text = trace.Chain;
        ShowTrace.IsEnabled = true;
        Purpose.Text = details.Purpose;
    }
}
