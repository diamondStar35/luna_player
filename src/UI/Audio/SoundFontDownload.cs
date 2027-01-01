using System.Globalization;
using LunaPlayer.Application;
using LunaPlayer.Media;
using LunaPlayer.Playback.Midi;
using LunaPlayer.UI.Contracts;

namespace LunaPlayer.UI.Audio;

internal static class SoundFontDownload
{
    internal static void Start(Func<ProgressPrompt, IProgressView> show, IApplicationDispatcher dispatcher,
        Action<string> completed, Action<string> failed)
    {
        var prompt = new ProgressPrompt(
            // Translators: Title of the MIDI instrument-bank download progress dialog.
            Tr("Downloading GeneralUser GS soundfont"),
            // Translators: Initial status while connecting to the soundfont download site.
            Tr("Contacting the download site..."), Describe) { Detailed = true };
        BackgroundProgress.Start(show(prompt), dispatcher, prompt,
            (report, token) =>
            {
                try
                {
                    var path = SoundFonts.Download(SoundFonts.DirectoryPath,
                        update => report(new ProgressUpdate((int)Math.Min(int.MaxValue, update.DownloadedBytes),
                            (int)Math.Min(int.MaxValue, update.TotalBytes), string.Empty,
                            BytesPerSecond: update.Speed, SecondsRemaining: update.Eta)), token);
                    return (Path: path, Error: string.Empty);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception error) { return (Path: string.Empty, Error: error.Message); }
            }, result =>
            {
                if (result.Error.Length > 0)
                {
                    // Translators: MIDI instrument-bank download failure. {details} explains what failed.
                    failed(TrFormat("Could not download the soundfont.\n\n{details}", result.Error));
                }
                else completed(result.Path);
            });
    }

    internal static string Describe(ProgressUpdate update)
    {
        // Translators: A download size or remaining time that the server has not provided yet.
        var unknown = Tr("Unknown");
        var percent = update.Total > 0 ? update.Value * 100d / update.Total : 0;
        return string.Join(Environment.NewLine,
            // Translators: Download size details. {total} and {got} are sizes; {percent} is a percentage.
            TrFormat("Total size: {total}\nDownloaded: {got}\nPercentage: {percent}%",
                update.Total > 0 ? Size(update.Total) : unknown, Size(update.Value),
                percent.ToString("F2", CultureInfo.CurrentCulture)),
            // Translators: Amount still to download, expressed as a file size.
            TrFormat("Remaining: {value}", update.Total > 0 ? Size(Math.Max(0, update.Total - update.Value)) : unknown),
            // Translators: Current download speed, for example 1.3 MB/s.
            TrFormat("Speed: {speed}", update.BytesPerSecond > 0
                // Translators: Download speed in file size per second.
                ? TrFormat("{size}/s", Size((long)update.BytesPerSecond)) : unknown),
            // Translators: Estimated time remaining for a download.
            TrFormat("Estimated time left: {time}", update.Total > 0 && update.BytesPerSecond > 0
                ? TimeSpan.FromSeconds(Math.Max(0, update.SecondsRemaining)).ToString(@"hh\:mm\:ss", CultureInfo.CurrentCulture)
                : unknown));
    }

    private static string Size(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return unit == 0 ? $"{bytes} {units[unit]}" : $"{value:F2} {units[unit]}";
    }
}
