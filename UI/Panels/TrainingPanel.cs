// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Training;

namespace Zetori.UI.Panels
{
    internal static class TrainingPanel
    {
        internal static string Summary()
        {
            if (RoutePractice.Draft.HasValue) return "Move to the finish";
            if (!(RoutePractice.Route is TrainingRoute route)) return "Set a start where you stand";
            if (route.Timer.Running) return $"Running · {route.Timer.Elapsed:F2}s";
            if (route.Timer.Ready) return "Ready · Leave the start";
            if (RoutePractice.Active && RoutePractice.Position is Vector3 point)
                return $"Return to start · {Vector3.Distance(point, route.Start):F1} m";
            return $"Saved route · {route.Length:F1} m";
        }

        internal static void Draw(IPanelSurface panel)
        {
            panel.Label(Summary());
            if (RoutePractice.Error.Length > 0) panel.Label(RoutePractice.Error);
            Vector3? position = RoutePractice.Position;
            if (RoutePractice.Draft is Vector3 start)
            {
                float distance = position.HasValue ? Vector3.Distance(start, position.Value) : 0f;
                panel.Label($"{distance:F1} m from start · 6 m minimum");
                panel.Button(RoutePractice.Route == null ? "Set Finish" : "Replace Route and Best", RoutePractice.SetFinish, distance >= TrainingRoute.MinimumLength);
                panel.Hint("Save your position as the finish. This replaces the previous route and its record.");
                panel.Button("Cancel", RoutePractice.Stop);
                panel.Hint("Discard this start and keep your saved route.");
                return;
            }
            if (RoutePractice.Route is TrainingRoute route)
            {
                RouteTimer timer = route.Timer;
                if (timer.BestTime > 0f) panel.Label($"Best · {timer.BestTime:F2}s");
                if (timer.LastTime > 0f) panel.Label($"Last · {timer.LastTime:F2}s");
                if (timer.Pace.HasValue) panel.Label(RoutePractice.Pace(timer));
                if (timer.Running && position.HasValue)
                {
                    float remaining = Vector3.Distance(position.Value, route.Finish);
                    panel.Label($"Finish · {remaining:F1} m");
                    panel.ProgressBar(Mathf.Clamp01(1f - (remaining - 1f) / (route.Length - 2f)));
                }
                if (RoutePractice.Active)
                {
                    if (position.HasValue) DrawBearing(panel, (timer.Running || timer.Ready ? route.Finish : route.Start) - position.Value);
                    panel.Button("Stop Practice", RoutePractice.Stop);
                    panel.Hint("Cancel this attempt and keep your personal best.");
                    return;
                }
                panel.Button("Practise Route", RoutePractice.Begin, position.HasValue);
                panel.Hint("Enter the 1 m start zone, then leave to begin. Get within 1 m of the finish to stop. Splits compare distance to the finish against your best run.");
                if (route.BestTrack.Count > 0)
                {
                    panel.Button("Race Best", RoutePractice.RaceBest, position.HasValue);
                    panel.Hint("A local cyan ball follows your fastest run until you finish. Stop practice to turn it off.");
                }
            }
            panel.Button(RoutePractice.Route == null ? "Set Start" : "New Route", RoutePractice.SetStart, position.HasValue);
            panel.Hint("Mark your current position, then move at least 6 m away and set the finish.");
        }

        private static void DrawBearing(IPanelSurface panel, Vector3 offset)
        {
            GorillaTagger? tagger = GorillaTagger.Instance;
            if (tagger == null || tagger.headCollider == null) return;
            Vector3 forward = tagger.headCollider.transform.forward;
            float height = offset.y;
            offset.y = 0f;
            forward.y = 0f;
            float angle = Vector3.SignedAngle(forward, offset, Vector3.up);
            string direction = offset.sqrMagnitude < 0.25f ? "Here"
                : Mathf.Abs(angle) < 10f ? "Ahead"
                : angle > 0f ? $"Right {angle:F0}°" : $"Left {-angle:F0}°";
            string elevation = Mathf.Abs(height) < 1f ? string.Empty
                : height > 0f ? $" · {height:F1} m up" : $" · {-height:F1} m down";
            panel.Label(direction + elevation);
        }
    }
}
