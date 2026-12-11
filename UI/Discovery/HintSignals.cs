// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Photo;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Player;
using Zetori.Replay;

namespace Zetori.UI.Discovery
{
    internal sealed class HintSignals
    {
        private const float PresetRefreshSeconds = 5f;

        private readonly string? launchReplay = ReplaySession.LastSaved;
        private readonly string? launchPhoto = PhotoCapture.LastSaved;
        private float nextPresetRefresh;

        internal bool ClipPressedWithoutSource { get; private set; }
        internal bool SwitchedPlayerByKey { get; private set; }
        internal bool FlewFreecam { get; private set; }
        internal bool UsedWebCamera { get; private set; }
        internal bool EditedHud { get; private set; }
        internal bool PlayedReplay { get; private set; }
        internal bool HidPanels { get; private set; }
        internal bool EnabledAutoRef { get; private set; }
        internal bool OpenedSearch { get; private set; }
        internal int PresetCount { get; private set; }

        internal bool ReplaySavedThisLaunch => !string.IsNullOrEmpty(ReplaySession.LastSaved) && ReplaySession.LastSaved != launchReplay;

        internal bool PhotoSavedThisLaunch => !string.IsNullOrEmpty(PhotoCapture.LastSaved) && PhotoCapture.LastSaved != launchPhoto;

        internal void Update(PanelOrchestrator panels)
        {
            ClipPressedWithoutSource |= ClipPressedNow();
            SwitchedPlayerByKey |= SwitchPlayerKeyPressed();
            FlewFreecam |= CameraManager.ActiveMode == CameraMode.Freecam && Mouse.current is Mouse mouse && mouse.rightButton.isPressed;
            UsedWebCamera |= CameraManager.ActiveMode == CameraMode.Web;
            EditedHud |= HudEditor.Editing;
            PlayedReplay |= ReplaySession.IsReplaying;
            HidPanels |= !CoreUI.Visible && !VrCameraRig.HeadsetActive;
            EnabledAutoRef |= AutoRefController.Enabled;
            OpenedSearch |= panels.SearchOpen;
            RefreshPresetCount();
        }

        private static bool SwitchPlayerKeyPressed() =>
            NetworkedPlayerManager.TryReadPlayerKey(out _)
            || CasterConfig.KeyPressed(CasterConfig.NextPlayerKey)
            || CasterConfig.KeyPressed(CasterConfig.PreviousPlayerKey);

        private static bool ClipPressedNow() =>
            CasterConfig.KeyPressed(CasterConfig.ClipKey)
            && !CasterConfig.InstantReplay.Value
            && !ReplaySession.IsRecording
            && !ReplaySession.IsBuffering
            && !ReplaySession.IsReplaying;

        private void RefreshPresetCount()
        {
            if (Time.unscaledTime < nextPresetRefresh) return;
            nextPresetRefresh = Time.unscaledTime + PresetRefreshSeconds;
            PresetCount = Presets.Names().Length;
        }
    }
}
