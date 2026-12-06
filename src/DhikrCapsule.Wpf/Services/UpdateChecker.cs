using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using DhikrCapsule.Core;

namespace DhikrCapsule.Wpf.Services;

public sealed record UpdateInfo(Version Version, string Tag, string ReleaseUrl, string InstallerUrl, string? ChecksumUrl);

/// <summary>
/// Free, serverless auto-update: the latest GitHub release on MalekMahmouda/dhikr-capsule
/// is the update feed. The installer asset is downloaded, verified against its SHA-256
/// sidecar, launched, and the app exits so setup can replace it in place.
/// All network failures are swallowed: the capsule stays a fully offline app.
/// </summary>
public static class UpdateChecker
{
    private const string LatestReleaseApi = "https://api.github.com/repos/MalekMahmouda/dhikr-capsule/releases/latest";
    private const string InstallerPrefix = "Dhikr-Capsule-WPF-Setup-";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DhikrCapsule", CurrentVersion().ToString(3)));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    public static Version CurrentVersion()
    {
        var informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (UpdateVersion.TryParseTag(informational, out var parsed)) return parsed;
        var assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version;
        return assemblyVersion is null ? new Version(1, 0, 0) : UpdateVersion.TryParseTag(assemblyVersion.ToString(), out var v) ? v : new Version(1, 0, 0);
    }

    /// <summary>Returns the newer release, or null when up to date or when the check cannot run.</summary>
    public static async Task<UpdateInfo?> CheckLatestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await Http.GetAsync(LatestReleaseApi, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = document.RootElement;

            var tag = root.GetProperty("tag_name").GetString();
            if (!UpdateVersion.IsNewer(tag, CurrentVersion())) return null;

            string? installerUrl = null;
            string? checksumUrl = null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? string.Empty;
                var url = asset.GetProperty("browser_download_url").GetString();
                if (url is null) continue;
                if (name.StartsWith(InstallerPrefix, StringComparison.Ordinal) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    installerUrl = url;
                else if (name.StartsWith(InstallerPrefix, StringComparison.Ordinal) && name.EndsWith(".exe.sha256", StringComparison.OrdinalIgnoreCase))
                    checksumUrl = url;
            }
            if (installerUrl is null) return null;

            var releaseUrl = root.TryGetProperty("html_url", out var htmlUrl) && htmlUrl.GetString() is { } link
                ? link
                : "https://github.com/MalekMahmouda/dhikr-capsule/releases/latest";
            return new UpdateInfo(UpdateVersion.TryParseTag(tag, out var v) ? v : CurrentVersion(), tag!, releaseUrl, installerUrl, checksumUrl);
        }
        catch
        {
            return null; // offline, DNS, rate limit: the capsule simply stays quiet
        }
    }

    /// <summary>Downloads the installer to %TEMP% and verifies it against the SHA-256 sidecar. Returns the local path, or null on failure.</summary>
    public static async Task<string?> DownloadInstallerAsync(UpdateInfo update, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var target = Path.Combine(Path.GetTempPath(), $"Dhikr-Capsule-WPF-Setup-{update.Version}.exe");
            using (var response = await Http.GetAsync(update.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? -1;
                await using var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                await using var output = File.Create(target);
                var buffer = new byte[81920];
                long read = 0;
                int chunk;
                while ((chunk = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, chunk), cancellationToken).ConfigureAwait(false);
                    read += chunk;
                    if (total > 0) progress?.Report((int)(read * 100 / total));
                }
            }

            if (update.ChecksumUrl is { } checksumUrl)
            {
                var sidecar = (await Http.GetStringAsync(checksumUrl, cancellationToken).ConfigureAwait(false)).Trim();
                var expected = sidecar.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];
                await using var fileStream = File.OpenRead(target);
                var actual = Convert.ToHexString(await SHA256.HashDataAsync(fileStream, cancellationToken).ConfigureAwait(false));
                if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(target);
                    return null;
                }
            }
            return target;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Hands over to setup and closes the capsule so the installer can replace it in place.</summary>
    public static void LaunchInstallerAndExit(string installerPath)
    {
        Process.Start(new ProcessStartInfo(installerPath) { UseShellExecute = true });
        System.Windows.Application.Current.Shutdown();
    }
}
