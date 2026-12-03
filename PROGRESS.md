# PROGRESS.md

Last updated: 2026-12-03
Status: In progress
Branch: development | Uncommitted changes: yes

## Goal
Plugin that keeps native Jellyfin Collections filled and rotated from rules, in place, so pinned TV rows never break. v1: rule set, daily rotation, scheduled task, preview/refresh API, config page.

## Current focus
- [ ] First run on a real Jellyfin server (none available yet)

## Next
- [ ] Publish: merge development into main, make the repo public, run Actions > Release once (steps in the thread)
- [ ] Verify BoxSet create/add/remove behavior and Guid stability against a live server
- [ ] Verify the config page renders and saves
- [ ] Replace docs/settings.png (stubbed render) with a real screenshot from a live server

## Waiting on me
Commands I still have to run (commit).
- [ ] Nothing pending
- [ ] Provide a test Jellyfin server or run one in Docker

## Last verification
- 2026-12-03 dotnet build (Jellyfin 12.2.0): succeeded, 0 warnings (warnings are errors)
- 2026-12-03 config page JS: node --check OK; rendered with stubbed ApiClient in headless Chromium, layout matches other Jelly plugins
- 2026-12-03 dotnet test: 14 passed (rules, genre any/all, title/tag/plot match, word start, rotation, sort/cap, diff, season window)
- Not run: anything against a live Jellyfin server (none available); config page never loaded in a browser

## Decisions
- 2026-12-03 Seasonal = yearly month/day window per shelf; off season is Keep (default) or Shrink to 1 item, never empty or delete. Reason: pins must survive. Rejected: emptying the collection.
- 2026-12-03 Target Jellyfin.Controller/Model 12.4.0 on net10.0. Reason: latest on NuGet, matches "latest server". Rejected: 10.11 (net9.0).
- 2026-12-03 Rule logic runs on plain Candidate records. Reason: testable without Jellyfin. Rejected: mocking Jellyfin interfaces.
- 2026-12-03 Watched = watched by at least one user in scope (all users or one). Reason: simplest single bool. Rejected: per-mode all/any.
- 2026-12-03 Engine finds BoxSet by stored Id, else adopts same-named BoxSet, else creates. Reason: a stale UI save must not orphan a pinned collection.
- 2026-12-03 Add before remove when diffing. Reason: Jellyfin may delete an emptied collection.
- 2026-12-03 Build against Jellyfin 12.2.0 via Directory.Build.props, targetAbi 12.2.0.0. Reason: same as the other Jelly plugins; supersedes the 12.4.0 choice above.
- 2026-12-03 Enums carry JsonStringEnumConverter. Reason: config page sends strings whatever the server JSON options are.
- 2026-12-03 xunit added as the test framework (new test project only).

## Open questions
- Does Jellyfin delete a collection that loses its last item? Assumed yes [Likely], so off season never empties it (Keep or Shrink to 1). Verify live.
- Does RemoveFromCollectionAsync of all-but-added items behave as expected on 12.x? (blocks: live verification)
- Does the series "played" state via item.IsPlayed match what clients show? (blocks: Series shelves)

## Known issues
- The Christmas preset word "Cold" also matches things like crime films called Cold Case. Remove it from the Mentions field if that bothers you.
- Plot matching can include a film that only mentions a holiday in passing. Words are chosen to be specific; tag or trim by hand if one slips in.
- Collection display order in clients follows Jellyfin's collection sort, not the shelf's rotation order.
- If the BoxSet is deleted by hand, a new one is created with a new Guid; pins must be redone.

## Log
- 2026-12-03 live page updates: settings are read with no-store fetch (likely cause of the stale page), Refresh now shows counts at once and re-runs an open preview, Refresh all updates in place, status lines poll every 15 s; checked in headless Chromium with a stubbed server / next: confirm on a real server
- 2026-12-03 Christmas preset now covers winter too (snow, frozen, blizzard, frost, cold, New Year words; 1 Dec to 6 Jan)
- 2026-12-03 season presets standardised (Christmas, Halloween, Thanksgiving, Valentine, New Year; Movies, 20, random, daily) and the words rule matches title, tag or plot at word start, so it works without tags; 14 tests pass / next: check false positives on a real library
- 2026-12-03 config page redesign: theme-aware fields (dark and light), custom select chevron, sections, range fields, pills, Quick start presets that reset old rules; title-or-tag rule; design principles from Leonxlnx/taste-skill (design-taste-frontend) applied: one system, contrast, 44px targets, visible labels, focus rings / next: live check in real Jellyfin dark theme
- 2026-12-03 workflows checked against JellyClean/JellyBadge: release replayed locally (zip with dll, meta.json, image; manifest with checksum and sourceUrl OK); build runs only on push to main (and by hand) / next: merge development to main, first release
- 2026-12-03 logo: jellyfish filling shelves (docs/logo.svg), used in docs/jellyshelf.png (README banner and plugin image), the config page header, plugin.json imageUrl and the release zip / next: live server check
- 2026-12-03 README in the style of the other repos, docs/jellyshelf.png (source docs/banner.html) and docs/settings.png / next: live server check, real screenshots
- 2026-12-03 genre shelves: GenreMatch Any/All (romcom), genre chips from the server, presets (Horror, Romcom, Sci-fi, Family, Action comedy, Documentary); 13 tests pass / next: live server check
- 2026-12-03 added seasonal shelves (yearly window, wraps new year, Keep or Shrink off season, presets in UI) and a title-contains rule; 12 tests pass / next: live server check
- 2026-12-03 restyled config page to match JellyClean/JellyBadge; added library filter, in-place rename, last-run status, poster preview, build/release workflows, plugin.json, Directory.Build.props, editorconfig, license / next: live server check
- 2026-12-03 scaffolded plugin, engine, task, API, config page, tests, docs / next: live server check

## Round: precision and artwork
- Rules: TitleContains = title or tag (strong). New PlotContains = overview only (weak, Christmas-specific words). Winter words (Snow, Winter, Frozen, Blizzard, Sleigh) are title/tag only.
- Artwork: 11 original jellyfish posters in Artwork/*.jpg, embedded, set once as the Primary image of the BoxSet via IProviderManager.SaveImage (Guid unchanged). Generator: tools/make-artwork.mjs. Shelf.Artwork / ArtworkApplied track it.
- Controller: anonymous GET Artwork/{key} for the config page thumbnail.
- Checks: dotnet build (0 warnings), dotnet test (19 passed).
- Unverified live: SaveImage on 12.2, AllowAnonymous on the artwork route, remaining title false positives (Winter Soldier, Frozen Empire).
- Next: first run on a real Jellyfin.

## Round: preset words checked against TVDB
- Reworded seasonal presets (dropped Snow, Winter, Holiday, Santa, bare Valentine; added phrases, Hocus Pocus, Nouvel An).
- tools/check-presets.mjs + tools/preset-fixtures.json: 41 real TVDB movies (ids, titles, abbreviated overviews) vs all seasonal presets. Run: node tools/check-presets.mjs. Result 41/41. Known misses (no season word in title or plot) are listed in the fixtures with a note.
- Genre gate not built: Jellyfin has no keyword or holiday genre import; TVDB "Holiday" genre only exists in TVDB-sourced libraries.

## Round: best matches, auto and manual
- Shelf.IncludeItems / ExcludeItems (ShelfPick: Id, Name, Year). Include = pinned first, counts toward MaxItems, never cut by the cap. Exclude wins over include and rules. Items added by hand in Jellyfin are still removed by the next diff, so use these lists.
- Score: curated list 3, tag or title word 2, plot word 1. Random order shuffles within each score, so the cap keeps the strongest. Other sort orders ignore the score.
- Engine/SeedLists.cs: curated films for christmas, halloween, thanksgiving, valentine, newyear. Matches TVDB id (where verified) or exact title plus year. Shelf.SeedList is set by the seasonal presets. Seeded films skip only the word rule, not the other rules.
- API: GET JellyShelf/Search?q=&type= for the picker. Preview items carry a Reason.
- Page: Hand-picked section (search-as-you-type), preview shows the reason plus Pin and Exclude buttons per poster, preview stays open after a re-render.
- Checks: build 0 warnings, 24 tests pass, page smoke-tested in Chromium with stubbed ApiClient (picker, reasons).
- Unverified live: ProviderIds["Tvdb"] key name, SearchTerm query behavior, seed title spelling vs the library (library names must match exactly, with the year).
