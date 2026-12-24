// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Sounds;

namespace Zetori.UI.InGame.Interaction
{
    internal static class InGameTouch
    {
        internal const float TapStrength = 0.15f;
        internal const float TapSeconds = 0.03f;
        internal const float HoldStrength = 0.35f;
        internal const float HoldSeconds = 0.08f;

        internal static void Feel(GorillaTagger tagger, InGamePointer pointer, InGamePress press)
        {
            if (press == InGamePress.None) return;
            if (press == InGamePress.Hold) InteractionSounds.Play(InteractionCue.Alternate);
            else if (pointer.Target != InGamePointer.Nothing || pointer.Scrolling) InteractionSounds.Play(InteractionCue.Tap);
            if (press == InGamePress.Hold) Pulse(tagger, pointer.IsLeft, HoldStrength, HoldSeconds);
            else Pulse(tagger, pointer.IsLeft, TapStrength, TapSeconds);
        }

        internal static void Pulse(GorillaTagger tagger, bool isLeft, float strength, float seconds)
        {
            if (CasterConfig.InGamePanelHaptics.Value) tagger.StartVibration(isLeft, strength, seconds);
        }

        internal static int PointedAt(InGameSurface surface, InGamePointer[] pointers)
        {
            foreach (InGamePointer pointer in pointers)
                if (pointer.Plane == InGamePlane.Panel && pointer.Hovered != InGamePointer.Nothing && pointer.Hovered < surface.Count) return pointer.Hovered;
            return InGamePointer.Nothing;
        }

        internal static string HintUnder(InGameSurface surface, InGamePointer[] pointers)
        {
            foreach (InGamePointer pointer in pointers)
            {
                if (pointer.Plane != InGamePlane.Panel || pointer.Hovered == InGamePointer.Nothing || pointer.Hovered >= surface.Count) continue;
                string hint = surface[pointer.Hovered].Hint;
                if (hint.Length > 0) return hint;
            }
            return string.Empty;
        }
    }
}
