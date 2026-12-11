// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;

namespace Zetori.UI.Discovery
{
    internal sealed class HintCard : IDisposable
    {
        private const string Title = "Tip";
        private const float LifeSeconds = 20f;
        private const float FadeInSeconds = 0.25f;
        private const float FadeOutSeconds = 0.4f;

        private readonly PanelOrchestrator panels;
        private readonly Action<IPanelSurface> drawContent;
        private readonly Action showMe;
        private readonly Action gotIt;
        private readonly Action stopTips;
        private PromptPanel? prompt;
        private string text = string.Empty;
        private PanelId? target;
        private float age;
        private float shown;
        private bool closeRequested;
        private bool revealRequested;

        internal bool Open => prompt != null;

        internal bool Hovered { get; private set; }

        internal bool CloseRequested => prompt != null && closeRequested;

        internal float ShownSeconds => shown;

        internal HintCard(PanelOrchestrator panels)
        {
            this.panels = panels;
            drawContent = DrawContent;
            showMe = () =>
            {
                revealRequested = true;
                closeRequested = true;
            };
            gotIt = () => closeRequested = true;
            stopTips = () =>
            {
                CasterConfig.FeatureHints.Value = false;
                closeRequested = true;
            };
        }

        internal void Show(string text, PanelId? target)
        {
            Close();
            this.text = text;
            this.target = target;
            age = 0f;
            shown = 0f;
            closeRequested = false;
            revealRequested = false;
            prompt = new PromptPanel(Title, true);
        }

        internal void Close()
        {
            prompt?.Dispose();
            prompt = null;
            Hovered = false;
        }

        internal void Tick(float dt)
        {
            if (prompt == null)
            {
                Hovered = false;
                return;
            }
            if (closeRequested || !prompt.Expanded)
            {
                if (revealRequested && target is PanelId id) panels.Reveal(id);
                Close();
                return;
            }
            prompt.Tick(dt);
            Hovered = MouseOverCard(prompt);
            shown += dt;
            if (!Hovered) age += dt;
            if (age >= LifeSeconds) Close();
        }

        internal void Draw()
        {
            if (prompt == null) return;
            Color previous = GUI.color;
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * Opacity());
            try { prompt.Draw(drawContent); }
            finally { GUI.color = previous; }
        }

        private float Opacity() => Mathf.Clamp01(Mathf.Min(shown / FadeInSeconds, (LifeSeconds - age) / FadeOutSeconds));

        private static bool MouseOverCard(PromptPanel card)
        {
            if (Mouse.current is not Mouse mouse) return false;
            Vector2 pixels = mouse.position.ReadValue();
            return card.Contains(new Vector2(pixels.x, Screen.height - pixels.y) / UiScale.Factor);
        }

        private void DrawContent(IPanelSurface surface)
        {
            surface.Label(text);
            surface.HorizontalArea(() =>
            {
                if (target is PanelId id)
                {
                    surface.Button("Show Me", showMe);
                    surface.Hint($"Open the {PanelCatalog.Title(id)} panel.");
                }
                surface.Button("Got It", gotIt);
                surface.Hint("Hide this tip. It won't show again.");
                surface.Button("Stop Tips", stopTips);
                surface.Hint("Turn off tips and the dots on unopened panels. Feature Hints in the Interface panel turns them back on.");
            });
        }

        public void Dispose() => Close();
    }
}
