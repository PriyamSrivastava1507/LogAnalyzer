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

            if (parser.TryParse(line, out _, out _))
                hits++;
        }

        return hits;
    }

    public static ILogParser Detect(IEnumerable<string> lines)
    {
        var sample = lines
        .Select(AnsiText.Strip)
        .Where(l => !string.IsNullOrWhiteSpace(l))
        .Take(SampleSize)
        .ToList();

        ILogParser[] candidates =
        [
          new SerilogJsonParser(),
          new JsonLogParser(),
          new AccessLogParser(),
          new IisLogParser(),
          new MelConsoleParser(),
          new MelJsonParser(),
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