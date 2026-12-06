namespace DhikrCapsule.Core;

/// <summary>How the capsule window sits on screen.</summary>
public static class DisplayModes
{
    /// <summary>Lives on the desktop itself, behind every window (the default).</summary>
    public const string Desktop = "desktop";
    /// <summary>Hides at the top edge of the screen and slides in on hover or when a prayer is near.</summary>
    public const string Dock = "dock";
    /// <summary>Legacy behavior: floats above every window.</summary>
    public const string Topmost = "topmost";

    public static string Normalize(string? value) =>
        string.Equals(value, Dock, StringComparison.OrdinalIgnoreCase) ? Dock :
        string.Equals(value, Topmost, StringComparison.OrdinalIgnoreCase) ? Topmost : Desktop;
}
