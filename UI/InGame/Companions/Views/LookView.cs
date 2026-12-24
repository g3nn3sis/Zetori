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
        private const string CurrentTitle = "Right Now";
        private const string OffTitle = "ZFX Off";
        private const string CurrentTip = "Where you stand, with the look you have now. It follows every slider.";
        private const string OffTip = "Where you stand without ZFX. Point at a look to see it here.";
        private const string Developing = "Taking the picture...";

        private ZfxPreset? preset;

        public float Height => 0.262f;

        internal void Use(ZfxPreset? shown) => preset = shown;

        public void Draw(InGameSurface surface)
        {
            bool on = CasterConfig.Zfx.Enabled.Value;
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(preset?.Name ?? (on ? CurrentTitle : OffTitle), Color.white);
            surface.EnterRegion(InGameRegion.Body);
            LookSubject subject = preset != null ? LookSubjects.Of(preset) : LookSubject.Here;
            surface.Photo(LookStudio.Look(subject, true), LookStudio.Aspect, Developing);
            surface.Caption(preset?.Description ?? (on ? CurrentTip : OffTip), DescriptionLines);
            float mist = ValueOf(ZfxControl.Fog, on);
            float shine = ValueOf(ZfxControl.Reflections, on) / ReflectionMaximum;
            using (surface.Row())
            {
                surface.Stat($"{mist:P0}", "Mist", (int)IconGlyph.Cloud, mist);
                surface.Stat($"{shine:P0}", "Shine", (int)IconGlyph.Sparkles, shine);
            }
        }

        private float ValueOf(ZfxControl control, bool on) => preset != null ? preset.Look[control] : on ? CasterConfig.Zfx.Of(control).Value : 0f;

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal() => preset = null;
    }
}
