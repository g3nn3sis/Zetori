// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class TourControls<T> where T : struct
    {
        private readonly TourProgress<T> progress;
        private readonly Action next;
        private readonly Action skip;
        private int labelIndex = -1;
        private string label = string.Empty;

        public TourControls(TourProgress<T> progress)
        {
            this.progress = progress;
            next = progress.Advance;
            skip = progress.Finish;
        }

        public void Draw(IControlSurface surface)
        {
            if (progress.Finished || progress.Index < 0) return;
            if (labelIndex != progress.Index)
            {
                labelIndex = progress.Index;
                label = $"Step {labelIndex + 1} of {progress.Count}";
            }
            surface.Label(label);
            surface.Label(progress.Text);
            using (surface.Row())
            {
                if (!progress.LastStep) surface.Button("Skip Tour", skip);
                surface.Button(progress.LastStep ? "Done" : "Next", next);
            }
        }
    }
}
