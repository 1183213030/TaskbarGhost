using System.Text;

namespace TaskbarGhost.Services;

public sealed class LoggingService
{
    private readonly object _syncRoot = new();

    public LoggingService(string? logDirectory = null)
    {
        LogDirectory = string.IsNullOrWhiteSpace(logDirectory)
            ? GetDefaultLogDirectory()
            : logDirectory;
    }

    public string LogDirectory { get; }

    public string CurrentLogFilePath =>
        Path.Combine(LogDirectory, $"taskbarghost-{DateTime.Now:yyyyMMdd}.log");

    public static string GetDefaultLogDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "TaskbarGhost", "logs");
    }

    public void Info(string message) => Write("INFO", message, null);

    public void Warn(string message) => Write("WARN", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        if (string.IsNullOrWhiteSpace(message) && exception is null)
        {
            return;
        }

        var builder = new StringBuilder();
        builder.Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz"));
        builder.Append(" [");
        builder.Append(level);
        builder.Append("] ");
        builder.Append(message);

        if (exception is not null)
        {
            builder.Append(" | ");
            builder.Append(exception.GetType().Name);
            builder.Append(": ");
            builder.Append(exception.Message);
        }

        builder.AppendLine();
        var line = builder.ToString();

        lock (_syncRoot)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(CurrentLogFilePath, line, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Logging must never crash desktop window management or recovery flows.
            }
        }
    }
}
