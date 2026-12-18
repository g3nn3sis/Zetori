// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Loading
{
    internal sealed class LoadingCard : IDisposable
    {
        public const int Width = 480;
        public const int Height = 258;
        private const float ShadowMargin = 16f;
        public const float Side = 18f;
        private const float ColumnGap = 8f;
        private const int Columns = 3;
        private const float GroupHeight = 44f;
        public const float IndicatorSize = 6f;
        public const float LabelInset = 12f;
        public const float FooterTop = 228f;
        public const float NameTop = 145f;
        public const float StateTop = 160f;
        public const float RowHeight = 16f;
        public const float BarTop = 250f;
        public const float BarThickness = 3f;
        public const float BarInset = 18f;
        public const float BarTrackAlpha = 0.18f;
        public const float VersionTop = 8f;
        public const float VersionInset = 14f;
        public const float NameAlpha = 0.55f;
        public const float PendingAlpha = 0.8f;
        public const int NameFontSize = 11;
        public const int StateFontSize = 12;

        private readonly int windowId = Panel.NextWindowId();
        private readonly PanelHost host;
        private readonly Texture2D? backdrop;
        private readonly string version;
        private readonly Func<IReadOnlyList<LoadingStep>, bool, string> footer;
        private readonly GUI.WindowFunction render;
        private IReadOnlyList<LoadingStep> steps = Array.Empty<LoadingStep>();
        private bool canContinue;
        private float shown;
        private GUIStyle? nameStyle;
        private GUIStyle? stateStyle;
        private GUIStyle? versionStyle;

        public LoadingCard(PanelHost host, string version, Texture2D? backdrop = null, Func<IReadOnlyList<LoadingStep>, bool, string>? footer = null)
        {
            this.host = host;
            this.version = version;
            this.backdrop = backdrop;
            this.footer = footer ?? Footer;
            render = DrawContents;
        }

        public static Rect Cell(int index)
        {
            const float width = (Width - Side * 2f - ColumnGap * (Columns - 1)) / Columns;
            return new Rect(Side + index % Columns * (width + ColumnGap), index / Columns * GroupHeight, width, GroupHeight);
        }

        public static readonly Color Ready = new Color(0.44f, 0.91f, 0.73f);

        public static Color Indicator(LoadingStep step) => step.Failed ? new Color(1f, 0.48f, 0.4f)
            : step.Settled ? Ready : new Color(1f, 0.78f, 0.39f);

        public void Draw(IReadOnlyList<LoadingStep> shownSteps, bool allowContinue, float completion)
        {
            if (shownSteps.Count > Columns * 2) throw new ArgumentOutOfRangeException(nameof(shownSteps));
            Matrix4x4 previous = GUI.matrix;
            float scale = host.Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            try
            {
                steps = shownSteps;
                canContinue = allowContinue;
                shown = completion;
                host.SetTheme(null);
                EnsureStyles();
                var window = new Rect(
                    (Screen.width / scale - Width) * 0.5f - ShadowMargin, (Screen.height / scale - Height) * 0.5f - ShadowMargin,
                    Width + ShadowMargin * 2f, Height + ShadowMargin * 2f);
                GUI.Window(windowId, window, render, GUIContent.none, GUIStyle.none);
                GUI.BringWindowToFront(windowId);
            }
            finally { GUI.matrix = previous; }
        }

        private void DrawContents(int id)
        {
            var card = new Rect(ShadowMargin, ShadowMargin, Width, Height);
            DesktopDecoration.Shadow(card, host.Theme);
            if (backdrop != null) GUI.DrawTexture(card, backdrop);
            else DesktopDecoration.Background(card, host.Theme.Skin.window);
            GUI.Label(new Rect(card.x, card.y + VersionTop, card.width - VersionInset, RowHeight), version, versionStyle);
            for (int i = 0; i < steps.Count; i++)
            {
                Rect cell = Cell(i);
                cell.position += card.position;
                DrawStep(cell, steps[i]);
            }
            GUI.Label(new Rect(card.x + Side, card.y + FooterTop, card.width - Side * 2f, RowHeight), footer(steps, canContinue), nameStyle);
            DrawBar(card);
        }

        private void DrawBar(Rect card)
        {
            var track = new Rect(card.x + BarInset, card.y + BarTop, card.width - BarInset * 2f, BarThickness);
            Color previous = GUI.color;
            try
            {
                GUI.color = new Color(1f, 1f, 1f, BarTrackAlpha);
                GUI.DrawTexture(track, Texture2D.whiteTexture);
                GUI.color = Ready;
                GUI.DrawTexture(new Rect(track.x, track.y, track.width * Mathf.Clamp01(shown), track.height), Texture2D.whiteTexture);
            }
            finally { GUI.color = previous; }
        }

        public static string Footer(IReadOnlyList<LoadingStep> steps, bool canContinue)
        {
            bool failed = false;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Blocking && !steps[i].Settled) return canContinue ? "Continue without waiting" : steps[i].State;
                failed |= steps[i].Failed;
            }
            return failed ? "Ready with limited services" : "Ready";
        }

        private void DrawStep(Rect column, LoadingStep step)
        {
            Color indicator = Indicator(step);
            float top = column.y + NameTop;
            DesktopDecoration.Dot(column.x + IndicatorSize * 0.5f, top + RowHeight * 0.5f, IndicatorSize, indicator);
            GUI.Label(new Rect(column.x + LabelInset, top, column.width - LabelInset, RowHeight), step.Name, nameStyle);
            Color previous = GUI.color;
            if (!step.Settled) GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * PendingAlpha);
            try { GUI.Label(new Rect(column.x + LabelInset, column.y + StateTop, column.width - LabelInset, RowHeight), step.State, stateStyle); }
            finally { GUI.color = previous; }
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
            if (backdrop != null) UnityEngine.Object.Destroy(backdrop);
        }
    }
}
