// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Local
{
    internal sealed class ColorDial
    {
        internal const int Steps = 9;
        private const float SettleSeconds = 0.45f;

        private readonly Action<float, float, float> preview;
        private readonly Action<float, float, float> send;
        private readonly int[] digits = new int[3];
        private float changedAt;

        internal ColorDial(Action<float, float, float> preview, Action<float, float, float> send)
        {
            this.preview = preview;
            this.send = send;
        }

        internal bool Pending { get; private set; }

        internal int this[int channel] => digits[channel];

        internal void Read(float red, float green, float blue)
        {
            if (Pending) return;
            digits[0] = DigitOf(red);
            digits[1] = DigitOf(green);
            digits[2] = DigitOf(blue);
        }

        internal void Turn(int channel, int digit, float now)
        {
            int chosen = Math.Max(0, Math.Min(Steps, digit));
            if (digits[channel] == chosen) return;
            digits[channel] = chosen;
            Pending = true;
            changedAt = now;
            preview(ValueOf(0), ValueOf(1), ValueOf(2));
        }

        internal void Tick(float now)
        {
            if (Pending && now - changedAt >= SettleSeconds) Flush();
        }

        internal void Flush()
        {
            if (!Pending) return;
            Pending = false;
            send(ValueOf(0), ValueOf(1), ValueOf(2));
        }

        internal static int DigitOf(float value) => float.IsNaN(value) ? 0 : Math.Max(0, Math.Min(Steps, (int)Math.Round(value * Steps)));

        private float ValueOf(int channel) => digits[channel] / (float)Steps;
    }
}
