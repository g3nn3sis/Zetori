// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal sealed class ZfxLook
    {
        private readonly float[] values = new float[ZfxControls.Count];

        internal ZfxLook()
        {
            for (int i = 0; i < values.Length; i++) values[i] = ZfxControls.Of((ZfxControl)i).Default;
        }

        internal float this[ZfxControl control]
        {
            get => values[(int)control];
            set => values[(int)control] = ZfxControls.Of(control).Clamp(value);
        }

        internal bool Uses(ZfxControl control) => values[(int)control] > 0.001f;

        internal void CopyFrom(ZfxLook other) => Array.Copy(other.values, values, values.Length);

        internal bool Matches(ZfxLook other)
        {
            for (int i = 0; i < values.Length; i++)
                if (Math.Abs(values[i] - other.values[i]) > 0.0005f) return false;
            return true;
        }
    }
}
