// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects
{
    internal static class EffectLight
    {
        internal static Vector3 OfFire(Vector3 light) => Adjusted(light, EffectController.TuningOf(EffectGroup.Fire));

        internal static Vector3 OfTaggedPlayer(Vector3 light) => Adjusted(light, EffectController.TuningOf(EffectGroup.TaggedPlayers));

        private static Vector3 Adjusted(Vector3 light, in EffectTuning tuning)
        {
            Vector3 shade = light;
            if (tuning.Color is (float red, float green, float blue))
            {
                Color tint = new Color(red, green, blue).linear;
                shade = new Vector3(tint.r, tint.g, tint.b) * ColorStrength.Of(light.x, light.y, light.z);
            }
            return shade * tuning.Brightness;
        }
    }
}
