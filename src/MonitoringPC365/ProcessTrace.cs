using System.IO;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MonitoringPC365;

internal sealed record ProcessTrace(ProcessRow Row, DateTimeOffset Time, string[] Parents, DiskReport? Report = null)
{
    public string Chain => Parents.Length == 0
        ? UiText.Get("Trace.NoParent")
        : string.Join(" → ", Parents.Append(ProcessDetails.SearchName(Row)));

    // Archify's template has text, attributes and JSON slots. Only plain text
    // without markup, quotes or backslashes may enter any of those contexts.
    private static string Plain(string value) =>
        Regex.Replace(value, @"[^\p{L}\p{N} .,:()/_→%—…-]", "·");

    private static string Short(string value) => value.Length > 20 ? value[..19] + "…" : value;

    public string Render()
    {
        using var stream = typeof(ProcessTrace).Assembly.GetManifestResourceStream("ArchifyProcessTrace")
            ?? throw new InvalidOperationException(UiText.Get("Trace.Missing"));
        using var reader = new StreamReader(stream);
        var slots = new Dictionary<string, string>
        {
            ["MPC_PARENT_NAME_00000"] = Short(Parents.LastOrDefault() ?? UiText.Get("Trace.Unknown")),
            ["MPC_PROCESS_NAME_00000"] = Short(Row.Name),
            ["MPC_PROCESS_ID_TIME_00"] = $"PID {Row.Pid} · {Time:HH:mm:ss}",
            ["MPC_READ_RATE_00"] = Row.ReadText,
            ["MPC_WRITE_RATE_00"] = Row.WrittenText,
            ["MPC_CHAIN_TEXT"] = Chain,
            ["MPC_PROCESS_TEXT"] = $"{Row.Name} · {Time:d} {Time:HH:mm:ss} · CPU {Row.CpuText} · RAM {Row.MemoryText}",
            ["MPC_IO_TEXT"] = Report == null || Report.Physical.Length + Report.Logical.Length == 0
                ? ProcessDetails.ExplainIo(Row) : $"ETW · {Report.Summary()} · {Report.Coverage}"
        };
        // One pass only. A process name that resembles a slot stays plain text.
        return Regex.Replace(reader.ReadToEnd(), @"MPC_[A-Z0-9_]+|\{\{(lang|html|json)(?::([\w.]+))?\}\}",
            match => match.Groups[1].Value switch
            {
                "lang" => UiText.LanguageCode,
                "html" => WebUtility.HtmlEncode(UiText.Get("Trace." + match.Groups[2].Value)),
                "json" => JsonSerializer.Serialize(UiText.Get("Trace." + match.Groups[2].Value)),
                _ => Plain(slots[match.Value])
            });
    }
}
