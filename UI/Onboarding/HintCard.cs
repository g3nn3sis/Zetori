// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Onboarding
{
    internal sealed class HintCard<T> : IDisposable where T : struct
    {
        private const float LifeSeconds = 20f;
        private const float FadeInSeconds = 0.25f;
        private const float FadeOutSeconds = 0.4f;

        private readonly Func<IHintPrompt> create;
        private readonly Action<T> reveal;
        private readonly Func<T, string> targetTitle;
        private readonly string stopHelp;
        private readonly Action<IPanelSurface> drawContent;
        private readonly Action showMe;
        private readonly Action gotIt;
        private readonly Action stopTips;
        private IHintPrompt? prompt;
        private string text = string.Empty;
        private string targetHelp = string.Empty;
        private T? target;
        private float age;
        private float shown;
        private bool closeRequested;
        private bool revealRequested;

        public bool Open => prompt != null;

        public bool Hovered { get; private set; }

        public bool CloseRequested => prompt != null && closeRequested;

        public float ShownSeconds => shown;

        public HintCard(Func<IHintPrompt> create, Action<T> reveal, Func<T, string> targetTitle, Action disable, string stopHelp = "Turn off feature hints.")
        {
            this.create = create;
            this.reveal = reveal;
            this.targetTitle = targetTitle;
            this.stopHelp = stopHelp;
            drawContent = DrawContent;
            showMe = () =>
            {
                revealRequested = true;
                closeRequested = true;
            };
            gotIt = () => closeRequested = true;
            stopTips = () =>
            {
                disable();
                closeRequested = true;
            };
        }

        public void Show(string text, T? target)
        {
            Close();
            this.text = text;
            this.target = target;
            targetHelp = target is T id ? $"Open the {targetTitle(id)} panel." : string.Empty;
            age = 0f;
            shown = 0f;
            closeRequested = false;
            revealRequested = false;
            prompt = create();
        }

        public void Close()
        {
            prompt?.Dispose();
            prompt = null;
            Hovered = false;
        }

        public void Tick(float dt)
        {
            if (prompt == null)
            {
                Hovered = false;
                return;
            }
            if (closeRequested || !prompt.Expanded)
            {
                if (revealRequested && target is T id) reveal(id);
                Close();
                return;
            }
            prompt.Tick(dt);
            Hovered = prompt.Hovered;
            shown += dt;
            if (!Hovered) age += dt;
            if (age >= LifeSeconds) Close();
        }

        public void Draw()
        {
            if (prompt == null) return;
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * Opacity());
            try { prompt.Draw(drawContent); }
            finally { GUI.color = previous; }
        }

        private float Opacity() => Mathf.Clamp01(Mathf.Min(shown / FadeInSeconds, (LifeSeconds - age) / FadeOutSeconds));

        private void DrawContent(IPanelSurface surface)
        {
            surface.Label(text);
            using (surface.Row())
            {
                if (target.HasValue)
                {
                    surface.Button("Show Me", showMe);
                    surface.Hint(targetHelp);
                }
                surface.Button("Got It", gotIt);
                surface.Hint("Hide this tip. It won't show again.");
                surface.Button("Stop Tips", stopTips);
                surface.Hint(stopHelp);
            }
        }

        public void Dispose() => Close();
    }
}
