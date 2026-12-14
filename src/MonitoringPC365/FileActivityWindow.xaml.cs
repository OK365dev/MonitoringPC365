using System.Windows;

namespace MonitoringPC365;

internal partial class FileActivityWindow : Window
{
    private readonly Func<DiskReport> getReport;

    public FileActivityWindow(Func<DiskReport> getReport, ProcessRow? process)
    {
        InitializeComponent();
        this.getReport = getReport;
        Heading.Text = process is { } row ? $"Soubory ETW · {row.Name} · PID {row.Pid}" : "Soubory ETW · všechny procesy";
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
            $"Zápis ve výběru   {Display.Bytes(physical ? report.PhysicalWritten : report.LogicalWritten)}";
        Explanation.Text = physical
            ? "Přenosy na disku vybraném v grafu. Zápis z mezipaměti může provést systém."
            : "Požadavky na soubory na všech discích bez stránkování Windows. Část dat může pocházet z mezipaměti.";
        Files.ItemsSource = rows;
        Empty.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
