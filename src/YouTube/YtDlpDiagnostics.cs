using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LunaPlayer.YouTube;

/// <summary>Keep a short cause alongside yt-dlp's error, even if progress messages follow it.
/// Warnings on successful runs go to diagnostics without interrupting playback.</summary>
internal sealed partial class YtDlpDiagnostics
{
    private string? _error;
    private string? _warning;
    private string? _last;

    internal void Add(string line)
    {
        if (line.Length == 0) return;
        if (line.StartsWith("WARNING:", StringComparison.OrdinalIgnoreCase))
        {
            var warning = Brief(line);
            Trace.TraceWarning("yt-dlp {0}", warning);
            // The explanation about missing URLs normally precedes the generic "only images" warning.
            if (_warning is null || IsRateLimit(warning)
                || (!IsRateLimit(_warning) && warning.Contains("missing a URL", StringComparison.OrdinalIgnoreCase)))
                _warning = warning;
        }
        else if (line.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
        {
            if (_error is null || !IsRateLimit(_error))
                _error = Brief(line);
        }
        else
            _last = line;
    }

    internal string Failure(int exitCode)
    {
        if (_error is not null && _warning is not null)
            return $"{_error}\n{_warning}";
        return _error ?? _warning ?? (_last is null ? $"yt-dlp exited with code {exitCode}." : Brief(_last));
    }

    internal static bool IsRateLimit(string text)
        => text.Contains("HTTP Error 429", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Too Many Requests", StringComparison.OrdinalIgnoreCase);

    private static string Brief(string line)
    {
        // Signed media URLs can contain account-specific query parameters.
        var safe = Url().Replace(line, "[URL]");
        return safe.Length <= 220 ? safe : string.Concat(safe.AsSpan(0, 220).TrimEnd(), "...");
    }

    [GeneratedRegex(@"https?://\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Url();
}
