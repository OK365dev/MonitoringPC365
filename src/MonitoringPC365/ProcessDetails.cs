using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace MonitoringPC365;

internal sealed record ProcessDetails(string Purpose, string Product, string Description, string Version,
    FileSignature Signature)
{
    public static string SearchName(ProcessRow row)
    {
        var file = Path.GetFileName(row.ImagePath);
        if (!string.IsNullOrWhiteSpace(file))
            return file;
        return Path.GetFileName(row.Name);
    }

    public static Uri SearchUri(ProcessRow row) =>
        new("https://www.google.com/search?q=" + Uri.EscapeDataString(SearchName(row)));

    public static ProcessDetails Read(ProcessRow row)
    {
        string? path = row.ImagePath;
        if (string.IsNullOrEmpty(path))
            return Unavailable("Windows neposkytl cestu k programu.");
        try
        {
            if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal)
                || new DriveInfo(path).DriveType != DriveType.Fixed)
                return Unavailable("Podrobnosti se načítají jen ze souborů na místním pevném disku.");

            using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var info = FileVersionInfo.GetVersionInfo(path);
            var signature = FileSignature.Verify(path, handle);
            var product = Clean(info.ProductName);
            var description = Clean(info.FileDescription);
            string purpose = Explain(row.Name, product, description, signature);
            return new(purpose, product, description, Clean(info.FileVersion), signature);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception
            or ArgumentException or NotSupportedException or CryptographicException or EntryPointNotFoundException)
        {
            return Unavailable("Soubor se nepodařilo přečíst nebo ověřit. Mohl se přesunout nebo být nepřístupný.");
        }
    }

    private static string Clean(string? field)
    {
        if (string.IsNullOrWhiteSpace(field))
            return "—";
        return new string(field.Trim().Where(c => !char.IsControl(c) &&
            char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format).Take(240).ToArray());
    }

    private static ProcessDetails Unavailable(string reason) =>
        new(reason, "—", "—", "—", new FileSignature(false, null, "Neověřeno"));

    internal static string Explain(string name, string product, string description, FileSignature signature)
    {
        if (name.Equals("AWCC.UCSubAgent", StringComparison.OrdinalIgnoreCase) &&
            product.Equals("Alienware Command Center", StringComparison.OrdinalIgnoreCase) &&
            signature is { Verified: true, Signer: "Dell Technologies Inc." or "Dell Inc." })
            return "Pomocný proces aplikace Alienware Command Center od společnosti Dell. " +
                "Aplikace spravuje například výkonové profily, chlazení a osvětlení počítače a příslušenství.";

        if (product != "—" && !product.Equals(name, StringComparison.OrdinalIgnoreCase))
            return $"Podle údajů souboru je tento proces součástí programu {product}.";
        if (description != "—" && !description.Equals(name, StringComparison.OrdinalIgnoreCase))
            return $"Popis dodaný s programem uvádí „{description}“.";
        return "Z místních údajů nelze určit, k čemu tento proces slouží.";
    }

    public static string ExplainIo(ProcessRow row)
    {
        if (row.Written == 0)
            return "V tomto vzorku proces nevykázal žádný zápis. Případný zápis na disku nelze z těchto údajů připsat tomuto procesu.";
        if (!row.Written.HasValue || !row.Read.HasValue)
            return "Pro tento snímek chybí úplné údaje o přenosech procesu.";
        return "Přenosy zahrnují soubory, síť a další zařízení. Z těchto čítačů nelze určit konkrétní disk ani soubor.";
    }
}
