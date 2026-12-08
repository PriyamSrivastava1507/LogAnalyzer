using System.Globalization;
using System.Text.Json;

static string Ip(Random random) =>
    $"{random.Next(11, 223)}.{random.Next(0, 256)}.{random.Next(0, 256)}.{random.Next(1, 255)}";

static Guid NextGuid(Random random)
{
    var bytes = new byte[16];
    random.NextBytes(bytes);
    return new Guid(bytes);
}

static (string Level, string Source, string Message, int DurationMs) DbTimeout(Random random)
{
    var timeout = random.Next(5000, 30000);
    return ("ERROR", "Db", $"Connection timeout after {timeout}ms to replica db-{random.Next(1, 4)}", timeout);
}

static (string Level, string Source, string Message, int DurationMs) NextEvent(Random random, bool inSpike)
{
    var roll = random.Next(100);

    if (inSpike && roll < 60)
        return DbTimeout(random);

    if (roll < 35)
    {
        var duration = random.Next(100) < 5 ? random.Next(400, 3000) : random.Next(5, 400);
        return ("INFO", "Api", $"Handled GET /api/orders/{random.Next(1, 90000)} in {duration}ms", duration);
    }

    if (roll < 50)
        return ("INFO", "AuthService", $"User {random.Next(1000, 99999)} logged in from {Ip(random)}", 0);

    if (roll < 60)
        return ("DEBUG", "Cache", $"Cache miss for key user:{random.Next(1000, 99999)}", 0);

    if (roll < 70)
    {
        var duration = random.Next(1, 250);
        var table = new[] { "orders", "users", "payments", "sessions" }[random.Next(4)];
        return ("INFO", "Db", $"Query took {duration}ms for table {table}", duration);
    }

    if (roll < 80)
        return ("WARN", "Cache", $"Eviction rate high: {random.Next(60, 99)}%", 0);

    if (roll < 88)
    {
        var duration = random.Next(800, 3000);
        var path = new[] { "search", "reports", "export" }[random.Next(3)];
        return ("WARN", "Api", $"Slow response {duration}ms for /api/{path}", duration);
    }

    if (roll < 93)
        return ("ERROR", "Payment", $"Payment {random.Next(100000, 999999)} declined: card ending {random.Next(1000, 9999)}", 0);

    if (roll < 97)
    {
        var status = new[] { 500, 502, 503 }[random.Next(3)];
        return ("ERROR", "Api", $"Request {NextGuid(random)} failed with status {status}", 0);
    }

    if (roll < 99)
        return DbTimeout(random);

    return ("FATAL", "Worker", $"Out of memory in job {random.Next(1, 500)}", 0);
}

var count = args.Length > 0 && int.TryParse(args[0], out var parsed) && parsed > 0 ? parsed : 5000;
var directory = args.Length > 1 ? args[1] : ".";

var random = new Random(42);
var start = new DateTimeOffset(2026, 11, 21, 8, 0, 0, TimeSpan.Zero);
var span = TimeSpan.FromHours(6);
var requestPool = Math.Max(2, count / 5);

using var textWriter = new StreamWriter(Path.Combine(directory, "generated.log"));
using var jsonWriter = new StreamWriter(Path.Combine(directory, "generated.jsonl"));

for (var i = 0; i < count; i++)
{
    var time = start.AddMilliseconds(span.TotalMilliseconds * i / count);
    var stamp = time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    var inSpike = i >= count * 35 / 100 && i < count * 40 / 100;
    var (level, source, message, durationMs) = NextEvent(random, inSpike);
    var requestId = $"req-{random.Next(1, requestPool)}";

    textWriter.WriteLine($"{stamp} {level} {source} {message}");

    var json = new Dictionary<string, object>
    {
        ["timestamp"] = time.ToString("yyyy-MM-dd'T'HH:mm:ss.fffK", CultureInfo.InvariantCulture),
        ["level"] = level.ToLowerInvariant(),
        ["source"] = source,
        ["message"] = message,
        ["requestId"] = requestId
    };

    if (durationMs > 0)
        json["durationMs"] = durationMs;

    jsonWriter.WriteLine(JsonSerializer.Serialize(json));

    if (i % 500 == 499)
    {
        textWriter.WriteLine($"{stamp} BOGUS Gen corrupted record");
        jsonWriter.WriteLine("{broken");
    }
}

Console.WriteLine($"Wrote {count} entries (+{count / 500} corrupted lines per file) to {Path.GetFullPath(directory)}");