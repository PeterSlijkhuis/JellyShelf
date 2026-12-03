using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.JellyShelf.Configuration;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ShelfItemType { Movie, Series }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OffSeason { Keep, Shrink }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ShelfSort { Random, Title, Year, DateAdded, CommunityRating, Runtime }

public class ShelfDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Name of the BoxSet. Used on creation or when adopting an existing BoxSet; later renames are not applied.</summary>
    public string Name { get; set; } = "New shelf";

    public bool Enabled { get; set; } = true;

    public ShelfItemType ItemType { get; set; } = ShelfItemType.Movie;

    public ShelfRule Rule { get; set; } = new();

    public ShelfSort Sort { get; set; } = ShelfSort.Random;

    /// <summary>Sort descending. Ignored for Random.</summary>
    public bool Descending { get; set; }

    /// <summary>Max items in the BoxSet. 0 means no cap.</summary>
    public int MaxItems { get; set; } = 20;

    /// <summary>Random order changes every N days. Minimum 1.</summary>
    public int RotationDays { get; set; } = 1;

    /// <summary>Empty = evaluate watched state across all users. Otherwise a single user id.</summary>
    public Guid UserId { get; set; } = Guid.Empty;

    /// <summary>Id of the managed BoxSet. Set by the engine; never change it by hand.</summary>
    public Guid BoxSetId { get; set; } = Guid.Empty;

    /// <summary>Season window, every year. All four unset = always active. A window may wrap the new year (Dec 15 to Jan 5).</summary>
    public int? SeasonStartMonth { get; set; }

    public int? SeasonStartDay { get; set; }

    public int? SeasonEndMonth { get; set; }

    public int? SeasonEndDay { get; set; }

    /// <summary>What to do outside the window. Keep leaves the collection as it is; Shrink cuts it to one item. It is never emptied or deleted, because Jellyfin may drop an empty collection and that would break pinned rows.</summary>
    public OffSeason OffSeason { get; set; } = OffSeason.Keep;

    /// <summary>Key of a curated film list (christmas, halloween, ...). Listed films pass the word rule and rank first. Empty = none.</summary>
    public string SeedList { get; set; } = string.Empty;

    /// <summary>Items that are always on the shelf, listed first, whatever the rules say. They count toward MaxItems.</summary>
    public List<ShelfPick> IncludeItems { get; set; } = [];

    /// <summary>Items that never go on the shelf. Wins over IncludeItems and over the rules.</summary>
    public List<ShelfPick> ExcludeItems { get; set; } = [];

    /// <summary>Key of the built-in collection artwork (christmas, halloween, ...). Empty = leave the collection image alone.</summary>
    public string Artwork { get; set; } = string.Empty;

    /// <summary>The artwork key the engine has already put on the collection. Set by the engine, so it never overwrites an image you changed by hand.</summary>
    public string ArtworkApplied { get; set; } = string.Empty;

    /// <summary>When the engine last refreshed this shelf. Set by the engine.</summary>
    public DateTime? LastRun { get; set; }

    public int LastAdded { get; set; }

    public int LastRemoved { get; set; }

    public int LastTotal { get; set; }
}
