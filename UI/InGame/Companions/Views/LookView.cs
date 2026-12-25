// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.UI.Icons;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class LookView : ICompanionView
    {
        private const int DescriptionLines = 3;
        private const float ReflectionMaximum = 1.5f;
        private const string OffTitle = "ZFX Off";
        private const string OffTip = "Forest without ZFX. Point at a look to see it here.";

        private ZfxPreset? pointed;

        public float Height => 0.262f;

        internal void Use(ZfxPreset? shown) => pointed = shown;

        public void Draw(InGameSurface surface)
        {
            bool on = CasterConfig.Zfx.Enabled.Value;
            ZfxPreset? preset = pointed ?? (on ? ZfxPresets.Find(CasterConfig.Zfx.Preset.Value) : null);
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(preset?.Name ?? (on ? CasterConfig.Zfx.Preset.Value : OffTitle), Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Photo((preset != null ? ForestPhotos.Of(preset) : ForestPhotos.CurrentLook).Whole, ForestPhoto.Aspect);
            surface.Caption(preset?.Description ?? (on ? string.Empty : OffTip), DescriptionLines);
            float mist = ValueOf(ZfxControl.Fog, on);
            float shine = ValueOf(ZfxControl.Reflections, on) / ReflectionMaximum;
            using (surface.Row())
            {
                surface.Stat(DisplayFormat.Number(mist, "P0"), "Mist", (int)IconGlyph.Cloud, mist);
                surface.Stat(DisplayFormat.Number(shine, "P0"), "Shine", (int)IconGlyph.Sparkles, shine);
            }
        }

        private float ValueOf(ZfxControl control, bool on) => pointed != null ? pointed.Look[control] : on ? CasterConfig.Zfx.Of(control).Value : 0f;

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal() => pointed = null;
    }
}
