namespace Jellyfin.Plugin.JellyShelf.Engine;

/// <summary>Plain snapshot of a library item, so rule logic is testable without Jellyfin types.</summary>
public sealed record Candidate(
    Guid Id,
    string Name,
    int? RuntimeMinutes,
    int? Year,
    DateTime DateAdded,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Tags,
    float? Rating,
    string? OfficialRating,
    bool Watched,
    bool Favorite,
    DateTime? LastPlayed,
    string? Overview = null,
    string? TvdbId = null,
    int Score = 0,
    string? Reason = null);
