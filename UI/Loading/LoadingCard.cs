// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;

namespace Zetori.UI.Loading
{
    internal sealed class LoadingCard : IDisposable
    {
        private const int Width = 480;
        private const int Height = 190;
        private const float ShadowMargin = 16f;
        private const float Side = 18f;
        private const float ColumnGap = 8f;
        private const float TrackTop = 138f;
        private const float TrackHeight = 3f;
        private const float NameTop = 145f;
        private const float StateTop = 160f;
        private const float RowHeight = 16f;
        private const float VersionTop = 8f;
        private const float VersionInset = 14f;
        private const float TrackAlpha = 0.16f;
        private const float NameAlpha = 0.55f;
        private const float PendingAlpha = 0.8f;
        private const int NameFontSize = 11;
        private const int StateFontSize = 12;

        private readonly int windowId = Panel.NextWindowId();
        private readonly PanelSkin skin = new PanelSkin();
        private readonly Texture2D? backdrop = LoadingBackdrop.Create(Width, Height);
        private IReadOnlyList<LoadingStep> steps = Array.Empty<LoadingStep>();
        private IReadOnlyList<float> filled = Array.Empty<float>();
        private GUIStyle? nameStyle;
        private GUIStyle? stateStyle;
        private GUIStyle? versionStyle;

        internal void Draw(IReadOnlyList<LoadingStep> shownSteps, IReadOnlyList<float> shownFill)
        {
            Matrix4x4 previous = UiScale.Begin();
            try
            {
                steps = shownSteps;
                filled = shownFill;
                skin.Ensure(UiScale.Factor, CasterConfig.PanelOpacity.Value, ColorSpace.Current.Color);
                EnsureStyles();
                var window = new Rect(
                    (UiScale.Width - Width) * 0.5f - ShadowMargin, (UiScale.Height - Height) * 0.5f - ShadowMargin,
                    Width + ShadowMargin * 2f, Height + ShadowMargin * 2f);
                GUI.Window(windowId, window, DrawContents, GUIContent.none, GUIStyle.none);
                GUI.BringWindowToFront(windowId);
            }
            finally { GUI.matrix = previous; }
        }

        private void DrawContents(int id)
        {
            var card = new Rect(ShadowMargin, ShadowMargin, Width, Height);
            skin.DrawShadow(card, 1f);
            if (backdrop != null) GUI.DrawTexture(card, backdrop);
            else skin.DrawFrame(card);
            GUI.Label(new Rect(card.x, card.y + VersionTop, card.width - VersionInset, RowHeight), $"v{PluginInfo.Version}", versionStyle);
            float column = (card.width - Side * 2f - ColumnGap * (steps.Count - 1)) / steps.Count;
            for (int i = 0; i < steps.Count; i++)
                DrawStep(new Rect(card.x + Side + i * (column + ColumnGap), card.y, column, card.height), steps[i], filled[i]);
        }

        private void DrawStep(Rect column, LoadingStep step, float shown)
        {
            var track = new Rect(column.x, column.y + TrackTop, column.width, TrackHeight);
            skin.DrawPill(track, new Color(1f, 1f, 1f, TrackAlpha));
            if (shown > 0f) skin.DrawPill(new Rect(track.x, track.y, track.width * shown, track.height), Color.white);
            GUI.Label(new Rect(column.x, column.y + NameTop, column.width, RowHeight), step.Name, nameStyle);
            Color previous = PanelSkin.Tint(new Color(1f, 1f, 1f, step.Settled ? 1f : PendingAlpha));
            GUI.Label(new Rect(column.x, column.y + StateTop, column.width, RowHeight), step.State, stateStyle);
            GUI.color = previous;
        }

        private void EnsureStyles()
        {
            if (nameStyle != null) return;
            nameStyle = TextStyle(TextAnchor.MiddleLeft, NameFontSize, FontStyle.Normal, NameAlpha);
            stateStyle = TextStyle(TextAnchor.MiddleLeft, StateFontSize, FontStyle.Bold, 1f);
            versionStyle = TextStyle(TextAnchor.MiddleRight, NameFontSize, FontStyle.Normal, NameAlpha);
        }

        private static GUIStyle TextStyle(TextAnchor alignment, int size, FontStyle weight, float alpha)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = alignment,
                fontSize = size,
                fontStyle = weight,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            style.normal.textColor = new Color(1f, 1f, 1f, alpha);
            return style;
        }

        public void Dispose()
        {
            skin.Dispose();
            if (backdrop != null) UnityEngine.Object.Destroy(backdrop);
        }
    }
}
