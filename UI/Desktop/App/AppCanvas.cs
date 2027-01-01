// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Desktop.Workspace.Navigation;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppCanvas
    {
        internal const float Bleed = 8;
        internal const float LinkHeight = 34;
        internal static readonly Color WarningInk = new Color(1f, 0.56f, 0.26f), WarningText = new Color(0.11f, 0.05f, 0.01f);
        private const int MostPercent = 400;
        private static readonly string?[] percents = new string?[MostPercent + 1];
        private const float VoiceRing = 3, LogoSize = 15, LogoGap = 7, WidestLogo = 1.5f;
        private const float ButtonRoom = 30, LeastButton = 84;
        private const float HeadingHeight = 36, HeadingDrop = 10;
        private const float PhotoLight = 0.94f;
        private const float HoverWash = 0.07f;
        private const float TwoColumns = 800;
        private const float ColumnGap = 32, ChipRoom = 26, ChipGap = 6;
        private readonly List<Rect> chips = new List<Rect>();
        private const string ItemGroup = "items";
        internal const float PlateCorner = 8;
        private const float ThirdHeight = 64, ThirdInset = 12, ThirdPadding = 15, ThirdTint = 0.5f;
        private const int ThirdGrowth = 11;
        private static readonly Color PlateShade = new Color(0.03f, 0.032f, 0.047f, 0.74f);

        internal WindowSurface Window { get; private set; } = null!;

        internal Theme Theme { get; private set; } = null!;

        internal float ViewHeight { get; set; }

        internal bool Painting => Event.current.type == EventType.Repaint;

        internal float Width => Window.Room;

        internal float Line => Window.RowHeight;

        internal float Corner => Mathf.Min(Theme.CornerRadius, 10);

        internal AppCanvas On(WindowSurface window)
        {
            Window = window;
            Theme = window.CurrentTheme;
            return this;
        }

        internal Rect Take(float height) => Window.Reserve(height);

        internal void Space(float height) => GUILayout.Space(height);

        internal static string Percent(float share)
        {
            int whole = Mathf.Clamp(Mathf.RoundToInt(share * 100), 0, MostPercent);
            return percents[whole] ??= whole + "%";
        }

        internal float Badge(Rect area, string text, bool right = false)
        {
            float wide = Window.MeasureRow(text) + 14, x = right ? area.xMax - wide : area.x;
            var pill = new Rect(x, area.center.y - 9, wide, 18);
            if (Painting) Window.Ring(pill, WarningInk, pill.height, pill.height / 2);
            Centred(pill, text, growth: -1, ink: WarningText);
            return wide;
        }

        internal void Title(string text, int growth = 4) => Window.Text(Take(26), text, bold: true, growth: growth);

        internal void Note(string text, float opacity = 0.65f) => Window.About(text, opacity);

        internal bool Heading(string text, string? action = null)
        {
            Rect area = Take(HeadingHeight);
            var line = new Rect(area.x, area.y + HeadingDrop, area.width, area.height - HeadingDrop);
            Window.Text(line, text, bold: true, growth: 1);
            if (action == null) return false;
            float width = Window.Measure(action) + 20;
            return Window.QuietButton(new Rect(area.xMax - width + Bleed, line.y, width, line.height), action);
        }

        internal float ButtonWidth(string caption) => Mathf.Max(LeastButton, Window.Measure(caption) + ButtonRoom);

        internal bool Button(Rect area, string caption, bool primary = false, bool enabled = true) =>
            primary ? Window.PrimaryButton(area, caption, enabled) : Window.PlainButton(area, caption, enabled);

        internal bool ButtonFromRight(ref Rect line, string caption, bool primary = false, bool enabled = true)
        {
            float width = ButtonWidth(caption);
            var area = new Rect(line.xMax - width, line.y, width, line.height);
            line.width -= width + 8;
            return Button(area, caption, primary, enabled);
        }

        internal void Mark(string group, MarkStyle style = MarkStyle.Plate, float radius = 0) => Window.PaintMark(group, style, radius);

        internal bool Item(float height, string id, out Rect inner, bool chosen = false, string? group = null, float apart = 0)
        {
            inner = Window.Glide(Take(height), group ?? ItemGroup, id);
            var area = new Rect(inner.x - Bleed, inner.y, inner.width + Bleed * 2, inner.height);
            bool clicked = Window.Pressed(new Rect(area.x, area.y, area.width - apart, area.height), ControlRole.Option);
            if (!Painting) return clicked;
            if (chosen && group != null) Window.AimMark(group, id.GetHashCode(), area);
            Window.Painter.DrawWash(area, HoverWash * Window.Lit(area));
            if (chosen && group == null) Window.Painter.DrawSelection(area);
            return clicked;
        }

        internal void Text(Rect area, string text, bool bold = false, float opacity = 1, int growth = 0, Color? ink = null, bool right = false) =>
            Window.Text(area, text, bold, opacity, growth, ink, right);

        internal void Pair(Rect area, string title, string about)
        {
            const float line = 17;
            float top = area.center.y - line;
            Text(new Rect(area.x, top, area.width, line), title);
            Text(new Rect(area.x, top + line, area.width, line), Window.Shortened(about, area.width), opacity: 0.6f, growth: -1);
        }

        internal void Centred(Rect area, string text, bool bold = false, int growth = 0, float opacity = 1, Color? ink = null) => Window.Middle(area, text, bold, growth, opacity, ink);

        internal void Icon(Rect area, IconGraphic? icon, Color color)
        {
            if (icon != null && Painting) Window.Icon(WindowIcons.Register(icon), area, color);
        }

        internal void Photo(Rect area, Thumbnail thumbnail, bool lit = false, float? radius = null) =>
            Window.Photo(area, Painting && thumbnail(out Texture picture, out _, out _) ? picture : null, radius ?? Corner, lit ? 1.08f : PhotoLight);

        internal void Face(Rect area, AppPlayer player)
        {
            Window.Dot(area, player.Color, player.Fur);
            float loud = player.Loudness;
            if (loud > 0.04f && Painting) DrawVoice(Window.Around(area, VoiceRing), loud);
        }

        internal float Name(Rect area, AppPlayer player, string name, float opacity = 1)
        {
            float logo = LogoWidth(player.Logo, LogoSize), room = logo > 0 ? area.width - logo - LogoGap : area.width, wide = Window.MeasureRow(name);
            if (wide > room)
            {
                name = Window.ShortenedRow(name, room);
                wide = Mathf.Min(Window.MeasureRow(name), room);
            }
            Text(new Rect(area.x, area.y, wide + 4, area.height), name, opacity: opacity);
            float end = area.x + wide;
            if (player.Logo == null) return end;
            Logo(new Rect(end + LogoGap, area.center.y - LogoSize / 2, logo, LogoSize), player.Logo);
            return end + LogoGap + logo;
        }

        internal void BigName(Rect area, AppPlayer player, int growth)
        {
            Centred(area, player.Name, bold: true, growth: growth);
            if (player.Logo == null) return;
            const float size = LogoSize + 4;
            float half = Window.MeasureBold(player.Name, growth) / 2, wide = LogoWidth(player.Logo, size);
            Logo(new Rect(Mathf.Min(area.center.x + half + LogoGap + 1, area.xMax - wide), area.center.y - size / 2, wide, size), player.Logo);
        }

        private static float LogoWidth(Texture? logo, float size) => logo == null ? 0 : Mathf.Min(size * WidestLogo, size * logo.width / Mathf.Max(1, logo.height));

        private void Logo(Rect area, Texture logo)
        {
            if (Painting) Window.Cutout(area, logo, new Rect(0, 0, 1, 1), logo.width / (float)Mathf.Max(1, logo.height));
        }

        internal void Stat(Rect area, AppStat stat, int growth = 3)
        {
            if (!Painting) return;
            Window.Painter.DrawTile(area, 0);
            Text(new Rect(area.x + 10, area.y + 7, area.width - 12, 22), stat.Value, bold: true, growth: growth);
            Text(new Rect(area.x + 10, area.y + 28, area.width - 12, 16), stat.Name, opacity: 0.55f, growth: -2);
            if (stat.Share != null) Window.Painter.DrawTrack(new Rect(area.x + 10, area.yMax - 9, area.width - 20, 3), stat.Level, Theme.Accent);
        }

        internal bool LinkTile(Rect area, IconGraphic? icon, string title, string tip, bool here = false, bool available = true)
        {
            bool enabled = GUI.enabled;
            GUI.enabled &= available;
            bool clicked = Window.Pressed(area);
            if (Painting)
            {
                Window.Painter.DrawWash(area, here ? 0.14f : 0.045f + 0.06f * Window.Lit(area));
                Icon(new Rect(area.x + 10, area.center.y - 7, 14, 14), icon, here ? Theme.Accent : Theme.Text);
                Window.Fitted(new Rect(area.x + 32, area.y, area.width - 36, area.height), title, here ? 1 : 0.8f);
                if (Window.Over(area)) Window.Tip = tip;
            }
            GUI.enabled = enabled;
            return clicked;
        }

        internal void PlaceTile(Rect area, int place)
        {
            if (LinkTile(area, AppPlaces.Icon(place), AppPlaces.Title(place), AppPlaces.About(place), available: AppPlaces.Ready(place))) AppPlaces.Go(place);
        }

        private void DrawVoice(Rect ring, float loud) => Window.Ring(ring, WindowSkin.WithAlpha(Theme.Accent, loud), Window.WholePixels(2), ring.width / 2);

        internal Rect LowerThird(Rect picture, string title, string about)
        {
            float wide = Mathf.Max(Window.MeasureBold(title, ThirdGrowth), Window.MeasureRow(about)) + ThirdPadding * 2 + 6;
            return new Rect(picture.x + ThirdInset, picture.yMax - ThirdInset - ThirdHeight, Mathf.Min(wide, picture.width - ThirdInset * 2), ThirdHeight);
        }

        internal void DrawLowerThird(Rect area, string title, string about, Color tint, float level, Color? ink = null)
        {
            if (!Painting || level <= 0) return;
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, level);
            Plate(area);
            Window.Tint(area, WindowSkin.WithAlpha(tint, ThirdTint), PlateCorner);
            float room = area.width - ThirdPadding * 2 + 6;
            Text(new Rect(area.x + ThirdPadding, area.y + 8, room, 30), title, bold: true, growth: ThirdGrowth, ink: Color.white);
            Text(new Rect(area.x + ThirdPadding, area.y + 37, room, 18), about, opacity: 0.85f, ink: ink ?? Color.white);
            GUI.color = outer;
        }

        internal void Plate(Rect area)
        {
            if (Painting) Window.Ring(area, PlateShade, area.height, PlateCorner);
        }

        internal bool PictureCard(Rect area, Texture? picture, string about, string title)
        {
            bool clicked = Window.Pressed(area);
            if (!Painting) return clicked;
            Window.Photo(area, picture, Corner, Mathf.Lerp(PhotoLight, 1.08f, Window.Lit(area)));
            Window.Shade(area, Corner);
            Text(new Rect(area.x + 14, area.yMax - 48, area.width - 22, 16), about, opacity: 0.75f, growth: -1, ink: Color.white);
            Text(new Rect(area.x + 14, area.yMax - 31, area.width - 22, 20), Window.ShortenedRow(title, area.width - 28, 2, true), bold: true, growth: 2, ink: Color.white);
            return clicked;
        }

        internal bool IconButton(Rect area, IconGraphic icon, string tip)
        {
            bool clicked = Window.Pressed(area);
            if (!Painting) return clicked;
            float level = Window.Lit(area);
            Window.Painter.DrawWash(area, 0.09f * level);
            Icon(new Rect(area.center.x - 7, area.center.y - 7, 14, 14), icon, WindowSkin.WithAlpha(Theme.Text, Mathf.Lerp(0.7f, 1, level)));
            if (Window.Over(area)) Window.Tip = tip;
            return clicked;
        }

        internal bool PhotoTile(Rect area, Thumbnail thumbnail, string title, string about, bool chosen, string group)
        {
            var picture = new Rect(area.x + 3, area.y + 3, area.width - 6, area.height - 6 - (about.Length > 0 ? 40 : 24));
            bool clicked = Window.Pressed(area, ControlRole.Option);
            if (!Painting) return clicked;
            Photo(picture, thumbnail, Window.Lit(area) > 0.2f);
            if (chosen) Window.AimMark(group, title.GetHashCode(), Window.Around(picture, 3));
            Text(new Rect(picture.x + 1, picture.yMax + 6, picture.width, 18), title);
            if (about.Length > 0) Text(new Rect(picture.x + 1, picture.yMax + 23, picture.width, 16), Window.Shortened(about, picture.width), opacity: 0.55f, growth: -2);
            return clicked;
        }

        internal float TileRing => Corner + 3;

        internal int Chips(string group, IReadOnlyList<string> names, int chosen) => Chips(group, names, chosen, out _);

        internal int Chips(string group, IReadOnlyList<string> names, int chosen, out int pointed)
        {
            pointed = -1;
            float room = Width, x = 0;
            int rows = 1;
            chips.Clear();
            for (int i = 0; i < names.Count; i++)
            {
                float width = Window.Measure(names[i]) + ChipRoom;
                if (x > 0 && x + width > room)
                {
                    x = 0;
                    rows++;
                }
                chips.Add(new Rect(x, (rows - 1) * (Line + ChipGap), width, Line));
                x += width + ChipGap;
            }
            Rect block = Take(rows * (Line + ChipGap));
            if (chosen >= 0) Window.AimMark(group, chosen, On(block, chips[chosen]));
            Mark(group);
            int picked = chosen;
            for (int i = 0; i < names.Count; i++)
            {
                if (Window.Over(On(block, chips[i]))) pointed = i;
                if (Window.ChipButton(On(block, chips[i]), names[i], i == chosen)) picked = i;
            }
            return picked;
        }

        private static Rect On(Rect block, Rect chip) => new Rect(block.x + chip.x, block.y + chip.y, chip.width, chip.height);

        internal void Switch(AppTurn turn, int wanted, Action<int> draw)
        {
            bool still = Theme.ReducedMotion;
            if (Event.current.type == EventType.Layout) turn.Turn(wanted, still);
            Color outer = GUI.color;
            GUI.color = outer * new Color(1, 1, 1, turn.Alpha);
            draw(turn.Shown);
            Window.EndFade();
            GUI.color = outer;
            if (Painting) turn.Step(Time.unscaledDeltaTime, still);
        }

        internal void Reveal(string key, bool visible, Action draw) => Window.Reveal(key, visible, draw);

        internal void Grid(int count, int columns, float height, float gap, Action<int, Rect> draw)
        {
            for (int first = 0; first < count; first += columns)
            {
                Rect line = Take(height + gap - Window.ItemGap);
                float width = (line.width - gap * (columns - 1)) / columns;
                for (int i = first; i < Mathf.Min(count, first + columns); i++)
                    draw(i, new Rect(line.x + (i - first) * (width + gap), line.y, width, height));
            }
        }

        internal void Split(float share, Action left, Action right)
        {
            float room = Width - ColumnGap, first = Mathf.Floor(room * share);
            GUILayout.BeginHorizontal();
            try
            {
                Window.Column(first, left);
                GUILayout.Space(ColumnGap);
                Window.Column(room - first, right);
            }
            finally { GUILayout.EndHorizontal(); }
        }

        internal void Columns(Action left, Action right)
        {
            if (Width >= TwoColumns)
            {
                Split(0.5f, left, right);
                return;
            }
            left();
            right();
        }

        internal Rect Screen(float tallest = float.PositiveInfinity)
        {
            float shape = UnityEngine.Screen.width / (float)Mathf.Max(1, UnityEngine.Screen.height);
            Rect line = Take(Mathf.Floor(Mathf.Min(Width / shape, tallest)));
            float wide = Mathf.Min(line.width, line.height * shape);
            var picture = new Rect(line.x + (line.width - wide) / 2, line.y, wide, line.height);
            Window.Photo(picture, Window.ScreenPicture, Corner);
            return picture;
        }

        internal void Form(AppForm form, bool rows = true)
        {
            form.DrawnAt = Time.frameCount;
            Window.Embed(form.State, rows, form.Folds, form.Surface.Title, form.Draw);
        }

        internal void Confirm(string title, string message, Action accept) => Window.Confirm(new Confirmation(title, message, accept));
    }
}
