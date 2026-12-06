namespace DhikrCapsule.Core;

/// <summary>
/// Version parsing and comparison for GitHub release tags such as "v1.1.0".
/// Kept dependency-free in Core so the portable checks can exercise it on any OS.
/// </summary>
public static class UpdateVersion
{
    /// <summary>Parses a tag like "v1.1.0" (also tolerates "1.1.0", "-beta" and "+build" suffixes).</summary>
    public static bool TryParseTag(string? tag, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;
        var text = tag.Trim();
        if (text.StartsWith('v') || text.StartsWith('V')) text = text[1..];
        var dash = text.IndexOf('-');
        if (dash >= 0) text = text[..dash];
        var plus = text.IndexOf('+');
        if (plus >= 0) text = text[..plus];
        if (!Version.TryParse(text, out var parsed) || parsed is null) return false;
        version = Normalize(parsed);
        return true;
    }

    /// <summary>True when the latest release tag names a version newer than the running one.</summary>
    public static bool IsNewer(string? latestTag, Version current) =>
        TryParseTag(latestTag, out var latest) && latest > Normalize(current);

    // new Version(1, 1) leaves Build/Revision at -1 and would compare below 1.1.0.0;
    // normalizing treats unspecified parts as zero.
    private static Version Normalize(Version value) => new(
        value.Major,
        value.Minor < 0 ? 0 : value.Minor,
        value.Build < 0 ? 0 : value.Build,
        value.Revision < 0 ? 0 : value.Revision);
}
