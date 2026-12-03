namespace Jellyfin.Plugin.JellyShelf.Configuration;

/// <summary>A hand-picked item. The name and year are only for showing it on the settings page; the Id is what counts.</summary>
public class ShelfPick
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int? Year { get; set; }
}
