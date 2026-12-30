// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Cinema
{
    internal sealed class ShotScout
    {
        internal const float FieldOfView = 34f;
        internal const float Aspect = 4.2f;
        private const int Attempts = 280;
        private const int AttemptsPerFrame = 2;
        private const int HeadingsPerSpot = 4;
        private const int MostShots = 6;
        private const float LeastScore = 0.2f;
        private const float LongestStep = 28f;
        private const float LeastStep = 2.5f;
        private const float WallRoom = 1f;
        private const float SpotRadius = 0.6f;
        private const float LowestSpot = 1.4f;
        private const float HighestSpot = 11f;
        private const float GroundReach = 60f;
        private const float ViewReach = 160f;
        private const float SecondStepChance = 0.65f;
        private const float MostDownward = 12f;
        private const float LeastDownward = -3f;
        private const float SameSpot = 8f;
        private const float SameHeading = 50f;
        private const float TravelShare = 0.09f;
        private const float LeastTravel = 0.7f;
        private const float MostTravel = 4.5f;
        private const float NearestFocus = 6f;
        private const float FarthestFocus = 30f;

        private readonly List<CinemaShot> shots = new List<CinemaShot>(MostShots + 1);
        private readonly float[] depths = new float[ShotRating.Columns * ShotRating.Rows];
        private System.Random random = new System.Random();
        private Vector3 start;
        private int layers;
        private int tried = Attempts;

        internal bool Finished => tried >= Attempts;

        internal IReadOnlyList<CinemaShot> Shots => shots;

        internal void Begin(Vector3 inside, int solidLayers)
        {
            start = inside;
            layers = solidLayers;
            tried = 0;
            shots.Clear();
        }

        internal void Use(int seed) => random = new System.Random(seed);

        internal void Forget()
        {
            shots.Clear();
            tried = Attempts;
        }

        internal void Step()
        {
            for (int i = 0; i < AttemptsPerFrame && !Finished; i++)
            {
                tried++;
                if (TryFindSpot(out Vector3 spot)) LookAround(spot);
            }
        }

        private bool TryFindSpot(out Vector3 spot)
        {
            spot = start;
            if (!TryWalk(ref spot)) return false;
            if (random.NextDouble() < SecondStepChance) TryWalk(ref spot);
            if (!Physics.Raycast(spot, Vector3.down, out RaycastHit ground, GroundReach, layers, QueryTriggerInteraction.Ignore)) return false;
            if (ground.distance > HighestSpot) spot.y = ground.point.y + Between(LowestSpot * 2f, HighestSpot);
            else if (ground.distance < LowestSpot) spot.y = ground.point.y + LowestSpot;
            return !Physics.CheckSphere(spot, SpotRadius, layers, QueryTriggerInteraction.Ignore);
        }

        private bool TryWalk(ref Vector3 from)
        {
            float turn = Between(0f, Mathf.PI * 2f), climb = Between(-0.15f, 0.7f);
            Vector3 direction = new Vector3(Mathf.Cos(turn), climb, Mathf.Sin(turn)).normalized;
            float room = Physics.Raycast(from, direction, out RaycastHit wall, LongestStep, layers, QueryTriggerInteraction.Ignore) ? wall.distance - WallRoom : LongestStep;
            if (room < LeastStep) return false;
            from += direction * (room * Between(0.35f, 0.95f));
            return true;
        }

        private void LookAround(Vector3 spot)
        {
            for (int i = 0; i < HeadingsPerSpot; i++)
            {
                Quaternion facing = Quaternion.Euler(Between(LeastDownward, MostDownward), Between(0f, 360f), 0f);
                float score = Rate(spot, facing, out float middle);
                if (score >= LeastScore) Offer(new CinemaShot(new Pose(spot, facing), Travel(spot, facing, middle), score));
            }
        }

        private float Rate(Vector3 spot, Quaternion facing, out float middle)
        {
            float up = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad), across = up * Aspect;
            for (int row = 0; row < ShotRating.Rows; row++)
            {
                float y = Mathf.Lerp(up, -up, row / (ShotRating.Rows - 1f));
                for (int column = 0; column < ShotRating.Columns; column++)
                {
                    float x = Mathf.Lerp(-across, across, column / (ShotRating.Columns - 1f));
                    Vector3 direction = facing * new Vector3(x, y, 1f).normalized;
                    depths[row * ShotRating.Columns + column] = Physics.Raycast(spot, direction, out RaycastHit seen, ViewReach, layers, QueryTriggerInteraction.Ignore) ? seen.distance : ShotRating.Sky;
                }
            }
            return ShotRating.Of(depths, out middle);
        }

        private Pose Travel(Vector3 spot, Quaternion facing, float middle)
        {
            float length = Mathf.Clamp(middle * TravelShare, LeastTravel, MostTravel);
            Vector3 focus = spot + facing * Vector3.forward * Mathf.Clamp(middle, NearestFocus, FarthestFocus);
            Vector3 aside = facing * (random.Next(2) == 0 ? Vector3.right : Vector3.left);
            Vector3 direction = IsClear(spot, aside, length) ? aside : IsClear(spot, -aside, length) ? -aside : Vector3.zero;
            if (direction == Vector3.zero) return new Pose(spot, facing);
            Vector3 end = spot + direction * length;
            return new Pose(end, Quaternion.LookRotation(focus - end));
        }

        private bool IsClear(Vector3 spot, Vector3 direction, float length) =>
            !Physics.SphereCast(spot, SpotRadius * 0.8f, direction, out _, length + SpotRadius, layers, QueryTriggerInteraction.Ignore);

        private void Offer(in CinemaShot shot)
        {
            for (int i = 0; i < shots.Count; i++)
            {
                if (!IsSame(shots[i].From, shot.From)) continue;
                if (shots[i].Score >= shot.Score) return;
                shots.RemoveAt(i--);
            }
            int at = 0;
            while (at < shots.Count && shots[at].Score >= shot.Score) at++;
            shots.Insert(at, shot);
            if (shots.Count > MostShots) shots.RemoveAt(MostShots);
        }

        private static bool IsSame(Pose first, Pose second) =>
            (first.position - second.position).sqrMagnitude < SameSpot * SameSpot && Quaternion.Angle(first.rotation, second.rotation) < SameHeading;

        private float Between(float least, float most) => least + (float)random.NextDouble() * (most - least);
    }
}
