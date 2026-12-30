// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.Shared;
using Zetori.Shared.Audio;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class MicStrip
    {
        private const float Height = 74, WaveShare = 0.46f, Padding = 16, LeastBar = 3;
        private const int Bars = 56;
        private const float BarSeconds = 0.045f, TalkingLevel = 0.35f, QuietSeconds = 0.4f;
        private readonly LevelTrail trail = new LevelTrail(Bars, BarSeconds);
        private float talkedAt = float.NegativeInfinity;

        internal void Draw(AppCanvas canvas)
        {
            Rect area = canvas.Take(Height);
            bool sound = MicOutput.IsPlaying(MicLane.Sound), speech = !sound && MicOutput.IsPlaying(MicLane.Speech);
            bool busy = SoundboardPlayer.IsBusy || TypedSpeech.IsBusy;
            if (canvas.Painting) canvas.Window.Painter.DrawTile(area, 0, 0);
            float split = area.x + area.width * WaveShare, stop = canvas.ButtonWidth("Stop");
            if (canvas.Button(new Rect(area.xMax - Padding - stop, area.center.y - canvas.Line / 2, stop, canvas.Line), "Stop", enabled: busy)) Stop();
            if (!canvas.Painting) return;
            DrawWave(canvas, new Rect(area.x + Padding, area.y + 12, split - area.x - Padding * 2, area.height - 24));
            var text = new Rect(split, area.y, area.xMax - Padding * 2 - stop - split, area.height);
            string playing = sound ? SoundboardPlayer.Playing : speech ? "Your typed line" : "Nothing playing";
            canvas.Text(new Rect(text.x, text.y + 13, text.width, 20), Time.unscaledTime - talkedAt < QuietSeconds ? "Talking" : "Quiet", bold: true);
            canvas.Text(new Rect(text.x, text.y + 32, text.width, 18), canvas.Window.Shortened(playing, text.width), opacity: 0.6f, growth: -1);
            float progress = sound ? MicOutput.Progress(MicLane.Sound) : speech ? MicOutput.Progress(MicLane.Speech) : 0;
            canvas.Window.Painter.DrawTrack(new Rect(text.x, area.yMax - 17, text.width, 3), progress, canvas.Theme.Accent);
        }

        private void DrawWave(AppCanvas canvas, Rect area)
        {
            float level = Decibels.Meter(MicLevel.Read()), now = Time.unscaledTime;
            trail.Hear(level, now);
            if (level > TalkingLevel) talkedAt = now;
            float slot = area.width / Bars;
            for (int i = 0; i < Bars; i++)
            {
                float height = Mathf.Max(LeastBar, area.height * trail[i]);
                var bar = new Rect(area.x + slot * (i + 0.2f), area.center.y - height / 2, slot * 0.6f, height);
                canvas.Window.Painter.DrawBead(bar, PanelSkin.WithAlpha(canvas.Theme.Accent, Mathf.Lerp(0.3f, 1, trail[i])));
            }
        }

        private static void Stop()
        {
            SoundboardPlayer.Stop();
            TypedSpeech.Stop();
        }
    }
}
