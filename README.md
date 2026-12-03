<p align="center">
  <img src="docs/jellyshelf.png" alt="JellyShelf" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/PeterSlijkhuis/JellyShelf/releases/latest"><img src="https://img.shields.io/github/v/release/PeterSlijkhuis/JellyShelf?style=flat-square&label=release&color=aa5cc3" alt="Latest release" /></a>
  <img src="https://img.shields.io/badge/Jellyfin-12.2%2B-00a4dc?style=flat-square" alt="Jellyfin 12.2 or newer" />
  <a href="https://github.com/PeterSlijkhuis/JellyShelf/actions/workflows/build.yaml"><img src="https://img.shields.io/github/actions/workflow/status/PeterSlijkhuis/JellyShelf/build.yaml?style=flat-square&label=build" alt="Build" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0-555?style=flat-square" alt="GPL-3.0" /></a>
</p>

<p align="center"><b>Collections that fill and rotate themselves, built for pinned rows on TV apps.</b></p>

JellyShelf keeps normal Jellyfin collections up to date from rules you set on the dashboard. A shelf can be *unwatched comedies under 100 minutes*, *a random 20 romcoms that changes every day*, or *Christmas films, only in December*. The collection is changed in place and never recreated, so a row you pinned in a TV app keeps working.

It runs entirely on the server. No web injection, no custom CSS, no client scripts. Any app that can show a collection can show a shelf.

## Contents

- [Why JellyShelf](#why-jellyshelf)
- [Screenshots](#screenshots)
- [What you get](#what-you-get)
- [Install](#install)
- [Getting started](#getting-started)
- [Rules](#rules)
- [Genre shelves](#genre-shelves)
- [Seasonal shelves](#seasonal-shelves)
- [How rotation works](#how-rotation-works)
- [FAQ](#faq)
- [For developers](#for-developers)
- [License](#license)

## Why JellyShelf

TV apps such as Wholphin let you pin a Jellyfin collection as a row on the home screen. That is a good way to get rows like *Family night* or *Short movies*, but a collection is static. Someone has to add and remove items by hand, and tools that rebuild the collection every night give it a new identity each time, so the pinned row breaks.

JellyShelf fixes the second part and automates the first.

- **Pins survive.** A collection is created once. After that it is only changed: items that no longer match are removed, new matches are added, everything else is left alone. The collection keeps the same ID, which is what apps pin.
- **Everything happens inside Jellyfin.** No extra container, no database, no script on another machine. It uses Jellyfin's own libraries, users and watch history.
- **Rules, not lists.** Describe what belongs on the shelf and JellyShelf keeps it true as your library grows.
- **Fresh without effort.** Shelves with a random order rotate on a schedule, so the row looks different every day or every week.
- **Seasonal on its own.** A shelf can switch on for part of the year and stay out of the way for the rest.
- **Preview before you trust it.** See the posters a shelf would hold today before the first refresh.

## Screenshots

**Settings.** One card per shelf: type, size, order, rules, genres, libraries and an optional season. Changes save on their own.

<img src="docs/settings.png" alt="JellyShelf settings with a romcom shelf" width="100%" />

## What you get

- **Any number of shelves**, each its own collection, for movies or for series.
- **Rules** for runtime, year, when it was added, rating, age rating, genre, tag, title words, library, watched state, favorites and time since last played.
- **Genre shelves** with *any of* or *all of* matching, so Romance and Comedy gives romcoms. Genres are picked from what is really in your library.
- **Seasonal windows** by month and day, including windows that cross New Year, with one-click presets for Christmas, Halloween, Thanksgiving, Valentine and New Year.
- **Rotation**: a random order that changes every N days, or a fixed order by title, year, date added, rating or runtime.
- **Per user or for everyone.** Watched state can follow one user or the whole household.
- **A daily refresh** at 04:00, which you can move in **Dashboard > Scheduled Tasks**, plus **Refresh now** per shelf.
- **Poster preview** of what each shelf would hold right now, without changing anything.
- **Renaming a shelf renames its collection** and keeps the ID, so pins keep working.

## Install

JellyShelf needs **Jellyfin 12.2 or newer**.

### Option 1: plugin repository (recommended)

1. Open **Dashboard > Plugins** and click **Manage Repositories**.
2. Click **+**, give it a name such as `JellyShelf` and paste this URL:
   ```
   https://github.com/PeterSlijkhuis/JellyShelf/releases/latest/download/manifest.json
   ```
3. Go back to **Plugins**, open **Available**, find **JellyShelf** and click **Install**.
4. Restart Jellyfin.

Updates show up in the same place and can install automatically.

### Option 2: manual install

1. Download `jellyshelf_x.y.z.0.zip` from the [latest release](https://github.com/PeterSlijkhuis/JellyShelf/releases/latest).
2. Unzip it into a folder called `JellyShelf` inside your Jellyfin `plugins` folder. With Docker this is usually `/config/plugins/JellyShelf`.
3. Restart Jellyfin.

## Getting started

1. Open **JellyShelf** in the dashboard menu and press **Add shelf**.
2. Name it, pick movies or series, and set the rules. Or start from a genre or season preset.
3. Press **Preview** to see what it would hold.
4. Press **Refresh now**. The collection appears in your library.
5. In your TV app, pin the new collection to the home screen.

From then on the daily task keeps it up to date. You never need to touch the pin again.

## Rules

All rules on a shelf must match. Leave a field empty to ignore it.

| Rule | What it does |
|---|---|
| Shortest / longest | Runtime in minutes |
| From year / to year | Production year |
| Added in the last / more than N days ago | When the item came into your library |
| Not played for | Days since anyone in scope last played it. Never played also matches |
| Lowest / highest rating | Community rating |
| Genres | See [Genre shelves](#genre-shelves) |
| Leave out genres | Items with any of these are skipped |
| Mentions | At least one of these words starts a word in the title, a tag or the plot summary, in any case |
| Tags | At least one of these tags |
| Age ratings | For example PG, PG-13 |
| Watched | Any, unwatched or watched |
| Favorites only | Only items marked as a favorite |
| Libraries | Only items in the chosen libraries. None chosen means all |

**Watched** is judged for the users the shelf looks at: all users, or one. An item counts as watched when at least one of those users has watched it.

## Genre shelves

Pick genres as chips, or press a Quick start preset: Horror, Romcom, Sci-fi, Family, Action comedy or Documentary. The chips come from the genres in your library.

- **Any of the genres**: the item has at least one of them. Good for Horror and Thriller together.
- **All of the genres**: the item has every one of them. Romance plus Comedy is a romcom, Action plus Comedy is an action comedy.

## Seasonal shelves

Give a shelf a window of month and day, such as 1 December to 31 December. Windows that cross New Year work too, for example 15 December to 5 January. A preset sets up the whole shelf in one click: name, season and a rule that looks for words such as Christmas, Xmas or Santa Claus in the title, the tags and the plot summary, so it works in libraries without tags. It clears any older rules first, so a Christmas shelf holds only Christmas films. Christmas also covers winter: it adds words such as snow, frozen, blizzard, cold and New Year, and runs from 1 December to 6 January. Every season preset uses the same standard: movies, 20 items, random order, rotating daily. A film whose title and plot never mention the season will not match, so tag it in Jellyfin to add it.

Outside the window the collection is **never emptied or deleted**, because Jellyfin may drop a collection that has no items and that would break the pin. You choose what happens instead:

- **Leave the collection as it is.** The default. The last Christmas picks stay until next year.
- **Cut it to one item.** The row stays pinned but almost empty.

A shelf that has no collection yet is not created outside its season.

## How rotation works

With a random order, the selection is a shuffle seeded by the shelf and the date. The same day always gives the same result, and a new period gives a new one. **Rotate every** sets the period in days. When the selection changes, only the difference is applied: the items that left are removed and the new ones are added, the collection itself stays.

Fixed orders (title, year, date added, rating, runtime) pick the first items in that order, optionally reversed.

## FAQ

**Which apps can show a shelf?** Any app that shows Jellyfin collections. Apps that let you pin a collection to the home screen, such as Wholphin on Android TV, give you a row per shelf.

**What happens if I delete a shelf's collection by hand?** The next refresh creates a new one with a new ID. Pins to the old one are gone and must be set again. Removing a shelf in the JellyShelf settings does not delete its collection.

**Why does the order in the row not match the shelf order?** The app sorts a collection by its own rules, not by the order JellyShelf picked the items. JellyShelf decides which items are in it, the app decides how they are shown.

**Can I change when it refreshes?** Yes, in **Dashboard > Scheduled Tasks** under JellyShelf. The default is every day at 04:00.

**Can two shelves overlap?** Yes. A title can be in any number of shelves.

**Does it change my media or metadata?** No. It only adds and removes items in the collections it manages.

## For developers

```bash
dotnet test JellyShelf.slnx
dotnet publish Jellyfin.Plugin.JellyShelf -c Release -o out
```

- Targets .NET 10 and Jellyfin 12.2. The Jellyfin version is set in `Directory.Build.props`.
- The rules, rotation, season window and collection diff are plain logic in `Engine/`, covered by unit tests. Only `Engine/ShelfEngine.cs` talks to Jellyfin.
- **Releasing.** Open **Actions > Release > Run workflow**, fill in the release notes and run it. It builds, tests and publishes a release with the plugin zip and `manifest.json`. Leave the version empty to count up from the latest release.
- A weekly workflow builds and tests against the newest Jellyfin release.

## License

JellyShelf is licensed under the [GNU General Public License v3.0](LICENSE).
