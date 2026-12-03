# Project Specification & Rules (CLAUDE.md)

Variant: coding and infrastructure. For papers and analysis projects use `CLAUDE-research.md`.

## 1. Project Overview
Name: JellyShelf
Owner: Peter
Purpose: Server-side Jellyfin plugin that fills and rotates native Collections (BoxSet) from rules, so TV clients can pin them as home rows.
Type: Jellyfin plugin
Architecture: Single plugin assembly: config models, rule engine, scheduled task, REST controller, embedded config page.
Runs on: Jellyfin server (latest, net10.0)
Critical rule: never delete and recreate a managed BoxSet. Clients pin by item Guid. Mutate in place (diff add/remove). The engine creates a BoxSet only when none exists.

## 2. Tech Stack & Environment
Language / Runtime: C# 14, .NET 10
Frameworks & Libraries: Jellyfin.Controller and Jellyfin.Model (version in Directory.Build.props, 12.2.0), ASP.NET Core (framework reference)
Database / Storage: Plugin XML config (BasePlugin<PluginConfiguration>)
Infrastructure: None yet. Jellyfin loads the built DLL from its plugins folder.

## 3. Repository Structure
Jellyfin.Plugin.JellyShelf/ - plugin (Plugin.cs, PluginServiceRegistrator.cs, Configuration/, Engine/, Tasks/, Api/)
Jellyfin.Plugin.JellyShelf.Tests/ - xunit tests for pure logic (RuleEvaluator, RotationStrategy)
JellyShelf.slnx - solution
PROGRESS.md, CLAUDE.md - state and rules

## 4. Deterministic Verification Commands
Install dependencies: dotnet restore
Format & Lint: dotnet build (warnings are errors)
Tests: dotnet test
Build: dotnet build -c Release

## 5. Session Protocol

1. Read `PROGRESS.md` first. It is the source of truth for state.
2. Confirm the current task in one line, then work.
3. If a change contradicts a decision logged in `PROGRESS.md`, stop and flag it.
4. Before ending, update `PROGRESS.md`: what changed, decisions, checks run, next task.

## 6. Communication

- Advisor, not assistant. Point out flaws in my reasoning first. No praise or agreement openers.
- Shortest complete answer. No preamble, recap, or closing offers. No explanation unless asked.
- Tag uncertain claims `[Likely]` or `[Guessing]`. Untagged means verified.
- No em dashes anywhere: code, comments, docs, commit messages.
- In chat, show changed lines only for existing files unless I ask for the whole file.
- Commands in complete copyable blocks. No interactive editors (nano/vim); write changes with a command.
- When a choice is unclear and changes what you build, ask with a short list of options. Otherwise pick the simplest and say so in one line.
- Use Firecrawl for external data and web research when its tools are available.

## 7. Permissions

- Edit files inside this repo freely, within the scope of the current task.
- Read-only inspection commands (ls, cat, grep, git status, git diff, docker ps, logs) are free.
- Ask before touching anything outside the repo.
- Live systems (containers, services, Home Assistant, the NAS, remote hosts): never restart, reload, deploy, reboot, or change them. Give me the commands; I run them.
- Git: never commit, push, or open PRs. Give me the commands and a commit message; I run them.

## 8. Coding Standards

- Simplest working solution. Reuse what is in the repo, then stdlib, then installed packages. No abstractions, config, or scaffolding for hypothetical needs.
- Type annotations on function signatures and public interfaces (Python, TypeScript, C#).
- Small, single-purpose functions; separate I/O from pure logic.
- Explicit error handling with actionable messages.
- One runnable check (an assert or one small test) for each piece of non-trivial logic: branches, parsers, data transforms, anything touching money or security. None for trivial code or config.
- Fix root causes: before patching a function, check its other callers.
- Config changes: keep them minimal, comment the reason, and state how to roll back.

## 9. Git

- Branches: `main` and `development` only. Work on `development`.
- Commit messages: first person, imperative, no mention of AI or Claude, no attribution or co-author lines.

## 10. Data & Privacy

- Secrets, tokens, and keys live in `.env` or `secrets.yaml`, never in code or commits. Keep `.env.example` current.
- No local absolute paths, LAN IPs, or hostnames hardcoded outside config files.
- Participant or user data (logs, chat transcripts, survey codes) stays inside the project. Never paste it into external services, and log only what the study design needs.

## 11. Forbidden Actions

- No placeholder code (`// TODO`, `# implement later`, stub bodies) in files you write. Eliding unchanged lines in chat is fine.
- No new packages outside the project manifest without explicit approval.
- No silently swallowed exceptions (`except Exception: pass`, empty `catch {}`).
- No destructive commands without explicit confirmation: `git push --force`, `git reset --hard`, `rm -rf`, `DROP TABLE`, `docker compose down -v`, `docker volume rm`, `docker system prune`.
- No refactoring of unrelated files and no unrequested features.
- No subagents unless I ask; then plan on the strong model and delegate to Sonnet/Haiku.

## 12. Definition of Done

1. Modified files are complete and follow Sections 7 to 11.
2. Applicable commands in Section 4 pass with zero errors. State which ones were run and which could not be.
3. Any step I still have to run (deploy, restart, commit) is given as a command block.
4. `PROGRESS.md` is updated.
## 13. Project Specifics
Key files: Engine/ShelfEngine.cs (Jellyfin I/O, BoxSet in-place update), Engine/RuleEvaluator.cs and RotationStrategy.cs (pure logic, tested), Configuration/configPage.html
Do not touch: Plugin.Id GUID (changing it breaks installed config)
Notes:
- Rule logic runs on Candidate snapshots so it is testable without Jellyfin.
- Watched = watched by at least one user in the shelf's scope (all users, or one).
- Renaming a shelf renames its BoxSet in place (Guid unchanged).
- Config page follows the other Jelly plugins: scoped CSS with a js- prefix, cards, switch tiles, autosave bar. Colors under text are solid and per theme (data-js-theme), selects use color-scheme. Keep it that way.
- Release, build and weekly latest-Jellyfin workflows live in .github/workflows (copied from JellyClean).
- Seasonal shelves: Engine/Season.cs. Off season the engine leaves the BoxSet alone (Keep) or cuts it to one item (Shrink). Never empty it.
- If a managed BoxSet is deleted, the engine recreates it with a new Guid and logs a warning. Pins must be redone.
- Test server: none yet. Needs a Jellyfin instance for the first real run.
- Word rules: TitleContains matches title or tag, PlotContains matches overview only. Both start-of-word, case-insensitive.
- Artwork: Artwork/*.jpg embedded, generated by tools/make-artwork.mjs, applied once per key to the BoxSet Primary image.
- Preset words are checked with node tools/check-presets.mjs (fixtures from TVDB). Rerun after changing PRESETS.
- Match strength and hand-picked lists: Engine/SeedLists.cs, ShelfDefinition.IncludeItems/ExcludeItems, RotationStrategy.Select (pinned first, score groups). Seed lists only apply to seasonal presets via ShelfDefinition.SeedList.
