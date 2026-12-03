using System.Reflection;

namespace Jellyfin.Plugin.JellyShelf.Engine;

/// <summary>Original artwork drawn for JellyShelf (tools/make-artwork.mjs), embedded in the plugin.</summary>
public static class ArtworkCatalog
{
    private static readonly Assembly Source = typeof(ArtworkCatalog).Assembly;

    private static string ResourceName(string key) => $"Jellyfin.Plugin.JellyShelf.Artwork.{key}.jpg";

    /// <summary>True for a key that has an embedded image. Keys are plain lower-case words.</summary>
    public static bool Exists(string key) =>
        key.Length > 0 && key.All(char.IsAsciiLetterLower) && Source.GetManifestResourceInfo(ResourceName(key)) is not null;

    public static Stream? Open(string key) => Exists(key) ? Source.GetManifestResourceStream(ResourceName(key)) : null;
}
