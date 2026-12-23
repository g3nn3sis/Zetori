# ZFX Live Rays Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Sun and moon shafts that drift, are cut by trees and roofs, and show wherever the camera looks.

**Architecture:** An orthographic depth camera looks along the light and renders a "cover map" of the
world around the viewer, only when something changed. A new low-resolution pass marches each view ray
through that map and drifting noise, a resolve pass steadies it over frames, and Finish adds it. Stage 2
reuses the cover map, pointed straight down, to keep ground under roofs dry.

**Tech Stack:** C# / net48 BepInEx, Unity 6000.2.9f1 URP render graph, HLSL, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-23-zfx-live-effects-design.md` (stage 1). Stages 2 to 4 get
their own plans after this one lands.

## Global Constraints

- Release build: warnings are errors, zero warnings. `python Tools/verify.py` passes before every commit.
- Comment-free C# with the three-line license header. One type per file, `internal sealed`.
- Never rename a config section or key. New key: `ZFX` / `Live Rays`, default `0.35`.
- The slider is the stage's switch: `0` is off. `Clear View` sets it to `0`.
- Both eyes match. Keep Frame Rate and quality levels scale the cost.
- Commit on `master`, no AI attribution lines.
- No per-frame allocations.

## Review Focus

- Spectator camera more than 32 m from the headset player: the headset's shafts lose tree shadows, nothing else breaks (Task 5).
- Replay playback: puppets and hidden live rigs must not be baked into the cover map (Task 5).
- A map load or teleport: the cover map redraws at once, not five seconds later (Task 1).
- Night, caves and heavy rain: shafts fade with sun visibility and never glow indoors under full cover (Task 4 probe).
- Saved looks made before this change load with Live Rays at its default (Task 2, existing config default behaviour).

---

### Task 1: When to redraw a cover map

**Files:**
- Create: `Zfx/Cover/CoverRefresh.cs`
- Create: `Tests/Zetori.Tests/Zfx/CoverRefreshTests.cs`
- Modify: `Tests/Zetori.Tests/Zetori.Tests.csproj` (add `..\..\Zfx\Cover\CoverRefresh.cs`)

**Interfaces:**
- Produces: `internal sealed class CoverRefresh` with
  `bool Due(float x, float y, float z, float towardX, float towardY, float towardZ, float time)` and `void Forget()`.
  `Due` remembers its arguments when it returns true. No Unity types.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void FirstAskIsDue()
[Fact] public void NothingChangedIsNotDue()
[Fact] public void MovingSixMetresIsDue()          // 5.9 m false, 6.1 m true
[Fact] public void SunTurningTwoDegreesIsDue()     // 1.5 degrees false, 2.5 degrees true
[Fact] public void OldMapsAreDueAfterFiveSeconds() // 4.9 s false, 5 s true
[Fact] public void ForgettingMakesItDue()
```

- [ ] **Step 2:** Run `dotnet test Tests/Zetori.Tests -c Release`. Expected: build fails, `CoverRefresh` not found.
- [ ] **Step 3:** Implement with `MoveDistance = 6f`, `TurnDegrees = 2f`, `MaximumAge = 5f` as `private const`.
- [ ] **Step 4:** Run the tests. Expected: PASS.
- [ ] **Step 5:** Commit "Add cover map refresh rules".

### Task 2: The Live Rays setting and its quality budget

**Files:**
- Modify: `Zfx/Looks/ZfxControl.cs`, `ZfxControls.cs`, `ZfxPresets.cs`, `ZfxBudget.cs`
- Modify: `UI/Panels/ZfxPanel.cs` (add `LiveRays` to `QuickControls`)
- Test: `Tests/Zetori.Tests/Zfx/ZfxLooksTests.cs`

**Interfaces:**
- Produces: `ZfxControl.LiveRays` (after `SunRays`), `int ZfxBudget.ShaftSteps`, `int ZfxBudget.CoverResolution`.

Control: group Atmosphere, name `Live Rays`, default `0.35`, range `0..2`, description
"Drifting shafts of sun or moon light through trees and mist, even when you look away from them."

| Preset | Live Rays | Preset | Live Rays |
| --- | --- | --- | --- |
| Natural | 0.35 | Rainforest | 0.6 |
| Clear View | 0 | Neon Night | 0.3 |
| Cinematic | 0.7 | Dream | 0.8 |
| Vivid Jungle | 0.5 | Haunted | 0.45 |
| Golden Hour | 1.0 | Comic Book | 0 |
| Moonlit | 0.5 | Old Tape | 0.25 |

| Quality | ShaftSteps | CoverResolution |
| --- | --- | --- |
| Performance | 10 | 512 |
| Balanced | 16 | 1024 |
| Quality | 24 | 1024 |
| Ultra (fallback arm) | 36 | 2048 |

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void ClearViewTurnsOffLiveRays() =>
    Assert.False(ZfxPresets.Find("Clear View")!.Look.Uses(ZfxControl.LiveRays));

[Fact] public void ShaftCostGrowsWithQuality() // ShaftSteps strictly rising, CoverResolution never falling
```

- [ ] **Step 2:** Run the tests. Expected: build fails on `ZfxControl.LiveRays`.
- [ ] **Step 3:** Add the control, preset values, budget fields and quick control.
- [ ] **Step 4:** Run the tests. Expected: PASS.
- [ ] **Step 5:** Commit "Add the Live Rays setting".

### Task 3: The cover map

**Files:**
- Create: `Zfx/Cover/CoverMap.cs`

**Interfaces:**
- Produces:
  `internal sealed class CoverMap : IDisposable` with `CoverMap(string name)`,
  `Texture? Texture { get; }` (null until first drawn), `Matrix4x4 WorldToMap { get; }`,
  `void Render(Vector3 centre, Vector3 toward, int resolution, IReadOnlyList<Renderer> excluded)`, `Dispose()`.
- No game types, so the Unity probe can compile it.

Decisions:
- A disabled orthographic camera, half size `32f`, depth range `80f`, `useOcclusionCulling = false`, post-processing and shadows off.
- Target: `RenderTexture(resolution, resolution, 24, RenderTextureFormat.Depth)`, point filtered. URP draws depth only for this format.
- Draw with `RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target })`.
- Set `forceRenderingOff` on `excluded` for the request only, then restore each renderer's earlier value in `finally`.
- Snap `centre` to whole texels in the light's plane, so shafts do not shimmer as the viewer moves.
- `WorldToMap = GL.GetGPUProjectionMatrix(camera.projectionMatrix, true) * camera.worldToCameraMatrix`.

- [ ] **Step 1:** Implement the class.
- [ ] **Step 2:** Run `dotnet build Zetori.csproj -c Release`. Expected: 0 warnings, 0 errors.
- [ ] **Step 3:** Commit "Add the ZFX cover map".

Its behaviour is proven by the probe in Task 4.

### Task 4: The shaft passes

**Files:**
- Create: `Tools/Shaders/Assets/Zetori/ZfxShafts.hlsl`
- Modify: `Zfx.shader` and `Zfx/Rendering/ZfxStep.cs` (append `Shafts`, `ShaftsResolve` after `Copy`)
- Modify: `ZfxCommon.hlsl`, `ZfxFinish.hlsl`, `Zfx/Rendering/ZfxView.cs`, `ZfxHistory.cs`, `ZfxShaderIds.cs`, `ZfxEnvironment.cs`
- Rebuild: `Resources/Shaders/zetori.shaders`

**Interfaces:**
- Consumes: `ZfxControl.LiveRays`, `ZfxBudget.ShaftSteps`, `CoverMap.Texture`, `CoverMap.WorldToMap`.
- Produces: `ZfxEnvironment.SunCover` (`Texture?`) and `ZfxEnvironment.SunCoverMatrix` (`Matrix4x4`).
- Shader inputs: `TEXTURE2D(_ZfxSunCover)`, `float4x4 _ZfxSunMap`, `float4 _ZfxShaft` (strength, reach, density, map valid),
  `float4 _ZfxShaftSteps` (steps, 0, 0, 0), `TEXTURE2D_X(_ZfxShafts)`.

Decisions:
- `CastsShafts` = `look.Uses(LiveRays) && environment.SunVisibility > 0.01f`. It also drives the Geometry pass and history advance.
- Shafts render at half of the trace size, `R16_SFloat`, with their own history buffer.
- Strength `look[LiveRays] * SunVisibility`, reach `40`, density `0.04 + look[Fog] * 0.06`.
- Outside the map, or with no map, a point counts as lit, fading in over the map's last 10 percent.
- ShaftsResolve: 3x3 blur, then reproject and clamp to the neighbourhood with the same depth test as `ZfxReflectionResolveFragment`.
- Finish adds `shafts * _ZfxSunColor.rgb * _ZfxShaft.x`.

The march:

```hlsl
float depth = min(ZfxHalfLinearDepth(uv), reach);
ray = world(uv, depth) - eye;
for each of steps: point = eye + ray * ((i + jitter) / steps);
    drift = smoothstep(0.25, 0.85, valueNoise3(point * 0.35 + float3(0.6, 0.15, 0.4) * time));
    sum += lit(point) * density * exp(-max(point.y - fogBase, 0) / fogHeight) * drift * 2 * length(ray) / steps;
phase = Henyey-Greenstein, g = 0.6, scaled to 1 toward the sun and never below 0.25;
return saturate(1 - exp(-sum)) * phase;
```

- [ ] **Step 1:** Write the passes and the C# recording.
- [ ] **Step 2:** `python Tools/build-shaders.py`. Expected: `Wrote Resources\Shaders\zetori.shaders`, no shader errors.
- [ ] **Step 3:** `dotnet build Zetori.csproj -c Release`. Expected: 0 warnings.
- [ ] **Step 4: Probe** in a throwaway copy of `Tools/Shaders` in the session scratchpad: a floor, a slatted roof over half of it,
  a low sun, `Zfx/Cover`, `Zfx/Looks`, `Zfx/Grading` and `Zfx/Rendering` copied in. Render with Live Rays at 0 and 1.
  Expected: the two images differ; shafts show under the slats with the sun behind the camera; air under a solid roof
  is darker than open air; shadows line up with the slats (this proves the map's flip and depth direction).
- [ ] **Step 5:** Commit "Add live light shafts to ZFX".

### Task 5: Feed it from the game

**Files:**
- Create: `Zfx/Cover/CoverSubjects.cs` (the renderers to leave out: active rigs and replay puppet bodies)
- Modify: `Zfx/ZfxController.cs`, `docs/zfx.md`

**Interfaces:**
- Consumes: `CoverRefresh`, `CoverMap`, `ZfxEnvironment.SunCover`, `ZfxEnvironment.SunCoverMatrix`.
- Produces: `internal sealed class CoverSubjects` with `IReadOnlyList<Renderer> Gather()`, reusing its list.

Decisions:
- Centre: the window camera when ZFX is on the game window and `CameraManager.camera` is alive, else `GTPlayer`.
- Redraw only when `LiveRays` is used, `SunVisibility > 0.01` and `CoverRefresh.Due`. Resolution from the window quality,
  or the headset quality when centred on the player.
- `ForgetHistory` also calls `CoverRefresh.Forget()`. Dispose the map in `OnDestroy`.
- A failed redraw logs once through `Log.ExceptionOnce("zfx-cover", ...)` and leaves shafts without cover.
- `docs/zfx.md`: a `Live Rays` row in the effect table, one line on the cover map, one in-game check
  ("Live Rays in Forest, Canyons and Caves, both eyes, and during a replay").

- [ ] **Step 1:** Implement and wire.
- [ ] **Step 2:** `python Tools/verify.py`. Expected: `All verification checks passed.`
- [ ] **Step 3:** Commit "Feed live rays from the game's map".
