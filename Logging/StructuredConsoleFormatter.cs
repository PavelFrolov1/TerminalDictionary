using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;

namespace TerminalDictionary.Logging;

public sealed class StructuredConsoleFormatter : ConsoleFormatter
{
    public const string FormatterName = "structured";

    public StructuredConsoleFormatter(IOptionsMonitor<ConsoleFormatterOptions> options)
        : base(FormatterName) { }

    public override void Write<TState>(
        in LogEntry<TState> logEntry,
        IExternalScopeProvider? scopeProvider,
        TextWriter textWriter)
    {
        var level = logEntry.LogLevel switch
        {
            LogLevel.Trace       => "TRACE",
            LogLevel.Debug       => "DEBUG",
            LogLevel.Information => "INFO",
            LogLevel.Warning     => "WARN",
            LogLevel.Error       => "ERROR",
            LogLevel.Critical    => "FATAL",
            _                    => "NONE"
        };

        var time    = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var message = logEntry.Formatter(logEntry.State, logEntry.Exception);

        textWriter.WriteLine($"{time} {level}: {message}");

        // Stack trace исключения — отдельной строкой, не теряем детали
        if (logEntry.Exception is not null)
            textWriter.WriteLine(logEntry.Exception.ToString());
    }
}
