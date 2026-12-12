// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay
{
    internal readonly struct HandTap
    {
        internal readonly float Time;
        internal readonly bool IsLeftHand;
        internal readonly int Surface;
        internal readonly float Volume;
        internal readonly bool IsDownTap;
        internal readonly bool OverridesSound;
        internal readonly string OverrideClip;

        internal HandTap(float time, bool isLeftHand, int surface, float volume, bool isDownTap = false, bool overridesSound = false, string overrideClip = "")
        {
            Time = time;
            IsLeftHand = isLeftHand;
            Surface = surface;
            Volume = volume;
            IsDownTap = isDownTap;
            OverridesSound = overridesSound;
            OverrideClip = overrideClip;
        }

        internal HandTap Shifted(float offset) => new HandTap(Time - offset, IsLeftHand, Surface, Volume, IsDownTap, OverridesSound, OverrideClip);

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Time);
            writer.Write(IsLeftHand);
            writer.Write(Surface);
            writer.Write(Volume);
            writer.Write(IsDownTap);
            writer.Write(OverridesSound);
            writer.Write(OverrideClip);
        }

        internal static HandTap Read(BinaryReader reader, bool hasSounds)
        {
            float time = reader.ReadSingle();
            bool isLeftHand = reader.ReadBoolean();
            int surface = reader.ReadInt32();
            float volume = reader.ReadSingle();
            if (!hasSounds) return new HandTap(time, isLeftHand, surface, volume);
            bool isDownTap = reader.ReadBoolean();
            bool overridesSound = reader.ReadBoolean();
            return new HandTap(time, isLeftHand, surface, volume, isDownTap, overridesSound, reader.ReadString());
        }
    }
}
