// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Replay;
using Zetori.UI.InGame;
using Zetori.UI.Tips;

namespace Zetori.UI.Discovery
{
    internal sealed class FeatureHints : IDisposable
    {
        private const float EvaluateSeconds = 0.5f;

        private readonly PanelOrchestrator panels;
        private readonly HintSignals signals = new HintSignals();
        private readonly VrHintSignals vrSignals = new VrHintSignals();
        private readonly HintFlow desktop;
        private readonly HintFlow vr;
        private readonly HintCard card;
        private readonly HeadsetHint headsetHint = new HeadsetHint();
        private float nextEvaluation;

        internal FeatureHints(PanelOrchestrator panels)
        {
            this.panels = panels;
            desktop = new HintFlow(HintCatalog.Build(signals));
            vr = new HintFlow(HintCatalog.BuildVr(vrSignals));
            card = new HintCard(panels);
        }

        internal void Tick(float dt, bool panelsShown, bool otherPromptOpen, InGamePanel? inGamePanel)
        {
            signals.Update(panels);
            vrSignals.Update(inGamePanel);
            float now = Time.unscaledTime;
            bool allowed = Allowed(panelsShown, otherPromptOpen);
            bool vrAllowed = VrAllowed(inGamePanel);
            if (desktop.Showing && !allowed) CloseCard(now);
            if (vr.Showing && !vrAllowed) CloseHeadsetHint(now);
            card.Tick(dt);
            headsetHint.Tick(dt);
            if (desktop.Showing && !card.Open) desktop.Close(now);
            if (vr.Showing && !headsetHint.Open) vr.Close(now);
            if (now < nextEvaluation) return;
            nextEvaluation = now + EvaluateSeconds;
            if (desktop.Evaluate(now, allowed) is FeatureHint hint) Show(hint);
            if (vr.Evaluate(now, vrAllowed) is FeatureHint vrHint) ShowInHeadset(vrHint);
        }

        internal void Draw() => card.Draw();

        private static bool Allowed(bool panelsShown, bool otherPromptOpen) =>
            CasterConfig.FeatureHints.Value && panelsShown && !otherPromptOpen
            && !VrCameraRig.HeadsetActive && !HudEditor.Editing && !ReplaySession.IsReplaying;

        private static bool VrAllowed(InGamePanel? inGamePanel) =>
            CasterConfig.FeatureHints.Value && VrCameraRig.HeadsetActive && !ReplaySession.IsReplaying
            && TipsSeen.InGamePanelOpened && (inGamePanel == null || !inGamePanel.IsOpen);

        private void Show(FeatureHint hint)
        {
            TipsSeen.Add(hint.SeenLine);
            try { card.Show(hint.Text(), hint.Target); }
            catch (Exception e)
            {
                Log.ExceptionOnce("hint-" + hint.Id, e, $"Showing the {hint.Id} hint failed");
                card.Close();
            }
        }

        private void ShowInHeadset(FeatureHint hint)
        {
            TipsSeen.Add(hint.SeenLine);
            try { headsetHint.Show(hint.Text()); }
            catch (Exception e)
            {
                Log.ExceptionOnce("hint-" + hint.Id, e, $"Showing the {hint.Id} hint failed");
                headsetHint.Close();
            }
        }

        private void CloseCard(float now)
        {
            card.Close();
            desktop.Close(now);
        }

        private void CloseHeadsetHint(float now)
        {
            headsetHint.Close();
            vr.Close(now);
        }

        public void Dispose()
        {
            card.Dispose();
            headsetHint.Dispose();
        }
    }
}
