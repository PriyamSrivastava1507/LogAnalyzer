namespace LogAnalyzer.Core;

public class IisLogParser : LogParserBase
{
    private static readonly Dictionary<string, string> FieldNames = new()
    {
        ["c-ip"] = "ip",
        ["cs-method"] = "method",
        ["cs-uri-stem"] = "path",
        ["sc-status"] = "status",
        ["cs(User-Agent)"] = "userAgent",
        ["time-taken"] = "timeTakenMs"
    };

    private string[]? _fields;

    private static Dictionary<string, string>? BuildFields(Dictionary<string, string> row)
    {
        var fields = new Dictionary<string, string>();
        foreach (var (name, value) in row)
        {
            if ((name is "date" or "time") || value == "-")
                continue;

            var key = FieldNames.GetValueOrDefault(name, name);
            fields[key] = name == "cs(User-Agent)" ? value.Replace('+', ' ') : value;
        }

        return fields.Count > 0 ? fields : null;
    }

    public override bool TryHandleDirective(string line)
    {
        if (!line.StartsWith('#'))
            return false;

        if (line.StartsWith("#Fields:", StringComparison.Ordinal))
            _fields = line["#Fields:".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return true;
    }

    public override LogEntry Parse(string line)
    {
        if (_fields is null)
            throw new LogParseException("No #Fields directive seen before this line.", line);

        var values = line.Split(' ');
        if (values.Length != _fields.Length)
            throw new LogParseException($"Expected {_fields.Length} columns but found {values.Length}.", line);

        var row = new Dictionary<string, string>();
        for (var i = 0; i < _fields.Length; i++)
            row[_fields[i]] = values[i];

        if (!row.TryGetValue("date", out var date) || !row.TryGetValue("time", out var time))
            throw new LogParseException("Missing date or time column.", line);

        var timestamp = ParseTimeStamp($"{date} {time}", line);

        var level = int.TryParse(row.GetValueOrDefault("sc-status"), out var status)
            ? LevelFromStatus(status)
            : LogLevel.Info;

        var message = $"{row.GetValueOrDefault("cs-method")} {row.GetValueOrDefault("cs-uri-stem")} {row.GetValueOrDefault("sc-status")}".Trim();

        return new LogEntry(timestamp, level, "iis", message, BuildFields(row));
    }
}