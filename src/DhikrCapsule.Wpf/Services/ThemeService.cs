using System.Windows;
using DhikrCapsule.Wpf.Models;
using Microsoft.Win32;

namespace DhikrCapsule.Wpf.Services;

/// <summary>Swaps the active color palette (dark, light, or the Windows app theme).</summary>
public static class ThemeService
{
    public static void Apply(string? theme)
    {
        var resolved = CapsuleTheme.Normalize(theme);
        if (resolved == CapsuleTheme.System)
            resolved = WindowsUsesLightTheme() ? CapsuleTheme.Light : CapsuleTheme.Dark;

        var source = new Uri(resolved == CapsuleTheme.Light ? "Themes/LightTheme.xaml" : "Themes/DarkTheme.xaml", UriKind.Relative);
        var merged = Application.Current.Resources.MergedDictionaries;
        for (var i = merged.Count - 1; i >= 0; i--)
            if (merged[i].Source?.OriginalString.Contains("Theme.xaml") == true)
                merged.RemoveAt(i);
        merged.Add(new ResourceDictionary { Source = source });
    }

    private static bool WindowsUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value != 0;
        }
        catch { return false; }
    }
}
