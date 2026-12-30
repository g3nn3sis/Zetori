// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Voice;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class RoomMix
    {
        private const float ChannelHeight = 214, NarrowestChannel = 62, WidestChannel = 96, Gap = 6, Face = 22, TintAlpha = 0.24f;
        private readonly List<AppPlayer> heard = new List<AppPlayer>();
        private readonly Action<int, Rect> drawChannel;
        private AppCanvas canvas = null!;

        internal RoomMix() => drawChannel = DrawChannel;

        internal void Draw(AppCanvas canvas, IReadOnlyList<AppPlayer> players)
        {
            this.canvas = canvas;
            if (Event.current.type == EventType.Layout) Listen(players);
            if (canvas.Heading("Room Mix", Changed() ? "Reset" : null)) ResetAll();
            if (heard.Count == 0)
            {
                canvas.Note("Everyone else in your room gets a fader here, from silent to twice as loud. Only you hear the difference.");
                return;
            }
            int fits = Mathf.Max(1, Mathf.FloorToInt((canvas.Width + Gap) / (NarrowestChannel + Gap)));
            int columns = Mathf.Max(Mathf.Min(fits, heard.Count), Mathf.CeilToInt((canvas.Width + Gap) / (WidestChannel + Gap)));
            canvas.Grid(heard.Count, Mathf.Min(fits, columns), ChannelHeight, Gap, drawChannel);
        }

        private void Listen(IReadOnlyList<AppPlayer> players)
        {
            heard.Clear();
            foreach (AppPlayer player in players)
                if (player.Rig is { isOfflineVRRig: false }) heard.Add(player);
        }

        private bool Changed()
        {
            foreach (AppPlayer player in heard)
                if (!Mathf.Approximately(PlayerVolume.Of(player.Rig!), PlayerVolume.Normal)) return true;
            return false;
        }

        private void ResetAll()
        {
            foreach (AppPlayer player in heard) PlayerVolume.Set(player.Rig!, PlayerVolume.Normal);
        }

        private void DrawChannel(int index, Rect area)
        {
            AppPlayer player = heard[index];
            float volume = PlayerVolume.Of(player.Rig!);
            canvas.Window.Tint(area, PanelSkin.WithAlpha(player.Color, TintAlpha), canvas.Theme.CornerRadius);
            canvas.Window.Painter.DrawTile(area, canvas.Window.Lit(area), 0);
            canvas.Face(new Rect(area.center.x - Face / 2, area.y + 12, Face, Face), player);
            var rail = new Rect(area.x + 8, area.y + 46, area.width - 16, area.height - 46 - 50);
            float chosen = canvas.Window.Fader(rail, volume, PlayerVolume.Minimum, PlayerVolume.Maximum, player.Color);
            if (!Mathf.Approximately(chosen, volume)) PlayerVolume.Set(player.Rig!, chosen);
            canvas.Centred(new Rect(area.x, area.yMax - 45, area.width, 18), $"{Mathf.RoundToInt(volume * 100)}%", bold: true);
            canvas.Centred(new Rect(area.x + 4, area.yMax - 26, area.width - 8, 16), canvas.Window.Shortened(player.Name, area.width - 10), growth: -2, opacity: 0.65f);
            if (canvas.Window.Over(area)) canvas.Window.Tip = $"How loud {player.Name} is for you.";
        }
    }
}
