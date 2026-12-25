// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.InGame.Feedback;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame
{
    internal sealed class InGameElement
    {
        public int Index { get; private set; }
        public InGameElementKind Kind { get; private set; }
        public InGameRegion Region { get; private set; }
        public int Group { get; private set; }
        public float Weight { get; private set; }
        public float Height { get; private set; }
        public string Text { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string Hint { get; set; } = string.Empty;
        public bool Interactable { get; private set; }
        public bool Active { get; set; }
        public bool HasAlternate { get; set; }
        public bool Marked { get; set; }
        public float Fraction { get; set; }
        public Color Color { get; set; }
        public bool Tinted { get; set; }
        public Vector2 Pick { get; set; }
        public int? Icon { get; set; }
        public int Step { get; set; }
        public int Steps { get; set; }
        public bool Fills { get; set; }
        public Texture? Badge { get; set; }
        public IReadOnlyList<float>? Levels { get; set; }
        public Thumbnail? Thumbnail { get; set; }
        public Texture? Texture { get; set; }
        public InGameStrip? Strip { get; set; }
        public int StripSlot { get; set; }
        public Vector2 Center { get; set; }
        public Vector2 Size { get; set; }
        public bool Visible { get; set; }
        public InGameClip Clip { get; set; }

        public InGamePlane Plane => Region == InGameRegion.Keyboard ? InGamePlane.Keyboard : InGamePlane.Panel;

        public bool Pressable =>
            Interactable && Visible && Kind is InGameElementKind.Button or InGameElementKind.Toggle or InGameElementKind.Field or InGameElementKind.Slider
                or InGameElementKind.Wheel or InGameElementKind.Card or InGameElementKind.Tile or InGameElementKind.Preview
                or InGameElementKind.Tab or InGameElementKind.Action or InGameElementKind.Fold or InGameElementKind.Picker or InGameElementKind.Player;

        public void Reset(int index, InGameElementKind kind, InGameRegion region, int group, float weight, float height, string text, bool interactable)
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
            Tinted = false;
            Pick = Vector2.zero;
            Icon = null;
            Step = 0;
            Steps = 0;
            Fills = false;
            Badge = null;
            Levels = null;
            Thumbnail = null;
            Texture = null;
            Strip = null;
            StripSlot = 0;
            Visible = false;
            Clip = InGameClip.None;
        }

        public float WheelRadius => Mathf.Min(Size.x, Size.y) * 0.5f;

        public bool Contains(Vector2 point) =>
            Mathf.Abs(point.x - Center.x) <= Size.x * 0.5f && Mathf.Abs(point.y - Center.y) <= Size.y * 0.5f && Clip.Contains(point.y);
    }
}
