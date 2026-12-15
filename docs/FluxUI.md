# FluxUI in Zetori

Zetori builds against FluxUI 1.1.0 and embeds both FluxUI.dll and FluxUI.VR.dll in the plugin. Players install one file. The demo is optional and distributed separately.

## Library location

FluxUI lives outside this repository, in a sibling checkout at `../FluxUI`, with its own .gitignore, LICENSE, Tests, Demo and VR. Keep its source-available terms in mind before publishing it.

Zetori builds and tests require a matching FluxUI source checkout. The default lookup is the sibling `../FluxUI`. To use any other location, set the FluxUIRoot environment variable or pass the absolute path to MSBuild.

```powershell
dotnet build Zetori.csproj -c Release -p:FluxUIRoot="D:\Repos\FluxUI"
dotnet test Tests/Zetori.Tests -c Release -p:FluxUIRoot="D:\Repos\FluxUI"
```

Tools that load the FluxUI projects on their own, such as `dotnet format`, do not inherit Zetori's `Directory.Build.props`. Set the `GamePath` environment variable to the game folder so FluxUI can find the Unity assemblies; Zetori's own build passes the path along and needs nothing.

For CI, check out the matching library revision before building. See the README in that checkout for standalone builds and the F8 demo. Increment the library version when changing the API. The loader can reuse an assembly with the same full identity.

## Desktop theme

Open **Interface → Desktop Theme Editor** to preview settings. **Save and apply** writes `Zetori/Configs/DesktopTheme.xml`. Disable **Use Desktop Theme** to restore the normal desktop palette, gradient, opacity and spacing. The editor can export separate XML files for use in other mods. Supply PNG icons named after panel titles. Icon packs are loaded for the session and are separate from theme files. The VR panel retains the original settings.
