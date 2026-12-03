using System.Security.Cryptography;
using System.Text;
using Jellyfin.Plugin.JellyShelf.Configuration;

namespace Jellyfin.Plugin.JellyShelf.Engine;

public static class RotationStrategy
{
    /// <summary>Pinned (always include) items come first, then the rule matches, up to MaxItems. Excluded items are never returned. Pinned items are never cut by the cap.</summary>
    public static List<Candidate> Select(IEnumerable<Candidate> matches, ShelfDefinition shelf, DateOnly today, IEnumerable<Candidate>? pinned = null)
    {
        var excluded = shelf.ExcludeItems.Select(p => p.Id).ToHashSet();
        var pins = (pinned ?? []).Where(c => !excluded.Contains(c.Id)).DistinctBy(c => c.Id).ToList();
        var pinIds = pins.Select(c => c.Id).ToHashSet();

        // Id order first so the same input always yields the same result.
        var list = matches.Where(c => !excluded.Contains(c.Id) && !pinIds.Contains(c.Id)).OrderBy(c => c.Id).ToList();

        if (shelf.Sort == ShelfSort.Random)
        {
            // Strongest matches first, shuffled within each strength, so the cap keeps the best ones.
            var seed = SeedFor(shelf.Id, today, shelf.RotationDays);
            list = list.GroupBy(c => c.Score).OrderByDescending(g => g.Key)
                .SelectMany(g => { var part = g.ToList(); Shuffle(part, seed); return part; }).ToList();
        }
        else
        {
            list = SortBy(list, shelf.Sort, shelf.Descending).ToList();
        }

        var room = shelf.MaxItems > 0 ? Math.Max(0, shelf.MaxItems - pins.Count) : int.MaxValue;
        return pins.Concat(list.Take(room)).ToList();
    }

    /// <summary>Items to add and to remove so <paramref name="current"/> becomes <paramref name="desired"/>.</summary>
    public static (List<Guid> Add, List<Guid> Remove) Diff(IEnumerable<Guid> current, IEnumerable<Guid> desired)
    {
        var cur = current.ToHashSet();
        var des = desired.ToHashSet();
        return (des.Where(g => !cur.Contains(g)).ToList(), cur.Where(g => !des.Contains(g)).ToList());
    }

    public static int SeedFor(Guid shelfId, DateOnly today, int rotationDays)
    {
        var period = today.DayNumber / Math.Max(1, rotationDays);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{shelfId:N}:{period}"));
        return BitConverter.ToInt32(hash, 0);
    }

    private static void Shuffle<T>(List<T> list, int seed)
    {
        var rng = new Random(seed);
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static IOrderedEnumerable<Candidate> SortBy(List<Candidate> list, ShelfSort sort, bool desc)
    {
        Func<Candidate, object?> key = sort switch
        {
            ShelfSort.Title => c => c.Name,
            ShelfSort.Year => c => c.Year ?? 0,
            ShelfSort.DateAdded => c => c.DateAdded,
            ShelfSort.CommunityRating => c => c.Rating ?? 0f,
            ShelfSort.Runtime => c => c.RuntimeMinutes ?? 0,
            _ => c => c.Id
        };
        return desc ? list.OrderByDescending(key) : list.OrderBy(key);
    }
}
