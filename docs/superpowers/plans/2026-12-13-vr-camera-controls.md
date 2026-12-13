# VR camera controls Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Roll Lock and Smooth Camera for the VR camera's first person view, buttons for both on the tablet, and the control panel's open/close animation on the tablet.

**Architecture:** One `PopTransition` class drives both the in-game panel and the tablet. Roll lock and smoothing act on the head pose in `VrCameraRig` before `VrCameraView`. The two new tablet buttons reuse an existing button mesh.

**Tech Stack:** C# net48, BepInEx, Unity, xunit.

**Spec:** `docs/superpowers/specs/2026-12-13-vr-camera-controls-design.md`

## Global Constraints

- Follow `CLAUDE.md`: no comments, license header on new files, warnings are errors.
- Do not commit; the main session reviews first.
- With both toggles off, the view behaves exactly as before (head turn rate 14, position snapped).
- Build: `dotnet build Zetori.csproj -c Release`. Tests: `dotnet test Tests/Zetori.Tests -c Release`. Never pass `-p:UploadRemoteAssets=false`.

## Review Focus

Unity types are not available to the test project, so lines 1 to 5 are checked by reading the diff.

1. Follower shot, or switching Follower to Hand from the menu: the stream stays on the lens, never jumps to the head.
2. Tablet put away and brought back mid-animation: it pops from nothing again.
3. Leaving the Camera mode mid-open: the tablet closes, hides and disables its preview camera.
4. Looking straight up or down with Roll Lock on: no flip.
5. Snap turn and fast swinging with Smooth Camera on: the camera stays within 2 cm of the eyes.

---

### Task 1: Shared pop transition

**Files:**
- Create: `Shared/Dynamics/PopTransition.cs`, `Tests/Zetori.Tests/Shared/Dynamics/PopTransitionTests.cs`
- Modify: `UI/InGame/InGamePanel.cs`

**Interfaces:**
- Produces `internal sealed class PopTransition` in `Zetori.Shared.Dynamics`: `bool Open` (direction of the last step), `float Openness`, `float Scale` (`Easing.OutBack(Openness)`), `bool Closed` (`Openness <= 0`), `bool Opened` (`Openness >= 1`), `void Step(bool open, float deltaTime)` (0.25 s to open, 0.15 s to close, clamped), `void Reset()` (openness 0, `Open` false).

- [ ] **Step 1:** Write tests: starts closed with `Scale` 0; `Step(true, 0.125f)` gives 0.5 and a second step gives `Opened` with `Scale` 1; from open, `Step(false, 0.075f)` gives 0.5 and a second step gives `Closed`; `Step(true, 0.2f)` gives `Scale > 1`; a 5 s step stops at 1 or 0; `Reset` after opening gives `Closed` and `Open` false.
- [ ] **Step 2:** Run the tests: compile failure.
- [ ] **Step 3:** Implement `PopTransition`; run the tests: pass.
- [ ] **Step 4:** Replace `openness`, `OpenSeconds` and `CloseSeconds` in `InGamePanel` with it. Behaviour unchanged.

### Task 2: Tablet opens and closes like the panel

**Files:**
- Modify: `GameCamera/Vr/VrCameraRig.cs`, `GameCamera/Vr/VrCameraModel.cs`, `GameCamera/CameraManager.cs`, `Tests/Zetori.Tests/Zetori.Tests.csproj`
- Delete: `GameCamera/Vr/VrCameraScreenPower.cs`, `Tests/Zetori.Tests/GameCamera/Vr/VrCameraScreenPowerTests.cs`

**Interfaces:**
- Consumes `PopTransition`.
- Produces `VrCameraRig.PutAway()` (was `FadeAway`) and a flag `arriving` in the rig: true from a summon until the pop finishes or the tablet is hidden.

- [ ] **Step 1: Rig.** One `StepOpening(camera, visible, scale, deltaTime)` replaces `StepScale`, `StepFade`, `StepSink` and the screen power step: when `visible != opening.Open`, kick `PanelMotion.OpenKick` or `CloseKick`; step the transition; tick the motion; `SetScale(scale * opening.Scale, motion.Scale)`; show, or hide when `Closed`. Remove the other open and close kicks (the grab kick stays). `Deploy` and `Place` call `opening.Reset()` when the tablet was not visible and put it straight at its target. Remove rise, ground probe, landing buzz, fade, sink and screen power with their constants.
- [ ] **Step 2: Rig state.** `TabletInteractive` is `TabletVisible && opening.Opened`. `Deploy` sets `arriving`, `Place` clears it, and the head view is used while `!deployed || arriving` (not `!opening.Opened`: the Follower shot hides the tablet but films from it). `FilmSubject` waits for `opening.Opened`. The preview updates while the transition is not `Closed`.
- [ ] **Step 3: Model.** Remove `SetFade`, `SetScreenPower` and everything only they used (blend properties, draw orders, saved material colours). The screen scale comes from the punch alone. Accent colours keep alpha 1.
- [ ] **Step 4:** Rename `CameraManager.FadeVrCamera` to `PutVrCameraAway`, delete the screen power files and csproj line, build and test.

### Task 3: Roll Lock and Smooth Camera

**Files:**
- Modify: `Base/Config/CasterConfig.cs`, `GameCamera/Vr/VrCameraShots.cs`, `GameCamera/Vr/VrCameraView.cs`, `GameCamera/Vr/VrCameraRig.cs`, `UI/Panels/VrCameraPanel.cs`

**Interfaces:**
- Produces `CasterConfig.VrRollLock` ("VR Camera", "Roll Lock", false, "Keeps the in-game VR camera's first person view level when you tilt your head.") and `CasterConfig.VrSmoothing` ("VR Camera", "Smooth Camera", false, "Very slightly smooths the in-game VR camera's first person view without bringing your body into shot.").

- [ ] **Step 1:** Add the entries and, after First Person Cosmetics on the panel, toggles "Roll Lock" and "Smooth Camera", each followed by `panel.Hint(entry)`.
- [ ] **Step 2:** Add to `VrCameraShots`:

```csharp
private const float LevelFadeSteepness = 0.35f;

internal static Pose Level(Pose head)
{
    Vector3 forward = head.rotation * Vector3.forward;
    float steepness = Vector3.ProjectOnPlane(forward, Vector3.up).magnitude;
    Quaternion level = Quaternion.LookRotation(forward, Vector3.up);
    return new Pose(head.position, Quaternion.Slerp(head.rotation, level, Mathf.Clamp01(steepness / LevelFadeSteepness)));
}
```

- [ ] **Step 3:** `VrCameraView.Step` gets a last parameter `float maximumTrail = float.PositiveInfinity`, clamping `Position` to that distance from the target after the lerp.
- [ ] **Step 4:** The rig's head view becomes `AimThroughEyes`: level the pose when roll lock is on. Smoothing off: the current `view.Step`. Smoothing on: move rate 14, turn rate 9, moving space `tagger.mainCamera.transform.parent` (the XR tracking space; not `headCollider.parent`, which the held tablet keeps using), trail `0.02f * scale`. Build.

### Task 4: Tablet buttons

**Files:**
- Modify: `GameCamera/Vr/VrCameraModel.cs`, `GameCamera/Vr/VrCameraRig.cs`

**Interfaces:**
- Produces `VrCameraButton RollLockButton`, `SmoothingButton` and `void SetSwitches(bool cosmetics, bool rollLock, bool smoothing)` (replaces `SetCosmeticsShown`).

- [ ] **Step 1:** In `Build`, after the loaded meshes are collected for disposal, add parts `button_rolllock` and `button_smooth`, each a `ModelPart` with `button_fovdown`'s mesh, and re-space the bottom row at y -0.1, z -0.0165: FOV- x -0.1575, FOV+ -0.0945, FLIP -0.0315, COSMETICS 0.0315, ROLL LOCK 0.0945, SMOOTH 0.1575 (the flip icon and dot move with FLIP). Labels "ROLL LOCK" and "SMOOTH". Each has its own accent material like Cosmetics; all three labels auto-size and grey outside the First shot.
- [ ] **Step 2:** One rig method handles the three switches: the button toggles its `ConfigEntry<bool>` only in the First shot. Build and test.
