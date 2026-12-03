using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Plugin.JellyShelf.Configuration;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyShelf.Engine;

public sealed record RefreshResult(Guid ShelfId, string ShelfName, int Added, int Removed, int Total);

public sealed class ShelfEngine
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private readonly ILibraryManager _library;
    private readonly ICollectionManager _collections;
    private readonly IUserManager _users;
    private readonly IUserDataManager _userData;
    private readonly IProviderManager _providers;
    private readonly ILogger<ShelfEngine> _log;

    public ShelfEngine(
        ILibraryManager library,
        ICollectionManager collections,
        IUserManager users,
        IUserDataManager userData,
        IProviderManager providers,
        ILogger<ShelfEngine> log)
    {
        _library = library;
        _collections = collections;
        _users = users;
        _userData = userData;
        _providers = providers;
        _log = log;
    }

    /// <summary>What the shelf would contain right now. Writes nothing.</summary>
    public IReadOnlyList<Candidate> Preview(ShelfDefinition shelf) => Evaluate(shelf);

    public async Task<IReadOnlyList<RefreshResult>> RefreshAllAsync(Guid? onlyShelfId, CancellationToken ct)
    {
        await Gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var config = Plugin.Instance!.Configuration;
            var results = new List<RefreshResult>();
            var changed = false;

            foreach (var shelf in config.Shelves.Where(s => s.Enabled && (onlyShelfId is null || s.Id == onlyShelfId)))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var result = await RefreshAsync(shelf).ConfigureAwait(false);
                    shelf.LastRun = DateTime.UtcNow;
                    shelf.LastAdded = result.Added;
                    shelf.LastRemoved = result.Removed;
                    shelf.LastTotal = result.Total;
                    results.Add(result);
                    changed = true;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // One bad shelf must not stop the others.
                    _log.LogError(ex, "JellyShelf: refresh of shelf '{Shelf}' failed", shelf.Name);
                }
            }

            if (changed)
            {
                Plugin.Instance.UpdateConfiguration(config);
            }

            return results;
        }
        finally
        {
            Gate.Release();
        }
    }

    private async Task<RefreshResult> RefreshAsync(ShelfDefinition shelf)
    {
        var boxSet = FindBoxSet(shelf);
        if (boxSet is not null)
        {
            await ApplyArtworkAsync(shelf, boxSet).ConfigureAwait(false);
        }

        var inSeason = Season.IsActive(shelf, DateOnly.FromDateTime(DateTime.Now));

        if (!inSeason && (boxSet is null || shelf.OffSeason == OffSeason.Keep))
        {
            // Off season: leave the collection alone, and never create one.
            if (boxSet is not null)
            {
                shelf.BoxSetId = boxSet.Id;
            }

            return new RefreshResult(shelf.Id, shelf.Name, 0, 0, boxSet?.GetLinkedChildren().Count ?? 0);
        }

        // Shrink keeps one item, so the collection is never empty and never dropped by Jellyfin.
        var desired = inSeason
            ? Evaluate(shelf).Select(c => c.Id).ToList()
            : boxSet!.GetLinkedChildren().Select(i => i.Id).Take(1).ToList();

        if (boxSet is null)
        {
            if (desired.Count == 0)
            {
                return new RefreshResult(shelf.Id, shelf.Name, 0, 0, 0);
            }

            // CreateCollection needs at least one item. This is the only place a BoxSet is created.
            boxSet = await _collections.CreateCollectionAsync(new CollectionCreationOptions
            {
                Name = shelf.Name,
                ItemIdList = desired.Select(g => g.ToString("N")).ToArray()
            }).ConfigureAwait(false);
            shelf.BoxSetId = boxSet.Id;
            await ApplyArtworkAsync(shelf, boxSet).ConfigureAwait(false);
            _log.LogInformation("JellyShelf: created BoxSet {Id} for shelf '{Shelf}'", boxSet.Id, shelf.Name);
            return new RefreshResult(shelf.Id, shelf.Name, desired.Count, 0, desired.Count);
        }

        shelf.BoxSetId = boxSet.Id;
        if (!string.Equals(boxSet.Name, shelf.Name, StringComparison.Ordinal))
        {
            // Renaming keeps the Guid, so pinned rows survive it.
            boxSet.Name = shelf.Name;
            await boxSet.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, CancellationToken.None).ConfigureAwait(false);
        }

        var current = boxSet.GetLinkedChildren().Select(i => i.Id).ToList();
        var (add, remove) = RotationStrategy.Diff(current, desired);

        // Add before remove so the collection is never emptied (an empty one can be auto-deleted).
        if (add.Count > 0)
        {
            await _collections.AddToCollectionAsync(boxSet.Id, add).ConfigureAwait(false);
        }

        if (remove.Count > 0)
        {
            await _collections.RemoveFromCollectionAsync(boxSet.Id, remove).ConfigureAwait(false);
        }

        return new RefreshResult(shelf.Id, shelf.Name, add.Count, remove.Count, desired.Count);
    }

    /// <summary>Puts the built-in artwork on the collection once per chosen key. Only the image changes, never the collection itself, so the Guid and pins stay.</summary>
    private async Task ApplyArtworkAsync(ShelfDefinition shelf, BoxSet boxSet)
    {
        if (shelf.Artwork.Length == 0 || shelf.Artwork == shelf.ArtworkApplied)
        {
            return;
        }

        await using var image = ArtworkCatalog.Open(shelf.Artwork);
        if (image is null)
        {
            _log.LogWarning("JellyShelf: no artwork called '{Key}' for shelf '{Shelf}'", shelf.Artwork, shelf.Name);
            return;
        }

        await _providers.SaveImage(boxSet, image, "image/jpeg", ImageType.Primary, null, CancellationToken.None).ConfigureAwait(false);
        await boxSet.UpdateToRepositoryAsync(ItemUpdateType.ImageUpdate, CancellationToken.None).ConfigureAwait(false);
        shelf.ArtworkApplied = shelf.Artwork;
    }

    /// <summary>Looks up by stored Id first, then adopts a BoxSet with the same name. Never creates.</summary>
    private BoxSet? FindBoxSet(ShelfDefinition shelf)
    {
        if (shelf.BoxSetId != Guid.Empty && _library.GetItemById(shelf.BoxSetId) is BoxSet existing)
        {
            return existing;
        }

        if (shelf.BoxSetId != Guid.Empty)
        {
            _log.LogWarning("JellyShelf: BoxSet {Id} of shelf '{Shelf}' is gone; pinned rows must be re-pinned", shelf.BoxSetId, shelf.Name);
        }

        return _library.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.BoxSet],
            Name = shelf.Name,
            Recursive = true
        }).OfType<BoxSet>().FirstOrDefault();
    }

    private List<Candidate> Evaluate(ShelfDefinition shelf)
    {
        var users = shelf.UserId == Guid.Empty
            ? _users.GetUsers().ToList()
            : _users.GetUsers().Where(u => u.Id == shelf.UserId).ToList();

        var kind = shelf.ItemType == ShelfItemType.Series ? BaseItemKind.Series : BaseItemKind.Movie;
        var items = _library.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [kind],
            Recursive = true,
            IsVirtualItem = false,
            AncestorIds = shelf.Rule.LibraryIds.ToArray()
        });

        var now = DateTime.UtcNow;
        var matches = items
            .Select(i => ToCandidate(i, users))
            .Select(c => (Item: c, Seeded: shelf.SeedList.Length > 0 && SeedLists.Matches(shelf.SeedList, c)))
            .Where(x => RuleEvaluator.Matches(shelf.Rule, x.Item, now, x.Seeded))
            .Select(x => RuleEvaluator.Annotate(shelf.Rule, x.Item, x.Seeded));

        var pinned = shelf.IncludeItems
            .Select(p => _library.GetItemById(p.Id))
            .OfType<BaseItem>()
            .Select(i => ToCandidate(i, users) with { Reason = "Pinned" });

        return RotationStrategy.Select(matches, shelf, DateOnly.FromDateTime(now), pinned);
    }

    /// <summary>Title search for the picker on the settings page.</summary>
    public IReadOnlyList<ShelfPick> Search(string term, ShelfItemType type)
    {
        var kind = type == ShelfItemType.Series ? BaseItemKind.Series : BaseItemKind.Movie;
        return _library.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [kind],
            Recursive = true,
            IsVirtualItem = false,
            SearchTerm = term,
            Limit = 20
        }).Select(i => new ShelfPick { Id = i.Id, Name = i.Name, Year = i.ProductionYear }).ToList();
    }

    private Candidate ToCandidate(BaseItem item, List<User> users)
    {
        var watched = false;
        var favorite = false;
        DateTime? last = null;

        foreach (var user in users)
        {
            var data = _userData.GetUserData(user, item);
            if (data is null)
            {
                continue;
            }

            watched |= item.IsPlayed(user, data);
            favorite |= data.IsFavorite;
            if (data.LastPlayedDate is { } lp && (last is null || lp > last))
            {
                last = lp;
            }
        }

        return new Candidate(
            item.Id,
            item.Name,
            item.RunTimeTicks is { } t ? (int)TimeSpan.FromTicks(t).TotalMinutes : null,
            item.ProductionYear,
            item.DateCreated,
            item.Genres ?? [],
            item.Tags ?? [],
            item.CommunityRating,
            item.OfficialRating,
            watched,
            favorite,
            last,
            item.Overview,
            item.ProviderIds.TryGetValue("Tvdb", out var tvdb) ? tvdb : null);
    }
}
