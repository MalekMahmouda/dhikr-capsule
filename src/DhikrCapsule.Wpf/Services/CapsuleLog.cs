using System.IO;

namespace DhikrCapsule.Wpf.Services;

/// <summary>
/// Tiny diagnostic log next to the settings file
/// (%LOCALAPPDATA%\DhikrCapsuleWpf\capsule.log), so "it does nothing" reports can be diagnosed.
/// </summary>
public static class CapsuleLog
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DhikrCapsuleWpf", "capsule.log");
    private static readonly object Gate = new();

    public static void Write(string message, Exception? error = null)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 64 * 1024)
                    File.WriteAllText(FilePath, string.Empty);
                var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                if (error is not null) line += $" :: {error.GetType().Name}: {error.Message}";
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
        }
        catch { /* Diagnostics must never break the app. */ }
    }
}
