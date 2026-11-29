using System.Security.Cryptography.X509Certificates;

namespace LogAnalyzer.Core;

public static class LogFormatDetector
{
    private const int SampleSize = 20;

    private static bool Parses(ILogParser parser, string line)
    {
        try
        {
            parser.Parse(line);
            return true;
        }
        catch (LogParseException)
        {
            return false;
        }
    }

    private static int CountHits(ILogParser parser, List<string> sample)
    {
        var hits = 0;
        foreach (var line in sample)
        {
            if (parser.TryHandleDirective(line))
                continue;

            try
            {
                parser.Parse(line);
                hits++;
            }
            catch (LogParseException)
            {
                // not this parser's format, so it simply doesn't score
            }
        }

        return hits;
    }

    public static ILogParser Detect(IEnumerable<string> lines)
    {
        var sample = lines
        .Where(l => !string.IsNullOrWhiteSpace(l))
        .Take(SampleSize)
        .ToList();

        ILogParser[] candidates =
        [
          new SerilogJsonParser(),
          new JsonLogParser(),
          new AccessLogParser(),
          new IisLogParser(),
          new PlainTextLogParser(),
        ];

        var (bestParser, bestHits) = candidates
            .Select(parser => (Parser: parser, Hits: CountHits(parser, sample)))
            .OrderByDescending(x => x.Hits)
            .First();

        return bestHits > 0 ? bestParser : new PlainTextLogParser();
    }

    public static ILogParser DetectFromFile(string path) => Detect(File.ReadLines(path));

}