using System.Text.Json;
using System.IO;

namespace DhikrCapsule.Wpf.Models;

public sealed class WidgetSettings
{
    public string City { get; set; } = "Riyadh, Saudi Arabia";
    public double Latitude { get; set; } = 24.7136;
    public double Longitude { get; set; } = 46.6753;
    public string Language { get; set; } = "en";
    public bool GentleCursorNudge { get; set; } = true;
    public bool AutoCheckUpdates { get; set; } = true;
    /// <summary>desktop (default), dock, or topmost; see DhikrCapsule.Core.DisplayModes.</summary>
    public string DisplayMode { get; set; } = "desktop";
    public bool Clock24Hours { get; set; } = true;
    /// <summary>Where the user dragged the capsule; null means the default top-center spot.</summary>
    public double? PositionLeft { get; set; }
    public double? PositionTop { get; set; }
}

public static class SettingsStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DhikrCapsuleWpf");
    private static readonly string FilePath = Path.Combine(Folder, "settings.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static WidgetSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var value = JsonSerializer.Deserialize<WidgetSettings>(File.ReadAllText(FilePath));
                if (value is not null && value.Latitude is >= -90 and <= 90 && value.Longitude is >= -180 and <= 180)
                    return value;
            }
        }
        catch { /* A malformed settings file falls back to the safe Riyadh defaults. */ }
        return new WidgetSettings();
    }

    public static void Save(WidgetSettings settings)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
