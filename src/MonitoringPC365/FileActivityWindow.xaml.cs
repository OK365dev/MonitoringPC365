using System.Windows;

namespace MonitoringPC365;

internal partial class FileActivityWindow : Window
{
    private readonly Func<DiskReport> getReport;

    public FileActivityWindow(Func<DiskReport> getReport, ProcessRow? process)
    {
        InitializeComponent();
        this.getReport = getReport;
        Heading.Text = process is { } row
            ? UiText.Format("Dialogs.EtwProcess", row.Name, row.Pid)
            : UiText.Get("Dialogs.EtwAll");
        RefreshReport();
    }

    private void Refresh(object sender, RoutedEventArgs e)
    {
        if (IsInitialized)
            RefreshReport();
    }

    private void RefreshReport()
    {
        var report = getReport();
        bool physical = Physical.IsChecked == true;
        var rows = physical ? report.Physical : report.Logical;
        Coverage.Text = report.Coverage;
        WriteTotal.Text = rows.Length == 0 ? "" :
            UiText.Format("Dialogs.WriteTotal", Display.Bytes(physical ? report.PhysicalWritten : report.LogicalWritten));
        Explanation.Text = physical
            ? UiText.Get("Dialogs.PhysicalHint")
            : UiText.Get("Dialogs.LogicalHint");
        Files.ItemsSource = rows;
        Empty.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
