using System.Text.Json;
using System.IO;

namespace DhikrCapsule.Wpf.Services;

/// <summary>
/// Persistent record of prayers the user marked as prayed ("yyyy-MM-dd:Prayer" keys),
/// used for the streak counter. Kept separate from settings so streaks survive reinstalls.
/// </summary>
public static class PrayerLogStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DhikrCapsuleWpf", "prayer-log.json");

    public static HashSet<string> Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var keys = JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(FilePath));
                if (keys is not null) return keys;
            }
        }
        catch { /* A malformed log starts fresh rather than taking the capsule down. */ }
        return new HashSet<string>(StringComparer.Ordinal);
    }

    public static void Save(HashSet<string> keys)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // Keep two months of history; older entries only grow the file.
            var cutoff = DateTime.Today.AddDays(-62).ToString("yyyy-MM-dd");
            var trimmed = keys.Where(key => string.CompareOrdinal(key, cutoff) >= 0).ToHashSet(StringComparer.Ordinal);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(trimmed));
        }
        catch { /* Logging is best-effort; never block the prayed action on disk. */ }
    }

    /// <summary>Consecutive days, ending today or yesterday, on which all five prayers were marked prayed.</summary>
    public static int CurrentStreak(HashSet<string> keys, DateTime today)
    {
        var streak = 0;
        var day = today.Date;
        if (!AllFivePrayed(keys, day)) day = day.AddDays(-1); // today still in progress does not break the streak
        while (AllFivePrayed(keys, day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }

    private static bool AllFivePrayed(HashSet<string> keys, DateTime day)
    {
        var prefix = day.ToString("yyyy-MM-dd");
        foreach (var prayer in new[] { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha" })
            if (!keys.Contains($"{prefix}:{prayer}")) return false;
        return true;
    }
}
