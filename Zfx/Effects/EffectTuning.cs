// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal readonly struct EffectTuning
    {
        internal static readonly EffectTuning Plain = new EffectTuning(true, 1f, 1f, 1f, 1f, null, false);

        internal readonly bool Shown;
        internal readonly float Amount;
        internal readonly float Size;
        internal readonly float Speed;
        internal readonly float Brightness;
        internal readonly (float Red, float Green, float Blue)? Color;
        internal readonly bool Realistic;

        internal EffectTuning(bool shown, float amount, float size, float speed, float brightness, (float Red, float Green, float Blue)? color, bool realistic)
        {
            Shown = shown;
            Amount = amount;
            Size = size;
            Speed = speed;
            Brightness = brightness;
            Color = color;
            Realistic = realistic;
        }

        internal bool Recolors => Color.HasValue;

        internal bool IsPlain => IsUntouched && !Realistic;

        internal bool IsUntouched => Shown && Amount == 1f && Size == 1f && Speed == 1f && Brightness == 1f && !Recolors;

        internal EffectTuning Enlarged(float growth) => new EffectTuning(Shown, Amount, Size * growth, Speed, Brightness, Color, Realistic);
    }
}
