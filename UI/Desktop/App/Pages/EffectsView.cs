// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews.Effects;
using Zetori.UI.Sections;
using Zetori.Zfx.Effects;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class EffectsView : IDisposable
    {
        private const string GroupMark = "effect groups";
        private const int FramesUnseen = 3, StatCount = 3;
        private const float StatHeight = 58, MostScale = 3;
        private static readonly string[] Names = Array.ConvertAll((EffectGroup[])Enum.GetValues(typeof(EffectGroup)), NameOf);
        private readonly EffectStudio studio = new EffectStudio();
        private readonly AppTurn turn = new AppTurn();
        private readonly AppStat[] stats = { new AppStat(), new AppStat(), new AppStat() };
        private readonly AppForm master;
        private readonly AppForm[] forms;
        private readonly Action<int> drawGroup;
        private readonly Action<int, Rect> drawStat;
        private readonly Action left, right;
        private AppCanvas canvas = null!;
        private int group;
        private int drawnAt = -FramesUnseen;

        internal EffectsView(AppContext context)
        {
            master = context.Make("ZFX Effects", ZfxEffectsSection.DrawMaster, AppView.Effects, SectionId.ZfxEffects);
            forms = CasterConfig.Effects.Groups.Select(settings =>
                context.Make(settings.Info.Title, surface => ZfxEffectsSection.DrawAlone(surface, settings), AppView.Effects, SectionId.ZfxEffects)).ToArray();
            drawGroup = _ => canvas.Split(0.5f, left!, right!);
            drawStat = (index, area) => canvas.Stat(area, stats[index]);
            left = DrawPreview;
            right = () => canvas.Form(forms[turn.Shown]);
        }

        private EffectGroupSettings Shown => CasterConfig.Effects.Groups[turn.Shown];

        internal void Seek(AppForm form)
        {
            int index = Array.IndexOf(forms, form);
            if (index >= 0) group = index;
        }

        internal void Draw(AppCanvas canvas)
        {
            this.canvas = canvas;
            drawnAt = Time.frameCount;
            canvas.Form(master);
            canvas.Space(8);
            group = canvas.Chips(GroupMark, Names, group);
            canvas.Switch(turn, group, drawGroup);
        }

        internal void Tick()
        {
            if (Time.frameCount - drawnAt >= FramesUnseen)
            {
                Rest();
                return;
            }
            EffectTuning tuning = CasterConfig.Effects.Enabled.Value ? Shown.Read() : EffectTuning.Plain;
            Describe(0, "Amount", tuning.Amount);
            Describe(1, "Size", tuning.Size);
            Describe(2, "Glow", tuning.Brightness);
            studio.Film(Shown.Info.Group, tuning, Time.unscaledDeltaTime);
        }

        internal void Rest() => studio.Rest();

        private void Describe(int index, string name, float value)
        {
            if (stats[index].Name.Length == 0 || !Mathf.Approximately(stats[index].Share ?? 0, value / MostScale)) stats[index].Set($"{value:0.0}x", name, value / MostScale);
        }

        private void DrawPreview()
        {
            float height = Mathf.Floor(canvas.Width / EffectStudio.Aspect);
            Rect picture = canvas.Take(height);
            bool shows = studio.Name.Length > 0;
            canvas.Window.Stage(picture, shows ? studio.Picture : null);
            if (!shows) canvas.Centred(picture, studio.Listing ? "Looking for it on this map..." : "None of these on this map", opacity: 0.7f);
            Rect line = canvas.Take(canvas.Line + 4);
            float step = canvas.Line + 6;
            if (canvas.Button(new Rect(line.x, line.y, step, canvas.Line), "<", enabled: studio.Several)) studio.Skip(-1);
            if (canvas.Button(new Rect(line.xMax - step, line.y, step, canvas.Line), ">", enabled: studio.Several)) studio.Skip(1);
            canvas.Centred(new Rect(line.x + step, line.y, line.width - step * 2, canvas.Line), studio.Name, bold: true);
            if (canvas.Painting) foreach (AppStat stat in stats) stat.Step(Time.unscaledDeltaTime, canvas.Theme.ReducedMotion);
            canvas.Grid(StatCount, StatCount, StatHeight, 6, drawStat);
            canvas.Space(2);
            canvas.Note(Shown.Info.Description);
        }

        private static string NameOf(EffectGroup group) => group switch
        {
            EffectGroup.TaggedPlayers => "Tagged Players",
            EffectGroup.HandTaps => "Hand Taps",
            EffectGroup.Map => "Everything Else",
            _ => group.ToString()
        };

        public void Dispose() => studio.Dispose();
    }
}
