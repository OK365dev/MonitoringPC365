using System.Globalization;
using System.Windows;

namespace MonitoringPC365;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("cs-CZ");
        base.OnStartup(e);
    }
}
