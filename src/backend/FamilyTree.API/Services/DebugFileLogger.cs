using System.Text;

namespace FamilyTree.API.Services;

public static class DebugFileLogger
{
    private const int MaxPayloadLength = 4000;
    private static readonly object SyncRoot = new();

    public static string GetLogFilePath()
    {
        var logDirectory = Path.Combine(Directory.GetCurrentDirectory(), "logs");
        Directory.CreateDirectory(logDirectory);

        var fileName = $"debug-{DateTime.Now:yyyy-MM-dd}.txt";
        return Path.Combine(logDirectory, fileName);
    }

    public static void Log(string message)
    {
        var logFile = GetLogFilePath();
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {SafeValue(message, MaxPayloadLength)}";

        lock (SyncRoot)
        {
            using var stream = new FileStream(
                logFile,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite | FileShare.Delete);

            using var writer = new StreamWriter(stream, Encoding.UTF8);
            writer.WriteLine(line);
        }
    }

    public static string SafeValue(string? value, int maxLength = MaxPayloadLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var text = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return text.Length > maxLength ? text.Substring(0, maxLength) + "..." : text;
    }
}
