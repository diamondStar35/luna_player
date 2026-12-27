using System.Globalization;
using System.Text.Json;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Media;

namespace LunaPlayer.YouTube.Client;

/// <summary>Turns a video into something playable through yt-dlp, the only thing that can decipher a
/// signed stream address.</summary>
///
/// <remarks>
/// Attempts JSON metadata first, then a formatted direct URL, and finally an unrestricted direct URL.
/// Later attempts provide less control over the selected format. It waits for an external process and must
/// run on a worker thread.
/// </remarks>
internal sealed class Resolver
{
    private readonly Runner _runner;

    internal Resolver(Runner runner) => _runner = runner;

    internal YouTubeClient PlayerClient => _runner.PlayerClient;
    internal bool UsePoTokenProvider => _runner.UsePoTokenProvider;

    /// <summary>Turns a video into something playable.</summary>
    internal ResolveOutcome Resolve(
        string watchUrl, YouTubeResult item, bool audioOnly, int quality, CancellationToken token)
    {
        // Deno is required as well as yt-dlp; without it, returned stream URLs can be severely throttled.
        if (!Utils.HasAll)
            return ResolveOutcome.Failed(ResolveFailure.MissingComponents);
        var format = Runner.Format(audioOnly, quality);
        var diagnostic = string.Empty;
        try
        {
            // A client can stop offering URLs without warning. Retry a failed override with yt-dlp's
            // current defaults while keeping the chosen quality and metadata.
            var client = PlayerClient;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                var full = _runner.Run(["--no-playlist", "--dump-single-json", "-f", format, watchUrl], token, client: client);
                if (Runner.RateLimited(full))
                    return ResolveOutcome.Failed(ResolveFailure.RateLimited, full.Diagnostic);
                if (!full.Failed && Helpers.Parse(full.Lines) is JsonElement { ValueKind: JsonValueKind.Object } data)
                {
                    item = Helpers.Describe(data, watchUrl, item);
                    if (Helpers.PickStream(data, audioOnly) is { } streams)
                        return Ready(item, streams);
                }
                if (full.Failed) diagnostic = full.Diagnostic;
                if (client == YouTubeClient.Default) break;
                client = YouTubeClient.Default;
            }

            var formatted = _runner.Run(["--no-playlist", "-g", "-f", format, watchUrl], token);
            if (Runner.RateLimited(formatted))
                return ResolveOutcome.Failed(ResolveFailure.RateLimited, formatted.Diagnostic);
            if (Helpers.PickStream(formatted.Lines, audioOnly) is { } selected)
                return Ready(item, selected);
            if (diagnostic.Length == 0) diagnostic = formatted.Diagnostic;

            var bare = _runner.Run(["--no-playlist", "-g", watchUrl], token);
            if (Runner.RateLimited(bare))
                return ResolveOutcome.Failed(ResolveFailure.RateLimited, bare.Diagnostic);
            if (Helpers.PickStream(bare.Lines, audioOnly) is { } fallback)
                return Ready(item, fallback);
            if (diagnostic.Length == 0) diagnostic = bare.Diagnostic;
        }
        catch (OperationCanceledException)
        {
            return ResolveOutcome.Cancelled;
        }
        catch (Exception failure)
        {
            return ResolveOutcome.Failed(ResolveFailure.Unknown, failure.Message);
        }
        return ResolveOutcome.Failed(ResolveFailure.NoStream, diagnostic);
    }

    internal static ResolveOutcome Ready(YouTubeResult item, (string Url, string? AudioUrl) streams)
    {
        var (address, audio) = streams;
        var expires = ExpiryOf(address);
        if (audio is not null)
        {
            var audioExpires = ExpiryOf(audio);
            if (audioExpires < expires) expires = audioExpires;
        }
        return ResolveOutcome.Ok(new Resolved(
            item.Url.Length > 0 ? item : item with { Url = address },
            address, audio, expires));
    }

    /// <summary>How long a resolved address is good for.</summary>
    ///
    /// <remarks>
    /// YouTube signs these addresses and states the deadline in the address itself, so it is read rather
    /// than guessed. A margin comes off it because playback starts some time after the resolve and the
    /// deadline applies to the request, not to the video; half an hour stands in when there is no
    /// <c>expire</c> to read, which is well inside the shortest lifetime YouTube is known to issue.
    /// </remarks>
    private static DateTimeOffset ExpiryOf(string url)
    {
        var margin = TimeSpan.FromMinutes(2);
        var stated = StatedExpiry(url);
        if (stated is not DateTimeOffset expiry)
            return DateTimeOffset.UtcNow + TimeSpan.FromMinutes(30) - margin;
        return expiry - margin;
    }

    private static DateTimeOffset? StatedExpiry(string url)
    {
        if (!LinkValidator.TryGetHttpUrl(url, out var uri))
            return null;
        var query = uri.Query;
        if (query.Length <= 1)
            return null;
        foreach (var pair in query[1..].Split('&'))
        {
            if (!pair.StartsWith("expire=", StringComparison.Ordinal))
                continue;
            if (long.TryParse(pair.AsSpan("expire=".Length), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
                return DateTimeOffset.FromUnixTimeSeconds(seconds);
            return null;
        }
        return null;
    }
}
