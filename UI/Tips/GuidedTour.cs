// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using UnityEngine;
using Zetori.Base.Config.Keys;

namespace Zetori.UI.Tips
{
    internal sealed class GuidedTour : IDisposable
    {
        private const string Title = "Getting Started";
        private const float PresetPollSeconds = 1f;

        private readonly PromptPanel prompt = new PromptPanel(Title, true);
        private readonly TourProgress<PanelId> progress;
        private readonly Action<IPanelSurface> draw;
        private bool panelsWereHidden;
        private CameraMode startMode;
        private bool[] overlaysAtStart = Array.Empty<bool>();
        private int presetsAtStart;
        private int presetCount;
        private float nextPresetPoll;

        internal bool Finished => progress.Finished;

        internal static bool Wanted => CasterConfig.ShowTips.Value && (LaunchHistory.FirstLaunch || TipsSeen.TourPending);

        private static bool Shown => !VrCameraRig.HeadsetActive;

        internal GuidedTour(PanelOrchestrator panels)
        {
            var steps = new[]
            {
                new TourStep<PanelId>(
                    () => $"Welcome to {PluginInfo.Name}. Press {KeyNames.Of(CasterConfig.MenuKey.Value)} to hide the panels, then press it again to bring them back.",
                    null, () => panelsWereHidden = false, PanelsCameBack),
                new TourStep<PanelId>(
                    () => "Pick a camera mode in the Camera panel. Spectator follows a player and Freecam flies on its own.",
                    PanelId.Camera, () => startMode = CameraManager.mode, () => CameraManager.mode != startMode),
                new TourStep<PanelId>(
                    () => "Turn on an overlay for your stream, such as the Leaderboard, NameTags or the Scoreboard.",
                    PanelId.Leaderboard, () => overlaysAtStart = Overlays(), OverlayTurnedOn),
                new TourStep<PanelId>(
                    () => "Save your setup as a preset in the Presets panel, then pick it as the default so it loads every time.",
                    PanelId.Presets, BeginPresetStep, PresetSaved),
                new TourStep<PanelId>(
                    () => $"That's it. Press {KeyNames.Of(CasterConfig.SearchKey.Value)} to search for any setting, and rest the mouse on a setting to see what it does.",
                    null, () => { }, () => false)
            };
            progress = new TourProgress<PanelId>(steps, panels.Reveal, TipsSeen.MarkTourFinished);
            draw = new TourControls<PanelId>(progress).Draw;
            TipsSeen.MarkTourPending();
        }

        internal void Tick(float dt)
        {
            if (Finished || !Shown) return;
            progress.Tick();
            if (!Finished) prompt.Tick(dt);
        }

        internal void Draw()
        {
            if (Finished || !Shown || progress.Index < 0) return;
            prompt.Draw(draw);
        }

        private bool PanelsCameBack()
        {
            if (!CoreUI.Visible) panelsWereHidden = true;
            return panelsWereHidden && CoreUI.Visible;
        }

        private static bool[] Overlays() => new[]
        {
            CasterConfig.NameTags.Value, CasterConfig.LeaderboardEnabled.Value, CasterConfig.ScoreboardEnabled.Value,
            CasterConfig.KillFeedEnabled.Value, CasterConfig.ClosestLavaEnabled.Value, CasterConfig.MiniMapEnabled.Value
        };

        private bool OverlayTurnedOn()
        {
            bool[] now = Overlays();
            for (int i = 0; i < now.Length; i++)
                if (now[i] && !overlaysAtStart[i]) return true;
            return false;
        }

        private void BeginPresetStep()
        {
            presetsAtStart = presetCount = Presets.Names().Length;
            nextPresetPoll = Time.unscaledTime + PresetPollSeconds;
        }

        private bool PresetSaved()
        {
            if (Time.unscaledTime >= nextPresetPoll)
            {
                nextPresetPoll = Time.unscaledTime + PresetPollSeconds;
                presetCount = Presets.Names().Length;
            }
            return presetCount > presetsAtStart;
        }

        public void Dispose() => prompt.Dispose();
    }
}
