using System.Text.RegularExpressions;
using Jellyfin.Plugin.JellyShelf.Configuration;

namespace Jellyfin.Plugin.JellyShelf.Engine;

public static class RuleEvaluator
{
    public static bool Matches(ShelfRule r, Candidate c, DateTime nowUtc, bool seeded = false)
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
        if ((r.TitleContains.Count > 0 || r.PlotContains.Count > 0) && !seeded && Why(r, c) is null) return false;
        if (r.OfficialRatings.Count > 0 &&
            !r.OfficialRatings.Contains(c.OfficialRating ?? string.Empty, StringComparer.OrdinalIgnoreCase)) return false;

        if (r.Watched == WatchedFilter.Watched && !c.Watched) return false;
        if (r.Watched == WatchedFilter.Unwatched && c.Watched) return false;
        if (r.FavoritesOnly && !c.Favorite) return false;
        if (r.NotPlayedForDays is { } days && c.LastPlayed is { } last && last > nowUtc.AddDays(-days)) return false;

        return true;
    }

    /// <summary>Adds the match strength and its reason: curated list 3, tag or title word 2, plot word 1, none 0. Used to fill the cap with the strongest matches first.</summary>
    public static Candidate Annotate(ShelfRule r, Candidate c, bool seeded)
    {
        if (seeded) return c with { Score = 3, Reason = "Curated list" };
        var why = Why(r, c);
        return why is null ? c : c with { Score = why.Value.Score, Reason = why.Value.Reason };
    }

    /// <summary>Title or tag words are strong evidence, plot words weak, and either is enough. A word must start a word, so "elf" does not match "himself".</summary>
    private static (int Score, string Reason)? Why(ShelfRule r, Candidate c)
    {
        foreach (var w in r.TitleContains)
        {
            if (c.Tags.Any(t => Starts(t, w))) return (2, "Tag: " + w.Trim());
            if (Starts(c.Name, w)) return (2, "Title: " + w.Trim());
        }

        foreach (var w in r.PlotContains)
        {
            if (Starts(c.Overview, w)) return (1, "Plot: " + w.Trim());
        }

        return null;
    }

    private static bool Starts(string? text, string word) =>
        !string.IsNullOrEmpty(text) &&
        Regex.IsMatch(text, @"\b" + Regex.Escape(word.Trim()), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static bool Overlaps(List<string> wanted, IReadOnlyList<string> have) =>
        have.Any(h => wanted.Contains(h, StringComparer.OrdinalIgnoreCase));
}
