# ZFX Real Materials Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the game's snow, rock, bark, planks and stone real bumps, shine and fine detail in ZFX Shaders.

**Architecture:** The game packs its textures into shared arrays named `TexArrayAtlas_*`. Zetori takes a small print of
every slice on the graphics card and matches it against a shipped catalogue, which gives each slice a surface kind. The ZFX
surface pass looks the kind up, adds detail from Zetori's own texture array to the normal, and writes shade, smoothness and
the undetailed normal to a fourth target that the lighting reads.

**Tech Stack:** C# net48, Unity 6000.2.9f1 URP render graph, HLSL, Python 3 with UnityPy and Pillow, xUnit.

**Spec:** [2026-12-30-zfx-materials-and-light-design.md](../specs/2026-12-30-zfx-materials-and-light-design.md), stage 1.
Stages 2 to 4 each get their own plan once the stage before is done, because each is tuned against its pictures.

## Global Constraints

- Player colours stay readable. Natural Classic and Clear View do not change.
- Performance, Balanced and the headset cost at most 10% more than now. Quality and Ultra get the full version.
- The game's materials, meshes and textures are read, never changed. Nothing is sent.
- A surface ZFX does not recognise looks exactly as it does now.
- Existing config keys keep their names. New settings load with the preset's value.
- Both eyes match in the headset.
- Material textures are CC0 from Poly Haven and listed in `THIRD_PARTY_NOTICES.md`.
- No comments except the license header, one type per file, zero warnings, no allocation per frame.
- Commit on `master` with no AI attribution. Every commit passes `python Tools/verify.py`.

## Review Focus

- A game update moves slices to other numbers: they are still recognised (Task 1).
- A game update changes a slice's picture: it becomes unknown, never the wrong material (Task 1).
- A plain white slice, such as a pillow or plastic, is not taken for snow (Task 1).
- Two arrays of the same size and slice count: neither is used, because the shader cannot tell them apart (Task 2).
- An array that loads later, with another map, is recognised then, and one that unloads is dropped (Task 3).

## Files

| File | Responsibility |
| --- | --- |
| `Zfx/Shaders/Surfaces/Materials/SurfaceKind.cs` | The kinds |
| `Zfx/Shaders/Surfaces/Materials/SlicePrint.cs` | One slice's print and how far two are apart |
| `Zfx/Shaders/Surfaces/Materials/SurfaceEntry.cs`, `SurfaceCatalogue.cs` | The shipped catalogue and matching |
| `Zfx/Shaders/Surfaces/Materials/AtlasShape.cs`, `KindTable.cs` | The lookup data the shader reads |
| `Zfx/Shaders/Surfaces/Materials/AtlasReader.cs` | Finds arrays, prints them, uploads the table |
| `Resources/Zfx/surfaces.txt` | The catalogue |
| `Tools/Materials/pack.py`, `catalogue.py` | Make the detail textures and the catalogue |
| `Tools/Shaders/Assets/Zetori/ZfxPrint.shader`, `ZfxMaterials.hlsl` | Printing, and detail in the surface pass |

---

### Task 1: Recognise a slice by its picture

**Files:**
- Create: `SurfaceKind.cs`, `SlicePrint.cs`, `SurfaceEntry.cs`, `SurfaceCatalogue.cs` in `Zfx/Shaders/Surfaces/Materials/`
- Test: `Tests/Zetori.Tests/Zfx/Shaders/Surfaces/Materials/SurfaceCatalogueTests.cs`, and the sources in `Zetori.Tests.csproj`

**Interfaces:**
- Produces: `enum SurfaceKind : byte { None, Snow, Rock, Bark, Planks, Stone }`
- Produces: `sealed class SlicePrint { const int Side = 8; const int Bytes = 256; SlicePrint(byte[] pixels, int offset); float Difference(SlicePrint other); string Serialize(); static SlicePrint Parse(string text); }`.
  Bytes are 8x8 RGBA: sRGB colour, and in alpha four times the brightness spread inside that cell. `Difference` is the mean absolute byte difference.
- Produces: `sealed class SurfaceEntry { string Name; SurfaceKind Kind; float Repeat; SlicePrint Print; byte[]? Mask; }`.
  `Mask` is 64x64 kinds for a slice that holds several surfaces, such as `forestatlas`; then `Kind` is `None`.
- Produces: `sealed class SurfaceCatalogue { static SurfaceCatalogue Parse(string text); IReadOnlyList<SurfaceEntry> Entries; SurfaceEntry? Match(SlicePrint print); }`

Line format, tab separated: `name kind repeat print [mask]`, print and mask in base64. `Match` returns the closest entry within 2.0, and null when a second entry of another kind is within 2.0 as well.

- [ ] **Step 1: Write the failing tests.** `Slice(seed)` builds a print from `new Random(seed)` bytes.

```csharp
[Fact] public void ASliceIsRecognisedWhereverItSits()          // offset 0 and offset 512 in one buffer both match "bark"
    => Assert.All(new[] { 0, 512 }, offset => Assert.Equal(SurfaceKind.Bark, catalogue.Match(new SlicePrint(buffer, offset))!.Kind));
[Fact] public void RoundingInTheGraphicsCardIsForgiven()       // every byte one higher
    => Assert.Equal(SurfaceKind.Bark, catalogue.Match(Shifted(bark, 1))!.Kind);
[Fact] public void AChangedPictureIsUnknown() => Assert.Null(catalogue.Match(Shifted(bark, 12)));
[Fact] public void PlainWhiteIsNotSnow()                       // snow: colour 235, spread 24. plain: colour 235, spread 0
    => Assert.Null(catalogue.Match(Flat(235, 0)));
[Fact] public void TwoKindsThatLookAlikeAreLeftAlone() => Assert.Null(ambiguous.Match(bark));
[Fact] public void PrintsSurviveSaving() => Assert.Equal(0f, SlicePrint.Parse(bark.Serialize()).Difference(bark));
[Fact] public void ADamagedLineIsSkipped() => Assert.Single(SurfaceCatalogue.Parse("broken\n" + good).Entries);
```

- [ ] **Step 2: Run** `dotnet test Tests/Zetori.Tests -c Release --filter SurfaceCatalogueTests`. Expected: does not compile, types missing.
- [ ] **Step 3: Implement the four types.**
- [ ] **Step 4: Run the same command.** Expected: 7 passed.
- [ ] **Step 5: Commit** "Recognise the game's surfaces by their pictures".

### Task 2: The table the shader reads

**Files:**
- Create: `AtlasShape.cs`, `KindTable.cs` in `Zfx/Shaders/Surfaces/Materials/`
- Test: `Tests/Zetori.Tests/Zfx/Shaders/Surfaces/Materials/KindTableTests.cs`

**Interfaces:**
- Consumes: `SurfaceEntry` from Task 1.
- Produces: `readonly struct AtlasShape { AtlasShape(int width, int slices); int Width; int Slices; }`, equatable.
- Produces: `sealed class KindTable { const int Rows = 8; const int Columns = 1024; const int Masks = 8; void Set(AtlasShape shape, SurfaceEntry?[] slices); void Remove(AtlasShape shape); void Block(AtlasShape shape); byte[] Pixels; byte[] MaskPixels; IReadOnlyList<AtlasShape> Shapes; }`.
  One RGBA pixel per slice: kind, repeat times 16, mask number plus one, 0. A blocked shape is left out until removed. Slices past 1024, and rows or masks past 8, are ignored.

- [ ] **Step 1: Write the failing tests** `EachSliceHoldsItsKindAndRepeat` (Bark, repeat 2 gives 3, 32, 0, 0), `UnknownSlicesAreEmpty`,
      `ASliceWithSeveralSurfacesPointsAtItsMask` (blue is 1 and `MaskPixels` starts with the mask), `ArraysOfTheSameShapeAreLeftOut` (`Set`, `Block`: `Shapes` is empty and pixels are 0),
      `ARemovedArrayGivesItsRowBack` and `TooManyArraysAreIgnored` (the ninth does not throw).
- [ ] **Step 2: Run** `dotnet test Tests/Zetori.Tests -c Release --filter KindTableTests`. Expected: does not compile.
- [ ] **Step 3: Implement both types.**
- [ ] **Step 4: Run again.** Expected: 6 passed.
- [ ] **Step 5: Commit** "Lay out recognised surfaces for the ZFX shaders".

### Task 3: Catalogue and runtime reader

**Files:**
- Create: `Tools/Materials/catalogue.py`, `Resources/Zfx/surfaces.txt`, `Tools/Shaders/Assets/Zetori/ZfxPrint.shader`, `Zfx/Shaders/Surfaces/Materials/AtlasReader.cs`
- Modify: `Zetori.csproj` (embedded resource), `BundleBuilder.cs`, `ShaderLibrary.cs` (`Print = "ZfxPrint"`, also in the load list), `ZfxController.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces: `sealed class AtlasReader : IDisposable { AtlasReader(Shader print, SurfaceCatalogue catalogue); void Refresh(); void Tick(); Texture? Table; Texture? Masks; Vector4[] Shapes; int Count; }`. `Shapes` holds width and slice count in x and y.

The print of a slice comes from the game's own small copies, read with `Load`: colour from the 8x8 level, spread from the 4x4 block of brightness each cell covers in the 32x32 level. Python and the graphics card decode those the same way, so prints agree to within rounding. Arrays without small copies are skipped.

- [ ] **Step 1: Write `catalogue.py`** with two commands. `survey <game folder> <out>` lists the slices that map geometry uses in Forest, Canyon, Beach, Mountain, Bayou, Sky Jungle and Metropolis by triangle area, and saves contact sheets with their names and numbers. `write <choices.json>` prints the chosen slices into `surfaces.txt`. Game pictures stay in the scratchpad and are never committed.
- [ ] **Step 2: Survey, look at the sheets and choose.** Take only slices that plainly are one of the five kinds. Draw masks for the 2048 slices `forestatlas` and `treeroomatlas`. Bark and planks get the repeat that makes one detail tile about 1 m; the other kinds use 1.
- [ ] **Step 3: Write `ZfxPrint.shader`,** one full-screen pass into an 8 by slices times 8 `R8G8B8A8_SRGB` target, one 8x8 block per slice.
- [ ] **Step 4: Write `AtlasReader`.** `Refresh` finds loaded `Texture2DArray` objects whose name starts with `TexArrayAtlas_`, draws each new one once and requests an `AsyncGPUReadback`, removes unloaded ones, and blocks shapes that two arrays share. `Tick` matches at most 100 finished slices a frame, then uploads the table. A failed readback logs once and leaves that array unknown.
- [ ] **Step 5: Wire it into `ZfxController`:** `Refresh` from `OnSceneLoaded`, `OnSceneUnloaded` and start, `Tick` from `Prepare`, `Dispose` in `OnDestroy`.
- [ ] **Step 6: Check in the probe** against the exported Forest and Canyon arrays, with array names set in `Forest.cs`. Log each match. Expected: every catalogued slice matches its own entry, no other slice matches, and swapping two slices still matches both.
- [ ] **Step 7: Build, verify, commit** "Find snow, rock, bark, planks and stone in the game's textures".

### Task 4: Detail textures

**Files:**
- Create: `Tools/Materials/pack.py`, `Tools/Shaders/Assets/Zetori/Materials/{snow,rock,bark,planks,stone}.png`
- Modify: `BundleBuilder.cs`, `ShaderLibrary.cs`, `THIRD_PARTY_NOTICES.md`

**Interfaces:**
- Produces: `ShaderLibrary.Layers(string name) : Texture2DArray?` and `ShaderLibrary.Materials = "materials"`: 1024x1024, 5 layers in `SurfaceKind` order less one, BC7, linear, with mips, trilinear, repeat.
  Red and green are the normal, blue is shade with an average of 0.5, alpha is smoothness.

| Kind | Poly Haven texture |
| --- | --- |
| Snow | `snow_02` |
| Rock | `rock_face_03` |
| Bark | `bark_brown_02` |
| Planks | `weathered_brown_planks` |
| Stone | `rustic_stone_wall_02` |

- [ ] **Step 1: Download the 1k PNG `Diffuse`, `nor_dx`, `Rough` and `AO` maps** (about 60 MB) into the scratchpad. Needs the owner's yes, given with this plan.
- [ ] **Step 2: Write `pack.py <in> <out>`:** shade is brightness over its own 128-pixel blur, times AO, scaled to average 0.5, so the game's colour and brightness stay. Smoothness is one minus roughness, never below 1/255. It exits with an error if an average is not 0.5 within 0.01.
- [ ] **Step 3: Build the array in `BundleBuilder`** beside `MakeVolume`, load it in `ShaderLibrary`, and run `python Tools/build-shaders.py`. Expected: `ZETORI built` with no errors, and at most 9 MB more than 8,094,587 bytes.
- [ ] **Step 4: List the five textures, their authors and CC0** in `THIRD_PARTY_NOTICES.md`.
- [ ] **Step 5: Build, verify, commit** "Add real snow, rock, bark, plank and stone detail".

### Task 5: The Real Materials control

**Files:**
- Modify: `ZfxControl.cs`, `ZfxControls.cs`, `ClassicLook.cs`, `ZfxBudget.cs`
- Test: `ZfxLooksTests.cs`, `ZfxSettingsTests.cs`

**Interfaces:**
- Produces: `ZfxControl.Materials` after `SurfaceDetail`: `Amount(ZfxControl.Materials, ZfxGroup.Light, "Real Materials", 1f, 1.5f, "Real bumps, shine and fine detail on snow, rock, bark, planks and stone. Needs Real Surfaces. Never used on players or in the headset.")`
- Produces: `static int ZfxBudget.MaterialDetail(ZfxQuality quality, bool eased)`: 0 when eased or at Performance, 1 at Balanced, 2 at Quality and Ultra.

- [ ] **Step 1: Write the failing tests.** Add `[InlineData((int)ZfxControl.Materials, 0f, 0f)]` to `NaturalClassicAndClearViewKeepTheirFormerValues`, `[InlineData((int)ZfxControl.Materials)]` to `ScenesAreBuiltOnNatural` and `ClearViewLeavesOutWhatNaturalAdds`, `MaterialsAreLeftOutInTheHeadsetAndAtPerformance`, and `AStoredLookGetsItsPresetsMaterials` (preset Natural Classic with no stored key gives 0, Natural gives 1).
- [ ] **Step 2: Run** `dotnet test Tests/Zetori.Tests -c Release --filter "ZfxLooksTests|ZfxSettingsTests"`. Expected: does not compile.
- [ ] **Step 3: Implement,** with `Materials` at 0 in `ClassicLook`, which Clear View is built on. The panel, reset and search read `ZfxControls.All`, so check that the slider appears in the Light group without more code.
- [ ] **Step 4: Run again.** Expected: all pass.
- [ ] **Step 5: Commit** "Add the Real Materials control".

### Task 6: Draw the detail

**Files:**
- Create: `Tools/Shaders/Assets/Zetori/ZfxMaterials.hlsl`
- Modify: `ZfxSurface.shader`, `ZfxMatter.hlsl`, `ZfxCommon.hlsl`, `ZfxLighting.hlsl`, `SurfaceRecorder.cs`, `SurfaceTargets.cs`, `ZfxEnvironment.cs`, `ZfxShaderIds.cs`, `ZfxView.cs`, `ZfxController.cs`

**Interfaces:**
- Consumes: `AtlasReader`, `ShaderLibrary.Layers`, `ZfxControl.Materials`, `ZfxBudget.MaterialDetail`.
- Produces: `SurfaceTargets.Relief` (`_ZfxRelief`, `R8G8B8A8_UNorm`): red shade, green smoothness with 0 meaning no material, blue and alpha the undetailed normal, octahedral.
- Produces: `ZfxMatter.flat`, `.shade`, `.smooth`. Stage 2 reads `flat` for its light lookups.

- [ ] **Step 1: Find the kind.** The vertex shader compares the array's width and slice count from `GetDimensions` with `_ZfxKindShapes` and passes the row on without interpolation. The fragment reads the table by slice, and the mask by `frac(uv)` when there is one. No kind for players, glowing materials, or a base map that is not in an array.
- [ ] **Step 2: Add the detail.** Snow, rock and stone are projected from three sides in object space times object scale, so moving things keep their pattern, with one tile per 2, 3 and 2 m. Bark and planks use the mesh UV times the repeat, so the grain follows the trunk or board, with a tangent frame from derivatives. Detail level 2 blends in the same texture at 0.27 of the scale from 8 to 30 m to hide tiling; level 1 uses the strongest side only and no second scale. Normal strength and shade follow the slider. Use `SampleGrad` inside branches.
- [ ] **Step 3: Light it.** The half-size normal and the weights in `ZfxUpsample` use `flat`, so the denoiser stays smooth. `ZfxOwnLight` uses the detailed normal. After `ZfxTouchUp` and `ZfxRelitSurface` the colour is multiplied by twice `shade`. Where the map keeps its painted light, it is also multiplied by `1 + clamp(dot(normal, toward) - dot(flat, toward), -0.45, 0.45)`, with `toward` as in `ZfxRelief`. `ZfxGrain` is left out where there is a material.
- [ ] **Step 4: Add the sun's highlight** in `ZfxRelitSurface`: GGX with 0.04 reflectance and roughness `1 - smooth`, times shadow and sun colour. Reflections keep reading the game's gloss.
- [ ] **Step 5: Bind it in `ZfxView`.** Without a table, detail textures or the control, the detail level is 0, the pass writes smoothness 0, and the fourth target is not created: `_ZfxRelief` is then a black texture and `flat` equals `normal`.
- [ ] **Step 6: Compare with the control at 0 against the version before this task** in the probe: Forest noon and night, City, Clear View. Expected: no pixel more than 1/255 apart.
- [ ] **Step 7: Take before and after pictures** at 1920x1080 of Forest at noon, dusk and night, Canyon, Mountain, Beach and City, near (1 m), mid (6 m) and far (30 m). Look for visible tiling, seams, shimmer while moving, wrong materials, and darker or tinted averages. Fix what shows.
- [ ] **Step 8: Build, verify, commit** "Draw real bumps, shine and detail on the game's surfaces".

### Task 7: Cost, both eyes and docs

**Files:**
- Modify: `CLAUDE.md`, `Updates/WhatsNew.cs`, `Resources/Previews/*`, this plan

- [ ] **Step 1: Time every quality** with the control at 0 and 1, in the window with `EASED=0`: `Cost5` with the game closed, else the fastest frames of `Cost6`. Limits: Balanced at most 10% more than 2.9 ms. Quality and Ultra are reported; above 0.5 ms more, simplify the second scale first. Time `Cost7`: the headset at most 0.1 ms more.
- [ ] **Step 2: Compare stereo with mono** in `Stereo.cs`. Expected: both eyes match as before.
- [ ] **Step 3: Retake the look, sky and time photos** with `Photos`. Expected: `PhotoNamesTests` passes.
- [ ] **Step 4: Update docs.** `CLAUDE.md`: the `Surfaces/Materials/` and `Tools/Materials/` layout lines, and a gotcha that slices are known by picture, so a game update can only make a surface unknown and `catalogue.py` adds it back. What's New: one line on Real Materials.
- [ ] **Step 5: Run `python Tools/verify.py` and the full tests, commit** "Show real materials in the previews and document them".
- [ ] **Step 6: Report** the pictures, timings and what still needs checking in the game and a headset. Then plan stage 2.
