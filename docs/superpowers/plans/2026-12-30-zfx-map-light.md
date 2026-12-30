# ZFX Map Light Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let sun and sky light bounce around the whole map, so shade picks up colour from sunlit cliffs and snow, and daylight reaches into cabins, wherever the camera looks.

**Architecture:** ZFX draws the map around the camera into a grid of half-metre blocks that hold colour and glow. Each frame a
compute shader lights some of the blocks from the sun, the sky and the last bounce, then refreshes some of the light probes that
stand every two metres by tracing rays through the blocks. The existing light trace asks the probes whenever a ray leaves the screen.

**Tech Stack:** C# net48, Unity 6000.2.9f1 URP render graph, HLSL compute (Direct3D 11), xUnit, the render probe.

**Spec:** [2026-12-30-zfx-materials-and-light-design.md](../specs/2026-12-30-zfx-materials-and-light-design.md), stage 2.

## Global Constraints

- Natural Classic, Clear View and the new control at 0 look exactly as before.
- Performance, Balanced and the headset cost at most 10% more. Performance and the headset leave map light out.
- Maps with one fixed painted light, such as City and Caves, keep it: map light runs only where Own Light does.
- Players never enter the grid, so they cast no blocky light. They receive it, with their colours readable.
- The game's meshes and materials are read, never changed. Nothing is sent.
- Existing config keys keep their names. New settings load with the preset's value.
- A graphics card or driver without compute shaders keeps today's light and logs it once.
- No comments except the license header, one type per file, zero warnings, no allocation per frame.
- Commit on `master` with no AI attribution. Every commit passes `python Tools/verify.py`.

## Review Focus

- The camera crosses the map or cuts to another player: light settles within a second, with no flash and no black (Tasks 1 and 3).
- A thin wall between a sunny and a dark side: light does not leak through it (Task 3).
- The sun sets or the sky changes: the bounce follows, and never grows brighter by itself (Task 3).
- The map unloads while the grid is being drawn: the old light is dropped, not carried to the new map (Task 2).
- Real frames pass between steps in every check, because stage 1's worst bug hid in a test without them (all tasks).

## Files

| File | Responsibility |
| --- | --- |
| `Zfx/Shaders/MapLighting/MapGrid.cs` | Where the grid stands and how it moves in whole steps |
| `Zfx/Shaders/MapLighting/LightSchedule.cs` | Which blocks and probes are refreshed this frame |
| `Zfx/Shaders/MapLighting/MapBlocks.cs`, `BlockPass.cs` | Draw the map into the blocks |
| `Zfx/Shaders/MapLighting/MapProbes.cs` | Light the blocks and refresh the probes |
| `Tools/Shaders/Assets/Zetori/ZfxBlocks.shader`, `ZfxMapLight.compute`, `ZfxMapLight.hlsl` | Drawing, lighting, and reading the probes |

---

### Task 1: Grid and schedule

**Files:** Create `MapGrid.cs`, `LightSchedule.cs`. Test: `Tests/Zetori.Tests/Zfx/Shaders/MapLighting/MapGridTests.cs`, `LightScheduleTests.cs`, and the sources in `Zetori.Tests.csproj`.

**Interfaces:**
- Produces: `readonly struct GridStep { int X, Y, Z }`, equatable.
- Produces: `sealed class MapGrid`: `BlockSize = 0.5f`, `BlocksWide = 160`, `BlocksHigh = 80`, `ProbeEvery = 4`, `ProbesWide = 40`, `ProbesHigh = 20`, `Slack = 12f`; `bool Follow(float x, float y, float z)` true when it moved; `GridStep Origin` in probes; `GridStep Shift` since the last move; `bool Jumped` when nothing overlaps; `void Forget()`.
- Produces: `sealed class LightSchedule`: `LightSchedule(int blockParts, int probeParts)`; `void Advance()`; `int BlockPart`, `int ProbePart`; `bool Settling` for the first full round after `void Restart()`, when all parts run at four times the rate.

- [ ] **Step 1: Write failing tests:** `ItStaysPutForSmallMoves` (11 m), `ItMovesInWholeProbes` (origin times 2 m, shift matches), `AFarMoveIsAJump` (100 m), `ForgettingMovesItAgain`, `EveryPartIsVisitedOncePerRound`, `ARestartSettlesFasterAndThenSlowsDown`.
- [ ] **Step 2: Run** `dotnet test Tests/Zetori.Tests -c Release --filter "MapGridTests|LightScheduleTests"`. Expected: does not compile.
- [ ] **Step 3: Implement. Step 4: Run again.** Expected: 6 passed.
- [ ] **Step 5: Commit** "Place the ZFX map light grid".

### Task 2: Draw the map into blocks

**Files:** Create `MapBlocks.cs`, `BlockPass.cs`, `ZfxBlocks.shader`. Modify `BundleBuilder.cs`, `ShaderLibrary.cs`, `ZfxShaderIds.cs`.

**Interfaces:**
- Consumes: `MapGrid`, `CoverSubjects.Gather()`.
- Produces: `sealed class MapBlocks : IDisposable { bool Advance(MapGrid grid, int layers, IReadOnlyList<Renderer> excluded); RenderTexture? Colour; RenderTexture? Glow; void Forget(); }`. `Colour` is `R8G8B8A8_UNorm` 160x80x160 with alpha 1 where something stands. `Glow` is `B10G11R11` at half that size. `Advance` returns true on the frame a new set is complete.

- [ ] **Step 1: Write the pass.** An orthographic camera like `CoverMap`'s looks along one axis per frame, three frames in all. `ZfxBlocks.shader` reads base colour and glow as `ZfxSurface.shader` does, moving those reads to a shared `ZfxBase.hlsl`, and writes them from the fragment shader into the back set. The sets swap when all three axes are done, so half-drawn blocks are never used. Redraw when the grid moves, on map events and every 20 s.
- [ ] **Step 2: Prove it in the probe** with real frames: a cut through the Forest at 1.5 m height beside a camera picture from above. Expected: walls, trunks and floor match, players are absent, and `Forget` during drawing leaves both textures null until the next full set.
- [ ] **Step 3: Time it.** Expected: at most 1 ms on each of the three frames. Otherwise draw one axis over several frames by layers of the grid.
- [ ] **Step 4: Build, verify, commit** "Draw the map into light blocks".

### Task 3: Light the blocks and probes

**Files:** Create `ZfxMapLight.compute`, `MapProbes.cs`. Modify `BundleBuilder.cs`, `ShaderLibrary.cs` (`Compute(string name)`).

**Interfaces:**
- Consumes: Tasks 1 and 2, and the sun, sky and cover fields of `ZfxEnvironment`.
- Produces: `sealed class MapProbes : IDisposable { void Advance(MapBlocks blocks, MapGrid grid, in ZfxEnvironment environment, ZfxQuality quality); Texture? Light; Vector4 Origin; void Forget(); }`. `Light` is `R16G16B16A16_SFloat`, 40x20x240: six directions stacked in depth, alpha is how far the probe can be trusted.

- [ ] **Step 1: Kernel `Light`,** one eighth of the blocks a frame: colour times (sun through the cover maps, sky where the cover map is open, plus the probes' last light), plus glow. Colour is capped at 0.8 so the bounce always dies out.
- [ ] **Step 2: Kernel `Gather`,** one sixteenth of the probes a frame, 32 rays each at Quality and Ultra and 16 at Balanced, up to 40 m through the blocks. A ray that leaves the grid upward takes the sky. New light blends in at 0.2. A probe inside a block gets trust 0.
- [ ] **Step 3: Kernel `Shift`** moves the probes when the grid moves; new ones start from their nearest neighbour and settle first.
- [ ] **Step 4: Check in the probe with real frames** and log numbers:
      a white closed box stays below 0.01 inside; a box with one opening is brightest near it; a wall of one block lets less than 5% through;
      with the sun removed the light falls every round and is below 1% after 2 s; after a 100 m jump it is within 10% of settled in 1 s.
- [ ] **Step 5: Build, verify, commit** "Bounce sun and sky light around the map".

### Task 4: Use it

**Files:** Modify `ZfxControl.cs`, `ZfxControls.cs`, `ClassicLook.cs`, `ZfxBudget.cs`, `ZfxEnvironment.cs`, `ZfxView.cs`, `ZfxController.cs`, `ZfxLighting.hlsl`; create `ZfxMapLight.hlsl`. Test: `ZfxLooksTests.cs`, `ZfxSettingsTests.cs`.

**Interfaces:**
- Produces: `ZfxControl.MapLight` after `Bounce`: `Amount(ZfxControl.MapLight, ZfxGroup.Light, "Map Light", 1f, 2f, "Sun and sky light that bounces around the whole map, so shade picks up colour from sunlit cliffs and snow and daylight reaches indoors. Works with Own Light. Never used in the headset.")`
- Produces: `static bool ZfxBudget.BouncesAround(ZfxQuality quality, bool eased)`: false when eased or at Performance.

- [ ] **Step 1: Write failing tests:** Classic and Clear View hold 0, scenes hold 1, a stored look gets its preset's value, and `MapLightIsLeftOutInTheHeadsetAndAtPerformance`. Run them, implement, run again.
- [ ] **Step 2: Trace.** A ray that misses on screen takes the probes in its direction in place of the sky guess. A hit on screen stays as it is. Sampling starts half a block off the surface along `ZfxMatter.flat` and weighs the eight probes by trust and by facing.
- [ ] **Step 3: Indoors.** In `ZfxRelitSurface`, half of the `sheltered` painted light gives way to the probes where they are trusted, so cabins follow the day and lamps keep their colour.
- [ ] **Step 4: Compare at 0 with the version before this plan,** with Clear View and Natural Classic. Expected: pixel-identical.
- [ ] **Step 5: Check that turning the camera does not change the light.** The same patch of shade with the sunlit cliff in view and out of view. Expected: within 3%. Log today's value beside it.
- [ ] **Step 6: Pictures before and after:** the pavilion inside, cliffs in shade and tree shade at noon, dusk and night in Forest, then Canyon, Mountain and Beach. Look for blocks, blotches, leaks, washed-out shade and tinted players. Fix what shows.
- [ ] **Step 7: Build, verify, commit** "Light shade and cabins from the whole map".

### Task 5: Cost, video and docs

- [ ] **Step 1: Time every quality** with the control at 0 and 1. Limits: Balanced at most 0.22 ms more, headset at most 0.1 ms more. Quality and Ultra are reported; above 0.6 ms more, halve the probe rate first.
- [ ] **Step 2: Exports.** The schedule runs once per picture. While `PictureClock.Paced`, it uses the settling rate, so the first pictures of a video are already lit. Compare picture 1 and picture 60 of a still camera. Expected: within 3%.
- [ ] **Step 3: Both eyes** match as before. **Step 4:** retake the preview photos.
- [ ] **Step 5: Docs:** `CLAUDE.md` layout lines for `Zfx/Shaders/MapLighting/` and gotchas (players stay out of the blocks; light must lose energy each bounce), README phrase.
- [ ] **Step 6: Full tests, `python Tools/verify.py`, commit, then one fresh reviewer,** told to look at behaviour over real frames.
