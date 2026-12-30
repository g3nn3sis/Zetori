// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal sealed class ZfxLook
    {
        private const float SunPerStep = 0.8f;
        private const float MostPaintedSun = 1.2f;
        private const float MostPaintedSky = 0.45f;

        internal static readonly ZfxLook Plain = CreatePlain();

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

        internal float SunBoost => (this[ZfxControl.SunLight] - ZfxControls.Of(ZfxControl.SunLight).Default) * SunPerStep;

        internal float SkyBoost => this[ZfxControl.SkyLight] - ZfxControls.Of(ZfxControl.SkyLight).Default;

        internal float PaintedSunLight => Painted(ZfxControl.SunLight, MostPaintedSun);

        internal float PaintedSkyLight => Painted(ZfxControl.SkyLight, MostPaintedSky);

        internal float MapLight => this[ZfxControl.MapLight] * this[ZfxControl.OwnLight];

        internal bool Uses(ZfxControl control) => values[(int)control] > 0.001f;

        internal void CopyFrom(ZfxLook other) => Array.Copy(other.values, values, values.Length);

        internal void RestFrom(ZfxLook other)
        {
            foreach (ZfxControlInfo info in ZfxControls.All)
                values[(int)info.Control] = Costs(info.Group) ? Plain.values[(int)info.Control] : other.values[(int)info.Control];
        }

        private static bool Costs(ZfxGroup group) => group is ZfxGroup.Light or ZfxGroup.Reflections or ZfxGroup.Atmosphere or ZfxGroup.Glow;

        internal void Blend(ZfxLook from, ZfxLook to, float amount)
        {
            for (int i = 0; i < values.Length; i++)
                this[(ZfxControl)i] = from.values[i] + (to.values[i] - from.values[i]) * amount;
        }

        private float Painted(ZfxControl control, float most)
        {
            float value = this[control];
            return Uses(ZfxControl.OwnLight) ? Math.Min(value, most) : value;
        }

        internal void KeepPaintedLight(float changing)
        {
            this[ZfxControl.OwnLight] *= changing;
            this[ZfxControl.SkyLight] *= changing;
            this[ZfxControl.Fog] *= changing;
            this[ZfxControl.DistanceHaze] *= changing;
        }

        private static ZfxLook CreatePlain()
        {
            var plain = new ZfxLook();
            foreach (ZfxControlInfo info in ZfxControls.All)
                if (!Shapes(info.Control)) plain[info.Control] = 0f;
            return plain;
        }

        private static bool Shapes(ZfxControl control) =>
            control is ZfxControl.LampColor or ZfxControl.Radius or ZfxControl.FogHeight or ZfxControl.FogSkyColor or ZfxControl.Roughness or ZfxControl.BloomThreshold
                or ZfxControl.BloomSpread or ZfxControl.ShadowHue or ZfxControl.HighlightHue;

        internal bool Matches(ZfxLook other)
        {
            for (int i = 0; i < values.Length; i++)
                if (Math.Abs(values[i] - other.values[i]) > 0.0005f) return false;
            return true;
        }
    }
}
