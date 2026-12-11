// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using UnityEngine;

namespace Zetori.UI.Tips
{
    internal sealed class GuidedTour : IDisposable
    {
        private const string Title = "Getting Started";
        private const float PresetPollSeconds = 1f;

        private readonly PanelOrchestrator panels;
        private readonly PromptPanel prompt = new PromptPanel(Title, true);
        private readonly TourStep[] steps;
        private readonly Action next;
        private readonly Action skip;
        private int step = -1;
        private bool panelsWereHidden;
        private CameraMode startMode;
        private bool[] overlaysAtStart = Array.Empty<bool>();
        private int presetsAtStart;
        private int presetCount;
        private float nextPresetPoll;

        internal bool Finished { get; private set; }

        internal static bool Wanted => CasterConfig.ShowTips.Value && (LaunchHistory.FirstLaunch || TipsSeen.TourPending);

        private static bool Shown => !VrCameraRig.HeadsetActive;

        internal GuidedTour(PanelOrchestrator panels)
        {
            this.panels = panels;
            next = Advance;
            skip = Finish;
            steps = new[]
            {
                new TourStep(
                    () => $"Welcome to {PluginInfo.Name}. Press {KeyNames.Of(CasterConfig.MenuKey.Value)} to hide the panels, then press it again to bring them back.",
                    null, () => panelsWereHidden = false, PanelsCameBack),
                new TourStep(
                    () => "Pick a camera mode in the Camera panel. Spectator follows a player and Freecam flies on its own.",
                    PanelId.Camera, () => startMode = CameraManager.mode, () => CameraManager.mode != startMode),
                new TourStep(
                    () => "Turn on an overlay for your stream, such as the Leaderboard, NameTags or the Scoreboard.",
                    PanelId.Leaderboard, () => overlaysAtStart = Overlays(), OverlayTurnedOn),
                new TourStep(
                    () => "Save your setup as a preset in the Presets panel, then pick it as the default so it loads every time.",
                    PanelId.Presets, BeginPresetStep, PresetSaved),
                new TourStep(
                    () => $"That's it. Press {KeyNames.Of(CasterConfig.SearchKey.Value)} to search for any setting, and rest the mouse on a setting to see what it does.",
                    null, () => { }, () => false)
            };
            TipsSeen.MarkTourPending();
        }

        private bool LastStep => step == steps.Length - 1;

        internal void Tick(float dt)
        {
            if (Finished || !Shown) return;
            if (step < 0) Enter(0);
            if (steps[step].Done()) Advance();
            if (!Finished) prompt.Tick(dt);
        }

        internal void Draw()
        {
            if (Finished || !Shown || step < 0) return;
            prompt.Draw(DrawContent);
        }

        private void DrawContent(IPanelSurface surface)
        {
            surface.Label($"Step {step + 1} of {steps.Length}");
            surface.Label(steps[step].Text());
            surface.HorizontalArea(() =>
            {
                if (!LastStep) surface.Button("Skip Tour", skip);
                surface.Button(LastStep ? "Done" : "Next", next);
            });
        }

        private void Advance()
        {
            if (LastStep) Finish();
            else Enter(step + 1);
        }

        private void Enter(int index)
        {
            step = index;
            TourStep current = steps[step];
            current.Begin();
            if (current.Target is PanelId target) panels.Reveal(target);
        }

        private void Finish()
        {
            Finished = true;
            TipsSeen.MarkTourFinished();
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
