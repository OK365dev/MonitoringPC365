using System.Windows;

namespace MonitoringPC365;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        UiText.Initialize(UiText.ResolveLanguage(e.Args, UiText.ReadPreference()));
        base.OnStartup(e);
    }
}
