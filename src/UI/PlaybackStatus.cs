namespace LunaPlayer.UI;

internal sealed record PlaybackStatus(string Title, string State, double? Elapsed, double? Remaining,
    double? Duration, int FileIndex, int FileCount, double Volume, double Speed);
