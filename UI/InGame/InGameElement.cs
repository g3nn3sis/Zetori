// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Wardrobe;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame
{
    internal sealed class InGameElement
    {
        internal int Index { get; private set; }
        internal InGameElementKind Kind { get; private set; }
        internal InGameRegion Region { get; private set; }
        internal int Group { get; private set; }
        internal float Weight { get; private set; }
        internal float Height { get; private set; }
        internal string Text { get; set; } = string.Empty;
        internal string Detail { get; set; } = string.Empty;
        internal string Hint { get; set; } = string.Empty;
        internal bool Interactable { get; private set; }
        internal bool Active { get; set; }
        internal bool HasAlternate { get; set; }
        internal bool Marked { get; set; }
        internal float Fraction { get; set; }
        internal Color Color { get; set; }
        internal Vector2 Pick { get; set; }
        internal IconGlyph? Icon { get; set; }
        internal WardrobeItem? Thumbnail { get; set; }
        internal Texture? Texture { get; set; }
        internal Vector2 Center { get; set; }
        internal Vector2 Size { get; set; }
        internal bool Visible { get; set; }
        internal InGameClip Clip { get; set; }

        internal InGamePlane Plane => Region == InGameRegion.Keyboard ? InGamePlane.Keyboard : InGamePlane.Panel;

        internal bool Pressable =>
            Interactable && Visible && Kind is InGameElementKind.Button or InGameElementKind.Toggle or InGameElementKind.Field or InGameElementKind.Slider
                or InGameElementKind.Wheel or InGameElementKind.Card or InGameElementKind.Tile or InGameElementKind.Preview
                or InGameElementKind.Tab;

        internal void Reset(int index, InGameElementKind kind, InGameRegion region, int group, float weight, float height, string text, bool interactable)
        {
            Index = index;
            Kind = kind;
            Region = region;
            Group = group;
            Weight = weight;
            Height = height;
            Text = text;
            Detail = string.Empty;
            Hint = string.Empty;
            Interactable = interactable;
            Active = false;
            HasAlternate = false;
            Marked = false;
            Fraction = 0f;
            Color = Color.white;
            Pick = Vector2.zero;
            Icon = null;
            Thumbnail = null;
            Texture = null;
            Visible = false;
            Clip = InGameClip.None;
        }

        internal float WheelRadius => Mathf.Min(Size.x, Size.y) * 0.5f;

        internal bool Contains(Vector2 point) =>
            Mathf.Abs(point.x - Center.x) <= Size.x * 0.5f && Mathf.Abs(point.y - Center.y) <= Size.y * 0.5f && Clip.Contains(point.y);
    }
}
