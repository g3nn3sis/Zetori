// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using UnityEngine;
using Zetori.Base.Config.Keys;
using Zetori.UI.Sections;

namespace Zetori.UI.Tips
{
    internal sealed class GuidedTour : IDisposable
    {
        private const string Title = "Getting Started";
        private const float PresetPollSeconds = 1f;

        private readonly DesktopPrompt prompt = new DesktopPrompt(Title, true);
        private readonly TourProgress<SectionId> progress;
        private readonly Action<IControlSurface> draw;
        private bool appWasHidden;
        private string presetAtStart = string.Empty;
        private int presetsAtStart;
        private int presetCount;
        private float nextPresetPoll;

        internal bool Finished => progress.Finished;

        internal static bool Wanted => CasterConfig.ShowTips.Value && (LaunchHistory.FirstLaunch || TipsSeen.TourPending);

        private static bool Shown => !VrCameraRig.HeadsetActive;

        internal GuidedTour(DesktopApp app)
        {
            var steps = new[]
            {
                new TourStep<SectionId>(
                    () => $"Welcome to {PluginInfo.Name}. Press {KeyNames.Of(CasterConfig.MenuKey.Value)} to hide the app, then press it again to bring it back.",
                    null, () => appWasHidden = false, AppCameBack),
                new TourStep<SectionId>(
                    () => "Give the game a new look: pick one of the pictures at the top of this page. The sky has its own page, Sky And Time.",
                    SectionId.Zfx, () => presetAtStart = CasterConfig.Zfx.Preset.Value, () => CasterConfig.Zfx.Preset.Value != presetAtStart),
                new TourStep<SectionId>(
                    () => "Save your setup as a preset on the Presets page, then pick it as the default so it loads every time.",
                    SectionId.Presets, BeginPresetStep, PresetSaved),
                new TourStep<SectionId>(
                    () => $"That's it. Press {KeyNames.Of(CasterConfig.SearchKey.Value)} to search for any setting, and rest the mouse on a setting to see what it does.",
                    null, () => { }, () => false)
            };
            progress = new TourProgress<SectionId>(steps, app.Reveal, TipsSeen.MarkTourFinished);
            draw = new TourControls<SectionId>(progress).Draw;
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

        private bool AppCameBack()
        {
            if (!CoreUI.Visible) appWasHidden = true;
            return appWasHidden && CoreUI.Visible;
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
