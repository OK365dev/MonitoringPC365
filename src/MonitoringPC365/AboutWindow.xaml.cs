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
        VersionText.Text = UiText.Format("Dialogs.AppVersion", version ?? assembly.GetName().Version?.ToString(3) ?? "—");
        AuthorText.Text = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? UiText.Get("Dialogs.UnknownAuthor");
        LanguageChoice.SelectedValue = UiText.ReadPreference() ?? UiText.LanguageCode;
        LanguageChoice.SelectionChanged += (_, _) => LanguageStatus.Text = UiText.Get("Dialogs.NextLaunch");
    }

    private void SaveLanguageClick(object sender, RoutedEventArgs e)
    {
        LanguageStatus.Text = LanguageChoice.SelectedItem is System.Windows.Controls.ComboBoxItem item &&
            UiText.TrySavePreference(item.Tag as string)
            ? UiText.Format("Dialogs.Saved", item.Content)
            : UiText.Get("Dialogs.Failed");
    }
}
