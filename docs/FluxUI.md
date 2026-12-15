# FluxUI in Zetori

Zetori uses FluxUI 1.1.0 as two NuGet packages, FluxUI and FluxUI.VR. The build copies `FluxUI.dll` and `FluxUI.VR.dll` next to the plugin in `BepInEx\plugins\Zetori\`, and releases ship all three files. The demo is optional and distributed separately.

## Library packages

FluxUI lives in its own repository, a sibling checkout at `../FluxUI`. Zetori restores it through `nuget.config` from `../FluxUI/nupkg`, with package source mapping so only the local feed can supply `FluxUI` and `FluxUI.*`. Pack the library there before the first build and after every change:

```powershell
dotnet pack FluxUI.csproj -c Release -o nupkg -p:GamePath="D:\Games\Gorilla Tag"
dotnet pack VR/FluxUI.VR.csproj -c Release -o nupkg -p:GamePath="D:\Games\Gorilla Tag"
```

Set `FluxUIVersion` in Zetori's `Directory.Build.props` to the packed version. NuGet caches packages by version, so increment the library version in FluxUI.props whenever its API or behaviour changes. Keep its source-available terms in mind before publishing the packages to a feed.

The in-game updater installs only `Zetori-<version>.dll`. A release that changes the FluxUI version needs the new library files placed beside the plugin by hand until the updater handles them.

CI needs the packages on a feed it can reach, or a pack step with the game's Managed folder available, before it can restore and test Zetori.

## Desktop theme

Open **Interface → Desktop Theme Editor** to preview settings. **Save and apply** writes `Zetori/Configs/DesktopTheme.xml`. Disable **Use Desktop Theme** to restore the normal desktop palette, gradient, opacity and spacing. The editor can export separate XML files for use in other mods. Supply PNG icons named after panel titles. Icon packs are loaded for the session and are separate from theme files. The VR panel retains the original settings.
