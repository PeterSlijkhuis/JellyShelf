using Jellyfin.Plugin.JellyShelf.Configuration;

namespace Jellyfin.Plugin.JellyShelf.Engine;

public static class Season
{
    /// <summary>True when today is inside the shelf's yearly window, or the shelf has no window.</summary>
    public static bool IsActive(ShelfDefinition s, DateOnly today)
    {
        if (s.SeasonStartMonth is not { } sm || s.SeasonStartDay is not { } sd ||
            s.SeasonEndMonth is not { } em || s.SeasonEndDay is not { } ed)
        {
            return true;
        }

        var now = (today.Month, today.Day);
        var start = (sm, sd);
        var end = (em, ed);
        return start.CompareTo(end) <= 0
            ? now.CompareTo(start) >= 0 && now.CompareTo(end) <= 0
            : now.CompareTo(start) >= 0 || now.CompareTo(end) <= 0;
    }
}
