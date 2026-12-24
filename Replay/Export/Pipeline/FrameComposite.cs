// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Framing;

namespace Zetori.Replay.Export.Pipeline
{
    internal static class FrameComposite
    {
        private const int Channels = 4;
        private const int Opaque = 255;

        internal static void Darken(byte[] pixels, int width, int height, FrameRect frame, float darkening)
        {
            if (darkening <= 0f) return;
            int left = Edge(frame.X, width), right = Edge(frame.X + frame.Width, width);
            int bottom = Edge(frame.Y, height), top = Edge(frame.Y + frame.Height, height);
            Blend(pixels, width, 0, left, 0, height, 0, 0, 0, darkening);
            Blend(pixels, width, right, width, 0, height, 0, 0, 0, darkening);
            Blend(pixels, width, left, right, 0, bottom, 0, 0, 0, darkening);
            Blend(pixels, width, left, right, top, height, 0, 0, 0, darkening);
        }

        internal static void Bars(byte[] pixels, int width, int height, FrameRect frame, float share, byte red, byte green, byte blue, float opacity)
        {
            if (share <= 0f || opacity <= 0f) return;
            int left = Edge(frame.X, width), right = Edge(frame.X + frame.Width, width);
            float thickness = frame.Height * share;
            float top = frame.Y + frame.Height;
            Blend(pixels, width, left, right, Edge(frame.Y, height), Edge(frame.Y + thickness, height), red, green, blue, opacity);
            Blend(pixels, width, left, right, Edge(top - thickness, height), Edge(top, height), red, green, blue, opacity);
        }

        private static int Edge(float share, int size) => Math.Max(0, Math.Min(size, (int)Math.Round(share * size)));

        private static void Blend(byte[] pixels, int width, int left, int right, int bottom, int top, byte red, byte green, byte blue, float opacity)
        {
            int alpha = Math.Max(0, Math.Min(Opaque, (int)Math.Round(opacity * Opaque)));
            for (int y = bottom; y < top; y++)
            {
                int end = (y * width + right) * Channels;
                for (int at = (y * width + left) * Channels; at < end; at += Channels)
                {
                    int behind = pixels[at + 3] * (Opaque - alpha) / Opaque;
                    int total = alpha + behind;
                    if (total == 0) continue;
                    pixels[at] = (byte)((red * alpha + pixels[at] * behind) / total);
                    pixels[at + 1] = (byte)((green * alpha + pixels[at + 1] * behind) / total);
                    pixels[at + 2] = (byte)((blue * alpha + pixels[at + 2] * behind) / total);
                    pixels[at + 3] = (byte)total;
                }
            }
        }
    }
}
