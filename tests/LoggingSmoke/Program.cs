using Ecommerce.Infrastructure.Logging;
using Microsoft.Extensions.Logging;

var directory = Path.Combine(Path.GetTempPath(), "ecommerce-logging-smoke-" + Guid.NewGuid().ToString("N"));
try
{
    using var provider = new DailyFileLoggerProvider(directory);
    var logger = provider.CreateLogger("LoggingSmoke");
    logger.LogCritical("Critical <sample>");

    var html = File.ReadAllText(Directory.GetFiles(directory, "*.html").Single());
    var json = File.ReadAllText(Directory.GetFiles(directory, "*.jsonl").Single());
    if (!html.Contains("class=\"critical\"") || !html.Contains("#dc2626") ||
        !html.Contains("&lt;sample&gt;") || html.Contains("<sample>") ||
        !json.Contains("\"level\":\"Critical\""))
        throw new Exception("Critical log formatting or HTML escaping failed.");

    logger.LogWarning("Warning");
    html = File.ReadAllText(Directory.GetFiles(directory, "*.html").Single());
    if (!html.EndsWith("</main></body></html>") || !html.Contains("Warning"))
        throw new Exception("Appending another log entry broke the HTML file.");
    Console.WriteLine("PASS: Critical entries are red, HTML is escaped, and JSONL remains available.");
}
finally
{
    if (Directory.Exists(directory))
    {
        foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
        Directory.Delete(directory);
    }
}
