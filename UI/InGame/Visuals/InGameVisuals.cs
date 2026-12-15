// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Hud;
using Zetori.Player.Wardrobe;
using Zetori.Shared.Dynamics;
using Zetori.UI.Effects;
using Zetori.UI.Gradients;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Feedback;
using Zetori.UI.InGame.Interaction;

namespace Zetori.UI.InGame.Visuals
{
    internal sealed class InGameVisuals
    {
        private const float TrackThickness = 0.006f;
        private const float KnobWidth = 0.007f;
        private const float KnobHeightRatio = 0.8f;
        private const float SwatchBorder = 0.0015f;
        private const float HoverLift = 0.2f;
        private const float PressedShade = 0.35f;
        private const float FocusedTint = 0.35f;
        private const float BrandIconRatio = 0.86f;
        private const float BrandGap = 0.005f;
        private const float CardTint = 0.1f;
        private const float CardBarWidth = 0.0025f;
        private const float CardInset = 0.007f;
        private const float CardIconRatio = 0.48f;
        private const float CardGap = 0.005f;
        private const float CardTitleRise = 0.15f;
        private const float CardTitleRatio = 0.4f;
        private const float CardDetailDrop = 0.19f;
        private const float CardDetailRatio = 0.3f;
        private const float TabInset = 0.007f;
        private const float TabIconRatio = 0.5f;
        private const float TabGap = 0.005f;
        private const float ThumbnailRise = 0.15f;
        private const float ThumbnailHeight = 0.56f;
        private const float TileLabelDrop = 0.26f;
        private const float TileLabelRatio = 0.32f;
        private const float UnexploredMarkerSide = 0.0039f;
        private const float MarkerSize = 0.009f;
        private const float MarkerCore = 0.0055f;
        private const float PressSquash = 0.06f;
        private const float PressSink = 0.0007f;
        private const float KnobHoverGrowth = 0.5f;
        private const float KnobPressGrowth = 0.5f;
        private const float KnobHeightGrowth = 0.15f;
        private const float TrackGrowth = 0.35f;
        private const float ThumbGrowth = 0.4f;
        private const float ScrollGlowRate = 10f;
        private const float KeyboardStiffness = 240f;
        private const float KeyboardDamping = 15f;
        private const float ReticleThreshold = 0.02f;
        private const float ReticleCenterThreshold = 0.15f;
        private const float ReticleWideSide = 0.034f;
        private const float ReticleTightSide = 0.015f;
        private const float ReticleThickness = 0.0012f;
        private const float ReticleDotWide = 0.0035f;
        private const float ReticleDotTight = 0.006f;
        private const int RuleSegments = 32;
        private const int BorderStrips = 12;
        private const int BorderGrid = 6;

        private static readonly Color FieldColor = new Color(0.07f, 0.07f, 0.09f);
        private static readonly Color TrackColor = new Color(0.1f, 0.1f, 0.12f);
        private static readonly Color KnobColor = new Color(0.92f, 0.92f, 0.95f);
        private static readonly Color ScrollTrackColor = new Color(0.07f, 0.07f, 0.09f);
        private static readonly Color ThumbColor = new Color(0.32f, 0.33f, 0.38f);
        private static readonly Color MenuColor = new Color(0.11f, 0.12f, 0.14f);

        private readonly InGameModel model;
        private readonly List<InGameVisual> pool = new List<InGameVisual>();
        private readonly List<InGameIcon> icons = new List<InGameIcon>();
        private readonly List<InGameImage> images = new List<InGameImage>();
        private readonly Dictionary<IconGlyph, Mesh?> iconMeshes = new Dictionary<IconGlyph, Mesh?>();
        private readonly InGameFeedbackBank feedback = new InGameFeedbackBank();
        private readonly InGameReveal mainReveal = new InGameReveal();
        private readonly InGameReveal menuReveal = new InGameReveal();
        private readonly InGameReveal keyboardReveal = new InGameReveal();
        private Spring keyboardSwing = default;
        private TMP_FontAsset? font;
        private Transform canvas;
        private int used;
        private int iconsUsed;
        private int imagesUsed;
        private float frameSeconds;
        private float scrollGlow;
        private bool hadMenu;
        private bool hadKeyboard;
        private Color accent;
        private InGameFrame frame;
        private InGameClip clip = InGameClip.None;
        private InGamePose pose = InGamePose.Identity;
        private string brandName = string.Empty;
        private string brandDetail = string.Empty;
        private string brandMarkup = string.Empty;

        internal InGameVisuals(InGameModel model)
        {
            this.model = model;
            canvas = model.Content;
        }

        internal void RestartReveal()
        {
            mainReveal.Restart();
            feedback.Reset();
        }

        internal void Render(InGameSurface surface, InGameLayout layout, InGamePointer[] pointers, Color32 accentColor, bool shown, float deltaTime)
        {
            SyncFont();
            accent = accentColor;
            frame = layout.Frame;
            frameSeconds = deltaTime;
            StepMotion(layout, pointers, shown);
            used = 0;
            iconsUsed = 0;
            imagesUsed = 0;
            canvas = model.Content;
            pose = InGamePose.Identity;
            DrawRules(layout);
            DrawElements(surface, layout, pointers, InGamePlane.Panel, false, 0f);
            if (layout.Scrollable) DrawScrollbar(layout);
            if (layout.HasMenu)
            {
                DrawMenuBackdrop(layout);
                DrawElements(surface, layout, pointers, InGamePlane.Panel, true, InGameMetrics.MenuLift);
            }
            DrawReticles(pointers, InGamePlane.Panel);
            if (layout.HasKeyboard)
            {
                canvas = model.Keyboard;
                frame = InGameFrame.Normal;
                DrawKeyboardBackdrop(layout);
                DrawElements(surface, layout, pointers, InGamePlane.Keyboard, false, 0f);
                DrawReticles(pointers, InGamePlane.Keyboard);
            }
            for (int i = 0; i < used; i++) pool[i].EndFrame();
            for (int i = used; i < pool.Count; i++) pool[i].Hide();
            for (int i = 0; i < iconsUsed; i++) icons[i].EndFrame();
            for (int i = iconsUsed; i < icons.Count; i++) icons[i].Hide();
            for (int i = 0; i < imagesUsed; i++) images[i].EndFrame();
            for (int i = imagesUsed; i < images.Count; i++) images[i].Hide();
        }

        private void StepMotion(InGameLayout layout, InGamePointer[] pointers, bool shown)
        {
            mainReveal.Step(shown, frameSeconds);
            StepReveal(menuReveal, layout.HasMenu, ref hadMenu);
            StepReveal(keyboardReveal, layout.HasKeyboard, ref hadKeyboard);
            keyboardSwing.Step(layout.HasKeyboard ? 1f : 0f, frameSeconds, KeyboardStiffness, KeyboardDamping);
            if (!layout.HasKeyboard) keyboardSwing.Snap(0f);
            model.SetKeyboardOpen(keyboardSwing.Value);
            scrollGlow = Easing.Approach(scrollGlow, AnyScrolling(pointers) ? 1f : 0f, ScrollGlowRate, frameSeconds);
        }

        private void StepReveal(InGameReveal reveal, bool present, ref bool wasPresent)
        {
            if (present && !wasPresent) reveal.Restart();
            wasPresent = present;
            reveal.Step(present, frameSeconds);
        }

        private void DrawElements(InGameSurface surface, InGameLayout layout, InGamePointer[] pointers, InGamePlane plane, bool menu, float lift)
        {
            for (int i = 0; i < surface.Count; i++)
            {
                InGameElement element = surface[i];
                if (element.Plane != plane || (element.Region == InGameRegion.Menu) != menu) continue;
                InGameElementFeedback state = feedback.For(element.Index, (int)element.Kind);
                StepFeedback(state, element, pointers);
                if (!element.Visible) continue;
                float reveal = RevealOf(element, layout);
                if (reveal <= 0f) continue;
                clip = element.Clip;
                pose = PoseOf(element, state, reveal);
                Draw(element, state, lift);
                pose = InGamePose.Identity;
            }
            clip = InGameClip.None;
        }

        private void StepFeedback(InGameElementFeedback state, InGameElement element, InGamePointer[] pointers)
        {
            bool pressed = element.Interactable && AnyTargets(pointers, element.Index);
            float hover = !element.Interactable ? 0f : pressed ? 1f : StrongestReach(pointers, element.Index);
            state.Step(frameSeconds, hover, pressed, element.Active);
        }

        private float RevealOf(InGameElement element, InGameLayout layout)
        {
            if (element.Plane == InGamePlane.Keyboard)
                return keyboardReveal.Of(-element.Center.y / Mathf.Max(layout.KeyboardHeight, Mathf.Epsilon));
            if (element.Region != InGameRegion.Menu)
                return mainReveal.Of((frame.Top - element.Center.y) / (frame.Top - frame.Bottom));
            float menuTop = layout.MenuCenter.y + layout.MenuSize.y * 0.5f;
            return menuReveal.Of((menuTop - element.Center.y) / Mathf.Max(layout.MenuSize.y, Mathf.Epsilon));
        }

        private static InGamePose PoseOf(InGameElement element, InGameElementFeedback state, float reveal)
        {
            float squash = 1f;
            float sink = 0f;
            if (element.Interactable && Squashes(element.Kind))
            {
                squash = 1f - PressSquash * state.Press;
                sink = PressSink * state.PressMix;
            }
            return new InGamePose(element.Center, InGameReveal.ScaleAt(reveal) * squash, new Vector2(0f, -InGameReveal.DropAt(reveal)), sink);
        }

        private static bool Squashes(InGameElementKind kind) =>
            kind is InGameElementKind.Button or InGameElementKind.Toggle or InGameElementKind.Card or InGameElementKind.Tile or InGameElementKind.Tab;

        private static bool AnyTargets(InGamePointer[] pointers, int index)
        {
            foreach (InGamePointer pointer in pointers)
                if (pointer.Target == index) return true;
            return false;
        }

        private static float StrongestReach(InGamePointer[] pointers, int index)
        {
            float reach = 0f;
            foreach (InGamePointer pointer in pointers)
                if (pointer.Hovered == index && pointer.Reach > reach) reach = pointer.Reach;
            return reach;
        }

        private static bool AnyScrolling(InGamePointer[] pointers)
        {
            foreach (InGamePointer pointer in pointers)
                if (pointer.Scrolling) return true;
            return false;
        }

        private void Draw(InGameElement element, InGameElementFeedback state, float lift)
        {
            switch (element.Kind)
            {
                case InGameElementKind.Label:
                    DrawText(element, InGameTextStyle.Label, InGameTheme.LabelColor, lift);
                    break;
                case InGameElementKind.Title:
                    DrawText(element, InGameTextStyle.Title, element.Color, lift);
                    break;
                case InGameElementKind.Block:
                    DrawText(element, InGameTextStyle.Block, InGameTheme.LabelColor, lift);
                    break;
                case InGameElementKind.Preview:
                    DrawImage(element, lift);
                    break;
                case InGameElementKind.Slider:
                    DrawSlider(element, state, lift);
                    break;
                case InGameElementKind.Progress:
                    DrawTrack(element, 0f, lift);
                    break;
                case InGameElementKind.Swatch:
                    DrawSwatch(element, lift);
                    break;
                case InGameElementKind.Wheel:
                    DrawWheel(element, lift);
                    break;
                case InGameElementKind.Brand:
                    DrawBrand(element, lift);
                    break;
                case InGameElementKind.Card:
                    DrawCard(element, state, lift);
                    break;
                case InGameElementKind.Tile:
                    DrawTile(element, state, lift);
                    break;
                case InGameElementKind.Tab:
                    DrawTab(element, state, lift);
                    break;
                case InGameElementKind.Spacer:
                    break;
                default:
                    DrawControl(element, state, lift);
                    break;
            }
        }

        private void DrawText(InGameElement element, InGameTextStyle style, Color color, float lift)
        {
            Next().ShowText(element.Text, element.Center, element.Size, InGameMetrics.TextDepth - lift, style, color);
        }

        private void DrawImage(InGameElement element, float lift)
        {
            Texture? texture = element.Texture;
            if (texture != null) NextImage().Show(texture, element.Center, element.Size, InGameMetrics.QuadDepth - lift);
        }

        private void DrawControl(InGameElement element, InGameElementFeedback state, float lift)
        {
            Color background = Background(element, state);
            Color text = ControlTextColor(element, state);
            InGameVisual visual = Next();
            visual.ShowQuad(element.Center, element.Size, InGameMetrics.QuadDepth - lift, background);
            visual.ShowText(element.Text, element.Center, element.Size, InGameMetrics.TextDepth - lift, InGameTextStyle.Control, text);
            if (element.Marked) DrawUnexploredMarker(element.Center, element.Size, lift);
        }

        private void DrawTab(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float right = center.x + size.x * 0.5f;
            float depth = InGameMetrics.TextDepth - lift;
            float textLeft = center.x - size.x * 0.5f + TabInset;
            Color text = ControlTextColor(element, state);
            if (Glyph(element) is Mesh icon)
            {
                float iconSize = size.y * TabIconRatio;
                NextIcon().Show(icon, new Vector2(textLeft + iconSize * 0.5f, center.y), iconSize, depth, text);
                textLeft += iconSize + TabGap;
            }
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Background(element, state));
            body.ShowText(element.Text, new Vector2((textLeft + right) * 0.5f, center.y), new Vector2(right - textLeft, size.y), depth, InGameTextStyle.Tab, text);
            if (element.Marked) DrawUnexploredMarker(center, size, lift);
        }

        private Color ControlTextColor(InGameElement element, InGameElementFeedback state)
        {
            if (!element.Interactable) return InGameTheme.DisabledTextColor;
            bool onAccent = state.Active > 0.5f && state.PressMix < 0.5f && element.Kind != InGameElementKind.Field;
            return onAccent ? InGameTheme.TextOn(AccentAt(element.Center)) : InGameTheme.TextColor;
        }

        private void DrawBrand(InGameElement element, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float left = center.x - size.x * 0.5f;
            float right = center.x + size.x * 0.5f;
            float depth = InGameMetrics.TextDepth - lift;
            float textLeft = left;
            if (Glyph(element) is Mesh icon)
            {
                float iconSize = size.y * BrandIconRatio;
                NextIcon().Show(icon, new Vector2(left + iconSize * 0.5f, center.y), iconSize, depth, IconTint(new Vector2(left + iconSize * 0.5f, center.y)));
                textLeft += iconSize + BrandGap;
            }
            var textCenter = new Vector2((textLeft + right) * 0.5f, center.y);
            Next().ShowText(BrandMarkup(element), textCenter, new Vector2(right - textLeft, size.y), depth, InGameTextStyle.Brand, InGameTheme.TextColor);
        }

        private void DrawCard(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float left = center.x - size.x * 0.5f;
            float right = center.x + size.x * 0.5f;
            float depth = InGameMetrics.TextDepth - lift;
            float textLeft = left + CardBarWidth + CardInset;
            if (Glyph(element) is Mesh icon)
            {
                float iconSize = size.y * CardIconRatio;
                var iconCenter = new Vector2(textLeft + iconSize * 0.5f, center.y);
                NextIcon().Show(icon, iconCenter, iconSize, depth, Color.Lerp(IconTint(iconCenter), InGameTheme.TextColor, state.PressMix));
                textLeft += iconSize + CardGap;
            }
            float textX = (textLeft + right) * 0.5f;
            float textWidth = right - textLeft;
            float titleRise = element.Detail.Length > 0 ? size.y * CardTitleRise : 0f;
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, CardBackground(AccentAt(center), state));
            body.ShowText(element.Text, new Vector2(textX, center.y + titleRise), new Vector2(textWidth, size.y * CardTitleRatio), depth, InGameTextStyle.Heading, InGameTheme.TextColor);
            InGameVisual bar = Next();
            bar.ShowQuad(new Vector2(left + CardBarWidth * 0.5f, center.y), new Vector2(CardBarWidth, size.y), InGameMetrics.FillDepth - lift, AccentAt(new Vector2(left, center.y)));
            bar.ShowText(element.Detail, new Vector2(textX, center.y - size.y * CardDetailDrop), new Vector2(textWidth, size.y * CardDetailRatio), depth, InGameTextStyle.Caption, InGameTheme.LabelColor);
            if (element.Marked) DrawUnexploredMarker(center, size, lift);
        }

        private void DrawTile(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            if (!WardrobeThumbnail.TryGet(element.Thumbnail, out Texture texture, out Rect uv, out float aspect))
            {
                DrawControl(element, state, lift);
                return;
            }
            var imageCenter = new Vector2(center.x, center.y + size.y * ThumbnailRise);
            var bounds = new Vector2(size.x - InGameMetrics.ColumnGap, size.y * ThumbnailHeight);
            NextImage().Show(texture, imageCenter, bounds, depth, uv, aspect);
            Color background = Background(element, state);
            Color tint = AccentAt(center);
            Color strip = Color.Lerp(Color.Lerp(background, tint, InGameTheme.TileStripTint), tint, state.Engaged);
            Color text = !element.Interactable ? InGameTheme.DisabledTextColor : state.Active > 0.5f ? InGameTheme.TextOn(tint) : InGameTheme.TextColor;
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, background);
            body.ShowText(element.Text, new Vector2(center.x, center.y - size.y * TileLabelDrop), new Vector2(size.x, size.y * TileLabelRatio), depth, InGameTextStyle.Control, text);
            Next().ShowQuad(new Vector2(center.x, center.y - (size.y - InGameTheme.TileStripHeight) * 0.5f), new Vector2(size.x, InGameTheme.TileStripHeight), InGameMetrics.FillDepth - lift, strip);
        }

        private void DrawUnexploredMarker(Vector2 center, Vector2 size, float lift)
        {
            float inset = UnexploredMarkerSide * 1.5f;
            var markerCenter = new Vector2(center.x + size.x * 0.5f - inset, center.y + size.y * 0.5f - inset);
            Next().ShowQuad(markerCenter, Vector2.one * UnexploredMarkerSide, InGameMetrics.FillDepth - lift, AccentAt(markerCenter));
        }

        private void DrawRules(InGameLayout layout)
        {
            DrawRule(layout.BodyTop + InGameMetrics.RegionGap * 0.5f);
            DrawRule(layout.BodyBottom - InGameMetrics.RegionGap * 0.5f);
        }

        private void DrawRule(float y)
        {
            float width = frame.Right - frame.Left;
            if (!PanelGradient.Active)
            {
                Next().ShowQuad(new Vector2((frame.Left + frame.Right) * 0.5f, y), new Vector2(width, InGameTheme.RuleThickness), InGameMetrics.QuadDepth, Color.Lerp(InGameModel.FaceColor, accent, InGameTheme.RuleTint));
                return;
            }
            float segment = width / RuleSegments;
            for (int i = 0; i < RuleSegments; i++)
            {
                var center = new Vector2(frame.Left + segment * (i + 0.5f), y);
                Next().ShowQuad(center, new Vector2(segment, InGameTheme.RuleThickness), InGameMetrics.QuadDepth, Color.Lerp(InGameModel.FaceColor, AccentAt(center), InGameTheme.RuleTint));
            }
        }

        private Color AccentAt(Vector2 point) => InGameTheme.AccentAt(point, accent, frame);

        private Color IconTint(Vector2 center) => InGameTheme.LiftedIcon(AccentAt(center));

        private void DrawGradientBorder(Vector2 center, Vector2 size, float depth)
        {
            if (!PanelGradient.Active)
            {
                Next().ShowQuad(center, size, depth, accent);
                return;
            }
            GradientDirection direction = PanelGradient.Direction;
            int columns = direction == GradientDirection.Vertical ? 1 : direction == GradientDirection.Horizontal ? BorderStrips : BorderGrid;
            int rows = direction == GradientDirection.Horizontal ? 1 : direction == GradientDirection.Vertical ? BorderStrips : BorderGrid;
            var cell = new Vector2(size.x / columns, size.y / rows);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    var cellCenter = new Vector2(center.x - size.x * 0.5f + cell.x * (column + 0.5f), center.y + size.y * 0.5f - cell.y * (row + 0.5f));
                    Color color = PanelGradient.SampleAt((column + 0.5f) / columns, (row + 0.5f) / rows);
                    Next().ShowQuad(cellCenter, cell, depth, color);
                }
            }
        }

        private string BrandMarkup(InGameElement element)
        {
            if (string.Equals(element.Text, brandName, StringComparison.Ordinal) && string.Equals(element.Detail, brandDetail, StringComparison.Ordinal)) return brandMarkup;
            brandName = element.Text;
            brandDetail = element.Detail;
            brandMarkup = InGameTheme.BrandMarkup(brandName, brandDetail);
            return brandMarkup;
        }

        private static Color CardBackground(Color tint, InGameElementFeedback state)
        {
            Color resting = Color.Lerp(Color.Lerp(InGameTheme.IdleColor, InGameTheme.HoverColor, state.Hover), tint, CardTint);
            return Color.Lerp(resting, Color.Lerp(tint, Color.black, PressedShade), state.PressMix);
        }

        private Mesh? Glyph(InGameElement element) => element.Icon is IconGlyph glyph ? IconMesh(glyph) : null;

        private void DrawMenuBackdrop(InGameLayout layout)
        {
            float grow = Easing.OutCubic(menuReveal.Of(0f));
            if (grow <= 0f) return;
            float top = layout.MenuCenter.y + layout.MenuSize.y * 0.5f;
            float height = layout.MenuSize.y * grow;
            var center = new Vector2(layout.MenuCenter.x, top - height * 0.5f);
            var size = new Vector2(layout.MenuSize.x, height);
            DrawGradientBorder(center, size, InGameMetrics.MenuBorderDepth);
            Vector2 inner = size - Vector2.one * (InGameMetrics.MenuBorder * 2f);
            Next().ShowQuad(center, inner, InGameMetrics.MenuDepth, MenuColor);
        }

        private void DrawKeyboardBackdrop(InGameLayout layout)
        {
            var center = new Vector2(0f, -layout.KeyboardHeight * 0.5f);
            var size = new Vector2(InGameMetrics.FaceHalfWidth * 2f, layout.KeyboardHeight);
            DrawGradientBorder(center, size + Vector2.one * (InGameMetrics.KeyboardBorder * 2f), InGameMetrics.KeyboardRimDepth);
            Next().ShowQuad(center, size, InGameMetrics.FaceDepth, InGameModel.FaceColor);
        }

        private Mesh? IconMesh(IconGlyph glyph)
        {
            if (iconMeshes.TryGetValue(glyph, out Mesh? cached)) return cached;
            Mesh? mesh = IconLibrary.CreateMesh(glyph);
            if (mesh != null) model.Adopt(mesh);
            iconMeshes[glyph] = mesh;
            return mesh;
        }

        private Color Background(InGameElement element, InGameElementFeedback state)
        {
            Color tint = AccentAt(element.Center);
            if (!element.Interactable) return element.Active ? Color.Lerp(InGameTheme.DisabledColor, tint, InGameTheme.DisabledActiveTint) : InGameTheme.DisabledColor;
            bool field = element.Kind == InGameElementKind.Field;
            Color resting = Color.Lerp(field ? FieldColor : InGameTheme.IdleColor, InGameTheme.HoverColor, state.Hover);
            Color lit = field ? Color.Lerp(FieldColor, tint, FocusedTint) : Color.Lerp(tint, Color.white, HoverLift * state.Hover);
            Color shown = Color.Lerp(resting, lit, state.Active);
            return Color.Lerp(shown, Color.Lerp(tint, Color.black, PressedShade), state.PressMix);
        }

        private void DrawTrack(InGameElement element, float engaged, float lift)
        {
            Vector2 center = element.Center;
            float width = element.Size.x;
            float fill = width * element.Fraction;
            float thickness = TrackThickness * (1f + TrackGrowth * engaged);
            Next().ShowQuad(center, new Vector2(width, thickness), InGameMetrics.QuadDepth - lift, TrackColor);
            var filled = new Vector2(center.x - width * 0.5f + fill * 0.5f, center.y);
            if (fill > 0f) Next().ShowQuad(filled, new Vector2(fill, thickness), InGameMetrics.FillDepth - lift, AccentAt(filled));
        }

        private void DrawSlider(InGameElement element, InGameElementFeedback state, float lift)
        {
            float engaged = state.Engaged;
            DrawTrack(element, engaged, lift);
            Vector2 center = element.Center;
            float width = element.Size.x;
            float left = center.x - width * 0.5f;
            float fill = width * element.Fraction;
            float knobWidth = KnobWidth * (1f + KnobHoverGrowth * state.Hover + KnobPressGrowth * state.PressMix);
            float knobHeight = element.Size.y * KnobHeightRatio * (1f + KnobHeightGrowth * engaged);
            float knobX = Mathf.Clamp(left + fill, left + knobWidth * 0.5f, left + width - knobWidth * 0.5f);
            Color knob = Color.Lerp(KnobColor, AccentAt(new Vector2(knobX, center.y)), HoverLift * engaged);
            Next().ShowQuad(new Vector2(knobX, center.y), new Vector2(knobWidth, knobHeight), InGameMetrics.KnobDepth - lift, knob);
        }

        private void DrawWheel(InGameElement element, float lift)
        {
            float radius = element.WheelRadius;
            NextImage().Show(ColorWheel.WheelOn(InGameModel.FaceColor), element.Center, Vector2.one * (radius * 2f), InGameMetrics.QuadDepth - lift);
            Vector2 marker = element.Center + ColorWheel.UpwardOffsetOf(element.Pick.x, element.Pick.y, radius);
            Next().ShowQuad(marker, Vector2.one * MarkerSize, InGameMetrics.KnobDepth - lift, KnobColor);
            Next().ShowQuad(marker, Vector2.one * MarkerCore, InGameMetrics.TextDepth - lift, element.Color);
        }

        private void DrawSwatch(InGameElement element, float lift)
        {
            Next().ShowQuad(element.Center, element.Size, InGameMetrics.QuadDepth - lift, AccentAt(element.Center));
            Vector2 inner = element.Size - Vector2.one * (SwatchBorder * 2f);
            Next().ShowQuad(element.Center, inner, InGameMetrics.FillDepth - lift, element.Color);
        }

        private void DrawScrollbar(InGameLayout layout)
        {
            float x = layout.TrackX;
            float trackHeight = layout.ViewportHeight;
            Next().ShowQuad(new Vector2(x, layout.BodyBottom + trackHeight * 0.5f), new Vector2(InGameMetrics.ScrollbarWidth, trackHeight), InGameMetrics.QuadDepth, ScrollTrackColor);
            var thumb = new Vector2(x, layout.ThumbCenterY);
            var thumbSize = new Vector2(InGameMetrics.ScrollbarWidth * (1f + ThumbGrowth * scrollGlow), layout.ThumbHeight);
            Next().ShowQuad(thumb, thumbSize, InGameMetrics.FillDepth, Color.Lerp(ThumbColor, AccentAt(thumb), scrollGlow));
        }

        private void DrawReticles(InGamePointer[] pointers, InGamePlane plane)
        {
            float now = Time.unscaledTime;
            foreach (InGamePointer pointer in pointers)
            {
                if (pointer.Plane != plane) continue;
                if (pointer.Reach > ReticleThreshold) DrawReticle(pointer.Cursor, pointer.Reach);
                if (!CasterConfig.InteractionEffects.Value) continue;
                if (pointer.Burst.Active(now)) DrawBurst(pointer.Contact, pointer.Burst, now);
                float progress = pointer.HoldProgress(now);
                if (progress > 0f) DrawHold(pointer.Cursor, progress);
            }
        }

        private void DrawBurst(Vector2 origin, TouchBurst burst, float now)
        {
            Color color = Color.Lerp(AccentAt(origin), Color.white, 0.15f + 0.55f * burst.Energy(now));
            for (int i = 0; i < TouchBurst.SparkCount; i++)
            {
                var spark = new TouchSpark(burst, now, i);
                Next().ShowQuad(origin + (Vector2)spark.Offset, spark.Size, InGameMetrics.CursorDepth + spark.Offset.z, color);
            }
        }

        private void DrawHold(Vector2 cursor, float progress)
        {
            const float width = 0.03f;
            const float height = 0.0024f;
            Vector2 center = cursor + Vector2.up * ReticleTightSide;
            Vector2 fill = center - Vector2.right * (width * (1f - progress) * 0.5f);
            Next().ShowQuad(center, new Vector2(width, height), InGameMetrics.CursorDepth, TrackColor);
            Next().ShowQuad(fill, new Vector2(width * progress, height), InGameMetrics.CursorDepth - 0.0004f, Color.Lerp(AccentAt(cursor), Color.white, progress));
        }

        private void DrawReticle(Vector2 cursor, float reach)
        {
            float side = Mathf.Lerp(ReticleWideSide, ReticleTightSide, Easing.OutCubic(reach));
            float edge = (side - ReticleThickness) * 0.5f;
            float inner = side - ReticleThickness * 2f;
            Color color = Color.Lerp(InGameTheme.LabelColor, AccentAt(cursor), reach);
            Next().ShowQuad(cursor + new Vector2(0f, edge), new Vector2(side, ReticleThickness), InGameMetrics.CursorDepth, color);
            Next().ShowQuad(cursor - new Vector2(0f, edge), new Vector2(side, ReticleThickness), InGameMetrics.CursorDepth, color);
            Next().ShowQuad(cursor - new Vector2(edge, 0f), new Vector2(ReticleThickness, inner), InGameMetrics.CursorDepth, color);
            Next().ShowQuad(cursor + new Vector2(edge, 0f), new Vector2(ReticleThickness, inner), InGameMetrics.CursorDepth, color);
            if (reach > ReticleCenterThreshold) Next().ShowQuad(cursor, Vector2.one * Mathf.Lerp(ReticleDotWide, ReticleDotTight, reach), InGameMetrics.CursorDepth, KnobColor);
        }

        private InGameVisual Next()
        {
            if (used == pool.Count)
            {
                var visual = new InGameVisual(model.Content, model.Quad, model.CreateMaterial(InGameTheme.IdleColor), font);
                model.Register(visual.QuadRenderer);
                model.Register(visual.TextRenderer);
                pool.Add(visual);
            }
            InGameVisual next = pool[used++];
            next.BeginFrame(canvas, clip, pose);
            return next;
        }

        private InGameIcon NextIcon()
        {
            if (iconsUsed == icons.Count)
            {
                var icon = new InGameIcon(model.Content, model.CreateMaterial(InGameTheme.TextColor));
                model.Register(icon.Renderer);
                icons.Add(icon);
            }
            InGameIcon next = icons[iconsUsed++];
            next.BeginFrame(canvas, clip, pose);
            return next;
        }

        private InGameImage NextImage()
        {
            if (imagesUsed == images.Count)
            {
                var image = new InGameImage(model.Content, model.CreateQuad(), model.CreateMaterial(Color.white));
                model.Register(image.Renderer);
                images.Add(image);
            }
            InGameImage next = images[imagesUsed++];
            next.BeginFrame(canvas, clip, pose);
            return next;
        }

        private void SyncFont()
        {
            TMP_FontAsset? current = HudFonts.VrPanelFont;
            if (current == null || current == font) return;
            font = current;
            foreach (InGameVisual visual in pool) visual.SetFont(current);
        }
    }
}
