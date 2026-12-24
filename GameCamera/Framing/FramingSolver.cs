// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Framing
{
    internal static class FramingSolver
    {
        internal const float MinimumScale = 0.25f;
        private const float NativeShiftRange = 0.5f;
        private const double RadiansPerDegree = Math.PI / 180.0;

        internal static FramingSolution Solve(
            float fieldOfView, float windowAspect, float targetAspect, FramingMode mode, float scale, float offsetX, float offsetY)
        {
            float tangent = Tangent(fieldOfView);
            float size = Math.Max(MinimumScale, Math.Min(1f, scale));
            float x = Clamp(offsetX);
            float y = Clamp(offsetY);
            return mode == FramingMode.Crop
                ? Crop(fieldOfView, tangent, windowAspect, targetAspect, size, x, y)
                : Native(tangent, windowAspect, targetAspect, size, x, y);
        }

        internal static float OffsetToCentre(
            float fieldOfView, float windowAspect, float targetAspect, FramingMode mode, float scale, float subjectTangent, bool horizontal)
        {
            FrameLens output = Solve(fieldOfView, windowAspect, targetAspect, mode, scale, 0f, 0f).Output;
            float half = Tangent(output.FieldOfView);
            float frame = horizontal ? half * output.Aspect : half;
            float room = mode == FramingMode.Native
                ? frame * 2f * NativeShiftRange
                : Tangent(fieldOfView) * (horizontal ? windowAspect : 1f) - frame;
            return room <= 1e-5f ? 0f : Clamp(subjectTangent / room);
        }

        private static FramingSolution Crop(float fieldOfView, float tangent, float window, float target, float size, float offsetX, float offsetY)
        {
            float height = (target <= window ? tangent : tangent * window / target) * size;
            float width = height * target;
            float centreX = offsetX * (tangent * window - width);
            float centreY = offsetY * (tangent - height);
            var output = new FrameLens(Degrees(height), target, centreX / (2f * width), centreY / (2f * height));
            var full = new FrameLens(fieldOfView, window, 0f, 0f);
            float rectWidth = width / (tangent * window);
            float rectHeight = height / tangent;
            var rect = new FrameRect(
                0.5f + centreX / (2f * tangent * window) - rectWidth * 0.5f,
                0.5f + centreY / (2f * tangent) - rectHeight * 0.5f,
                rectWidth, rectHeight);
            return new FramingSolution(output, full, rect);
        }

        private static FramingSolution Native(float tangent, float window, float target, float size, float offsetX, float offsetY)
        {
            float height = tangent * size;
            float shiftX = offsetX * NativeShiftRange;
            float shiftY = offsetY * NativeShiftRange;
            var output = new FrameLens(Degrees(height), target, shiftX, shiftY);
            float rectWidth = target <= window ? target / window : 1f;
            float rectHeight = target <= window ? 1f : window / target;
            float windowHeight = height / rectHeight;
            var full = new FrameLens(
                Degrees(windowHeight), window,
                shiftX * 2f * height * target / (2f * windowHeight * window),
                shiftY * 2f * height / (2f * windowHeight));
            return new FramingSolution(output, full, new FrameRect((1f - rectWidth) * 0.5f, (1f - rectHeight) * 0.5f, rectWidth, rectHeight));
        }

        private static float Clamp(float offset) => float.IsNaN(offset) ? 0f : Math.Max(-1f, Math.Min(1f, offset));

        private static float Tangent(float fieldOfView) => (float)Math.Tan(fieldOfView * RadiansPerDegree * 0.5);

        private static float Degrees(float halfTangent) => (float)(2.0 * Math.Atan(halfTangent) / RadiansPerDegree);
    }
}
