namespace TargetCS_Gaming.org.Services;

/// <summary>Small file logger. Writing a log line must never throw.</summary>
public static class AppLog
{
    private const long MaxLogBytes = 1_000_000;
    private static readonly object Gate = new();

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception == null ? message : $"{message}: {exception}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                var directory = AppPaths.LogsDirectory;
                Directory.CreateDirectory(directory);

                var file = Path.Combine(directory, "app.log");
                if (File.Exists(file) && new FileInfo(file).Length > MaxLogBytes)
                    File.Move(file, Path.Combine(directory, "app.1.log"), overwrite: true);

                File.AppendAllText(file,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging is best-effort.
        }
    }
}
