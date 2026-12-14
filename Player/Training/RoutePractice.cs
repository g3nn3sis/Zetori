// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.History;
using Zetori.Replay;
using Zetori.UI.Toasts;

namespace Zetori.Player.Training
{
    internal sealed class RoutePractice : ObjectComponent
    {
        private static Vector3? previous;
        private static PaceMarker? marker;
        private static string room = string.Empty;

        internal static TrainingRoute? Route { get; private set; }
        internal static Vector3? Draft { get; private set; }
        internal static bool Active { get; private set; }
        internal static string Error { get; private set; } = string.Empty;

        internal static Vector3? Position
        {
            get
            {
                VRRig? rig = NetworkedPlayerManager.LocalRig;
                return rig == null || ReplaySession.IsReplaying ? null : rig.transform.position;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            Stop();
            try { Route = TrainingRoute.Load(); }
            catch (Exception e)
            {
                Error = "Could not load the saved route.";
                Log.Exception(e, Error);
            }
        }

        internal static void SetStart()
        {
            if (!(Position is Vector3 start)) return;
            Stop();
            Draft = start;
            room = PlayerHistory.CurrentRoom;
        }

        internal static void SetFinish()
        {
            if (!(Position is Vector3 finish) || !(Draft is Vector3 start) || room != PlayerHistory.CurrentRoom) return;
            if (Vector3.Distance(start, finish) < TrainingRoute.MinimumLength) return;
            var next = new TrainingRoute(start, finish);
            if (!Save(next)) return;
            Route = next;
            Begin();
        }

        private static bool Save(TrainingRoute route)
        {
            try
            {
                route.Save();
                Error = string.Empty;
                return true;
            }
            catch (Exception e)
            {
                Error = "Could not save route or best time.";
                Log.Exception(e, Error);
                return false;
            }
        }

        internal static void Begin()
        {
            Stop();
            room = PlayerHistory.CurrentRoom;
            Active = Route != null && Position.HasValue;
        }

        internal static void RaceBest()
        {
            Begin();
            if (Active && Route != null && Route.BestTrack.Count > 0) marker = new PaceMarker();
        }

        protected override void OnDestroy()
        {
            Stop();
            base.OnDestroy();
        }

        internal static void Stop()
        {
            marker?.Dispose();
            marker = null;
            Route?.Timer.Cancel();
            Draft = null;
            previous = null;
            Active = false;
        }

        internal void Update()
        {
            if (!Active && !Draft.HasValue) return;
            if (room != PlayerHistory.CurrentRoom || !(Position is Vector3 position))
            {
                Stop();
                return;
            }
            if (!Active || Route == null) return;
            RouteTimer timer = Route.Timer;
            float delta = Time.unscaledDeltaTime;
            Vector3? last = previous;
            previous = position;
            if (delta <= 0f || delta > 0.5f || (last.HasValue && Vector3.Distance(last.Value, position) >= 5f))
            {
                timer.Cancel();
                marker?.Hide();
                return;
            }
            bool ready = timer.Ready;
            int stage = timer.Stage;
            timer.Advance(delta, Vector3.Distance(position, Route.Start), Vector3.Distance(position, Route.Finish), Route.Length);
            Route.Capture(position, stage < RouteTimer.Stages && timer.Stage == RouteTimer.Stages);
            if (marker != null)
            {
                try
                {
                    if (timer.Running) marker.Show(Route.BestTrack, timer.Elapsed);
                    else marker.Hide();
                }
                catch (Exception e)
                {
                    marker?.Dispose();
                    marker = null;
                    Error = "Pace marker unavailable.";
                    Log.Exception(e, Error);
                }
            }
            if (timer.Ready && !ready) Toast.Show(ToastTopic.Room, "Ready · Leave the start to run");
            if (stage >= timer.Stage) return;
            if (timer.Stage == RouteTimer.Stages)
            {
                if (timer.Record) Save(Route);
                string title = timer.Record ? "New best" : "Finish";
                Toast.Show(ToastTopic.Room, $"{title} · {timer.LastTime:F2}s {Pace(timer)}", ToastKind.Success);
            }
            else if (timer.Pace.HasValue)
            {
                Toast.Show(ToastTopic.Room, $"{timer.Stage * 25}% · {Pace(timer)}");
            }
        }

        internal static string Pace(RouteTimer timer) => timer.Pace is float gap
            ? gap.ToString("+0.00;-0.00;0.00") + "s vs best"
            : string.Empty;
    }
}
