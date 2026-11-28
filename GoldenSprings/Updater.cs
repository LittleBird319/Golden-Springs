using System.Diagnostics;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using GoldenSprings.Speech;

namespace GoldenSprings;

/// <summary>Checks GitHub for a newer release and, if the player agrees, runs its installer.</summary>
public static class Updater
{
    private const string LatestUrl = "https://api.github.com/repos/LittleBird319/Golden-Springs/releases/latest";
    private const string InstallerName = "GoldenSprings-Setup.exe";

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);

    public record UpdateInfo(Version Version, string DownloadUrl);

    /// <summary>Returns the newer release, or null if up to date. Throws if GitHub can't be reached.</summary>
    public static async Task<UpdateInfo?> CheckAsync()
    {
        using var http = NewClient();
        using var doc = JsonDocument.Parse(await http.GetStringAsync(LatestUrl));
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v'), out var latest)) return null;
        if (latest <= Normalize(CurrentVersion)) return null;

        foreach (var asset in root.GetProperty("assets").EnumerateArray())
            if (asset.GetProperty("name").GetString() == InstallerName)
                return new UpdateInfo(latest, asset.GetProperty("browser_download_url").GetString()!);
        return null;
    }

    /// <summary>Downloads the installer to a temporary file and returns its path.</summary>
    public static async Task<string> DownloadAsync(UpdateInfo update)
    {
        using var http = NewClient();
        var path = Path.Combine(Path.GetTempPath(), InstallerName);
        await using (var file = File.Create(path))
        await using (var stream = await http.GetStreamAsync(update.DownloadUrl))
            await stream.CopyToAsync(file);
        return path;
    }

    /// <summary>Starts the downloaded installer silently. The caller should close the game right afterwards.
    /// The installer reopens the game when it finishes.</summary>
    public static void StartInstaller(string path) =>
        Process.Start(new ProcessStartInfo(path, "/SILENT /CLOSEAPPLICATIONS") { UseShellExecute = true });

    public static string Describe(Version v) => v.Build > 0 ? v.ToString(3) : $"{v.Major}.{v.Minor}";

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    private static HttpClient NewClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("GoldenSprings", "1.0"));
        return http;
    }
}
