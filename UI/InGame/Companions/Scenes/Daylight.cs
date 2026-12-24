// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal readonly struct Daylight
    {
        private const float DuskSine = -0.03f;
        private const float DarkSine = -0.23f;

        private static readonly (float Sine, SceneColor Zenith, SceneColor Horizon, SceneColor Light)[] Heights =
        {
            (-0.3f, new SceneColor(0.05f, 0.08f, 0.2f), new SceneColor(0.16f, 0.22f, 0.37f), new SceneColor(0.42f, 0.52f, 0.72f)),
            (-0.1f, new SceneColor(0.1f, 0.11f, 0.3f), new SceneColor(0.5f, 0.3f, 0.45f), new SceneColor(0.48f, 0.45f, 0.62f)),
            (0.02f, new SceneColor(0.2f, 0.27f, 0.52f), new SceneColor(1f, 0.56f, 0.3f), new SceneColor(0.95f, 0.66f, 0.46f)),
            (0.25f, new SceneColor(0.25f, 0.46f, 0.8f), new SceneColor(0.95f, 0.8f, 0.62f), new SceneColor(1f, 0.87f, 0.68f)),
            (0.6f, new SceneColor(0.18f, 0.44f, 0.86f), new SceneColor(0.68f, 0.84f, 0.97f), new SceneColor(1f, 0.97f, 0.9f)),
            (1f, new SceneColor(0.13f, 0.38f, 0.84f), new SceneColor(0.62f, 0.82f, 0.98f), new SceneColor(1f, 1f, 0.96f))
        };

        internal readonly SceneColor Zenith;
        internal readonly SceneColor Horizon;
        internal readonly SceneColor Light;
        internal readonly float Night;

        private Daylight(SceneColor zenith, SceneColor horizon, SceneColor light, float night)
        {
            Zenith = zenith;
            Horizon = horizon;
            Light = light;
            Night = night;
        }

        internal static Daylight At(float sine)
        {
            float night = Math.Max(0f, Math.Min(1f, (DuskSine - sine) / (DuskSine - DarkSine)));
            int next = 1;
            while (next < Heights.Length - 1 && sine > Heights[next].Sine) next++;
            var low = Heights[next - 1];
            var high = Heights[next];
            float t = (sine - low.Sine) / (high.Sine - low.Sine);
            return new Daylight(low.Zenith.Toward(high.Zenith, t), low.Horizon.Toward(high.Horizon, t), low.Light.Toward(high.Light, t), night);
        }

        internal SceneColor SkyAt(float height) => Horizon.Toward(Zenith, (float)Math.Pow(Math.Max(0f, Math.Min(1f, height)), 0.7));
    }
}
