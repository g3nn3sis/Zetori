// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews.Effects;
using Zetori.UI.Icons;
using Zetori.Zfx.Effects;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class EffectView : ICompanionView
    {
        private const string Earlier = "<";
        private const string Later = ">";
        private const string Listing = "Looking for it...";
        private const string Missing = "Not on this map right now";
        private const string SkipHint = "See another of the game's effects in this group.";
        private const float NameWeight = 4f;
        private const float MostScale = 3f;

        private readonly EffectStage stage;
        private readonly Action earlier;
        private readonly Action later;
        private EffectGroupSettings? group;
        private EffectTuning tuning = EffectTuning.Plain;

        internal EffectView(EffectStage stage)
        {
            this.stage = stage;
            earlier = () => stage.Skip(-1);
            later = () => stage.Skip(1);
        }

        public float Height => 0.129f;

        internal EffectGroup? Group => group?.Info.Group;

        internal EffectTuning Tuning => tuning;

        internal void Use(EffectGroupSettings? pointed)
        {
            group = pointed ?? group ?? CasterConfig.Effects.Groups[0];
            tuning = CasterConfig.Effects.Enabled.Value ? group.Read() : EffectTuning.Plain;
        }

        public void Draw(InGameSurface surface)
        {
            if (group == null) return;
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(group.Info.Title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            bool several = stage.Count > 1;
            using (surface.Row())
            {
                surface.Button(Earlier, earlier, several);
                surface.Hint(SkipHint);
                surface.Weighted(NameWeight);
                surface.Title(stage.Name.Length > 0 ? stage.Name : stage.Listing ? Listing : Missing, Color.white);
                surface.Button(Later, later, several);
                surface.Hint(SkipHint);
            }
            using (surface.Row())
            {
                surface.Stat(Times(tuning.Amount), "Amount", (int)IconGlyph.Burst, tuning.Amount / MostScale);
                surface.Stat(Times(tuning.Size), "Size", (int)IconGlyph.Crop, tuning.Size / MostScale);
                surface.Stat(Times(tuning.Brightness), "Glow", (int)IconGlyph.Sparkles, tuning.Brightness / MostScale);
            }
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal()
        {
        }

        private static string Times(float value) => $"{value:0.0}x";
    }
}
