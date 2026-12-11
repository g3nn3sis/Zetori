// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Replay;
using Zetori.UI.Tips;

namespace Zetori.UI.Discovery
{
    internal sealed class FeatureHints : IDisposable
    {
        private const float EvaluateSeconds = 0.5f;

        private readonly PanelOrchestrator panels;
        private readonly HintSignals signals = new HintSignals();
        private readonly FeatureHint[] hints;
        private readonly HintSchedule schedule;
        private readonly HintState[] states;
        private readonly HintCard card;
        private float nextEvaluation;

        internal FeatureHints(PanelOrchestrator panels)
        {
            this.panels = panels;
            hints = HintCatalog.Build(signals);
            schedule = new HintSchedule(hints.Length);
            states = new HintState[hints.Length];
            card = new HintCard(panels);
        }

        internal void Tick(float dt, bool panelsShown, bool otherPromptOpen)
        {
            signals.Update(panels);
            float now = Time.unscaledTime;
            bool allowed = Allowed(panelsShown, otherPromptOpen);
            if (schedule.Showing && !allowed) CloseCard(now);
            card.Tick(dt);
            if (schedule.Showing && !card.Open) schedule.Close(now);
            if (now < nextEvaluation) return;
            nextEvaluation = now + EvaluateSeconds;
            Evaluate(now, allowed);
        }

        internal void Draw() => card.Draw();

        private static bool Allowed(bool panelsShown, bool otherPromptOpen) =>
            CasterConfig.FeatureHints.Value && panelsShown && !otherPromptOpen
            && !VrCameraRig.HeadsetActive && !HudEditor.Editing && !ReplaySession.IsReplaying;

        private void Evaluate(float now, bool allowed)
        {
            for (int i = 0; i < hints.Length; i++)
            {
                string line = hints[i].SeenLine;
                bool seen = TipsSeen.Contains(line);
                if (!seen && Evaluate(hints[i], hints[i].Retired))
                {
                    TipsSeen.Add(line);
                    seen = true;
                }
                states[i] = new HintState(seen, !seen && Evaluate(hints[i], hints[i].Ready), hints[i].HoldSeconds, hints[i].Immediate);
            }
            if (schedule.Tick(now, allowed, states) is int index) Show(hints[index]);
        }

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

        private void CloseCard(float now)
        {
            card.Close();
            schedule.Close(now);
        }

        private static bool Evaluate(FeatureHint hint, Func<bool> condition)
        {
            try { return condition(); }
            catch (Exception e)
            {
                Log.ExceptionOnce("hint-" + hint.Id, e, $"Checking the {hint.Id} hint failed");
                return false;
            }
        }

        public void Dispose() => card.Dispose();
    }
}
