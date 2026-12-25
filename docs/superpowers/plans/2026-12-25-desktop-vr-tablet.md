# Desktop VR Tablet Implementation Plan

**Goal:** F9 opens the VR tablet over the current desktop camera.

**Architecture:** The tablet keeps a camera-relative anchor and is re-placed from the output camera every tick and again before that camera renders. `VrPreview` gains a second mouse-driven state beside the first-person preview.

**Spec:** `docs/superpowers/specs/2026-12-25-desktop-vr-tablet-design.md`

## Global Constraints

- No new saved settings and no renamed config keys.
- Warnings are errors, no comments beyond the license header.

## Review Focus

- A moving camera: clicks must still land, so the ray is mapped into the frame the targets were offered from.
- A wide or narrow field of view and a raised near clip: same size on screen, never clipped.
- Video export starting with the tablet open: the tablet must not appear in the video.
- Camera tablet summoned from the desktop tablet: switches to VR Preview.
- Camera side panel: must not picture itself.

## Tasks

- [ ] `Shared/Geometry/ScreenAnchor.cs` with tests in `Tests/Zetori.Tests/Shared/Geometry/ScreenAnchorTests.cs`: `ScreenAnchor(across, up, depth)`, `Centered`, `ViewOffset(distance, halfViewTangent)`, `FromViewOffset(offset, distance, halfViewTangent)`.
- [ ] `UI/InGame/DesktopPlacement.cs`: `Distance`, `Scale`, `ReachRange`, `Reset`, `Place`, `Keep`.
- [ ] `VrPreview`: `TabletActive`, `MouseDriven`, `CloseTablet`, F9 toggle, moving-camera ray mapping. `PreviewHand.Step` takes the reach range.
- [ ] `InGamePanel`, `CoreUI`, `CameraManager`, `CameraFeed`, `GorillaController` follow the new state.
- [ ] WASD panel button, F9 description, README, CLAUDE.md gotcha.
- [ ] `python Tools/verify.py`, review the diff, commit.
