// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using UnityEngine;

namespace Zetori.GameCamera.Cinema
{
    internal sealed class ShotScout
    {
        internal const float FieldOfView = 34f;
        internal const float Aspect = 4.2f;
        private const int Attempts = 420;
        private const int HeadingsPerSpot = 4;
        private const int MostShots = 6;
        private const int MostPlaces = 64;
        private const int NewestPlaces = 12;
        private const float LeastScore = 0.2f;
        private const float LongestStep = 28f;
        private const float LeastStep = 0.8f;
        private const float WallRoom = 0.5f;
        private const float SpotRadius = 0.6f;
        private const float LowestSpot = 1.4f;
        private const float HighestSpot = 11f;
        private const float GroundReach = 60f;
        private const float FarthestGround = 200f;
        private const float ViewReach = 160f;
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
        private readonly List<Vector3> places = new List<Vector3>(MostPlaces);
        private readonly float[] depths = new float[ShotRating.Columns * ShotRating.Rows];
        private readonly Stopwatch watch = new Stopwatch();
        private System.Random random = new System.Random();
        private CinemaShot? spare;
        private int layers;
        private int tried = Attempts;

        internal bool Finished => tried >= Attempts;

        internal IReadOnlyList<CinemaShot> Shots => shots;

        internal CinemaShot? Spare => spare;

        internal void Begin(IReadOnlyList<Vector3> inside, int solidLayers)
        {
            places.Clear();
            places.AddRange(inside);
            layers = solidLayers;
            tried = 0;
            spare = null;
            shots.Clear();
        }

        internal void Reuse(IReadOnlyList<CinemaShot> known, int solidLayers)
        {
            layers = solidLayers;
            tried = Attempts;
            spare = null;
            shots.Clear();
            foreach (CinemaShot shot in known)
                if (Stands(shot)) shots.Add(shot);
        }

        internal void Use(int seed) => random = new System.Random(seed);

        internal void Step(float milliseconds)
        {
            if (places.Count == 0) tried = Attempts;
            watch.Restart();
            while (!Finished && watch.Elapsed.TotalMilliseconds < milliseconds)
            {
                tried++;
                if (TryWalk(NextPlace(), out Vector3 place) && TryStand(place, out Vector3 spot)) LookAround(spot);
            }
        }

        internal bool Stands(in CinemaShot shot)
        {
            if (Physics.CheckSphere(shot.From.position, SpotRadius * 0.8f, layers, QueryTriggerInteraction.Ignore)) return false;
            See(shot.From.position, shot.From.rotation);
            return ShotRating.Of(depths, out _) > 0f;
        }

        private Vector3 NextPlace()
        {
            int newest = Mathf.Max(0, places.Count - NewestPlaces);
            return places[random.Next(2) == 0 ? random.Next(newest, places.Count) : random.Next(places.Count)];
        }

        private bool TryWalk(Vector3 from, out Vector3 place)
        {
            place = from;
            float turn = Between(0f, Mathf.PI * 2f), climb = Between(-0.35f, 0.6f);
            Vector3 direction = new Vector3(Mathf.Cos(turn), climb, Mathf.Sin(turn)).normalized;
            float room = Physics.Raycast(from, direction, out RaycastHit wall, LongestStep, layers, QueryTriggerInteraction.Ignore) ? wall.distance - WallRoom : LongestStep;
            if (room < LeastStep) return false;
            place += direction * (room * Between(0.4f, 1f));
            if (!Physics.Raycast(place, Vector3.down, FarthestGround, layers, QueryTriggerInteraction.Ignore)) return false;
            if (places.Count < MostPlaces) places.Add(place);
            else places[random.Next(places.Count)] = place;
            return true;
        }

        private bool TryStand(Vector3 place, out Vector3 spot)
        {
            spot = place;
            if (!Physics.Raycast(place, Vector3.down, out RaycastHit ground, GroundReach, layers, QueryTriggerInteraction.Ignore)) return false;
            if (ground.distance > HighestSpot) spot.y = ground.point.y + Between(LowestSpot * 2f, HighestSpot);
            else if (ground.distance < LowestSpot) spot.y = ground.point.y + LowestSpot;
            return !Physics.CheckSphere(spot, SpotRadius, layers, QueryTriggerInteraction.Ignore);
        }

        private void LookAround(Vector3 spot)
        {
            for (int i = 0; i < HeadingsPerSpot; i++)
            {
                Quaternion facing = Quaternion.Euler(Between(LeastDownward, MostDownward), Between(0f, 360f), 0f);
                See(spot, facing);
                float score = ShotRating.Of(depths, out float middle);
                if (score >= LeastScore) Offer(new CinemaShot(new Pose(spot, facing), Travel(spot, facing, middle), score));
                else if (shots.Count == 0) OfferSpare(spot, facing);
            }
        }

        private void OfferSpare(Vector3 spot, Quaternion facing)
        {
            float score = ShotRating.Loosely(depths, out float middle);
            if (score > (spare?.Score ?? 0f)) spare = new CinemaShot(new Pose(spot, facing), Travel(spot, facing, middle), score);
        }

        private void See(Vector3 spot, Quaternion facing)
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
