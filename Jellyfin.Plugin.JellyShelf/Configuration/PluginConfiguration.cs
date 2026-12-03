using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.JellyShelf.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    public List<ShelfDefinition> Shelves { get; set; } = new();
}
