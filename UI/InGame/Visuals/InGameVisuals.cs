// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.InGame.Feedback;
using Zetori.UI.InGame.Interaction;
using Zetori.UI.Gradients;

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
        private const float LeastSwitchWidth = 0.084f;
        private const float SwitchWidth = 0.024f;
        private const float SwitchHeight = 0.0125f;
        private const float SwitchInset = 0.006f;
        private const float SwitchKnob = 0.0095f;
        private const float HeroInset = 0.007f;
        private const float HeroBadge = 0.034f;
        private const float HeroIconRatio = 0.66f;
        private const float HeroTitleShare = 0.42f;
        private const float StatInset = 0.005f;
        private const float StatIcon = 0.011f;
        private const float StatBar = 0.0026f;
        private const float ActionIcon = 0.016f;
        private const float FoldMark = 0.0085f;
        private const float FoldStroke = 0.0016f;
        private const float PickerDot = 0.0026f;
        private const float MarkWidth = 0.0014f;
        private const float MarkHeightRatio = 0.62f;
        private const int MostMarks = 24;
        private const float WaveInset = 0.005f;
        private const float WaveBarShare = 0.62f;
        private const float PickerDotGap = 0.0052f;
        private const int MostPickerDots = 14;
        private const float PlayerInset = 0.0035f;
        private const float PlayerBadge = 0.014f;
        private const int VoiceBars = 4;
        private const float VoiceBarWidth = 0.0022f;
        private const float VoiceBarGap = 0.0014f;
        private const float VoiceRate = 11f;
        private const float FillingHeight = 0.76f;
        private const float CardBarShare = 0.5f;
        private const float FurShade = 0.55f;
        private const float PictureShare = 0.72f;
        private const float PictureLight = 0.9f;
        private const float EmblemRatio = 0.86f;
        private const float EmblemTint = 0.35f;
        private const float EmblemGlow = 0.8f;
        private const float HeroTextShare = 0.72f;
        private const float BackdropSink = 0.0002f;
        private const float StateSplit = 0.45f;
        private const float PlayerNameRatio = 0.62f;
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
        private static readonly Color TaggedColor = new Color(1f, 0.52f, 0.3f);
        private static readonly Color PictureRest = new Color(0.88f, 0.88f, 0.9f);
        private static readonly Color MarkColor = new Color(1f, 0.82f, 0.3f);
        private static readonly Color MenuColor = new Color(0.11f, 0.12f, 0.14f);

        private readonly InGameModel model;
        private readonly List<InGameVisual> pool = new List<InGameVisual>();
        private readonly List<InGameIcon> icons = new List<InGameIcon>();
        private readonly List<InGameImage> images = new List<InGameImage>();
        private readonly Dictionary<int, Mesh?> iconMeshes = new Dictionary<int, Mesh?>();
        private readonly List<int> warmGlyphs = new List<int>();
        private readonly InGameFeedbackBank feedback = new InGameFeedbackBank();
        private readonly InGameReveal mainReveal = new InGameReveal();
        private readonly InGameReveal menuReveal = new InGameReveal();
        private readonly InGameReveal keyboardReveal = new InGameReveal();
        private Spring keyboardSwing = default;
        private TMP_FontAsset? font;
        private Transform canvas;
        private int warmVisualTarget;
        private int warmIconTarget;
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

        public InGameVisuals(InGameModel model)
        {
            this.model = model;
            canvas = model.Content;
        }

        public void Warm(IReadOnlyList<int> glyphs, int visualTarget, int iconTarget)
        {
            warmGlyphs.Clear();
            foreach (int glyph in glyphs)
                if (!iconMeshes.ContainsKey(glyph) && !warmGlyphs.Contains(glyph)) warmGlyphs.Add(glyph);
            warmVisualTarget = Mathf.Max(warmVisualTarget, visualTarget);
            warmIconTarget = Mathf.Max(warmIconTarget, iconTarget);
        }

        public bool Warming => warmGlyphs.Count > 0 || pool.Count < warmVisualTarget || icons.Count < warmIconTarget;

        public void WarmStep()
        {
            SyncFont();
            if (warmGlyphs.Count > 0)
            {
                int glyph = warmGlyphs[warmGlyphs.Count - 1];
                warmGlyphs.RemoveAt(warmGlyphs.Count - 1);
                IconMesh(glyph);
                return;
            }
            if (pool.Count < warmVisualTarget)
            {
                AddVisual();
                return;
            }
            if (icons.Count < warmIconTarget) AddIcon();
        }

        public void RestartReveal()
        {
            mainReveal.Restart();
            feedback.Reset();
        }

        public void Render(InGameSurface surface, InGameLayout layout, InGamePointer[] pointers, Color32 accentColor, bool shown, float deltaTime)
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
            WarmStep();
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
            kind is InGameElementKind.Button or InGameElementKind.Toggle or InGameElementKind.Card or InGameElementKind.Tile or InGameElementKind.Tab
                or InGameElementKind.Action or InGameElementKind.Fold or InGameElementKind.Picker or InGameElementKind.Player;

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
                case InGameElementKind.Toggle when element.Size.x >= LeastSwitchWidth:
                    DrawSwitch(element, state, lift);
                    break;
                case InGameElementKind.Hero:
                    DrawHero(element, lift);
                    break;
                case InGameElementKind.Reading:
                    DrawReading(element, lift);
                    break;
                case InGameElementKind.Stat:
                    DrawStat(element, lift);
                    break;
                case InGameElementKind.Action:
                    DrawAction(element, state, lift);
                    break;
                case InGameElementKind.Fold:
                    DrawFold(element, state, lift);
                    break;
                case InGameElementKind.Picker:
                    DrawPicker(element, state, lift);
                    break;
                case InGameElementKind.Player:
                    DrawPlayer(element, state, lift);
                    break;
                case InGameElementKind.Wave:
                    DrawWave(element, lift);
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
            if (element.Fills)
            {
                DrawPhoto(element, lift);
                return;
            }
            if (texture != null) NextImage().Fill(texture, element.Center, element.Size, InGameMetrics.QuadDepth - lift, new Rect(0f, 0f, 1f, 1f), texture.width / (float)Mathf.Max(1, texture.height), InGameTheme.CardRadius, Color.white);
        }

        private void DrawPhoto(InGameElement element, float lift)
        {
            InGameVisual frameVisual = Next();
            frameVisual.ShowQuad(element.Center, element.Size, InGameMetrics.QuadDepth - lift, InGameTheme.IdleColor, InGameTheme.CardRadius);
            if (element.Thumbnail == null || !element.Thumbnail(out Texture texture, out Rect uv, out float aspect))
            {
                frameVisual.ShowText(element.Text, element.Center, element.Size, InGameMetrics.TextDepth - lift, InGameTextStyle.Note, InGameTheme.LabelColor);
                return;
            }
            NextImage().Fill(texture, element.Center, element.Size, InGameMetrics.FillDepth - lift, uv, aspect, InGameTheme.CardRadius, Color.white);
        }

        private void DrawControl(InGameElement element, InGameElementFeedback state, float lift)
        {
            Color background = Background(element, state);
            Color text = ControlTextColor(element, state);
            InGameVisual visual = Next();
            visual.ShowQuad(element.Center, element.Size, InGameMetrics.QuadDepth - lift, background, InGameTheme.ControlRadius);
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
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Background(element, state), InGameTheme.ControlRadius);
            body.ShowText(element.Text, new Vector2((textLeft + right) * 0.5f, center.y), new Vector2(right - textLeft, size.y), depth, InGameTextStyle.Tab, text);
            if (element.Marked) DrawUnexploredMarker(center, size, lift);
        }

        private bool DrawBackdrop(InGameElement element, float hover, float lift)
        {
            if (element.Thumbnail == null || !element.Thumbnail(out Texture texture, out Rect uv, out float aspect)) return false;
            float depth = InGameMetrics.FillDepth + BackdropSink - lift;
            if (element.Tinted)
            {
                Color shade = element.Color * (FurShade + hover * HoverLift);
                shade.a = 1f;
                NextImage().Fill(texture, element.Center, element.Size, depth, uv, aspect, InGameTheme.CardRadius, shade);
                return true;
            }
            var size = new Vector2(element.Size.x * PictureShare, element.Size.y);
            var center = new Vector2(element.Center.x + (element.Size.x - size.x) * 0.5f, element.Center.y);
            NextImage().FadeIn(texture, center, size, depth, uv, aspect, InGameTheme.CardRadius, Color.white * (PictureLight + hover * (1f - PictureLight)));
            return true;
        }

        private void DrawEmblem(InGameElement element, float lift)
        {
            if (Glyph(element) is not Mesh icon) return;
            float side = element.Size.y * EmblemRatio;
            var place = new Vector2(element.Center.x + element.Size.x * 0.5f - side * 0.5f - HeroInset, element.Center.y);
            Color glow = AccentAt(place);
            NextImage().FadeIn(Texture2D.whiteTexture, element.Center, element.Size, InGameMetrics.FillDepth + BackdropSink - lift, new Rect(0f, 0f, 1f, 1f), 1f, InGameTheme.CardRadius, glow.linear * EmblemGlow);
            NextIcon().Show(icon, place, side, InGameMetrics.FillDepth - lift, Color.Lerp(glow, InGameTheme.TextOn(glow), EmblemTint));
        }

        private void DrawSwitch(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            float right = center.x + size.x * 0.5f - SwitchInset;
            float left = center.x - size.x * 0.5f + TabInset * 0.5f;
            var track = new Vector2(right - SwitchWidth * 0.5f, center.y);
            Color tint = AccentAt(track);
            Color text = element.Interactable ? InGameTheme.TextColor : InGameTheme.DisabledTextColor;
            InGameVisual row = Next();
            row.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, element.Interactable ? Color.Lerp(InGameTheme.IdleColor, InGameTheme.HoverColor, state.Engaged) : InGameTheme.DisabledColor, InGameTheme.ControlRadius);
            float textRight = track.x - SwitchWidth * 0.5f - TabGap;
            bool worded = element.Detail.Length > 0;
            float split = worded ? Mathf.Lerp(left, textRight, StateSplit) : textRight;
            row.ShowText(element.Text, new Vector2((left + split) * 0.5f, center.y), new Vector2(split - left, size.y), depth, InGameTextStyle.Tab, text);
            InGameVisual rail = Next();
            rail.ShowQuad(track, new Vector2(SwitchWidth, SwitchHeight), InGameMetrics.FillDepth - lift, Color.Lerp(TrackColor, element.Interactable ? tint : InGameTheme.DisabledTextColor, state.Active), SwitchHeight);
            if (worded) rail.ShowText(element.Detail, new Vector2((split + textRight) * 0.5f, center.y), new Vector2(textRight - split, size.y), depth, InGameTextStyle.Value, InGameTheme.LabelColor);
            float travel = (SwitchWidth - SwitchHeight) * 0.5f;
            Next().ShowQuad(new Vector2(track.x + Mathf.Lerp(-travel, travel, state.Active), track.y), Vector2.one * SwitchKnob * (1f + state.PressMix * PressSquash), InGameMetrics.KnobDepth - lift, element.Interactable ? KnobColor : InGameTheme.DisabledTextColor, SwitchKnob);
        }

        private void DrawHero(InGameElement element, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            Next().ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Color.Lerp(InGameTheme.IdleColor, AccentAt(center), CardTint), InGameTheme.CardRadius);
            if (!DrawBackdrop(element, 0f, lift)) DrawEmblem(element, lift);
            var badge = new Vector2(center.x - size.x * 0.5f + HeroInset + HeroBadge * 0.5f, center.y);
            Color tint = element.Tinted ? InGameTheme.LiftedIcon(element.Color) : AccentAt(badge);
            Next().ShowQuad(badge, Vector2.one * HeroBadge, InGameMetrics.KnobDepth - lift, tint, InGameTheme.CardRadius);
            if (element.Badge != null) NextImage().Show(element.Badge, badge, Vector2.one * (HeroBadge * HeroIconRatio), depth);
            else if (Glyph(element) is Mesh icon) NextIcon().Show(icon, badge, HeroBadge * HeroIconRatio, depth, InGameTheme.TextOn(tint));
            float left = badge.x + HeroBadge * 0.5f + HeroInset;
            float right = element.Tinted ? center.x + size.x * 0.5f - StatInset : center.x + size.x * (HeroTextShare - 0.5f);
            float titleHeight = size.y * HeroTitleShare;
            bool titled = element.Text.Length > 0;
            var words = new Vector2((left + right) * 0.5f, center.y + size.y * 0.5f - StatInset);
            InGameVisual body = Next();
            if (titled) body.ShowText(element.Text, new Vector2(words.x, words.y - titleHeight * 0.5f), new Vector2(right - left, titleHeight), depth, InGameTextStyle.Heading, InGameTheme.TextColor);
            float rest = size.y - StatInset * 2f - (titled ? titleHeight : 0f);
            Next().ShowText(element.Detail, new Vector2(words.x, center.y - size.y * 0.5f + StatInset + rest * 0.5f), new Vector2(right - left, rest), depth, InGameTextStyle.Blurb, InGameTheme.LabelColor);
        }

        private void DrawReading(InGameElement element, float lift)
        {
            Next().ShowText(element.Text, element.Center, element.Size, InGameMetrics.TextDepth - lift, InGameTextStyle.Label, InGameTheme.LabelColor);
            Next().ShowText(element.Detail, element.Center, element.Size, InGameMetrics.TextDepth - lift, InGameTextStyle.Value, InGameTheme.TextColor);
        }

        private void DrawStat(InGameElement element, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            float left = center.x - size.x * 0.5f + StatInset;
            float width = size.x - StatInset * 2f;
            Color tint = element.Tinted ? element.Color : AccentAt(center);
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Color.Lerp(InGameTheme.IdleColor, tint, CardTint), InGameTheme.CardRadius);
            body.ShowText(element.Text, new Vector2(center.x, center.y - size.y * 0.06f), new Vector2(width, size.y * 0.54f), depth, InGameTextStyle.Figure, InGameTheme.TextColor);
            var row = new Vector2(left + StatIcon * 0.5f, center.y + size.y * 0.5f - StatInset - StatIcon * 0.4f);
            if (Glyph(element) is Mesh icon) NextIcon().Show(icon, row, StatIcon, depth, InGameTheme.LiftedIcon(tint));
            float labelLeft = left + StatIcon + TabGap * 0.4f;
            Next().ShowText(element.Detail, new Vector2((labelLeft + left + width) * 0.5f, row.y), new Vector2(left + width - labelLeft, StatIcon), depth, InGameTextStyle.Caption, InGameTheme.LabelColor);
            if (element.Fraction < 0f) return;
            var bar = new Vector2(center.x, center.y - size.y * 0.5f + StatInset);
            Next().ShowQuad(bar, new Vector2(width, StatBar), InGameMetrics.FillDepth - lift, TrackColor, StatBar);
            float fill = width * Mathf.Clamp01(element.Fraction);
            if (fill > StatBar) Next().ShowQuad(new Vector2(left + fill * 0.5f, bar.y), new Vector2(fill, StatBar), InGameMetrics.KnobDepth - lift, tint, StatBar);
        }

        private void DrawAction(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            Color text = ControlTextColor(element, state);
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Background(element, state), InGameTheme.CardRadius);
            body.ShowText(element.Text, new Vector2(center.x, center.y - size.y * 0.29f), new Vector2(size.x, size.y * 0.34f), depth, InGameTextStyle.Note, text);
            if (Glyph(element) is not Mesh icon) return;
            var place = new Vector2(center.x, center.y + size.y * 0.15f);
            NextIcon().Show(icon, place, ActionIcon * (1f + state.Hover * CardTint), depth, element.Interactable && state.Active < 0.5f ? IconTint(place) : text);
        }

        private void DrawFold(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float left = center.x - size.x * 0.5f + TabInset;
            Color tint = AccentAt(center);
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Color.Lerp(Color.Lerp(InGameTheme.DisabledColor, InGameTheme.IdleColor, state.Engaged), tint, CardTint * state.Active), InGameTheme.ControlRadius);
            body.ShowText(element.Text, new Vector2(center.x + TabInset * 0.5f, center.y), new Vector2(size.x - TabInset, size.y), InGameMetrics.TextDepth - lift, InGameTextStyle.Tab, InGameTheme.TextColor);
            Next().ShowQuad(new Vector2(left - TabInset * 0.5f, center.y), new Vector2(FoldStroke, size.y * CardBarShare), InGameMetrics.FillDepth - lift, Color.Lerp(InGameTheme.HoverColor, tint, Mathf.Max(state.Active, state.Hover)), FoldStroke);
            var mark = new Vector2(center.x + size.x * 0.5f - TabInset - FoldMark * 0.5f, center.y);
            Next().ShowQuad(mark, new Vector2(FoldMark, FoldStroke), InGameMetrics.FillDepth - lift, tint, FoldStroke);
            float upright = FoldMark * (1f - state.Active);
            if (upright > FoldStroke) Next().ShowQuad(mark, new Vector2(FoldStroke, upright), InGameMetrics.FillDepth - lift, tint, FoldStroke);
        }

        private void DrawPicker(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Background(element, state), InGameTheme.ControlRadius);
            body.ShowText(element.Text, new Vector2(center.x, center.y - size.y * 0.07f), new Vector2(size.x, size.y * 0.48f), depth, InGameTextStyle.Title, element.Interactable ? InGameTheme.TextColor : InGameTheme.DisabledTextColor);
            Next().ShowText(element.Detail, new Vector2(center.x, center.y + size.y * 0.31f), new Vector2(size.x, size.y * 0.32f), depth, InGameTextStyle.Note, InGameTheme.LabelColor);
            if (element.Steps < 2 || element.Steps > MostPickerDots) return;
            float first = center.x - (element.Steps - 1) * PickerDotGap * 0.5f;
            for (int i = 0; i < element.Steps; i++)
            {
                var dot = new Vector2(first + i * PickerDotGap, center.y - size.y * 0.38f);
                bool chosen = i == element.Step;
                Next().ShowQuad(dot, new Vector2(chosen ? PickerDot * 1.7f : PickerDot, PickerDot), InGameMetrics.FillDepth - lift, chosen ? AccentAt(dot) : InGameTheme.DisabledTextColor, PickerDot);
            }
        }

        private void DrawPlayer(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            float left = center.x - size.x * 0.5f + PlayerInset;
            float right = center.x + size.x * 0.5f - PlayerInset;
            float furSide = size.y - PlayerInset * 2f;
            var fur = new Vector2(left + furSide * 0.5f, center.y);
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, Color.Lerp(CardBackground(element.Color, state), element.Color, element.Fraction * CardTint * 2f), InGameTheme.CardRadius);
            if (element.Texture != null) NextImage().Fill(element.Texture, fur, Vector2.one * furSide, InGameMetrics.FillDepth - lift, new Rect(0f, 0f, 1f, 1f), element.Texture.width / (float)Mathf.Max(1, element.Texture.height), InGameTheme.ControlRadius, element.Color);
            else Next().ShowQuad(fur, Vector2.one * furSide, InGameMetrics.FillDepth - lift, element.Color, InGameTheme.ControlRadius);
            float textLeft = left + furSide + TabGap;
            float badge = Mathf.Min(PlayerBadge, furSide * 0.7f);
            if (element.Badge != null) NextImage().Show(element.Badge, new Vector2(right - badge * 0.5f, center.y), Vector2.one * badge, depth);
            float voice = right - badge - TabGap;
            DrawVoice(new Vector2(voice, center.y), furSide * 0.6f, element.Fraction, element.Color, lift);
            float textRight = voice - VoiceBars * (VoiceBarWidth + VoiceBarGap) - TabGap * 0.5f;
            bool detailed = element.Detail.Length > 0;
            Color name = element.Marked ? TaggedColor : InGameTheme.TextColor;
            body.ShowText(element.Text, new Vector2((textLeft + textRight) * 0.5f, center.y + (detailed ? size.y * CardTitleRise : 0f)), new Vector2(textRight - textLeft, size.y * (detailed ? CardTitleRatio : PlayerNameRatio)), depth, InGameTextStyle.Heading, name);
            if (detailed) Next().ShowText(element.Detail, new Vector2((textLeft + textRight) * 0.5f, center.y - size.y * CardDetailDrop), new Vector2(textRight - textLeft, size.y * CardDetailRatio), depth, InGameTextStyle.Caption, InGameTheme.LabelColor);
        }

        private void DrawVoice(Vector2 right, float height, float loudness, Color tint, float lift)
        {
            for (int i = 0; i < VoiceBars; i++)
            {
                float wave = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * VoiceRate + i * 1.9f);
                float bar = Mathf.Max(VoiceBarWidth, height * Mathf.Clamp01(loudness) * wave);
                var place = new Vector2(right.x - (VoiceBars - i - 0.5f) * (VoiceBarWidth + VoiceBarGap), right.y);
                Next().ShowQuad(place, new Vector2(VoiceBarWidth, bar), InGameMetrics.FillDepth - lift, loudness > ReticleThreshold ? InGameTheme.LiftedIcon(tint) : InGameTheme.HoverColor, VoiceBarWidth);
            }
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
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, CardBackground(AccentAt(center), state), InGameTheme.CardRadius);
            DrawBackdrop(element, state.Hover, lift);
            body.ShowText(element.Text, new Vector2(textX, center.y + titleRise), new Vector2(textWidth, size.y * CardTitleRatio), depth, InGameTextStyle.Heading, InGameTheme.TextColor);
            InGameVisual bar = Next();
            bar.ShowQuad(new Vector2(left + CardInset * 0.5f, center.y), new Vector2(CardBarWidth, size.y * CardBarShare), InGameMetrics.FillDepth - lift, AccentAt(new Vector2(left, center.y)), CardBarWidth);
            bar.ShowText(element.Detail, new Vector2(textX, center.y - size.y * CardDetailDrop), new Vector2(textWidth, size.y * CardDetailRatio), depth, InGameTextStyle.Caption, InGameTheme.LabelColor);
            if (element.Marked) DrawUnexploredMarker(center, size, lift);
        }

        private void DrawTile(InGameElement element, InGameElementFeedback state, float lift)
        {
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            float depth = InGameMetrics.TextDepth - lift;
            if (element.Thumbnail == null || !element.Thumbnail(out Texture texture, out Rect uv, out float aspect))
            {
                DrawControl(element, state, lift);
                return;
            }
            if (element.Fills)
            {
                float pictureHeight = size.y * FillingHeight;
                NextImage().Fill(texture, new Vector2(center.x, center.y + (size.y - pictureHeight) * 0.5f), new Vector2(size.x, pictureHeight), InGameMetrics.FillDepth - lift, uv, aspect, InGameTheme.ControlRadius, Color.Lerp(PictureRest, Color.white, state.Engaged));
            }
            else NextImage().Fit(texture, new Vector2(center.x, center.y + size.y * ThumbnailRise), new Vector2(size.x - InGameMetrics.ColumnGap, size.y * ThumbnailHeight), depth, uv, aspect);
            Color background = Background(element, state);
            Color tint = AccentAt(center);
            Color strip = Color.Lerp(Color.Lerp(background, tint, InGameTheme.TileStripTint), tint, state.Engaged);
            Color text = !element.Interactable ? InGameTheme.DisabledTextColor : state.Active > 0.5f ? InGameTheme.TextOn(tint) : InGameTheme.TextColor;
            InGameVisual body = Next();
            body.ShowQuad(center, size, InGameMetrics.QuadDepth - lift, background, InGameTheme.ControlRadius);
            float labelHeight = size.y * (element.Fills ? 1f - FillingHeight : TileLabelRatio);
            float labelCenter = element.Fills ? center.y - (size.y - labelHeight) * 0.5f : center.y - size.y * TileLabelDrop;
            body.ShowText(element.Text, new Vector2(center.x, labelCenter), new Vector2(size.x, labelHeight), depth, InGameTextStyle.Control, text);
            Next().ShowQuad(new Vector2(center.x, center.y - (size.y - InGameTheme.TileStripHeight) * 0.5f), new Vector2(size.x - InGameTheme.ControlRadius * 2f, InGameTheme.TileStripHeight), InGameMetrics.FillDepth - lift, strip, InGameTheme.TileStripHeight);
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
            if (!model.Gradient.Active)
            {
                Next().ShowQuad(new Vector2((frame.Left + frame.Right) * 0.5f, y), new Vector2(width, InGameTheme.RuleThickness), InGameMetrics.QuadDepth, Color.Lerp(model.SurfaceColor, accent, InGameTheme.RuleTint));
                return;
            }
            float segment = width / RuleSegments;
            for (int i = 0; i < RuleSegments; i++)
            {
                var center = new Vector2(frame.Left + segment * (i + 0.5f), y);
                Next().ShowQuad(center, new Vector2(segment, InGameTheme.RuleThickness), InGameMetrics.QuadDepth, Color.Lerp(model.SurfaceColor, AccentAt(center), InGameTheme.RuleTint));
            }
        }

        private Color AccentAt(Vector2 point) => InGameTheme.AccentAt(point, accent, model.Gradient, frame);

        private Color IconTint(Vector2 center) => InGameTheme.LiftedIcon(AccentAt(center));

        private void DrawGradientBorder(Vector2 center, Vector2 size, float depth)
        {
            if (!model.Gradient.Active)
            {
                Next().ShowQuad(center, size, depth, accent);
                return;
            }
            GradientDirection direction = model.Gradient.Direction;
            int columns = direction == GradientDirection.Vertical ? 1 : direction == GradientDirection.Horizontal ? BorderStrips : BorderGrid;
            int rows = direction == GradientDirection.Horizontal ? 1 : direction == GradientDirection.Vertical ? BorderStrips : BorderGrid;
            var cell = new Vector2(size.x / columns, size.y / rows);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    var cellCenter = new Vector2(center.x - size.x * 0.5f + cell.x * (column + 0.5f), center.y + size.y * 0.5f - cell.y * (row + 0.5f));
                    Color color = model.Gradient.SampleAt((column + 0.5f) / columns, (row + 0.5f) / rows);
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

        private Mesh? Glyph(InGameElement element) => element.Icon is int glyph ? IconMesh(glyph) : null;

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
            Next().ShowQuad(center, inner, InGameMetrics.MenuDepth, MenuColor, InGameTheme.ControlRadius);
        }

        private void DrawKeyboardBackdrop(InGameLayout layout)
        {
            var center = new Vector2(0f, -layout.KeyboardHeight * 0.5f);
            var size = new Vector2(InGameMetrics.FaceHalfWidth * 2f, layout.KeyboardHeight);
            DrawGradientBorder(center, size + Vector2.one * (InGameMetrics.KeyboardBorder * 2f), InGameMetrics.KeyboardRimDepth);
            Next().ShowQuad(center, size, InGameMetrics.FaceDepth, model.SurfaceColor);
        }

        private Mesh? IconMesh(int glyph)
        {
            if (iconMeshes.TryGetValue(glyph, out Mesh? cached)) return cached;
            Mesh? mesh = model.CreateIcon(glyph);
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
            Next().ShowQuad(center, new Vector2(width, thickness), InGameMetrics.QuadDepth - lift, TrackColor, thickness);
            var filled = new Vector2(center.x - width * 0.5f + fill * 0.5f, center.y);
            if (fill > 0f) Next().ShowQuad(filled, new Vector2(fill, thickness), InGameMetrics.FillDepth - lift, element.Tinted ? element.Color : AccentAt(filled), thickness);
        }

        private void DrawSlider(InGameElement element, InGameElementFeedback state, float lift)
        {
            float engaged = state.Engaged;
            DrawTrack(element, engaged, lift);
            DrawMarks(element, lift);
            Vector2 center = element.Center;
            float width = element.Size.x;
            float left = center.x - width * 0.5f;
            float fill = width * element.Fraction;
            float knobWidth = KnobWidth * (1f + KnobHoverGrowth * state.Hover + KnobPressGrowth * state.PressMix);
            float knobHeight = element.Size.y * KnobHeightRatio * (1f + KnobHeightGrowth * engaged);
            float knobX = Mathf.Clamp(left + fill, left + knobWidth * 0.5f, left + width - knobWidth * 0.5f);
            Color knob = Color.Lerp(KnobColor, AccentAt(new Vector2(knobX, center.y)), HoverLift * engaged);
            Next().ShowQuad(new Vector2(knobX, center.y), new Vector2(knobWidth, knobHeight), InGameMetrics.KnobDepth - lift, knob, knobWidth);
        }

        private void DrawMarks(InGameElement element, float lift)
        {
            if (element.Levels is not { } marks) return;
            float left = element.Center.x - element.Size.x * 0.5f;
            var size = new Vector2(MarkWidth, element.Size.y * MarkHeightRatio);
            for (int i = 0; i < marks.Count && i < MostMarks; i++)
                Next().ShowQuad(new Vector2(left + element.Size.x * marks[i], element.Center.y), size, InGameMetrics.FillDepth + BackdropSink - lift, MarkColor, MarkWidth);
        }

        private void DrawWave(InGameElement element, float lift)
        {
            if (element.Levels is not { Count: > 0 } levels) return;
            Vector2 center = element.Center;
            Vector2 size = element.Size;
            Next().ShowQuad(center, size, InGameMetrics.QuadDepth - lift, FieldColor, InGameTheme.CardRadius);
            float pitch = (size.x - WaveInset * 2f) / levels.Count;
            float width = pitch * WaveBarShare;
            float tallest = size.y - WaveInset * 2f;
            for (int i = 0; i < levels.Count; i++)
            {
                var place = new Vector2(center.x - size.x * 0.5f + WaveInset + pitch * (i + 0.5f), center.y);
                float age = (i + 1f) / levels.Count;
                Next().ShowQuad(place, new Vector2(width, Mathf.Max(width, tallest * levels[i])), InGameMetrics.FillDepth - lift, Color.Lerp(TrackColor, AccentAt(place), 0.25f + 0.75f * age), width);
            }
        }

        private void DrawWheel(InGameElement element, float lift)
        {
            float radius = element.WheelRadius;
            NextImage().Show(model.Wheel.WheelOn(model.SurfaceColor), element.Center, Vector2.one * (radius * 2f), InGameMetrics.QuadDepth - lift);
            Vector2 marker = element.Center + ColorWheel.UpwardOffsetOf(element.Pick.x, element.Pick.y, radius);
            Next().ShowQuad(marker, Vector2.one * MarkerSize, InGameMetrics.KnobDepth - lift, KnobColor);
            Next().ShowQuad(marker, Vector2.one * MarkerCore, InGameMetrics.TextDepth - lift, element.Color);
        }

        private void DrawSwatch(InGameElement element, float lift)
        {
            Next().ShowQuad(element.Center, element.Size, InGameMetrics.QuadDepth - lift, AccentAt(element.Center), InGameTheme.ControlRadius);
            Vector2 inner = element.Size - Vector2.one * (SwatchBorder * 2f);
            Next().ShowQuad(element.Center, inner, InGameMetrics.FillDepth - lift, element.Color, InGameTheme.ControlRadius);
        }

        private void DrawScrollbar(InGameLayout layout)
        {
            float x = layout.TrackX;
            float trackHeight = layout.ViewportHeight;
            Next().ShowQuad(new Vector2(x, layout.BodyBottom + trackHeight * 0.5f), new Vector2(InGameMetrics.ScrollbarWidth, trackHeight), InGameMetrics.QuadDepth, ScrollTrackColor, InGameMetrics.ScrollbarWidth);
            var thumb = new Vector2(x, layout.ThumbCenterY);
            var thumbSize = new Vector2(InGameMetrics.ScrollbarWidth * (1f + ThumbGrowth * scrollGlow), layout.ThumbHeight);
            Next().ShowQuad(thumb, thumbSize, InGameMetrics.FillDepth, Color.Lerp(ThumbColor, AccentAt(thumb), scrollGlow), InGameMetrics.ScrollbarWidth);
        }

        private void DrawReticles(InGamePointer[] pointers, InGamePlane plane)
        {
            foreach (InGamePointer pointer in pointers)
            {
                if (pointer.Plane == plane && pointer.Reach > ReticleThreshold) DrawReticle(pointer.Cursor, pointer.Reach);
            }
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
            if (used == pool.Count) AddVisual();
            InGameVisual next = pool[used++];
            next.BeginFrame(canvas, clip, pose);
            return next;
        }

        private void AddVisual()
        {
            var visual = new InGameVisual(model.Content, NewShape(), model.CreateMaterial(InGameTheme.IdleColor), font);
            model.Register(visual.QuadRenderer);
            model.Register(visual.TextRenderer);
            pool.Add(visual);
        }

        private RoundedMesh NewShape()
        {
            var shape = new RoundedMesh();
            model.Adopt(shape.Mesh);
            return shape;
        }

        private void AddIcon()
        {
            var icon = new InGameIcon(model.Content, model.CreateMaterial(InGameTheme.TextColor));
            model.Register(icon.Renderer);
            icons.Add(icon);
        }

        private InGameIcon NextIcon()
        {
            if (iconsUsed == icons.Count) AddIcon();
            InGameIcon next = icons[iconsUsed++];
            next.BeginFrame(canvas, clip, pose);
            return next;
        }

        public void SetPictureHidden(Texture picture, bool hidden)
        {
            for (int i = 0; i < images.Count; i++) images[i].SetHidden(picture, hidden);
        }

        private InGameImage NextImage()
        {
            if (imagesUsed == images.Count)
            {
                var image = new InGameImage(model, NewShape());
                model.Register(image.Renderer);
                images.Add(image);
            }
            InGameImage next = images[imagesUsed++];
            next.BeginFrame(canvas, clip, pose);
            return next;
        }

        private void SyncFont()
        {
            TMP_FontAsset? current = model.Font;
            if (current == null || current == font) return;
            font = current;
            foreach (InGameVisual visual in pool) visual.SetFont(current);
        }
    }
}
