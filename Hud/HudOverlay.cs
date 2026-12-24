// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base;
using Zetori.Hud.Editing;
using Zetori.Hud.Layout;
using UnityEngine;

namespace Zetori.Hud
{
    internal abstract class HudOverlay : ObjectComponent
    {
        protected const float EdgeInset = 24f;

        protected static readonly Vector2 EmptySize = new Vector2(320f, 90f);

        private static readonly List<HudOverlay> live = new List<HudOverlay>();

        private RectTransform? instance;
        private int appliedFont = -1;
        private bool failed;
        private HudStyle builtStyle;
        private HudFlow builtFlow;

        protected abstract bool Active { get; }

        protected abstract bool ShownWhileEditing { get; }

        protected abstract int SortingOrder { get; }

        protected abstract ConfigEntry<HudStyle> Style { get; }

        protected abstract ConfigEntry<int> Font { get; }

        protected virtual HudFlow Flow => HudFlow.Centered;

        protected virtual bool Broadcast => true;

        internal static IReadOnlyList<HudOverlay> Live => live;

        internal HudPlacement? Placement { get; private protected set; }

        internal bool Shown => instance != null && instance.gameObject.activeSelf;

        internal Canvas? Canvas => instance != null ? instance.GetComponent<Canvas>() : null;

        private string OverlayName => GetType().Name;

        protected abstract bool Build(RectTransform canvas, HudStyle style, HudFlow flow);

        protected abstract void Arrange();

        protected abstract void Refresh();

        protected virtual void Idle() { }

        protected override void Awake()
        {
            base.Awake();
            live.Add(this);
        }

        internal void LateUpdate()
        {
            HudStyle style = Style.Value;
            HudFlow flow = Flow;
            if (style != builtStyle || flow != builtFlow)
            {
                Teardown();
                failed = false;
            }
            if (failed) return;
            bool active = Active;
            if (!active && instance != null)
            {
                try { Idle(); }
                catch (Exception e) { Log.ExceptionOnce($"hud-idle-{OverlayName}", e, $"Clearing the {OverlayName} overlay failed"); }
            }
            if (!active && !(HudEditor.Editing && ShownWhileEditing))
            {
                if (instance != null && instance.gameObject.activeSelf) instance.gameObject.SetActive(false);
                return;
            }
            if (instance == null && !Construct(style, flow)) return;
            bool visible = BroadcastHud.Shows(Broadcast, HudEditor.Editing);
            if (instance!.gameObject.activeSelf != visible) instance.gameObject.SetActive(visible);
            try
            {
                Arrange();
                if (active) Refresh();
                ApplyFontIfChanged();
            }
            catch (Exception e) { Log.ExceptionOnce($"hud-{OverlayName}", e, $"Updating the {OverlayName} overlay failed"); }
        }

        private bool Construct(HudStyle style, HudFlow flow)
        {
            builtStyle = style;
            builtFlow = flow;
            RectTransform canvas = HudCanvas.Create($"_{PluginInfo.Name} {OverlayName}", SortingOrder);
            bool built;
            try { built = Build(canvas, style, flow); }
            catch (Exception e)
            {
                Log.Exception(e, $"Building the {OverlayName} overlay threw");
                built = false;
            }
            if (!built)
            {
                Log.Error($"Building the {OverlayName} overlay failed.");
                failed = true;
                Placement = null;
                Destroy(canvas.gameObject);
                return false;
            }
            instance = canvas;
            return true;
        }

        private void Teardown()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
            Placement = null;
            appliedFont = -1;
        }

        protected static void Place(RectTransform target, Vector2 origin, ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY, float largestScale = float.MaxValue)
        {
            Vector3 size = Vector3.one * Mathf.Min(scale.Value, largestScale);
            if (!target.localScale.Equals(size)) target.localScale = size;
            SetAnchoredPosition(target, origin + new Vector2(offsetX.Value, offsetY.Value));
        }

        protected static void SetAnchoredPosition(RectTransform target, Vector2 position)
        {
            if (!target.anchoredPosition.Equals(position)) target.anchoredPosition = position;
        }

        protected static void Place(RectTransform target, HudPosition position, float inset, ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY, float largestScale = float.MaxValue)
        {
            Vector2 anchor = AnchorOf(position);
            if (target.pivot != anchor || target.anchorMin != anchor || target.anchorMax != anchor)
            {
                target.anchorMin = anchor;
                target.anchorMax = anchor;
                target.pivot = anchor;
            }
            Vector2 inward = (new Vector2(0.5f, 0.5f) - anchor) * 2f;
            Place(target, inward * inset, scale, offsetX, offsetY, largestScale);
        }

        protected static Vector2 AnchorOf(HudPosition position) => position switch
        {
            HudPosition.BottomLeft => new Vector2(0f, 0f),
            HudPosition.BottomRight => new Vector2(1f, 0f),
            HudPosition.TopRight => new Vector2(1f, 1f),
            _ => new Vector2(0.5f, 1f)
        };

        protected void ApplyFontIfChanged()
        {
            int font = Font.Value;
            if (font == appliedFont) return;
            appliedFont = font;
            HudFonts.ApplyFont(instance!.gameObject, font);
        }

        protected void InvalidateFont() => appliedFont = -1;

        protected override void OnDestroy()
        {
            live.Remove(this);
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
            base.OnDestroy();
        }
    }
}
