# Contributing to Zetori

Thanks for helping. Bug reports, fixes and new caster features are all welcome.

## Before you start

- Check the [open issues](https://github.com/g3nn3sis/Zetori/issues) so work is not duplicated. For a larger feature, open an issue first to agree on the approach.
- Panels only configure features. A feature that draws on screen (an overlay, a scoreboard, a HUD) belongs in its own class, not inside a panel.
- On-screen UI is laid out at 1080p in `UiScale` units and must look right from 720p to 4K.

## Building

Follow **Build from source** in the [README](README.md). Check your change with the build, the tests and the [verification command](#verification), and say in the pull request which checks passed and what still needs testing in game.

The [license](LICENSE) does not allow running your own builds, so maintainers do the in-game testing. The build copies the plugin into your game folder: delete that DLL and put the official release back before you start the game.

## Feature ownership

- Put a feature and its Harmony patches in its feature folder. Put helpers shared by related
  features at the area root. Check `Shared/` before introducing a cross-feature helper.
  The [repository map](CLAUDE.md#layout) lists the existing owners.
- Inherit `ObjectComponent` for persistent Unity features. `ComponentHost` discovers concrete
  components and owns the persistent object. `ComponentOrder` pins creation order. Add a type
  there when startup order matters. Remaining types follow in ordinal order by full name.
- Call `base.Awake()` in overrides. Subscribe once in `Awake` or `Start` with
  `WatchSetting(entry, callback)`. The base detaches those listeners before `OnShutdown`.
  Pair other event registrations with removal. Use `OnShutdown` for work that must run once
  on quit or destruction, such as flushing a recording. Release Unity resources in `OnDestroy`
  and ensure `base.OnDestroy()` runs even if cleanup fails.
- Read room identity through `LiveRoom.Current` or `LiveRoom.Name`. Use
  `NetworkedPlayerManager.ActiveRigs` for the polled spectator roster. It starts empty and
  respects Register New Rigs. Use `LiveRoom.PlayersLocalFirst()` for live player menus
  that need current membership regardless of polling. Sort on refresh, outside frame loops.
- Use `RigFrameRate.Read` for integer FPS and `RigPlatform.Resolve` for a display estimate.
  Use `RigPlatform.TryGetConfirmed` when a guess would be misleading. Use `PlayerKey.Of`
  for identifiers and `PlayerCache<T>` for per-user values. Anonymous actor numbers are
  scoped to one room instance, even when the next room has the same name.
- Group controls with `using (panel.Row())`. This closes the row on early returns or
  exceptions and avoids a capturing callback. Use `panel.HorizontalArea(draw)` when
  the feature already owns a reusable draw delegate.
- Keep panel controls in `UI/Panels/` and draw through `IPanelSurface`. Give controls a
  `panel.Hint` and include resettable entries in `PanelSettings.For`. Keep rules and
  persistence in the owning feature. Preserve existing config keys, section names and `PanelId` values.
- Use `Shared/AtomicFile` for saved data. Create the parent directory first. Use
  `WriteAllText`, `WriteAllLines` or `Write` with a stream callback. For create-only saves,
  pass `overwrite: false` and handle a `false` result before reporting success.

## Code style

- Start every owned C# file with the three license lines from [ObjectComponent.cs](Base/ObjectComponent.cs).
  Use descriptive names and small methods. Omit other comments. Leave `External/` unchanged.
- Use one top-level type per file and match its name to the filename (a partial type may split into
  `Type.Feature.cs` files, as `UI/Desktop` does). Use a block-scoped
  namespace matching the folder under `Zetori`. Tests mirror the source under `Zetori.Tests`.
  Only test doubles that stand in for external or plugin types use the original namespace.
- Default to `internal` and `sealed`. Respect nullable annotations and Unity's destroyed-object
  checks. Keep imports outside the namespace and remove unused imports.
- Follow [.editorconfig](.editorconfig). Use four spaces for C#, opening braces on their own
  lines for multiline blocks, one blank line between members, no trailing whitespace and
  one final newline. Group related fields together.
- Keep frame loops allocation-free. Cache delegates and reflection lookups. Use `Log` for
  diagnostics, with `WarningOnce` or `ExceptionOnce` for repeated failures. Never leave
  a catch block empty.
- Bind user-facing settings in `CasterConfig.Bind`. Keep internal tuning constants in the
  owning class. Read keybinds through `CasterConfig.KeyPressed` and `KeyHeld` and register
  new bindings and their scopes in `KeyBinds.All`.

## Verification

Install the local commit gate once per clone and run the full verification command before
declaring work complete:

```powershell
python Tools/install-hooks.py
python Tools/verify.py
```

The commit gate checks an isolated copy of the staged files, so unstaged fixes cannot hide
errors in the commit. See [agent rule enforcement](docs/agent-rules.md) for setup and limitations.

Run these from the repository root. The source checker needs Python 3 and the .NET 10 SDK
for its Roslyn parser. The plugin still targets .NET Framework 4.8 and needs the game assemblies.

```powershell
dotnet build Zetori.csproj -c Release
dotnet test Tests/Zetori.Tests -c Release
python -B .github/scripts/test_code_standard.py
python -B Tools/test_verification.py
python .github/scripts/check_agent_instructions.py
python .github/scripts/check_code_standard.py
dotnet format style Zetori.csproj --no-restore --diagnostics IDE0005 --severity info --verify-no-changes
git diff --cached --check
```

The build copies the plugin into the configured game folder. The source checker includes tracked
and nonignored untracked C# files, and skips deleted files.
The [UI framework](docs/UI.md) builds directly into Zetori. CI runs xUnit and checks C# files
for license headers, whitespace, namespaces, type names and counts, comments, empty catches,
missing base calls in `Awake` and `OnDestroy` overrides, inline row callbacks, direct `CasterConfig` entry subscriptions
and matching plugin versions.

Add regression tests for defects that can run without a Unity scene. Review resource ownership,
frame allocations, settings compatibility and UI behavior manually. List the affected
features that maintainers need to test in game and any checks you could not run.

## Documentation

Keep `README.md` concise: explain what Zetori does and how to install and start using it.
Summarise features and essential controls; use in-game help or linked docs for detailed settings
and workflows. Keep release notes in releases rather than appending them to the README.

## Releases

1. Update `<Version>` in `Directory.Build.props` and `Version` in `Base/PluginInfo.cs`.
2. Build with `dotnet build -c Release`. The build drops `Zetori-<version>.dll` into your game's `BepInEx\plugins\Zetori\` folder to test.
3. Attach `bin/Release/net48/Zetori-<version>.dll` and `Zetori-<version>.dll.sha256` to the GitHub release. Link [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) in the release notes. The in-game updater installs only a release with a `Zetori-<version>.dll` file whose version matches the tag (`v<version>`), and refuses it unless its SHA-256 is published, in the `.sha256` file or in the release notes. Publish it as the latest release, not a pre-release or draft, or the updater does not see it.
