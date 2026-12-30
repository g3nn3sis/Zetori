// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Search
{
    internal sealed class PanelSearch : IDisposable
    {
        private const float Width = 260f;
        private const float Top = 48f;
        private const float AppWidth = 420f;
        private const int QueryLength = 40;
        private const int MaximumResults = 8;
        private const string Title = "Search";

        private static readonly string[] Suggestions = { "Replay", "Skies", "Webs", "Scoreboard" };

        private readonly Action<PanelId, IReadOnlyList<string>> reveal;
        private readonly PanelContent content;
        private Panel panel;
        private readonly Action<IPanelSurface> drawContent;
        private readonly Action close;
        private readonly Action[] choose = new Action[MaximumResults];
        private readonly Action[] suggest = new Action[Suggestions.Length];
        private readonly string[] resultLabels = new string[MaximumResults];
        private readonly string[] suggestHints = Array.ConvertAll(Suggestions, word => $"Search for {word}.");
        private readonly Action drawSuggestions;
        private IPanelSurface? suggestSurface;
        private SearchIndex? index;
        private bool indexedAdvanced;
        private SearchEntry<PanelId>[] results = Array.Empty<SearchEntry<PanelId>>();
        private string query = string.Empty;
        private string searched = string.Empty;

        internal bool Open { get; private set; }

        internal PanelSearch(PanelOrchestrator owner, Action<PanelId, IReadOnlyList<string>> reveal)
        {
            this.reveal = reveal;
            content = new PanelContent(owner);
            panel = DesktopHost.Create(Width, Title, IconGlyph.Zetori);
            drawContent = DrawContent;
            close = Close;
            drawSuggestions = DrawSuggestions;
            for (int i = 0; i < Suggestions.Length; i++)
            {
                string word = Suggestions[i];
                suggest[i] = () => Suggest(word);
            }
            for (int i = 0; i < MaximumResults; i++)
            {
                int slot = i;
                choose[i] = () => Choose(slot);
            }
        }

        internal void Show()
        {
            Close();
            Fit(CasterConfig.App.Active ? AppWidth : Width);
            Open = true;
            query = string.Empty;
            searched = string.Empty;
            results = Array.Empty<SearchEntry<PanelId>>();
            index = null;
            panel.Expanded = true;
            panel.FocusField();
            KeyBinds.BeginTyping(panel);
        }

        private void Fit(float width)
        {
            if (panel.Width == width) return;
            panel.Dispose();
            panel = DesktopHost.Create(width, Title, IconGlyph.Zetori);
        }

        internal void Close()
        {
            if (!Open) return;
            Open = false;
            panel.Expanded = false;
            panel.Hide();
            KeyBinds.EndTyping(panel);
        }

        internal void Tick()
        {
            if (!Open) return;
            if (!panel.Expanded)
            {
                Close();
                return;
            }
            panel.SetPosition(new Vector2((UiScale.Width - panel.Rect.width) * 0.5f, Top));
            panel.ClampToScreen();
        }

        internal void Draw()
        {
            if (!Open) return;
            panel.Draw(drawContent);
        }

        private void DrawContent(IPanelSurface surface)
        {
            string input = surface.TextField(query, QueryLength);
            if (input != query) query = Normalize(input);
            Refresh();
            if (string.IsNullOrWhiteSpace(query))
            {
                surface.Label("Type a panel or setting name.");
                suggestSurface = surface;
                surface.HorizontalArea(drawSuggestions);
            }
            else if (results.Length == 0) surface.Label("Nothing matches.");
            for (int i = 0; i < results.Length; i++)
            {
                surface.Button(resultLabels[i], choose[i]);
                surface.Hint(results[i].Help);
            }
            surface.Button("Close", close);
        }

        private void DrawSuggestions()
        {
            IPanelSurface? surface = suggestSurface;
            if (surface == null) return;
            for (int i = 0; i < Suggestions.Length; i++)
            {
                surface.Button(Suggestions[i], suggest[i]);
                surface.Hint(suggestHints[i]);
            }
        }

        internal void HandleKeys()
        {
            if (!Open || !GUI.enabled) return;
            Event current = Event.current;
            if (current.type != EventType.KeyDown || DesktopHost.Instance.Typing && !panel.NavigationActive) return;
            if (current.keyCode == KeyCode.Escape)
            {
                current.Use();
                Close();
                return;
            }
            if (current.keyCode != KeyCode.Return && current.keyCode != KeyCode.KeypadEnter) return;
            if (panel.KeyboardFocused && !DesktopHost.Instance.Typing) return;
            current.Use();
            if (results.Length > 0) Choose(0);
        }

        private void Refresh()
        {
            bool advanced = CasterConfig.AdvancedMode.Value;
            if (query == searched && advanced == indexedAdvanced) return;
            searched = query;
            if (index == null || advanced != indexedAdvanced) index = new SearchIndex(content);
            indexedAdvanced = advanced;
            results = index.Find(query, MaximumResults);
            for (int i = 0; i < results.Length; i++) resultLabels[i] = results[i].Shown;
        }

        private void Suggest(string word)
        {
            query = word;
            panel.FocusField();
        }

        private void Choose(int slot)
        {
            if (slot >= results.Length) return;
            SearchEntry<PanelId> chosen = results[slot];
            Close();
            reveal(chosen.Panel, chosen.FoldPath);
        }

        private static string Normalize(string text)
        {
            var builder = new StringBuilder(text.Length);
            foreach (char character in text)
                if (char.IsLetterOrDigit(character) || character == ' ') builder.Append(character);
            return builder.ToString();
        }

        public void Dispose()
        {
            Close();
            panel.Dispose();
        }
    }
}
