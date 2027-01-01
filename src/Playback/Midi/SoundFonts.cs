using System.Security.Cryptography;
using LunaPlayer.Configuration;
using LunaPlayer.Downloads;
using NAudio.SoundFont;

namespace LunaPlayer.Playback.Midi;

internal static class SoundFonts
{
    private const string Source = "https://api.github.com/repos/mrbumpy409/GeneralUser-GS/contents/";
    private const string Revision = "?ref=684543d5e5efaef08d02be50dcda8d552478fa60";
    internal const string GeneralUserHash = "9575028C7A1F589F5770FCCC8CFF2734566AF40CD26ED836944E9A5152688CFE";
    private static readonly HttpClient Shared = CreateClient();
    private static readonly SemaphoreSlim DownloadLock = new(1, 1);
    internal static string DirectoryPath => Path.Combine(Paths.RootDirectory, "soundfonts");
    internal static string DefaultPath => Path.Combine(DirectoryPath, "GeneralUser-GS-2.0.3.sf2");

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.Identifier);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github.raw+json");
        return client;
    }

    internal static void Validate(string path)
    {
        if (!Path.GetExtension(path).Equals(".sf2", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Choose an SF2 soundfont file.");
        var font = new SoundFont(path);
        _ = font.ReadSampleDataFloat();
        foreach (var preset in font.Presets) _ = preset.ResolveRegions();
    }

    internal static async Task<string> ResolveAsync(string selected, CancellationToken token)
    {
        if (!string.IsNullOrWhiteSpace(selected)) return Path.GetFullPath(selected);
        await DownloadLock.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!File.Exists(DefaultPath))
                await Task.Run(() => Download(DirectoryPath, _ => { }, token), token).ConfigureAwait(false);
            return DefaultPath;
        }
        finally { DownloadLock.Release(); }
    }

    internal static string Download(string directory, Action<Progress> report, CancellationToken token, HttpClient? client = null)
    {
        Directory.CreateDirectory(directory);
        var staging = Path.Combine(directory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            var result = HttpJob.Create(new Uri(Source + "GeneralUser-GS.sf2" + Revision),
                Path.Combine(staging, "GeneralUser-GS.sf2"), client ?? Shared).Run(report, token);
            using (var stream = File.OpenRead(result.FilePath))
                if (Convert.ToHexString(SHA256.HashData(stream)) != GeneralUserHash)
                    throw new InvalidDataException("The downloaded soundfont did not pass verification.");
            Validate(result.FilePath);
            var license = HttpJob.Create(new Uri(Source + "documentation/LICENSE.txt" + Revision),
                Path.Combine(staging, "LICENSE.txt"), client ?? Shared).Run(_ => { }, token);
            token.ThrowIfCancellationRequested();
            var destination = Path.Combine(directory, "GeneralUser-GS-2.0.3.sf2");
            File.Move(license.FilePath, Path.Combine(directory, "GeneralUser-GS-LICENSE.txt"), overwrite: true);
            File.Move(result.FilePath, destination, overwrite: true);
            return destination;
        }
        finally { Directory.Delete(staging, recursive: true); }
    }
}
