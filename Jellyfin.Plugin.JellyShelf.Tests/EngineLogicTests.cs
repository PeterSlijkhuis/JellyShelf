using Jellyfin.Plugin.JellyShelf.Configuration;
using Jellyfin.Plugin.JellyShelf.Engine;

namespace Jellyfin.Plugin.JellyShelf.Tests;

public class EngineLogicTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private static Candidate C(
        int n,
        int? runtime = 100,
        int? year = 2020,
        int addedDaysAgo = 10,
        string[]? genres = null,
        float? rating = 7f,
        string? official = "PG",
        bool watched = false,
        bool favorite = false,
        int? playedDaysAgo = null) =>
        new(new Guid(n, 0, 0, new byte[8]), $"Item{n:D3}", runtime, year, Now.AddDays(-addedDaysAgo),
            genres ?? ["Drama"], [], rating, official, watched, favorite,
            playedDaysAgo is { } d ? Now.AddDays(-d) : null);

    [Fact]
    public void Rule_filters_each_criterion()
    {
        Assert.True(RuleEvaluator.Matches(new ShelfRule(), C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { MaxRuntimeMinutes = 90 }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { MinRuntimeMinutes = 90 }, C(1, runtime: null), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { MinYear = 2021 }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { AddedWithinDays = 5 }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { AddedBeforeDays = 30 }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { MinCommunityRating = 8 }, C(1), Now));
        Assert.True(RuleEvaluator.Matches(new ShelfRule { Genres = ["drama"] }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { Genres = ["Horror"] }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { ExcludeGenres = ["Drama"] }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { OfficialRatings = ["R"] }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { Watched = WatchedFilter.Unwatched }, C(1, watched: true), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { Watched = WatchedFilter.Watched }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { FavoritesOnly = true }, C(1), Now));
        Assert.False(RuleEvaluator.Matches(new ShelfRule { NotPlayedForDays = 30 }, C(1, playedDaysAgo: 5), Now));
        Assert.True(RuleEvaluator.Matches(new ShelfRule { NotPlayedForDays = 30 }, C(1), Now));
    }

    [Fact]
    public void Random_rotation_is_stable_within_period_and_changes_after()
    {
        var items = Enumerable.Range(1, 50).Select(i => C(i)).ToList();
        var shelf = new ShelfDefinition { MaxItems = 10, RotationDays = 3 };

        var a = RotationStrategy.Select(items, shelf, Today).Select(c => c.Id).ToList();
        var sameDay = RotationStrategy.Select(items.AsEnumerable().Reverse(), shelf, Today).Select(c => c.Id).ToList();
        Assert.Equal(10, a.Count);
        Assert.Equal(a, sameDay);

        var later = RotationStrategy.Select(items, shelf, Today.AddDays(3)).Select(c => c.Id).ToList();
        Assert.NotEqual(a, later);
    }

    [Fact]
    public void Sort_and_cap()
    {
        var items = new[] { C(1, year: 2001), C(2, year: 2003), C(3, year: 2002) };
        var shelf = new ShelfDefinition { Sort = ShelfSort.Year, Descending = true, MaxItems = 2 };
        Assert.Equal(["Item002", "Item003"], RotationStrategy.Select(items, shelf, Today).Select(c => c.Name));
    }

    [Fact]
    public void Diff_touches_only_the_difference()
    {
        var (a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (add, remove) = RotationStrategy.Diff([a, b], [b, c]);
        Assert.Equal([c], add);
        Assert.Equal([a], remove);
        var (add2, remove2) = RotationStrategy.Diff([a, b], [a, b]);
        Assert.Empty(add2);
        Assert.Empty(remove2);
    }
}
