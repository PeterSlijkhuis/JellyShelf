using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.JellyShelf.Configuration;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GenreMatch { Any, All }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WatchedFilter { Any, Unwatched, Watched }

public class ShelfRule
{
    public int? MinRuntimeMinutes { get; set; }

    public int? MaxRuntimeMinutes { get; set; }

    /// <summary>Production year range.</summary>
    public int? MinYear { get; set; }

    public int? MaxYear { get; set; }

    /// <summary>Only items added to the library within the last N days.</summary>
    public int? AddedWithinDays { get; set; }

    /// <summary>Only items added to the library more than N days ago.</summary>
    public int? AddedBeforeDays { get; set; }

    /// <summary>Genres the item must have, see GenreMatch. Empty = any.</summary>
    public List<string> Genres { get; set; } = new();

    /// <summary>Any = at least one of Genres. All = every one of them (Romance and Comedy for a romcom).</summary>
    public GenreMatch GenreMatch { get; set; } = GenreMatch.Any;

    public List<string> ExcludeGenres { get; set; } = new();

    public List<string> Tags { get; set; } = new();

    /// <summary>Words that count when they start a word in the title or in a tag (any case). Strong evidence.</summary>
    public List<string> TitleContains { get; set; } = new();

    /// <summary>Words that count when they start a word in the plot summary. Weaker evidence, so keep them specific.
    /// An item passes when it hits TitleContains or PlotContains. Both empty = no check.</summary>
    public List<string> PlotContains { get; set; } = new();

    /// <summary>Official ratings such as PG-13. Empty = any.</summary>
    public List<string> OfficialRatings { get; set; } = new();

    public float? MinCommunityRating { get; set; }

    public float? MaxCommunityRating { get; set; }

    /// <summary>Watched state across the shelf's users. Watched means watched by at least one of them.</summary>
    public WatchedFilter Watched { get; set; } = WatchedFilter.Any;

    public bool FavoritesOnly { get; set; }

    /// <summary>Only items inside these libraries (virtual folder ids). Empty = all libraries.</summary>
    public List<Guid> LibraryIds { get; set; } = new();

    /// <summary>Not played in the last N days (never played also matches).</summary>
    public int? NotPlayedForDays { get; set; }
}
