# AGENTS.md

Entry point for AI agents and contributors working on **Zetori**, a BepInEx spectator/
casting plugin for Gorilla Tag (net48, builds to a single `Zetori-<version>.dll`).

Before editing, read this file, `CLAUDE.md` and `CONTRIBUTING.md`, then any `AGENTS.md`
inside the directories you will change. Read linked feature documentation when relevant.
These are shared repository rules for every agent, regardless of the model or editor.

Start here, then follow the right door:

| You want to… | Read |
| --- | --- |
| **Work in this repo** (build, conventions, the safety net) | **[CLAUDE.md](CLAUDE.md)** |
| Contribution policy, code style, release steps | [CONTRIBUTING.md](CONTRIBUTING.md) |
| What the mod does, install, controls | [README.md](README.md) |

## The short version

- **Keep `README.md` concise:** cover the purpose, installation, main features, essential controls,
  troubleshooting and build entry point. Use in-game help or linked docs for detailed settings;
  do not turn the README into a panel-by-panel manual or changelog.
- **Build:** `dotnet build Zetori.csproj -c Release` — a successful build copies the DLL
  into the game's `BepInEx\plugins\Zetori\`.
- **The game can't be launched from here.** Build with warnings as errors after each change.
  Run `dotnet test Tests/Zetori.Tests -c Release` and the [code checks](CONTRIBUTING.md#verification)
  before committing. Document anything that still needs testing in Unity.
- **Code standard: professional, production-grade, and comment-free.** Code documents itself
  through naming and structure — keep the required license header and omit explanatory comments. Whitespace is
  consistent: four-space indent, one blank line between members, no trailing whitespace, single
  trailing newline. The vendored `External/` tree is exempt (left as upstream). See
  [CLAUDE.md](CLAUDE.md#code-standard).
- **Every feature has its own folder** (`Cheats/`, `Hud/Overlays/`, `Replay/Highlights/`, …) holding all
  of its code, Harmony patches included; the namespace mirrors the folder. Code several features of
  one area share goes at the area's root, helpers no single feature owns go in `Shared/`, and panel
  draw code stays in `UI/Panels/`. Reuse a shared helper instead of copying it. See
  [CLAUDE.md](CLAUDE.md#where-code-goes).
- A feature is just a class that subclasses `ObjectComponent` — it is auto-discovered by
  reflection and attached to the persistent `_Zetori` object. No registry; creation order is
  pinned in `Base/ComponentOrder`. Use `WatchSetting` for subscriptions and `OnShutdown`
  for cleanup that must run once. See [feature ownership](CONTRIBUTING.md#feature-ownership).
- Settings live in `CasterConfig`; never rename an existing section/key. Don't edit
  `External/` (vendored). Keep per-frame code allocation-free.
- **Git:** commit directly on `master` — no per-feature local branches merged back in. Never
  add a `Co-Authored-By: Claude …` trailer or other AI attribution to a commit message. See
  [CLAUDE.md](CLAUDE.md#git).

**Working instructions are in [CLAUDE.md](CLAUDE.md). Read it before changing code.**

## Required workflow

- Preserve existing uncommitted work. Inspect `git status` and the affected code before editing.
- Include the applicable rules and required checks in any delegated task; review its diff yourself.
- Run `python Tools/verify.py` before declaring coding work complete. Fix failures caused by your
  changes; report unrelated failures and unavailable checks accurately. Never report an unrun check as passed.
- Install the local commit gate once per clone with `python Tools/install-hooks.py`. Do not disable
  hooks, weaken checks or edit the rules to make a failing change pass.
- Report what changed, which checks passed and what still needs testing in Unity.

See [agent rule enforcement](docs/agent-rules.md) for supported entry points, setup and limitations.
