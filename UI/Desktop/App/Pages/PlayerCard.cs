// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.History.Social;
using Zetori.Player.Inspection;
using Zetori.Player.Moderation;
using Zetori.Player.Movement;
using Zetori.Player.Wardrobe;
using Zetori.TagManager;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Icons;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PlayerCard : IDisposable
    {
        internal const float Width = 324;
        private const float StatHeight = 58, SignalHeight = 24, WornHeight = 96, Gap = 6;
        private const int Columns = 3;
        private const float RoomyWidth = 270;
        private const float SignalLabelShare = 0.34f;
        private static readonly GorillaPlayerLineButton.ButtonType[] Reasons =
        {
            GorillaPlayerLineButton.ButtonType.HateSpeech, GorillaPlayerLineButton.ButtonType.Cheating, GorillaPlayerLineButton.ButtonType.Toxicity
        };
        private static readonly string[] ReasonNames = { "Hate Speech", "Cheating", "Toxicity" };
        private readonly AppContext context;
        private readonly PlayerStage stage = new PlayerStage();
        private readonly AppPlayerFacts facts = new AppPlayerFacts();
        private readonly WornCosmetics worn = new WornCosmetics();
        private readonly Action<int, Rect> drawStat, drawWornItem, drawPlace;
        private AppCanvas canvas = null!;

        internal PlayerCard(AppContext context)
        {
            this.context = context;
            drawStat = (index, area) => canvas.Stat(area, facts.Stat(index));
            drawWornItem = DrawWornItem;
            drawPlace = (place, area) => canvas.PlaceTile(area, place);
        }

        private int TileColumns => canvas.Width < RoomyWidth ? Columns - 1 : Columns;

        internal void Tick() => stage.Tick();

        internal void Rest() => stage.Rest();

        internal void Draw(AppCanvas canvas, AppPlayer player)
        {
            this.canvas = canvas;
            if (Event.current.type == EventType.Layout) facts.Refresh(player);
            canvas.Space(6);
            stage.Draw(canvas, player);
            Rect name = canvas.Take(48);
            canvas.BigName(new Rect(name.x, name.y + 4, name.width, 24), player, 5);
            canvas.Centred(new Rect(name.x, name.y + 28, name.width, 18), canvas.Window.Shortened(facts.Summary, name.width), growth: -1, opacity: 0.6f);
            DrawButtons(player);
            canvas.Space(4);
            if (canvas.Painting) facts.Step(player, Time.unscaledDeltaTime, canvas.Theme.ReducedMotion);
            canvas.Grid(facts.StatCount, TileColumns, StatHeight, Gap, drawStat);
            if (player.Rig is not { } rig) return;
            if (player.You) DrawYou();
            else DrawActions(player, rig);
            DrawWorn(rig);
            if (!player.You) DrawSignals();
        }

        private void DrawButtons(AppPlayer player)
        {
            Rect line = canvas.Take(canvas.Line + 2);
            if (player.Rig != null && !player.You)
            {
                bool muted = PlayerMute.IsMuted(facts.Line);
                if (canvas.ButtonFromRight(ref line, muted ? "Unmute" : "Mute", enabled: facts.Line != null)) PlayerMute.Set(facts.Line!, !muted);
            }
            bool watched = player.Is(context.Roster.Watched);
            if (!canvas.Button(line, watched ? "Watching" : "Watch", !watched, !watched)) return;
            context.Roster.Watch(player);
            AppShell.Film(CameraMode.Spectator);
        }

        private void DrawYou()
        {
            canvas.Heading("Outfit");
            Rect line = canvas.Take(canvas.Line);
            bool ready = WardrobeOutfits.CanSwitch;
            float step = line.height + 6;
            if (canvas.Button(new Rect(line.x, line.y, step, line.height), "<", enabled: ready)) WardrobeOutfits.Switch(false);
            if (canvas.Button(new Rect(line.x + step + Gap, line.y, step, line.height), ">", enabled: ready)) WardrobeOutfits.Switch(true);
            canvas.Text(new Rect(line.x + step * 2 + Gap * 3, line.y, 90, line.height), $"Outfit {WardrobeOutfits.Number}");
            if (canvas.ButtonFromRight(ref line, "Wardrobe")) context.Route.Open(AppView.Wardrobe);
            if (!AppPlaces.Offered) return;
            canvas.Heading("Teleport To");
            canvas.Grid(AppPlaces.Count, TileColumns, AppCanvas.LinkHeight, Gap, drawPlace);
        }

        private void DrawActions(AppPlayer player, VRRig rig)
        {
            canvas.Heading("Actions");
            if (AppPlaces.Offered && RigTeleport.Allowed && Action("Teleport To Them", IconGlyph.Route)) RigTeleport.ToPlayer(rig);
            if (Action("Wear Their Color", IconGlyph.Palette)) PlayerAppearance.Apply(rig.playerColor);
            string? id = rig.Creator?.UserId;
            if (!string.IsNullOrEmpty(id) && Action(player.Pinned ? "Unpin" : "Pin To The Top", IconGlyph.Flag)) SessionPins.Toggle(id);
            if (TagManagerControl.CanControl && Action(player.Tagged ? "Untag" : "Tag", IconGlyph.Flame)) TagManagerControl.Toggle(rig);
            if (VrCameraRig.HeadsetActive && Action(VrCameraDirector.IsFilming(rig) ? "Stop Filming" : "Film With The Tablet", IconGlyph.Camcorder)) Film(rig);
            if (facts.Line is { } line && PlayerReport.CanReport(line) && Action(PlayerReport.HasReportedAny(line) ? "Reported" : "Report...", IconGlyph.Alert)) OpenReport(line);
        }

        private bool Action(string title, IconGlyph icon)
        {
            bool click = canvas.Item(canvas.Line + 4, title, out Rect row);
            canvas.Icon(new Rect(row.x, row.center.y - 7, 14, 14), IconLibrary.Graphic(icon), canvas.Theme.Text);
            canvas.Text(new Rect(row.x + 24, row.y, row.width - 24, row.height), title, opacity: 0.9f);
            return click;
        }

        private static void Film(VRRig rig)
        {
            if (VrCameraDirector.IsFilming(rig)) VrCameraDirector.StopFilming();
            else VrCameraDirector.Film(rig);
        }

        private void OpenReport(GorillaPlayerScoreboardLine line)
        {
            var entries = new List<MenuEntry>();
            for (int i = 0; i < Reasons.Length; i++)
            {
                GorillaPlayerLineButton.ButtonType reason = Reasons[i];
                bool sent = PlayerReport.HasReported(line, reason);
                entries.Add(new MenuEntry(ReasonNames[i], () => { if (!sent) PlayerReport.Send(line, reason); }) { Checked = sent });
            }
            canvas.Window.OpenMenu(entries);
        }

        private void DrawWorn(VRRig rig)
        {
            if (Event.current.type == EventType.Layout) worn.Read(rig);
            if (worn.Items.Count == 0) return;
            canvas.Heading("Wearing");
            canvas.Grid(worn.Items.Count, Columns, WornHeight, Gap, drawWornItem);
        }

        private void DrawWornItem(int index, Rect area)
        {
            if (!canvas.Painting) return;
            WornCosmetics.Worn item = worn.Items[index];
            canvas.Window.Painter.DrawWash(area, 0.05f);
            var frame = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 32);
            if (item.Picture(out Texture picture, out Rect source, out float aspect)) canvas.Window.Cutout(frame, picture, source, aspect);
            canvas.Window.Fitted(new Rect(area.x, area.yMax - 23, area.width - 4, 20), item.Name, 0.8f);
            if (canvas.Window.Over(area)) canvas.Window.Tip = item.Owned ? $"{item.Name}. You own this one." : item.Name;
        }

        private void DrawSignals()
        {
            canvas.Heading("Cheat And Mod Signals");
            canvas.Note(facts.SignalStatus);
            for (int i = 0; i < facts.SignalCount; i++)
            {
                Rect row = canvas.Take(SignalHeight - canvas.Window.ItemGap);
                (string label, string value, bool raised) = facts.Signal(i);
                float split = row.width * SignalLabelShare;
                canvas.Text(new Rect(row.x, row.y, split, row.height), label, opacity: 0.6f, growth: -1);
                canvas.Text(new Rect(row.x + split, row.y, row.width - split, row.height), canvas.Window.Shortened(value, row.width - split - 8), growth: -1, ink: raised ? AppCanvas.WarningInk : null);
            }
            if (facts.SignalCount > 0) canvas.Note(InGameSignalReport.CaveatText, 0.45f);
        }

        public void Dispose() => stage.Dispose();
    }
}
