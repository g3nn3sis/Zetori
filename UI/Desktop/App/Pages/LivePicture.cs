// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Hud;
using Zetori.Hud.Editing;
using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class LivePicture
    {
        private const float MeasureSeconds = 0.25f, StepSeconds = 0.18f;
        private const int Parts = 3;
        private readonly HudBoxes boxes = new HudBoxes();
        private readonly float[] levels = new float[Parts];
        private AppCanvas canvas = null!;
        private Rect area;
        private float nextMeasure;

        internal void Draw(AppCanvas canvas, Rect area, float radius)
        {
            (this.canvas, this.area) = (canvas, area);
            if (Event.current.type == EventType.Layout && Time.unscaledTime >= nextMeasure)
            {
                nextMeasure = Time.unscaledTime + MeasureSeconds;
                boxes.Measure();
            }
            canvas.Window.Photo(area, canvas.Window.ScreenPicture, radius);
        }

        internal float Caption(int part, Rect place) => Step(part, !canvas.Window.Over(area) && !Covered(place));

        internal float Control(int part, Rect place) => Step(part, canvas.Window.Over(area) || !Covered(place));

        private float Step(int part, bool shown)
        {
            if (!canvas.Painting) return Easing.SmoothStep(levels[part]);
            float wanted = shown ? 1 : 0;
            levels[part] = canvas.Theme.ReducedMotion ? wanted : Easing.MoveTowards(levels[part], wanted, Time.unscaledDeltaTime / StepSeconds);
            return Easing.SmoothStep(levels[part]);
        }

        private bool Covered(Rect place)
        {
            float scale = Mathf.Max(area.width / Mathf.Max(1, Screen.width), area.height / Mathf.Max(1, Screen.height));
            Vector2 start = area.center - new Vector2(Screen.width, Screen.height) * scale / 2;
            foreach ((HudPlacement _, Rect box) in boxes.All)
                if (new Rect(start + box.position * scale, box.size * scale).Overlaps(place)) return true;
            return false;
        }
    }
}
