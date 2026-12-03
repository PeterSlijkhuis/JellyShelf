using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.JellyShelf.Engine;

/// <summary>
/// Curated films per seasonal preset, for libraries where title, tag and plot never say the season (Home Alone 2).
/// Matches on the TVDB id when the library has one, otherwise on exact title plus year, so it works without any provider ids.
/// </summary>
public static class SeedLists
{
    private sealed record Seed(string Title, int Year, string? Tvdb = null);

    private static readonly Dictionary<string, Seed[]> Lists = new(StringComparer.OrdinalIgnoreCase)
    {
        ["christmas"] =
        [
            new("Home Alone", 1990, "112269"), new("Home Alone 2: Lost in New York", 1992, "653"), new("Home Sweet Home Alone", 2021, "165956"),
            new("National Lampoon's Christmas Vacation", 1989, "893"), new("It's a Wonderful Life", 1946), new("Miracle on 34th Street", 1947),
            new("Miracle on 34th Street", 1994), new("A Christmas Story", 1983), new("Elf", 2003), new("The Polar Express", 2004),
            new("How the Grinch Stole Christmas", 2000), new("The Grinch", 2018), new("Love Actually", 2003), new("The Holiday", 2006),
            new("Bad Santa", 2003), new("Jingle All the Way", 1996), new("The Santa Clause", 1994), new("Scrooged", 1988),
            new("White Christmas", 1954), new("Gremlins", 1984), new("Klaus", 2019), new("The Muppet Christmas Carol", 1992),
            new("Fred Claus", 2007), new("Deck the Halls", 2006), new("The Family Stone", 2005), new("Frozen", 2013), new("Frozen II", 2019),
            new("Rise of the Guardians", 2012), new("Krampus", 2015), new("Arthur Christmas", 2011, "2483"), new("The Nightmare Before Christmas", 1993, "1498")
        ],
        ["halloween"] =
        [
            new("Halloween", 1978, "623"), new("Halloween", 2018, "55"), new("Hocus Pocus", 1993), new("Hocus Pocus 2", 2022),
            new("Halloweentown", 1998, "6963"), new("Trick 'r Treat", 2007), new("Beetlejuice", 1988), new("Casper", 1995),
            new("The Addams Family", 1991), new("Scream", 1996), new("Practical Magic", 1998), new("Coraline", 2009),
            new("Ghostbusters", 1984), new("Hotel Transylvania", 2012), new("Monster House", 2006), new("ParaNorman", 2012),
            new("Corpse Bride", 2005), new("Sleepy Hollow", 1999), new("The Craft", 1996), new("Fright Night", 1985),
            new("Hubie Halloween", 2020, "140519"), new("Goosebumps", 2015), new("The Nightmare Before Christmas", 1993, "1498")
        ],
        ["thanksgiving"] =
        [
            new("Planes, Trains and Automobiles", 1987), new("A Charlie Brown Thanksgiving", 1973, "14184"), new("Free Birds", 2013),
            new("Home for the Holidays", 1995), new("Pieces of April", 2003), new("Thanksgiving", 2023, "349452")
        ],
        ["valentine"] =
        [
            new("Valentine's Day", 2010, "2750"), new("My Bloody Valentine", 2009, "6087"), new("Love Actually", 2003),
            new("10 Things I Hate About You", 1999), new("Sleepless in Seattle", 1993), new("Say Anything...", 1989),
            new("He's Just Not That Into You", 2009), new("Crazy, Stupid, Love.", 2011), new("Romeo + Juliet", 1996),
            new("Pretty Woman", 1990), new("The Princess Bride", 1987), new("La La Land", 2016), new("Ghost", 1990), new("The Notebook", 2004)
        ],
        ["newyear"] =
        [
            new("New Year's Eve", 2011, "6696"), new("When Harry Met Sally...", 1989), new("The Apartment", 1960), new("Trading Places", 1983),
            new("Bridget Jones's Diary", 2001), new("The Poseidon Adventure", 1972), new("Happy New Year", 2014, "11249")
        ]
    };

    public static bool Matches(string key, Candidate c)
    {
        if (!Lists.TryGetValue(key, out var seeds))
        {
            return false;
        }

        var name = Normalize(c.Name);
        return seeds.Any(s => (s.Tvdb is not null && s.Tvdb == c.TvdbId) || (c.Year == s.Year && Normalize(s.Title) == name));
    }

    private static string Normalize(string text) => Regex.Replace(text.ToLowerInvariant(), "[^a-z0-9]", string.Empty);
}
