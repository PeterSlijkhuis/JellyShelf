using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellyShelf.Configuration;

namespace Jellyfin.Plugin.JellyShelf.Engine;

public static class RuleEvaluator
{
    public static bool Matches(ShelfRule r, Candidate c, DateTime nowUtc)
    {
        if (r.MinRuntimeMinutes is { } minRt && (c.RuntimeMinutes is null || c.RuntimeMinutes < minRt)) return false;
        if (r.MaxRuntimeMinutes is { } maxRt && (c.RuntimeMinutes is null || c.RuntimeMinutes > maxRt)) return false;
        if (r.MinYear is { } minY && (c.Year is null || c.Year < minY)) return false;
        if (r.MaxYear is { } maxY && (c.Year is null || c.Year > maxY)) return false;
        if (r.AddedWithinDays is { } within && c.DateAdded < nowUtc.AddDays(-within)) return false;
        if (r.AddedBeforeDays is { } before && c.DateAdded > nowUtc.AddDays(-before)) return false;
        if (r.MinCommunityRating is { } minR && (c.Rating is null || c.Rating < minR)) return false;
        if (r.MaxCommunityRating is { } maxR && (c.Rating is null || c.Rating > maxR)) return false;

        if (r.Genres.Count > 0 && !(r.GenreMatch == GenreMatch.All
                ? r.Genres.All(g => c.Genres.Contains(g, StringComparer.OrdinalIgnoreCase))
                : Overlaps(r.Genres, c.Genres))) return false;
        if (r.ExcludeGenres.Count > 0 && Overlaps(r.ExcludeGenres, c.Genres)) return false;
        if (r.Tags.Count > 0 && !Overlaps(r.Tags, c.Tags)) return false;
        if (r.TitleContains.Count > 0 && !r.TitleContains.Any(w => Mentions(c, w))) return false;
        if (r.OfficialRatings.Count > 0 &&
            !r.OfficialRatings.Contains(c.OfficialRating ?? string.Empty, StringComparer.OrdinalIgnoreCase)) return false;

        if (r.Watched == WatchedFilter.Watched && !c.Watched) return false;
        if (r.Watched == WatchedFilter.Unwatched && c.Watched) return false;
        if (r.FavoritesOnly && !c.Favorite) return false;
        if (r.NotPlayedForDays is { } days && c.LastPlayed is { } last && last > nowUtc.AddDays(-days)) return false;

        return true;
    }

    /// <summary>The word starts a word in the title, a tag or the plot. "elf" does not match "himself", "Christmas" matches "Christmases".</summary>
    private static bool Mentions(Candidate c, string word)
    {
        var pattern = @"\b" + Regex.Escape(word.Trim());
        bool Hit(string? text) => !string.IsNullOrEmpty(text) && Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return Hit(c.Name) || c.Tags.Any(Hit) || Hit(c.Overview);
    }

    private static bool Overlaps(List<string> wanted, IReadOnlyList<string> have) =>
        have.Any(h => wanted.Contains(h, StringComparer.OrdinalIgnoreCase));
}
