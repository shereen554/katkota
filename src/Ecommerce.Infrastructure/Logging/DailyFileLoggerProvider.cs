using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Logging;

public sealed class DailyFileLoggerProvider(string directory) : ILoggerProvider
{
    private readonly object _gate = new();
    private const string HtmlFooter = "</main></body></html>";
    private const string HtmlHeader = """
        <!doctype html>
        <html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
        <title>API error log</title>
        <style>
        body{font:14px system-ui,sans-serif;background:#f8fafc;color:#172033;margin:2rem;max-width:1100px}
        article{background:white;border:1px solid #dbe2ea;border-left:5px solid #94a3b8;border-radius:6px;padding:1rem;margin:0 0 1rem}
        article.error{border-left-color:#d97706;background:#fffbeb}
        article.critical{border-left-color:#dc2626;background:#fef2f2;color:#991b1b}
        .meta{font-size:12px;color:#475569;margin-bottom:.5rem}
        article.critical .meta{color:#7f1d1d}
        pre{white-space:pre-wrap;overflow-wrap:anywhere;font:12px ui-monospace,monospace}
        </style></head><body><main><h1>API error log</h1>
        """;

    public ILogger CreateLogger(string categoryName) => new DailyFileLogger(this, categoryName);

    public void Dispose() { }

    private void Write(LogLevel level, string category, string message, Exception? exception)
    {
        var now = DateTimeOffset.UtcNow;
        var line = JsonSerializer.Serialize(new
        {
            timestampUtc = now,
            level = level.ToString(),
            category,
            message,
            exception = exception?.ToString()
        }) + Environment.NewLine;

        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, $"api-{now:yyyy-MM-dd}.jsonl"), line, Encoding.UTF8);
                AppendHtml(now, level, category, message, exception);
            }
        }
        catch (IOException) { /* Logging must not turn a handled API error into another failure. */ }
        catch (UnauthorizedAccessException) { /* Console logging remains available. */ }
    }

    private void AppendHtml(DateTimeOffset now, LogLevel level, string category, string message, Exception? exception)
    {
        var path = Path.Combine(directory, $"api-{now:yyyy-MM-dd}.html");
        var cssClass = level == LogLevel.Critical ? "critical" : level == LogLevel.Error ? "error" : "warning";
        var row = $"<article class=\"{cssClass}\"><div class=\"meta\">{HtmlEncoder.Default.Encode(now.ToString("u"))} UTC · " +
            $"{HtmlEncoder.Default.Encode(level.ToString())} · {HtmlEncoder.Default.Encode(category)}</div>" +
            $"<pre>{HtmlEncoder.Default.Encode(message)}</pre>" +
            (exception is null ? "" : $"<pre>{HtmlEncoder.Default.Encode(exception.ToString())}</pre>") +
            "</article>";

        if (!File.Exists(path))
        {
            File.WriteAllText(path, HtmlHeader + row + HtmlFooter, Encoding.UTF8);
            return;
        }

        var footerBytes = Encoding.UTF8.GetBytes(HtmlFooter);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
        if (stream.Length < footerBytes.Length)
            throw new IOException("The HTML log file is incomplete.");
        stream.SetLength(stream.Length - footerBytes.Length);
        stream.Seek(0, SeekOrigin.End);
        stream.Write(Encoding.UTF8.GetBytes(row));
        stream.Write(footerBytes);
    }

    private sealed class DailyFileLogger(DailyFileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                provider.Write(logLevel, category, formatter(state, exception), exception);
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
