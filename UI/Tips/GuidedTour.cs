// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Functions;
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
        private Experience? experienceAtStart;
        private string presetAtStart = string.Empty;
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
                    () => "Tell Zetori how you play in the Functions panel. It loads only what that needs, and you can change it any time.",
                    PanelId.Functions, () => experienceAtStart = FunctionLoader.Experience, () => FunctionLoader.Experience != experienceAtStart),
                new TourStep<PanelId>(
                    () => "Give the game a new look: pick a preset in the ZFX panel, and a sky in Skies.",
                    PanelId.Zfx, () => presetAtStart = CasterConfig.Zfx.Preset.Value, () => CasterConfig.Zfx.Preset.Value != presetAtStart),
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
