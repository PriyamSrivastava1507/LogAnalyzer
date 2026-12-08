namespace LogAnalyzer.Core;

public sealed record TemplateInfo(
    string Source,
    string Template,
    string Example,
    int Count,
    DateTimeOffset? FirstSeen,
    DateTimeOffset? LastSeen);

public sealed class ErrorTemplates(int maxTemplates = 1000)
{
    private sealed class KeyComparer : IEqualityComparer<(string Source, string Template)>
    {
        public bool Equals((string Source, string Template) x, (string Source, string Template) y) =>
            string.Equals(x.Source, y.Source, StringComparison.OrdinalIgnoreCase)
            && string.Equals(x.Template, y.Template, StringComparison.Ordinal);

        public int GetHashCode((string Source, string Template) key) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(key.Source),
                StringComparer.Ordinal.GetHashCode(key.Template));
    }

    private readonly Dictionary<(string Source, string Template), TemplateInfo> _templates = new(new KeyComparer());

    public int DistinctCount => _templates.Count;

    public int Overflow { get; private set; }

    private static DateTimeOffset? Earliest(DateTimeOffset? a, DateTimeOffset? b) =>
        a is null ? b : b is null ? a : (a < b ? a : b);

    private static DateTimeOffset? Latest(DateTimeOffset? a, DateTimeOffset? b) =>
        a is null ? b : b is null ? a : (a > b ? a : b);

    public void Add(LogEntry entry)
    {
        var template = MessageTemplate.Normalize(entry.Message);
        var key = (entry.Source, template);

        if (_templates.TryGetValue(key, out var existing))
        {
            _templates[key] = existing with
            {
                Count = existing.Count + 1,
                FirstSeen = Earliest(existing.FirstSeen, entry.TimeStamp),
                LastSeen = Latest(existing.LastSeen, entry.TimeStamp)
            };
        }
        else if (_templates.Count < maxTemplates)
        {
            _templates[key] = new TemplateInfo(
                entry.Source, template, MessageTemplate.FirstLine(entry.Message), 1, entry.TimeStamp, entry.TimeStamp);
        }
        else
        {
            Overflow++;
        }
    }

    public IEnumerable<TemplateInfo> Top(int count) =>
        _templates.Values.OrderByDescending(t => t.Count).Take(count);
}