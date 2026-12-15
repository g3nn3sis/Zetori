// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using FluxUI.Search;
using System.Text;
using UnityEngine;
using Zetori.Base.Config.Keys;
using Zetori.UI.Icons;
using Zetori.UI.Panels;

namespace Zetori.UI.Search
{
    internal sealed class PanelSearch : IDisposable
    {
        private const float Width = 260f;
        private const float Top = 48f;
        private const int QueryLength = 40;
        private const int MaximumResults = 8;
        private const string Title = "Search";

        private static readonly string[] Suggestions = { "Replay", "Photo", "Webs", "Scoreboard" };

        private readonly Action<PanelId, string> reveal;
        private readonly PanelContent content;
        private readonly Panel panel;
        private readonly Action<IPanelSurface> drawContent;
        private readonly Action close;
        private readonly Action[] choose = new Action[MaximumResults];
        private readonly Action[] suggest = new Action[Suggestions.Length];
        private readonly string[] suggestHints = Array.ConvertAll(Suggestions, word => $"Search for {word}.");
        private readonly Action drawSuggestions;
        private IPanelSurface? suggestSurface;
        private SearchIndex? index;
        private SearchEntry<PanelId>[] results = Array.Empty<SearchEntry<PanelId>>();
        private string query = string.Empty;
        private string searched = string.Empty;

        internal bool Open { get; private set; }

        internal Rect Area => panel.Rect;

        internal PanelSearch(PanelOrchestrator owner, Action<PanelId, string> reveal)
        {
            this.reveal = reveal;
            content = new PanelContent(owner);
            panel = DesktopHost.Create(Width, Title, IconGlyph.Zetori, ColorSpace.Current.Color);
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
            Open = true;
            query = string.Empty;
            searched = string.Empty;
            results = Array.Empty<SearchEntry<PanelId>>();
            index = null;
            panel.SetAccent(ColorSpace.Current.Color);
            panel.Expanded = true;
            panel.FocusField();
            KeyBinds.BeginTyping(this);
        }

        internal void Close()
        {
            if (!Open) return;
            Open = false;
            panel.Expanded = false;
            KeyBinds.EndTyping(this);
        }

        internal void Tick(float dt)
        {
            if (!Open) return;
            if (!panel.Expanded)
            {
                Close();
                return;
            }
            panel.SetAccent(ColorSpace.Current.Color);
            panel.Animate(dt);
            panel.SetPosition(new Vector2((UiScale.Width - Width) * 0.5f, Top));
        }

        internal void Draw()
        {
            if (!Open) return;
            panel.Draw(drawContent);
            panel.BringToFront();
        }

        private void DrawContent(IPanelSurface surface)
        {
            if (HandleKeys()) return;
            query = surface.TextField(query, QueryLength, Normalize);
            Refresh();
            if (query.Trim().Length == 0)
            {
                surface.Label("Type a panel or setting name.");
                suggestSurface = surface;
                surface.HorizontalArea(drawSuggestions);
            }
            else if (results.Length == 0) surface.Label("Nothing matches.");
            for (int i = 0; i < results.Length; i++)
            {
                surface.Button(results[i].Shown, choose[i]);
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

        private bool HandleKeys()
        {
            Event current = Event.current;
            if (current.type != EventType.KeyDown) return false;
            if (current.keyCode == KeyCode.Escape)
            {
                current.Use();
                Close();
                return true;
            }
            if (current.keyCode != KeyCode.Return && current.keyCode != KeyCode.KeypadEnter) return false;
            current.Use();
            if (results.Length > 0) Choose(0);
            return true;
        }

        private void Refresh()
        {
            if (query == searched) return;
            searched = query;
            index ??= new SearchIndex(content);
            results = index.Find(query, MaximumResults);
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
            reveal(chosen.Panel, chosen.Fold);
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
            KeyBinds.EndTyping(this);
            panel.Dispose();
        }
    }
}
