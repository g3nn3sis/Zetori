// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Replay;
using Zetori.UI.Sections;
using Zetori.UI.Tips;
using Zetori.UI.InGame;

namespace Zetori.UI.Discovery
{
    internal sealed class FeatureHints : IDisposable
    {
        private const float EvaluateSeconds = 0.5f;
        private const float ReadSeconds = 4f;

        private readonly DesktopApp app;
        private readonly HintSignals signals = new HintSignals();
        private readonly VrHintSignals vrSignals = new VrHintSignals();
        private readonly HintFlow<SectionId> desktop;
        private readonly HintFlow<SectionId> vr;
        private readonly HintCard<SectionId> card;
        private readonly HeadsetHint headsetHint = new HeadsetHint();
        private FeatureHint<SectionId>? onCard;
        private FeatureHint<SectionId>? inHeadset;
        private float nextEvaluation;

        internal FeatureHints(DesktopApp app)
        {
            this.app = app;
            desktop = new HintFlow<SectionId>(HintCatalog.Build(signals), TipsSeen.History, CheckFailed);
            vr = new HintFlow<SectionId>(HintCatalog.BuildVr(vrSignals), TipsSeen.History, CheckFailed);
            card = HintCard.Create(app);
        }

        private static void CheckFailed(string id, Exception error) =>
            Log.ExceptionOnce("hint-" + id, error, $"Checking the {id} hint failed");

        internal bool KeepsAppAwake => card.Hovered || (card.Open && card.ShownSeconds < ReadSeconds);

        internal void Tick(float dt, bool appShown, bool otherPromptOpen, InGamePanel? inGamePanel)
        {
            float now = Time.unscaledTime;
            if (!CasterConfig.FeatureHints.Value)
            {
                signals.SyncSaveBaselines();
                if (desktop.Showing) CloseWhileOff(now);
                if (vr.Showing) CloseHeadsetHint(now);
                return;
            }
            signals.Update(app);
            vrSignals.Update(inGamePanel);
            bool allowed = Allowed(appShown, otherPromptOpen);
            bool vrAllowed = VrAllowed(inGamePanel);
            if (desktop.Showing && !allowed) CloseCard(now);
            if (vr.Showing && !vrAllowed) CloseHeadsetHint(now);
            card.Tick(dt);
            TickHeadsetHint(dt);
            if (desktop.Showing && !card.Open) CloseFinished(desktop, ref onCard, now);
            if (vr.Showing && !headsetHint.Open) CloseFinished(vr, ref inHeadset, now);
            if (now < nextEvaluation) return;
            nextEvaluation = now + EvaluateSeconds;
            if (desktop.Evaluate(now, allowed) is FeatureHint<SectionId> hint) Show(hint);
            if (vr.Evaluate(now, vrAllowed) is FeatureHint<SectionId> vrHint) ShowInHeadset(vrHint);
        }

        internal void Draw() => card.Draw();

        private void TickHeadsetHint(float dt)
        {
            try { headsetHint.Tick(dt); }
            catch (Exception e) { Log.ExceptionOnce("headset-hint", e, "Showing a headset hint failed"); }
        }

        private void CloseWhileOff(float now)
        {
            if (!card.CloseRequested)
            {
                CloseCard(now);
                return;
            }
            card.Close();
            CloseFinished(desktop, ref onCard, now);
        }

        private static bool Allowed(bool appShown, bool otherPromptOpen) =>
            CasterConfig.FeatureHints.Value && appShown && !otherPromptOpen
            && !VrCameraRig.HeadsetActive && !HudEditor.Editing && !ReplaySession.IsReplaying;

        private static bool VrAllowed(InGamePanel? inGamePanel) =>
            CasterConfig.FeatureHints.Value && VrCameraRig.HeadsetActive && !ReplaySession.IsReplaying
            && TipsSeen.InGamePanelOpened && (inGamePanel == null || !inGamePanel.IsOpen);

        private static void CloseFinished(HintFlow<SectionId> flow, ref FeatureHint<SectionId>? shownHint, float now)
        {
            if (shownHint != null) TipsSeen.Add(shownHint.SeenLine);
            shownHint = null;
            flow.Close(now);
        }

        private static void CloseForced(HintFlow<SectionId> flow, ref FeatureHint<SectionId>? shownHint, float shownSeconds, float now)
        {
            if (shownHint != null && shownSeconds >= ReadSeconds) TipsSeen.Add(shownHint.SeenLine);
            shownHint = null;
            flow.Close(now);
        }

        private void Show(FeatureHint<SectionId> hint)
        {
            onCard = hint;
            try { card.Show(hint.Text(), hint.Target); }
            catch (Exception e)
            {
                Log.ExceptionOnce("hint-" + hint.Id, e, $"Showing the {hint.Id} hint failed");
                card.Close();
            }
        }

        private void ShowInHeadset(FeatureHint<SectionId> hint)
        {
            inHeadset = hint;
            try { headsetHint.Show(hint.Text()); }
            catch (Exception e)
            {
                Log.ExceptionOnce("hint-" + hint.Id, e, $"Showing the {hint.Id} hint failed");
                headsetHint.Close();
            }
        }

        private void CloseCard(float now)
        {
            float shownSeconds = card.ShownSeconds;
            card.Close();
            CloseForced(desktop, ref onCard, shownSeconds, now);
        }

        private void CloseHeadsetHint(float now)
        {
            float shownSeconds = headsetHint.ShownSeconds;
            headsetHint.Close();
            CloseForced(vr, ref inHeadset, shownSeconds, now);
        }

        public void Dispose()
        {
            card.Dispose();
            headsetHint.Dispose();
        }
    }
}
