// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class PanelState
    {
        internal sealed class Choice
        {
            internal Vector2 Scroll;
            internal float Amount;
            internal Rect Bounds;
        }

        internal readonly string Key;
        internal readonly Dictionary<(string Section, string Label), string> About = new();
        internal readonly List<string> Chips = new();
        internal readonly List<string> Names = new();
        internal readonly PanelFolds Folds = new();
        internal readonly Dictionary<string, float> FoldHeights = new();
        internal readonly Dictionary<int, Choice> Choices = new();
        internal readonly Dictionary<int, (Color Value, float Hue, float Saturation)> Hues = new();
        internal readonly HashSet<int> SaturationFocus = new();
        internal readonly List<ButtonRow> Rows = new();
        internal readonly List<float> Highlights = new(), Slides = new();
        internal readonly Dictionary<string, SlideMark> Marks = new();
        internal readonly List<SlideMark> Thumbs = new();
        internal readonly Dictionary<(string Section, string Name, int Repeat), RowSpot> Spots = new();
        internal int PaintedAt = -2, SoughtFor;
        internal Vector2 Scroll, RippleOrigin;
        internal int? Menu, NextMenu;
        internal string? Numeric;
        internal string Draft = "";
        internal string? Chip, Sought, SoughtRow, FoundRow;
        internal (string Label, float Value)? Held;
        internal bool FocusEdit;
        internal int RippleControl = -1;
        internal float RippleAge, ContentHeight, FoundAge, PaintedWidth;

        internal PanelState(string key = "") => Key = key;
    }
}
