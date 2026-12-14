using System.IO;

namespace HoverText.App;

/// <summary>
/// Minimal local error log so unexpected failures are recorded instead of silently crashing the tray app.
/// The log stays on this machine and is capped in size.
/// </summary>
public static class ErrorLog
{
    private const long MaxLogBytes = 256 * 1024;
    private static readonly object Gate = new();

    public static void Write(string context, Exception exception)
    {
        try
        {
            lock (Gate)
            {
                string path = AppPaths.ErrorLogFilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var info = new FileInfo(path);
                if (info.Exists && info.Length > MaxLogBytes)
                {
                    File.Move(path, path + ".old", overwrite: true);
                }

                File.AppendAllText(
                    path,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never throw.
        }
    }
}
