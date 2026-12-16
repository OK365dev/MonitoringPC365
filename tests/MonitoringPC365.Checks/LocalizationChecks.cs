using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.Json;
using System.Text.RegularExpressions;
using MonitoringPC365;
using static Program;

internal static class LocalizationChecks
{
    internal static void Run()
    {
        Require(UiText.ResolveLanguage([], null) == "cs"
            && UiText.ResolveLanguage([], "en") == "en"
            && UiText.ResolveLanguage(["--language", "en"], "cs") == "en"
            && UiText.ResolveLanguage(["--language", "cs"], "en") == "cs"
            && UiText.ResolveLanguage(["--language", "unknown"], "en") == "en"
            && UiText.ResolveLanguage(["--language"], "unknown") == "cs", "Language precedence");
        Require(UiText.ResolveLanguage([], null, "en") == "en"
            && UiText.ResolveLanguage([], "cs", "en") == "cs"
            && UiText.ResolveLanguage(["--language", "en"], "cs", "cs") == "en"
            && UiText.ResolveLanguage(["--language", "bad"], "bad", "en") == "en"
            && UiText.ResolveLanguage([], null, "bad") == "cs", "Installer language precedence");

        const string app = @"C:\Program Files\MonitoringPC365\";
        Require(UiText.MatchesInstallation(@"c:\Program Files\.\monitoringpc365", app)
            && !UiText.MatchesInstallation(null, app)
            && !UiText.MatchesInstallation(@"C:Program Files\MonitoringPC365", app)
            && !UiText.MatchesInstallation(@"C:\Program Files\MonitoringPC365" + '\0', app)
            && !UiText.MatchesInstallation(app, app + @"Portable\")
            && !UiText.MatchesInstallation(app, @"D:\MonitoringPC365\"), "Installer directory isolation");

        foreach (string group in new[] { "Main", "Dialogs", "Trace" })
        {
            var manager = new ResourceManager($"MonitoringPC365.Localization.{group}", typeof(UiText).Assembly);
            var neutral = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
            var english = manager.GetResourceSet(CultureInfo.GetCultureInfo("en"), true, false)!;
            Require(neutral.Cast<DictionaryEntry>().Count() == english.Cast<DictionaryEntry>().Count(), group);
            foreach (DictionaryEntry entry in neutral)
            {
                string key = (string)entry.Key;
                string? translation = english.GetString(key);
                Require(!string.IsNullOrWhiteSpace(translation) && !string.IsNullOrWhiteSpace((string?)entry.Value)
                    && Parameters(translation).SequenceEqual(Parameters((string)entry.Value!)), key);
            }
        }

        bool en = UiText.LanguageCode == "en";
        Require(UiText.Get("Main.Pause") == (en ? "Pause" : "Pozastavit")
            && UiText.Get("Dialogs.About") == (en ? "About" : "O aplikaci")
            && CultureInfo.CurrentCulture.Name == (en ? "en-US" : "cs-CZ"), "Active UI culture");
        var row = new ProcessRow("MPC_CHAIN_TEXT", 12, 1000, 0, 312, 0);
        string html = new ProcessTrace(row, DateTimeOffset.Now, ["</script>\"\\&"]).Render();
        Require(html.Contains($"<html lang=\"{UiText.LanguageCode}\"")
            && html.Contains(en ? "Process trace" : "Trasa procesu")
            && System.Net.WebUtility.HtmlDecode(html).Contains(en ? "aria-label=\"Find a node\"" : "aria-label=\"Najít uzel\"")
            && !html.Contains("{{html:") && !html.Contains("{{json:") && !html.Contains("</script>\"\\&"),
            "Archify HTML localization and escaping");
        using var labels = ReadData(html, "i18n");
        using var explanations = ReadData(html, "explanations");
        Require(labels.RootElement.GetProperty("locale").GetString() == UiText.LanguageCode
            && labels.RootElement.GetProperty("messages").GetProperty("viewer.theme.dark").GetString() == (en ? "Dark" : "Tmavý")
            && explanations.RootElement.GetProperty("process").GetString()!.Contains("MPC_CHAIN_TEXT"),
            "Archify JSON localization and single-pass replacement");
        Console.WriteLine($"OK: resource parity and Archify localization ({UiText.LanguageCode}).");
    }

    private static IEnumerable<string> Parameters(string text) =>
        Regex.Matches(text, @"\{\w+").Select(m => m.Value).Order(StringComparer.Ordinal);

    private static JsonDocument ReadData(string html, string name) =>
        JsonDocument.Parse(Regex.Match(html, $"id=\"archify-{name}-data\"[^>]*>(.*?)</script>").Groups[1].Value);
}
