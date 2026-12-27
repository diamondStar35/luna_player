using System.Diagnostics;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;

namespace LunaPlayer.YouTube.Client;

/// <summary>What one run of yt-dlp produced.</summary>
/// <param name="Lines">Its output, blank lines dropped.</param>
/// <param name="Diagnostic">The failure and any supporting warning. Empty on success.</param>
internal readonly record struct YtDlpRun(IReadOnlyList<string> Lines, string Diagnostic)
{
    internal bool Failed => Diagnostic.Length > 0;
}

/// <summary>Runs yt-dlp and hands back what it printed.</summary>
///
/// <remarks>
/// Resolving, listing channels and updating run on a worker thread. Downloads have their own progress
/// reader and share the extraction options with this runner.
/// </remarks>
internal sealed class Runner
{
    private readonly Settings _settings;

    /// <param name="settings">Read live on each run, so a cookie source chosen in preferences takes effect
    /// on the next yt-dlp call without the runner being rebuilt.</param>
    internal Runner(Settings settings) => _settings = settings;

    internal YouTubeClient PlayerClient => _settings.YouTube.PlayerClient;
    internal bool UsePoTokenProvider => _settings.YouTube.UsePoTokenProvider;

    /// <summary>The yt-dlp format selector for sound alone, capped at a bitrate in kbps. A cap of 0 means no
    /// cap (take the best) and a negative cap means take the worst.</summary>
    private static string AudioFormat(int abr)
        => abr switch
        {
            0 => "bestaudio[ext=m4a]/bestaudio/best",
            < 0 => "worstaudio/worst",
            _ => $"bestaudio[abr<=?{abr}][ext=m4a]/bestaudio[abr<=?{abr}]/bestaudio[ext=m4a]/bestaudio/best",
        };

    /// <summary>The yt-dlp format selector for a video capped at a picture height. A cap of 0 means no cap
    /// (take the best) and a negative cap means take the worst.</summary>
    internal static string VideoFormat(int height)
        => height switch
        {
            0 => "bv*+ba/b",
            < 0 => "wv*+wa/w",
            _ => $"bv*[height<=?{height}]+ba/b[height<=?{height}]/bv*+ba/b",
        };

    /// <summary>The format selector for a play: sound alone capped at a bitrate, or picture capped at a
    /// height. The number is a bitrate in kbps when <paramref name="audioOnly"/>, a height otherwise.</summary>
    internal static string Format(bool audioOnly, int quality)
        => audioOnly ? AudioFormat(quality) : VideoFormat(quality);

    /// <summary>Whether a run was refused for making too many requests.</summary>
    internal static bool RateLimited(YtDlpRun run)
        => YtDlpDiagnostics.IsRateLimit(run.Diagnostic);

    internal YtDlpRun Run(
        IEnumerable<string> arguments,
        CancellationToken token,
        Action<string>? onLine = null,
        TimeSpan? timeout = null,
        YouTubeClient client = YouTubeClient.Default)
    {
        var all = new List<string>();
        Utils.AddExtractionOptions(all, _settings.YouTube, client);
        all.AddRange(arguments);

        using var process = Utils.Start(Utils.YtDlpPath, all);
        // Killed the moment the token is set rather than at the next line of output. yt-dlp can sit for a
        // long time saying nothing - a slow site, a retry, a stalled connection - and a Cancel button that
        // only answers when the program next speaks is a Cancel button that does not work.
        using var abort = token.Register(() => Stop(process));
        var lines = new List<string>();
        var diagnostics = new YtDlpDiagnostics();
        // Read on a thread of its own. A program that fills one pipe while nothing drains the other stops
        // there for good, and yt-dlp writes a great deal to both.
        var reading = Task.Run(() =>
        {
            string? line;
            while ((line = process.StandardError.ReadLine()) is not null)
                diagnostics.Add(line.Trim());
        }, CancellationToken.None);
        try
        {
            string? line;
            while ((line = process.StandardOutput.ReadLine()) is not null)
            {
                token.ThrowIfCancellationRequested();
                var trimmed = line.Trim();
                if (trimmed.Length == 0)
                    continue;
                onLine?.Invoke(trimmed);
                lines.Add(trimmed);
            }
            var span = timeout ?? TimeSpan.FromMinutes(3);
            if (!process.WaitForExit((int)span.TotalMilliseconds))
                throw new TimeoutException($"yt-dlp did not finish within {span.TotalSeconds:F0} seconds.");
            // A killed process exits like any other, so the abort is reported here rather than left to look
            // like a program that failed.
            token.ThrowIfCancellationRequested();
        }
        catch (Exception)
        {
            Stop(process);
            throw;
        }
        finally
        {
            reading.Wait(TimeSpan.FromSeconds(2));
        }
        if (process.ExitCode == 0)
            return new YtDlpRun(lines, string.Empty);
        foreach (var line in lines)
            if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                diagnostics.Add(line);
        return new YtDlpRun([], diagnostics.Failure(process.ExitCode));
    }

    internal static void Stop(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException)
        {
            // It finished between the test and the kill, which is the outcome that was wanted.
        }
    }
}
