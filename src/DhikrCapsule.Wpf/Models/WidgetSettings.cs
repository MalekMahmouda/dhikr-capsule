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
    /// <summary>dark (default), light, or system (follows Windows app theme).</summary>
    public string Theme { get; set; } = "dark";
    /// <summary>When true, mascot motion, bubbles and shakes calm down (also follows Windows reduced motion).</summary>
    public bool ReduceMotion { get; set; }
    /// <summary>Minutes before a prayer when the capsule switches to its alert state.</summary>
    public int NotifyBeforeMinutes { get; set; } = 15;
    /// <summary>Play a short chime when a prayer check-in appears.</summary>
    public bool SoundAtPrayer { get; set; }
    public bool AlertFajr { get; set; } = true;
    public bool AlertDhuhr { get; set; } = true;
    public bool AlertAsr { get; set; } = true;
    public bool AlertMaghrib { get; set; } = true;
    public bool AlertIsha { get; set; } = true;
    /// <summary>False until the first-run welcome has been shown once.</summary>
    public bool Welcomed { get; set; }

    public bool AlertsEnabledFor(string prayer) => prayer switch
    {
        "Fajr" => AlertFajr,
        "Dhuhr" => AlertDhuhr,
        "Asr" => AlertAsr,
        "Maghrib" => AlertMaghrib,
        "Isha" => AlertIsha,
        _ => true,
    };
}

public static class CapsuleTheme
{
    public const string Dark = "dark";
    public const string Light = "light";
    public const string System = "system";

    public static string Normalize(string? value) =>
        string.Equals(value, Light, StringComparison.OrdinalIgnoreCase) ? Light :
        string.Equals(value, System, StringComparison.OrdinalIgnoreCase) ? System : Dark;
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
