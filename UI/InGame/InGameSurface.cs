// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.InGame.Interaction;

namespace Zetori.UI.InGame
{
    internal sealed class InGameSurface : IStripSurface
    {
        private const string Caret = "_";
        private const string PreviewHint = "Drag to look around the player. Double-tap to face forward.";
        private const char MaskCharacter = '*';
        private const string EmptyField = "Tap to type";
        private const string StepDown = "-";
        private const string StepUp = "+";
        private const string NoChoiceText = "None";
        private const string LessText = "-";
        private const string MoreText = "+";
        private const string OnText = "On";
        private const string NoPictureText = "No picture of this one";
        private const string OffText = "Off";
        private const float PickerWeight = 6f;
        private const float SwitchWeight = 8f;
        private const float SliderStep = 0.02f;
        private const string BrightnessLabel = "Brightness";
        private const float ColorTolerance = 0.003f;
        private const float StepWeight = 1f;
        private const float TrackWeight = 5f;
        private const float DefaultWeight = 1f;
        private const int NotEditing = -1;
        private const int NoMenu = -1;
        private const string EarlierText = "<";
        private const string LaterText = ">";
        private const float ChannelLabelWeight = 1.4f;

        private enum InteractionType
        {
            Click,
            Hold,
            Focus,
            Slide,
            Pick,
            Drag
        }

        private readonly struct QueuedInteraction
        {
            internal readonly InteractionType Type;
            internal readonly int Index;
            internal readonly InGameElementKind Kind;
            internal readonly string Text;
            internal readonly float Fraction;
            internal readonly Vector2 Point;
            internal readonly bool IsLeft;

            internal QueuedInteraction(InteractionType type, InGameElement element, float fraction, Vector2 point = default, bool isLeft = false)
            {
                Type = type;
                Index = element.Index;
                Kind = element.Kind;
                Text = element.Text;
                Fraction = fraction;
                Point = point;
                IsLeft = isLeft;
            }

            internal bool Targets(InteractionType type, InGameElement element) =>
                Type == type && Index == element.Index && Kind == element.Kind && (!MatchesByText(Kind) || Text == element.Text);

            private static bool MatchesByText(InGameElementKind kind) =>
                kind == InGameElementKind.Toggle || kind == InGameElementKind.Button || kind == InGameElementKind.Card || kind == InGameElementKind.Tile
                || kind == InGameElementKind.Tab || kind == InGameElementKind.Action || kind == InGameElementKind.Fold || kind == InGameElementKind.Player;
        }

        private readonly Action<Action, bool> pressButton;
        private readonly List<InGameElement> elements = new List<InGameElement>();
        private readonly Dictionary<int, (Color Color, Vector3 Hsv)> pickedColors = new Dictionary<int, (Color Color, Vector3 Hsv)>();
        private readonly List<QueuedInteraction> queued = new List<QueuedInteraction>();
        private readonly List<QueuedInteraction> pending = new List<QueuedInteraction>();
        private readonly Dictionary<int, HashSet<string>> foldsByPage = new Dictionary<int, HashSet<string>>();
        private HashSet<string> folds = new HashSet<string>(StringComparer.Ordinal);
        private readonly PendingConfirmation confirmation = new PendingConfirmation();
        private readonly Action acceptConfirmation;
        private readonly Action cancelConfirmation;
        private InGameRegion region;
        private int nextGroup;
        private int rowDepth;
        private Action? endRow;
        private int rowGroup;
        private int controlStart;
        private float nextWeight = DefaultWeight;
        private bool editedThisFrame;
        private bool dismissMenu;
        private bool menuChosen;
        private object? spotted;
        private SwipeStrip? strip;
        private readonly List<SwipeStrip> strips = new List<SwipeStrip>();
        private string editText = string.Empty;
        private int editMaxLength;

        public InGameSurface(Action<Action, bool> pressButton)
        {
            this.pressButton = pressButton;
            acceptConfirmation = confirmation.Accept;
            cancelConfirmation = confirmation.Cancel;
        }

        public InGameFrame Frame { get; private set; }
        public bool HasSide { get; private set; }
        public float SideWidth { get; private set; }
        public int Count { get; private set; }
        public int EditingIndex { get; private set; } = NotEditing;
        public bool Editing => EditingIndex != NotEditing;
        public int MenuAnchor { get; private set; } = NoMenu;
        public int MenuFirst { get; private set; }
        public int MenuEnd { get; private set; }
        public bool HasMenu => MenuAnchor != NoMenu;
        public bool Confirming => confirmation.Current != null;
        public bool DrewConfirmation { get; private set; }

        public int Pointed { get; set; } = InGamePointer.Nothing;
        public object? Spotlight { get; private set; }
        public IReadOnlyList<SwipeStrip> Strips => strips;

        public InGameElement this[int index] => elements[index];

        private float RegionWidth => region switch
        {
            InGameRegion.Body => HasSide ? Frame.BodyContentWidth - SideWidth - InGameMetrics.SideGap : Frame.BodyContentWidth,
            InGameRegion.Side => SideWidth,
            InGameRegion.Keyboard => InGameMetrics.Right - InGameMetrics.Left,
            _ => Frame.Right - Frame.Left
        };

        public void Begin(InGameFrame frame)
        {
            Frame = frame;
            HasSide = false;
            DrewConfirmation = false;
            SideWidth = InGameMetrics.SideWidth;
            Count = 0;
            controlStart = 0;
            nextGroup = 0;
            rowDepth = 0;
            nextWeight = DefaultWeight;
            region = InGameRegion.Body;
            editedThisFrame = false;
            spotted = null;
            strip = null;
            strips.Clear();
            pending.Clear();
            pending.AddRange(queued);
            queued.Clear();
            dismissMenu = HasMenu && PendingOutsideMenu();
            MenuAnchor = NoMenu;
            MenuFirst = 0;
            MenuEnd = 0;
        }

        public void End()
        {
            if (Editing && !editedThisFrame) StopEditing();
            if (Pointed != InGamePointer.Nothing) Spotlight = spotted;
        }

        public void EnterRegion(InGameRegion value)
        {
            region = value;
            rowDepth = 0;
        }

        public void EnterSide(float width)
        {
            SideWidth = width;
            EnterRegion(InGameRegion.Side);
        }

        public void Weighted(float weight) => nextWeight = weight;

        public void ShowFoldsFor(int page)
        {
            if (!foldsByPage.TryGetValue(page, out HashSet<string> shown)) foldsByPage[page] = shown = new HashSet<string>(StringComparer.Ordinal);
            folds = shown;
        }

        public void Spacer() => Add(InGameElementKind.Spacer, string.Empty, 0f, false);

        public InGameElement Reserve(float height) => Add(InGameElementKind.Spacer, string.Empty, height, false);

        public void Spot(int first, object subject)
        {
            if (Pointed >= first && Pointed < Count) spotted = subject;
        }

        public void ForgetSpotlight()
        {
            Spotlight = null;
            Pointed = InGamePointer.Nothing;
        }

        public void BeginStrip(SwipeStrip shown)
        {
            strip = shown;
            strips.Add(shown);
            shown.Begin();
            if (rowDepth++ == 0) rowGroup = nextGroup++;
        }

        public void EndStrip()
        {
            strip = null;
            rowDepth--;
        }

        public void StripScroller(SwipeStrip scrolled)
        {
            int start = Count;
            using (Row())
            {
                if (Stepped(EarlierText, scrolled.Scrollable)) scrolled.Page(-1);
                nextWeight = TrackWeight;
                InGameElement track = Add(InGameElementKind.Slider, string.Empty, InGameMetrics.SliderHeight, scrolled.Scrollable);
                if (scrolled.Scrollable && Take(InteractionType.Slide, track, out float fraction)) scrolled.Seek(fraction);
                track.Fraction = scrolled.Fraction;
                if (Stepped(LaterText, scrolled.Scrollable)) scrolled.Page(1);
            }
            controlStart = start;
        }

        public int Channel(string label, int value, int maximum, Color tint)
        {
            int start = Count;
            using (Row())
            {
                nextWeight = ChannelLabelWeight;
                Add(InGameElementKind.Label, label, InGameMetrics.SliderHeight, false);
                if (Stepped(StepDown, value > 0)) value--;
                nextWeight = TrackWeight;
                InGameElement track = Add(InGameElementKind.Slider, string.Empty, InGameMetrics.SliderHeight, true);
                if (Take(InteractionType.Slide, track, out float fraction)) value = Mathf.RoundToInt(fraction * maximum);
                if (Stepped(StepUp, value < maximum)) value++;
                value = Mathf.Clamp(value, 0, maximum);
                track.Fraction = value / (float)maximum;
                track.Color = tint;
                track.Tinted = true;
            }
            controlStart = start;
            return value;
        }

        public void Title(string text, Color color) => Add(InGameElementKind.Title, text, InGameMetrics.TitleHeight, false).Color = color;

        public Vector2 Preview(Texture texture, float height, Vector2 orbit)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Preview, string.Empty, height, true);
            element.Texture = texture;
            element.Hint = PreviewHint;
            if (Take(InteractionType.Click, element, out _)) orbit = Vector2.zero;
            while (TakeInteraction(InteractionType.Drag, element, out QueuedInteraction drag)) orbit = PreviewOrbit.Drag(orbit, drag.Point.x, drag.Point.y);
            return orbit;
        }

        public void Block(string text, float height) => Add(InGameElementKind.Block, text, height, false);

        public void Caption(string text, int minimumLines) =>
            Add(InGameElementKind.Label, text, Mathf.Max(InGameMetrics.BlockHeight(minimumLines), InGameMetrics.LabelHeight(text, RegionWidth)), false);

        public void Brand(string name, string detail, int icon) => Decorate(Add(InGameElementKind.Brand, name, InGameMetrics.BrandHeight, false), detail, icon);

        public void Card(string title, string detail, int icon, Action onClick, bool marked, Thumbnail? picture = null, Color? tint = null)
        {
            InGameElement element = Launcher(InGameElementKind.Card, title, InGameMetrics.CardHeight, onClick);
            element.Thumbnail = picture;
            element.Color = tint ?? Color.white;
            element.Tinted = element.Color != Color.white;
            element.Marked = marked;
            Decorate(element, detail, icon);
        }

        public void Tab(string title, int icon, bool selected, bool marked, Action onClick)
        {
            InGameElement element = Launcher(InGameElementKind.Tab, title, InGameMetrics.RailTabHeight, onClick);
            element.Active = selected;
            element.Marked = marked;
            element.Icon = icon;
        }

        public void Tab(string title, int icon, bool selected, Action onClick) => Tab(title, icon, selected, false, onClick);

        public void Hero(string title, string detail, int icon, Thumbnail? picture, Color tint, Texture? badge = null)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Hero, title, InGameMetrics.HeroHeight, false);
            element.Thumbnail = picture;
            element.Color = tint;
            element.Badge = badge;
            element.Tinted = tint != Color.white;
            Decorate(element, detail, icon);
        }

        public void Photo(Thumbnail? picture, float aspect, string waiting = "")
        {
            InGameElement element = Add(InGameElementKind.Preview, picture == null ? NoPictureText : waiting, RegionWidth / aspect, false);
            element.Thumbnail = picture;
            element.Fills = true;
        }

        public void Reading(string label, string value) => Add(InGameElementKind.Reading, label, InGameMetrics.ReadingHeight, false).Detail = value;

        public void Wave(IReadOnlyList<float> levels) => Add(InGameElementKind.Wave, string.Empty, InGameMetrics.WaveHeight, false).Levels = levels;

        public bool Timeline(float fraction, IReadOnlyList<float> marks, out float moved)
        {
            controlStart = Count;
            InGameElement track = Add(InGameElementKind.Slider, string.Empty, InGameMetrics.SliderHeight, true);
            track.Fraction = Mathf.Clamp01(fraction);
            track.Levels = marks;
            if (!Take(InteractionType.Slide, track, out moved)) return false;
            track.Fraction = moved;
            return true;
        }

        public void Stat(string value, string label, int icon, float fraction = -1f, Color? tint = null)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Stat, value, InGameMetrics.StatHeight, false);
            element.Fraction = fraction;
            element.Tinted = tint.HasValue;
            element.Color = tint ?? Color.white;
            Decorate(element, label, icon);
        }

        public void Action(string label, int icon, Action onClick, bool active = false, bool enabled = true)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Action, label, InGameMetrics.ActionHeight, enabled);
            element.Active = active;
            element.Icon = icon;
            if (enabled && TakeInteraction(InteractionType.Click, element, out QueuedInteraction click)) pressButton(onClick, click.IsLeft);
        }

        public void Player(string name, string detail, Texture? fur, Color tint, Texture? badge, float loudness, bool tagged, bool small, Action open)
        {
            InGameElement element = Launcher(InGameElementKind.Player, name, small ? InGameMetrics.SmallPlayerHeight : InGameMetrics.PlayerHeight, open);
            element.Detail = detail;
            element.Texture = fur;
            element.Color = tint;
            element.Badge = badge;
            element.Fraction = loudness;
            element.Marked = tagged;
        }

        public void Tile(string name, bool selected, Thumbnail thumbnail, Action select, bool enabled, bool fills)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Tile, name, InGameMetrics.TileHeight, enabled);
            element.Fills = fills;
            element.Thumbnail = thumbnail;
            element.Active = selected;
            if (enabled && Take(InteractionType.Click, element, out _)) select();
        }

        public void Tile(string name, bool selected, Thumbnail thumbnail, Action select, bool enabled) =>
            Tile(name, selected, thumbnail, select, enabled, false);

        public void ResetInteraction()
        {
            queued.Clear();
            pending.Clear();
            confirmation.Cancel();
            StopEditing();
        }

        public void Confirm(Confirmation asked)
        {
            StopEditing();
            confirmation.Ask(asked);
        }

        public void DrawConfirmation()
        {
            if (confirmation.Current is not { } asked) return;
            DrewConfirmation = true;
            Title(asked.Title, Color.white);
            Label(asked.Message);
            using (Row())
            {
                Button(Confirmation.AcceptLabel, acceptConfirmation);
                Button(Confirmation.CancelLabel, cancelConfirmation);
            }
        }

        public void QueueClick(InGameElement element, bool isLeft) => queued.Add(new QueuedInteraction(InteractionType.Click, element, 0f, isLeft: isLeft));

        public void QueueHold(InGameElement element) => queued.Add(new QueuedInteraction(InteractionType.Hold, element, 0f));

        public void QueueFocus(InGameElement element) => queued.Add(new QueuedInteraction(InteractionType.Focus, element, 0f));

        public void QueueSlide(InGameElement element, float fraction) => queued.Add(new QueuedInteraction(InteractionType.Slide, element, fraction));

        public void QueuePick(InGameElement element, Vector2 hueSaturation) => queued.Add(new QueuedInteraction(InteractionType.Pick, element, 0f, hueSaturation));

        public void QueueDrag(InGameElement element, Vector2 fraction) => queued.Add(new QueuedInteraction(InteractionType.Drag, element, 0f, fraction));

        public void Type(char character)
        {
            if (Editing && editText.Length < editMaxLength) editText += character;
        }

        public void Backspace()
        {
            if (Editing && editText.Length > 0) editText = editText.Substring(0, editText.Length - 1);
        }

        public void ClearText()
        {
            if (Editing) editText = string.Empty;
        }

        public void StopEditing() => EditingIndex = NotEditing;

        public void Label(string text)
        {
            controlStart = Count;
            Add(InGameElementKind.Label, text, InGameMetrics.LabelHeight(text, RegionWidth), false);
        }

        public void Button(string text, Action? onClick, bool interactable = true) => Press(text, onClick, null, interactable);

        public void Button(string text, Action? onClick, Action onRightClick, bool interactable = true) => Press(text, onClick, onRightClick, interactable);

        public bool Dropdown(string text, bool open, Action drawOptions, bool interactable = true)
        {
            controlStart = Count;
            InGameElement anchor = Add(InGameElementKind.Button, text, InGameMetrics.ButtonHeight, interactable);
            if (!interactable) return false;
            if (Take(InteractionType.Click, anchor, out _)) open = !open;
            else if (dismissMenu) open = false;
            if (!open || HasMenu) return false;
            anchor.Active = true;
            return DrawMenu(anchor.Index, drawOptions);
        }

        public bool Toggle(string label, bool value, string on = "On", string off = "Off", bool interactable = true)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Toggle, label, InGameMetrics.ButtonHeight, interactable);
            element.Active = value;
            element.Detail = StateText(value, on, off);
            return interactable && Take(InteractionType.Click, element, out _) ? !value : value;
        }

        private static string StateText(bool value, string on, string off)
        {
            string state = value ? on : off;
            return state is OnText or OffText ? string.Empty : state;
        }

        private void FlipFold(string title)
        {
            if (!folds.Add(title)) folds.Remove(title);
        }

        public bool Fold(string title)
        {
            controlStart = Count;
            bool open = folds.Contains(title);
            InGameElement element = Add(InGameElementKind.Fold, title, InGameMetrics.ButtonHeight, true);
            element.Active = open;
            if (Take(InteractionType.Click, element, out _))
            {
                FlipFold(title);
                open = !open;
            }
            return open;
        }

        public bool FoldToggle(string label, bool value, out bool open, bool interactable = true)
        {
            controlStart = Count;
            open = folds.Contains(label);
            using (Row())
            {
                nextWeight = SwitchWeight;
                InGameElement toggle = Add(InGameElementKind.Toggle, label, InGameMetrics.ButtonHeight, interactable);
                toggle.Active = value;
                if (interactable && Take(InteractionType.Click, toggle, out _)) value = !value;
                InGameElement chevron = Add(InGameElementKind.Button, open ? LessText : MoreText, InGameMetrics.ButtonHeight, true);
                chevron.Active = open;
                if (Take(InteractionType.Click, chevron, out _))
                {
                    FlipFold(label);
                    open = !open;
                }
            }
            return value;
        }

        public void Indented(Action draw) => draw();

        public int Choice(string label, int selected, IReadOnlyList<string> options, bool interactable = true)
        {
            int start = Count;
            int count = options.Count;
            bool steppable = interactable && count > 0;
            int result = selected;
            using (Row())
            {
                if (Clicked(EarlierText, steppable)) result = Wrapped(selected, -1, count);
                nextWeight = PickerWeight;
                InGameElement picker = Add(InGameElementKind.Picker, selected >= 0 && selected < count ? options[selected] : NoChoiceText, InGameMetrics.PickerHeight, steppable);
                picker.Detail = label;
                picker.Step = selected;
                picker.Steps = count;
                if (steppable && Take(InteractionType.Click, picker, out _)) result = Wrapped(selected, 1, count);
                if (Clicked(LaterText, steppable)) result = Wrapped(selected, 1, count);
            }
            controlStart = start;
            return result;
        }

        private bool Clicked(string text, bool interactable)
        {
            InGameElement element = Add(InGameElementKind.Button, text, InGameMetrics.PickerHeight, interactable);
            return interactable && Take(InteractionType.Click, element, out _);
        }

        private static int Wrapped(int selected, int step, int count) => (Mathf.Clamp(selected, 0, count - 1) + step + count) % count;

        public float Slider(string label, float value, float min, float max, string format = "F2", string unit = "", float step = 0f, bool interactable = true)
        {
            int start = Count;
            Add(InGameElementKind.Reading, label, InGameMetrics.ReadingHeight, false).Detail = DisplayFormat.Number(value, format) + unit;
            float increment = Mathf.Max(step, (max - min) * SliderStep);
            using (Row())
            {
                if (Stepped(StepDown, interactable)) value -= increment;
                nextWeight = TrackWeight;
                InGameElement track = Add(InGameElementKind.Slider, label, InGameMetrics.SliderHeight, interactable);
                if (interactable && Take(InteractionType.Slide, track, out float fraction)) value = Mathf.Lerp(min, max, fraction);
                if (Stepped(StepUp, interactable)) value += increment;
                value = Mathf.Clamp(value, min, max);
                track.Fraction = Mathf.InverseLerp(min, max, value);
            }
            controlStart = start;
            return value;
        }

        public void ProgressBar(float fraction)
        {
            controlStart = Count;
            Add(InGameElementKind.Progress, string.Empty, InGameMetrics.SliderHeight, false).Fraction = Mathf.Clamp01(fraction);
        }

        public string TextField(string text, int maxLength, Func<string, string>? normalize = null) => Field(text, maxLength, normalize, false);

        public string MaskedField(string text, int maxLength, Func<string, string>? normalize = null) => Field(text, maxLength, normalize, true);

        public void FinishTyping() => StopEditing();

        private string Field(string text, int maxLength, Func<string, string>? normalize, bool masked)
        {
            string current = text ?? string.Empty;
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Field, current, InGameMetrics.ButtonHeight, true);
            if (Take(InteractionType.Focus, element, out _)) StartEditing(element.Index, current);
            if (EditingIndex != element.Index)
            {
                element.Text = current.Length > 0 ? Shown(current, masked) : EmptyField;
                return current;
            }
            editedThisFrame = true;
            editMaxLength = maxLength;
            editText = Normalize(editText, maxLength, normalize);
            element.Active = true;
            element.Text = Shown(editText, masked) + Caret;
            return editText;
        }

        private static string Shown(string text, bool masked) => masked ? new string(MaskCharacter, text.Length) : text;

        public void ColorSwatch(Color color)
        {
            controlStart = Count;
            Add(InGameElementKind.Swatch, string.Empty, InGameMetrics.SwatchHeight, false).Color = color;
        }

        public Color ColorPicker(Color color)
        {
            int start = Count;
            Vector3 hsv = RememberedHsv(start, color);
            InGameElement wheel = Add(InGameElementKind.Wheel, string.Empty, InGameMetrics.WheelHeight, true);
            bool changed = false;
            if (TakeInteraction(InteractionType.Pick, wheel, out QueuedInteraction pick))
            {
                hsv.x = pick.Point.x;
                hsv.y = pick.Point.y;
                changed = true;
            }
            wheel.Pick = new Vector2(hsv.x, hsv.y);
            wheel.Color = Color.HSVToRGB(hsv.x, hsv.y, 1f);
            float brightness = Slider(BrightnessLabel, hsv.z, 0f, 1f, "P0");
            if (brightness != hsv.z)
            {
                hsv.z = brightness;
                changed = true;
            }
            Color picked = changed ? Color.HSVToRGB(hsv.x, hsv.y, hsv.z) : color;
            ColorSwatch(picked);
            pickedColors[start] = (picked, hsv);
            controlStart = start;
            return picked;
        }

        private Vector3 RememberedHsv(int index, Color color)
        {
            if (pickedColors.TryGetValue(index, out (Color Color, Vector3 Hsv) remembered) && SameColor(remembered.Color, color)) return remembered.Hsv;
            Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);
            return new Vector3(hue, saturation, brightness);
        }

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) <= ColorTolerance && Mathf.Abs(a.g - b.g) <= ColorTolerance && Mathf.Abs(a.b - b.b) <= ColorTolerance;

        public PanelRow Row()
        {
            if (rowDepth++ == 0) rowGroup = nextGroup++;
            return new PanelRow(endRow ??= EndRow);
        }

        public Vector2 ScrollArea(Vector2 scroll, float maximumHeight, int buttonRows, Action draw)
        {
            draw();
            return scroll;
        }

        public void Hint(string text)
        {
            for (int i = controlStart; i < Count; i++) elements[i].Hint = text;
        }

        private InGameElement Press(string text, Action? onClick, Action? onHold, bool interactable)
        {
            controlStart = Count;
            InGameElement element = Add(InGameElementKind.Button, text, InGameMetrics.ButtonHeight, interactable);
            element.HasAlternate = onHold != null;
            if (!interactable) return element;
            if (onHold != null && Take(InteractionType.Hold, element, out _)) onHold();
            else if (TakeInteraction(InteractionType.Click, element, out QueuedInteraction click) && onClick != null) pressButton(onClick, click.IsLeft);
            return element;
        }

        private InGameElement Launcher(InGameElementKind kind, string text, float height, Action onClick)
        {
            controlStart = Count;
            InGameElement element = Add(kind, text, height, true);
            if (Take(InteractionType.Click, element, out _)) onClick();
            return element;
        }

        private static void Decorate(InGameElement element, string detail, int icon)
        {
            element.Detail = detail;
            element.Icon = icon;
        }

        private bool DrawMenu(int anchor, Action drawOptions)
        {
            InGameRegion outerRegion = region;
            int outerDepth = rowDepth;
            int outerGroup = rowGroup;
            region = InGameRegion.Menu;
            rowDepth = 0;
            menuChosen = false;
            MenuAnchor = anchor;
            MenuFirst = Count;
            try { drawOptions(); }
            finally
            {
                MenuEnd = Count;
                if (menuChosen) MenuAnchor = NoMenu;
                region = outerRegion;
                rowDepth = outerDepth;
                rowGroup = outerGroup;
            }
            return !menuChosen;
        }

        private bool PendingOutsideMenu()
        {
            foreach (QueuedInteraction interaction in pending)
                if (interaction.Index != MenuAnchor && (interaction.Index < MenuFirst || interaction.Index >= MenuEnd)) return true;
            return false;
        }

        private bool Stepped(string text, bool interactable)
        {
            nextWeight = StepWeight;
            InGameElement element = Add(InGameElementKind.Button, text, InGameMetrics.SliderHeight, interactable);
            return interactable && Take(InteractionType.Click, element, out _);
        }

        private void StartEditing(int index, string text)
        {
            EditingIndex = index;
            editText = text;
            editMaxLength = int.MaxValue;
        }

        private static string Normalize(string text, int maxLength, Func<string, string>? normalize)
        {
            string limited = text.Length > maxLength ? text.Substring(0, maxLength) : text;
            return normalize != null ? normalize(limited) : limited;
        }

        private bool Take(InteractionType type, InGameElement element, out float fraction)
        {
            bool taken = TakeInteraction(type, element, out QueuedInteraction interaction);
            fraction = taken ? interaction.Fraction : 0f;
            return taken;
        }

        private bool TakeInteraction(InteractionType type, InGameElement element, out QueuedInteraction taken)
        {
            for (int i = 0; i < pending.Count; i++)
            {
                QueuedInteraction interaction = pending[i];
                if (!interaction.Targets(type, element)) continue;
                taken = interaction;
                pending.RemoveAt(i);
                if (element.Region == InGameRegion.Menu) menuChosen = true;
                return true;
            }
            taken = default;
            return false;
        }

        private void EndRow() => rowDepth--;

        private InGameElement Add(InGameElementKind kind, string text, float height, bool interactable)
        {
            if (Count == elements.Count) elements.Add(new InGameElement());
            InGameElement element = elements[Count];
            int group = rowDepth > 0 ? rowGroup : nextGroup++;
            element.Reset(Count, kind, region, group, nextWeight, height, text, interactable);
            if (region == InGameRegion.Side) HasSide = true;
            if (strip != null)
            {
                element.Strip = strip;
                element.StripSlot = strip.Take();
            }
            nextWeight = DefaultWeight;
            Count++;
            return element;
        }
    }
}
