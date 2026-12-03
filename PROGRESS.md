# PROGRESS.md

Last updated: 2026-12-03
Status: In progress
Branch: development | Uncommitted changes: yes

## Goal
Plugin that keeps native Jellyfin Collections filled and rotated from rules, in place, so pinned TV rows never break. v1: rule set, daily rotation, scheduled task, preview/refresh API, config page.

## Current focus
- [ ] First run on a real Jellyfin server (none available yet)

## Next
- [ ] Verify BoxSet create/add/remove behavior and Guid stability against a live server
- [ ] Verify the config page renders and saves
- [ ] Add build.yaml / release packaging if distributing

## Waiting on me
Commands I still have to run (commit).
- [ ] Commit on development (see thread for commands)
- [ ] Provide a test Jellyfin server or run one in Docker

## Last verification
- 2026-12-03 dotnet build: succeeded, 0 warnings (warnings are errors)
- 2026-12-03 dotnet test: 4 passed (rules, rotation, sort/cap, diff)
- Not run: anything against a live Jellyfin server (none available); config page never loaded in a browser

## Decisions
- 2026-12-03 Target Jellyfin.Controller/Model 12.4.0 on net10.0. Reason: latest on NuGet, matches "latest server". Rejected: 10.11 (net9.0).
- 2026-12-03 Rule logic runs on plain Candidate records. Reason: testable without Jellyfin. Rejected: mocking Jellyfin interfaces.
- 2026-12-03 Watched = watched by at least one user in scope (all users or one). Reason: simplest single bool. Rejected: per-mode all/any.
- 2026-12-03 Engine finds BoxSet by stored Id, else adopts same-named BoxSet, else creates. Reason: a stale UI save must not orphan a pinned collection.
- 2026-12-03 Add before remove when diffing. Reason: Jellyfin may delete an emptied collection.
- 2026-12-03 xunit added as the test framework (new test project only).

## Open questions
- Does RemoveFromCollectionAsync of all-but-added items behave as expected on 12.x? (blocks: live verification)
- Does the series "played" state via item.IsPlayed match what clients show? (blocks: Series shelves)

## Known issues
- Renaming a shelf does not rename its existing BoxSet.
- Collection display order in clients follows Jellyfin's collection sort, not the shelf's rotation order.
- If the BoxSet is deleted by hand, a new one is created with a new Guid; pins must be redone.

## Log
- 2026-12-03 scaffolded plugin, engine, task, API, config page, tests, docs / next: live server check
