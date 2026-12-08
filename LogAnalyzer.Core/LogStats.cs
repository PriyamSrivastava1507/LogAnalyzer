namespace LogAnalyzer.Core;

public static class LogStats
{
    public static IEnumerable<(TKey Key, int Count)> CountBySelector<TKey>(
    this IEnumerable<LogEntry> entries,
    Func<LogEntry, TKey> keySelector,
    IEqualityComparer<TKey>? comparer = null) =>
    entries
        .GroupBy(keySelector, comparer)
        .Select(g => (Key: g.Key, Count: g.Count()))
        .OrderByDescending(x => x.Count);
}