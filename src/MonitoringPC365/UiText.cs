using System.Globalization;
using System.IO;
using System.Resources;
using System.Security;
using System.Windows.Markup;
using Microsoft.Win32;

namespace MonitoringPC365;

public static class UiText
{
    private const string SettingsPath = @"Software\MonitoringPC365";
    private const string LanguageValue = "Language";
    private static readonly ResourceManager Main = ResourcesFor("Main");
    private static readonly ResourceManager Dialogs = ResourcesFor("Dialogs");
    private static readonly ResourceManager Trace = ResourcesFor("Trace");

    private static ResourceManager ResourcesFor(string group) =>
        new($"MonitoringPC365.Localization.{group}", typeof(UiText).Assembly);

    public static string LanguageCode { get; private set; } = "cs";
    public static XmlLanguage XamlLanguage => XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.Name);

    public static void Initialize(string? language)
    {
        LanguageCode = Normalize(language) ?? "cs";
        var culture = CultureInfo.GetCultureInfo(LanguageCode == "en" ? "en-US" : "cs-CZ");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = culture;
    }

    private static string? Normalize(string? language) => language?.ToLowerInvariant() switch
    {
        "cs" or "cs-cz" => "cs",
        "en" or "en-us" => "en",
        _ => null
    };

    public static string ResolveLanguage(string[] args, string? saved)
    {
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i].Equals("--language", StringComparison.OrdinalIgnoreCase)
                && Normalize(args[i + 1]) is string language)
                return language;
        return Normalize(saved) ?? "cs";
    }

    public static string? ReadPreference()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsPath);
            return Normalize(key?.GetValue(LanguageValue, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string);
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static bool TrySavePreference(string? language)
    {
        if (Normalize(language) is not string code)
            return false;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(SettingsPath);
            key.SetValue(LanguageValue, code, RegistryValueKind.String);
            return true;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static string Get(string key)
    {
        var resources = key.Split('.', 2)[0] switch
        {
            "Main" => Main,
            "Dialogs" => Dialogs,
            "Trace" => Trace,
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
        };
        return resources.GetString(key, CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException(key);
    }

    public static string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}

[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => UiText.Get(key);
}
