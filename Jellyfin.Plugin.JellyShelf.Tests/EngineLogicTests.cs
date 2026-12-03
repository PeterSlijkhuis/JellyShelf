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

    [Fact]
    public void Title_contains_matches_any_word_ignoring_case()
    {
        var rule = new ShelfRule { TitleContains = ["christmas", "santa"] };
        Assert.True(RuleEvaluator.Matches(rule, C(1) with { Name = "The Santa Clause" }, Now));
        Assert.False(RuleEvaluator.Matches(rule, C(1) with { Name = "Heat" }, Now));
        Assert.True(RuleEvaluator.Matches(rule, C(1) with { Name = "Heat", Tags = ["Christmas"] }, Now));
        Assert.False(RuleEvaluator.Matches(rule, C(1) with { Name = "Heat", Overview = "A cop on Christmas Eve." }, Now));
    }

    [Fact]
    public void Plot_contains_matches_overview_only()
    {
        var rule = new ShelfRule { PlotContains = ["christmas"] };
        Assert.True(RuleEvaluator.Matches(rule, C(1) with { Name = "Heat", Overview = "A cop on Christmas Eve." }, Now));
        Assert.False(RuleEvaluator.Matches(rule, C(1) with { Name = "Christmas Heat" }, Now));
    }

    [Fact]
    public void Mentions_start_a_word_so_elf_does_not_match_himself()
    {
        var rule = new ShelfRule { PlotContains = ["elf"] };
        Assert.False(RuleEvaluator.Matches(rule, C(1) with { Overview = "He found himself alone." }, Now));
        Assert.True(RuleEvaluator.Matches(rule, C(1) with { Overview = "An elf in New York." }, Now));
    }

    [Theory]
    [InlineData(12, 15, true)]
    [InlineData(12, 31, true)]
    [InlineData(1, 5, true)]
    [InlineData(1, 6, false)]
    [InlineData(12, 14, false)]
    [InlineData(7, 1, false)]
    public void Season_window_wraps_the_new_year(int month, int day, bool active)
    {
        var shelf = new ShelfDefinition { SeasonStartMonth = 12, SeasonStartDay = 15, SeasonEndMonth = 1, SeasonEndDay = 5 };
        Assert.Equal(active, Season.IsActive(shelf, new DateOnly(2026, month, day)));
    }

    [Fact]
    public void Season_window_inside_one_year_and_unset_window()
    {
        var oct = new ShelfDefinition { SeasonStartMonth = 10, SeasonStartDay = 1, SeasonEndMonth = 10, SeasonEndDay = 31 };
        Assert.True(Season.IsActive(oct, new DateOnly(2026, 10, 31)));
        Assert.False(Season.IsActive(oct, new DateOnly(2026, 11, 1)));
        Assert.True(Season.IsActive(new ShelfDefinition(), new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void Genre_all_needs_every_genre_any_needs_one()
    {
        var romcom = C(1, genres: ["Romance", "Comedy"]);
        var drama = C(2, genres: ["Romance", "Drama"]);
        var all = new ShelfRule { Genres = ["romance", "comedy"], GenreMatch = GenreMatch.All };
        var any = new ShelfRule { Genres = ["Romance", "Comedy"], GenreMatch = GenreMatch.Any };
        Assert.True(RuleEvaluator.Matches(all, romcom, Now));
        Assert.False(RuleEvaluator.Matches(all, drama, Now));
        Assert.True(RuleEvaluator.Matches(any, drama, Now));
    }

    [Theory]
    [InlineData("christmas")]
    [InlineData("halloween")]
    [InlineData("romcom")]
    [InlineData("actioncomedy")]
    public void Artwork_is_embedded(string key)
    {
        Assert.True(ArtworkCatalog.Exists(key));
        Assert.False(ArtworkCatalog.Exists("nope"));
    }

    [Fact]
    public void Included_items_come_first_count_toward_the_cap_and_excluded_never_appear()
    {
        var (pin, drop, a, b, c) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var shelf = new ShelfDefinition
        {
            Sort = ShelfSort.Title,
            MaxItems = 3,
            IncludeItems = [new ShelfPick { Id = pin }, new ShelfPick { Id = drop }],
            ExcludeItems = [new ShelfPick { Id = drop }]
        };
        var matches = new[] { C(1) with { Id = a, Name = "A" }, C(1) with { Id = b, Name = "B" }, C(1) with { Id = c, Name = "C" }, C(1) with { Id = drop, Name = "D" } };
        var pinned = new[] { C(1) with { Id = pin, Name = "Z" }, C(1) with { Id = drop, Name = "D" } };

        var result = RotationStrategy.Select(matches, shelf, new DateOnly(2026, 1, 1), pinned).Select(x => x.Id).ToList();

        Assert.Equal([pin, a, b], result);
    }

    [Fact]
    public void Pinned_items_are_never_cut_by_a_smaller_cap()
    {
        var (p1, p2) = (Guid.NewGuid(), Guid.NewGuid());
        var shelf = new ShelfDefinition { MaxItems = 1, IncludeItems = [new ShelfPick { Id = p1 }, new ShelfPick { Id = p2 }] };
        var pinned = new[] { C(1) with { Id = p1 }, C(1) with { Id = p2 } };
        Assert.Equal(2, RotationStrategy.Select([C(1)], shelf, new DateOnly(2026, 1, 1), pinned).Count);
    }

    [Fact]
    public void Seed_list_matches_by_tvdb_id_or_title_and_year_and_lets_the_film_past_the_word_rule()
    {
        var rule = new ShelfRule { TitleContains = ["christmas"] };
        var byTitle = C(1) with { Name = "Home Alone 2: Lost in New York", Year = 1992 };
        var byId = C(1) with { Name = "Something else", Year = 2000, TvdbId = "653" };
        var wrongYear = C(1) with { Name = "Elf", Year = 1999 };
        Assert.True(SeedLists.Matches("christmas", byTitle));
        Assert.True(SeedLists.Matches("christmas", byId));
        Assert.False(SeedLists.Matches("christmas", wrongYear));
        Assert.False(RuleEvaluator.Matches(rule, byTitle, Now));
        Assert.True(RuleEvaluator.Matches(rule, byTitle, Now, seeded: true));
    }

    [Fact]
    public void Strongest_matches_fill_the_cap_first()
    {
        var weak = Enumerable.Range(0, 10).Select(_ => C(1) with { Id = Guid.NewGuid(), Score = 1 }).ToList();
        var strong = Enumerable.Range(0, 3).Select(_ => C(1) with { Id = Guid.NewGuid(), Score = 3 }).ToList();
        var shelf = new ShelfDefinition { Sort = ShelfSort.Random, MaxItems = 5 };
        var ids = RotationStrategy.Select(weak.Concat(strong), shelf, new DateOnly(2026, 1, 1)).Select(x => x.Id).ToList();
        Assert.All(strong, s => Assert.Contains(s.Id, ids));
        Assert.Equal(5, ids.Count);
    }

    [Fact]
    public void Annotate_reports_why_an_item_matched()
    {
        var rule = new ShelfRule { TitleContains = ["christmas"], PlotContains = ["santa claus"] };
        Assert.Equal("Title: christmas", RuleEvaluator.Annotate(rule, C(1) with { Name = "Black Christmas" }, false).Reason);
        Assert.Equal("Plot: santa claus", RuleEvaluator.Annotate(rule, C(1) with { Name = "Heat", Overview = "Santa Claus arrives" }, false).Reason);
        Assert.Equal("Curated list", RuleEvaluator.Annotate(rule, C(1), true).Reason);
    }
}
