// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Hud.Editing;
using Zetori.Player;
using Zetori.Replay;
using Zetori.UI.Tips;

namespace Zetori.UI.Discovery
{
    internal sealed class HintSignals
    {
        private const float PresetRefreshSeconds = 5f;
        private const float RecentSeconds = 30f;

        private static readonly string PresetsSeenLine = HintCatalog.SeenLine("Presets");

        private string? lastReplay = ReplaySession.LastSaved;
        private float replaySavedAt = float.NegativeInfinity;
        private float nextPresetRefresh;

        internal bool SwitchedPlayerByKey { get; private set; }
        internal bool FlewFreecam { get; private set; }
        internal bool UsedWebCamera { get; private set; }
        internal bool EditedHud { get; private set; }
        internal bool PlayedReplay { get; private set; }
        internal bool UsedMenuKey { get; private set; }
        internal bool EnabledAutoRef { get; private set; }
        internal bool OpenedSearch { get; private set; }
        internal int PresetCount { get; private set; }

        internal bool ReplaySavedRecently => Time.unscaledTime - replaySavedAt <= RecentSeconds;

        internal void Update(PanelOrchestrator panels)
        {
            if (ReplayJustSaved()) replaySavedAt = Time.unscaledTime;
            SwitchedPlayerByKey |= SwitchPlayerKeyPressed();
            FlewFreecam |= CameraManager.ActiveMode == CameraMode.Freecam && Mouse.current is Mouse mouse && mouse.rightButton.isPressed;
            UsedWebCamera |= CameraManager.ActiveMode == CameraMode.Web;
            EditedHud |= HudEditor.Editing;
            PlayedReplay |= ReplaySession.IsReplaying;
            UsedMenuKey |= CasterConfig.KeyPressed(CasterConfig.MenuKey);
            EnabledAutoRef |= AutoRefController.Enabled;
            OpenedSearch |= panels.SearchOpen;
            RefreshPresetCount();
        }

        internal void SyncSaveBaselines() => lastReplay = ReplaySession.LastSaved;

        private bool ReplayJustSaved()
        {
            string? current = ReplaySession.LastSaved;
            if (string.IsNullOrEmpty(current) || current == lastReplay) return false;
            lastReplay = current;
            return true;
        }

        private static bool SwitchPlayerKeyPressed() =>
            SpectatorKeys.TryRead(out _)
            || CasterConfig.KeyPressed(CasterConfig.NextPlayerKey)
            || CasterConfig.KeyPressed(CasterConfig.PreviousPlayerKey);

        private void RefreshPresetCount()
        {
            if (Time.unscaledTime < nextPresetRefresh || TipsSeen.Contains(PresetsSeenLine)) return;
            nextPresetRefresh = Time.unscaledTime + PresetRefreshSeconds;
            PresetCount = Presets.Names().Length;
        }
    }
}
