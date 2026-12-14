using System.Reflection;
using System.Windows;

namespace MonitoringPC365;

internal partial class AboutWindow : Window
{
    internal AboutWindow()
    {
        InitializeComponent();
        var assembly = typeof(AboutWindow).Assembly;
        string? version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0];
        VersionText.Text = $"Verze {version ?? assembly.GetName().Version?.ToString(3)}";
        AuthorText.Text = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "Neuvedeno";
    }
}
