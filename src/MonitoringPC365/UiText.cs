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
    private const string UninstallPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MonitoringPC365";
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

    public static string ResolveLanguage(string[] args, string? saved, string? installed = null)
    {
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i].Equals("--language", StringComparison.OrdinalIgnoreCase)
                && Normalize(args[i + 1]) is string language)
                return language;
        return Normalize(saved) ?? (installed == "en" ? "en" : "cs");
    }

    internal static string? ReadInstallerLanguage()
    {
        try
        {
            using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = machine.OpenSubKey(UninstallPath, writable: false);
            if (key is null || key.GetValueKind("InstallLocation") != RegistryValueKind.String
                || !MatchesInstallation(key.GetValue("InstallLocation", null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames) as string, AppContext.BaseDirectory)
                || key.GetValueKind("InstallerLanguage") != RegistryValueKind.String)
                return null;

            var language = key.GetValue("InstallerLanguage", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            return language is "cs" or "en" ? language : null;
        }
        catch (Exception ex) when (ex is SecurityException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static bool MatchesInstallation(string? location, string appDirectory)
    {
        if (string.IsNullOrWhiteSpace(location) || !Path.IsPathFullyQualified(location))
            return false;
        try
        {
            return string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(location)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(appDirectory)), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
        {
            return false;
        }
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
