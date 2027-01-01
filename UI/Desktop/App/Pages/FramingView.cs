// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class FramingView
    {
        private const float TallestPicture = 300, PictureShare = 0.5f;
        private readonly AppForm shape, bars, frame, guides;
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal FramingView(AppContext context)
        {
            shape = context.Make("Framing", FramingSection.DrawShape, AppView.Framing, SectionId.Framing);
            bars = context.Make("Letterbox", FramingSection.DrawBars, AppView.Framing, SectionId.Framing);
            frame = context.Make("Frame", FramingSection.DrawFrame, AppView.Framing, SectionId.Framing);
            guides = context.Make("Guides", FramingSection.DrawGuides, AppView.Framing, SectionId.Framing);
            left = () =>
            {
                canvas.Screen(Mathf.Min(TallestPicture, canvas.ViewHeight * PictureShare));
                canvas.Form(shape);
                canvas.Form(bars);
            };
            right = () =>
            {
                canvas.Heading("Frame");
                canvas.Form(frame);
                canvas.Heading("Guides");
                canvas.Form(guides);
            };
        }

        internal void Draw(AppCanvas shared)
        {
            canvas = shared;
            canvas.Space(4);
            canvas.Columns(left, right);
        }
    }
}
