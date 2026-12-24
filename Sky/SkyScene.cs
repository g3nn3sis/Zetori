// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Sky
{
    internal readonly struct SkyScene : IEquatable<SkyScene>
    {
        private const char Separator = '|';
        private const int Parts = 11;

        internal readonly SkyMode Mode;
        internal readonly bool HoldTime;
        internal readonly float Hour;
        internal readonly MoonChoice Moon;
        internal readonly float Clouds;
        internal readonly float CloudDrift;
        internal readonly float Stars;
        internal readonly float Galaxy;
        internal readonly float Haze;
        internal readonly float Brightness;
        internal readonly float Saturation;

        internal SkyScene(SkyMode mode, bool holdTime, float hour, MoonChoice moon, float clouds, float cloudDrift, float stars, float galaxy, float haze, float brightness, float saturation)
        {
            Mode = mode;
            HoldTime = holdTime;
            Hour = hour;
            Moon = moon;
            Clouds = clouds;
            CloudDrift = cloudDrift;
            Stars = stars;
            Galaxy = galaxy;
            Haze = haze;
            Brightness = brightness;
            Saturation = saturation;
        }

        internal static SkyScene At(float hour, float clouds, MoonChoice moon = MoonChoice.None, float haze = 1f, float stars = 1f, float galaxy = 1f, float brightness = 1f, float saturation = 1f) =>
            new SkyScene(SkyMode.DayAndNight, true, hour, moon, clouds, 1f, stars, galaxy, haze, brightness, saturation);

        internal SkyScene HeldAt(float hour) => new SkyScene(Mode, true, hour, Moon, Clouds, CloudDrift, Stars, Galaxy, Haze, Brightness, Saturation);

        internal string Serialize() => string.Join(Separator.ToString(), Mode, HoldTime, Text(Hour), Moon, Text(Clouds), Text(CloudDrift), Text(Stars), Text(Galaxy), Text(Haze), Text(Brightness), Text(Saturation));

        internal static bool TryParse(string text, out SkyScene scene)
        {
            scene = default;
            string[] parts = text.Split(Separator);
            if (parts.Length != Parts || !Enum.TryParse(parts[0], out SkyMode mode) || !bool.TryParse(parts[1], out bool hold) || !Enum.TryParse(parts[3], out MoonChoice moon)) return false;
            var numbers = new float[Parts];
            foreach (int i in new[] { 2, 4, 5, 6, 7, 8, 9, 10 })
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])) return false;
            scene = new SkyScene(mode, hold, numbers[2], moon, numbers[4], numbers[5], numbers[6], numbers[7], numbers[8], numbers[9], numbers[10]);
            return true;
        }

        private static string Text(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        public bool Equals(SkyScene other) => Serialize() == other.Serialize();

        public override bool Equals(object? other) => other is SkyScene scene && Equals(scene);

        public override int GetHashCode() => Serialize().GetHashCode();
    }
}
