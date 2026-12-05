# Contributing to Zetori

Thanks for helping. Bug reports, fixes and new caster features are all welcome.

## Before you start

- Check the [open issues](https://github.com/g3nn3sis/Zetori/issues) so work is not duplicated. For a larger feature, open an issue first to agree on the approach.
- Panels only configure features. A feature that draws on screen (an overlay, a scoreboard, a HUD) belongs in its own class, not inside a panel.
- On-screen UI is laid out at 1080p in `UiScale` units and must look right from 720p to 4K.

## Building

Follow **Build from source** in the [README](README.md). Test every change in game before opening a pull request, and say in the pull request what you tested.

## Code style

- Match the surrounding code: four-space indents, braces on their own line, `internal` unless something needs to be public.
- Log through `Log` (BepInEx), never `Console.WriteLine` or `Debug.Log`. Code that runs every frame reports failures with `Log.WarningOnce` or `Log.ExceptionOnce`.
- Never leave a `catch` block empty.
- Every user-facing setting goes in `CasterConfig` so it is saved. Only UI settings belong there — internal tuning values (animation timing, lerp damping, layout spacing, thresholds) stay as `const` in their class, not in the config.
- Write self-documenting, comment-free code: make it readable through naming and structure
  rather than comments. Consistent whitespace — four-space indent, one blank line between
  members, no trailing whitespace. (The vendored `External/` tree is left as upstream ships it.)

## Documentation

Keep `README.md` concise: explain what Zetori does and how to install and start using it.
Summarise features and essential controls; use in-game help or linked docs for detailed settings
and workflows. Keep release notes in releases rather than appending them to the README.

## Releases

1. Update `<Version>` in `Directory.Build.props` and `Version` in `Base/PluginInfo.cs`.
2. Build with `dotnet build -c Release`. The build drops `Zetori-<version>.dll` into your game's `BepInEx\plugins\Zetori\` folder to test, and uploads any remote asset whose hash is new (fonts, models, HUD bundle, DiscordRPC) to R2 with `wrangler`, so `wrangler` must be logged in; check the build output for `Uploaded …` when an asset changed.
3. Attach `bin/Release/net48/Zetori-<version>.dll` and `Zetori-<version>.dll.sha256` to the GitHub release; they are the only files a release needs. Link [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) in the release notes. The in-game updater installs only a release with a `Zetori-<version>.dll` file whose version matches the tag (`v<version>`), and refuses it unless its SHA-256 is published, in the `.sha256` file or in the release notes. Publish it as the latest release, not a pre-release or draft, or the updater does not see it.
