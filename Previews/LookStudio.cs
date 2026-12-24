// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using Zetori.Base;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Shared;
using Zetori.UI.Loading;

namespace Zetori.Previews
{
    internal sealed class LookStudio : ObjectComponent
    {
        private const float ExposuresPerSecond = 45f;
        private const float HeadsetExposuresPerSecond = 22f;
        private const float IdlePhotosPerSecond = 0.4f;
        private const float LivePhotosPerSecond = 8f;
        private const float MoveDistance = 5f;
        private const float PackUpSeconds = 20f;
        private const float RetrySeconds = 10f;

        private static LookStudio? instance;

        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        private readonly PhotoAlbum album = new PhotoAlbum();
        private readonly List<LookSubject> wanted = new List<LookSubject>();
        private readonly Dictionary<string, float> failedUntil = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Cadence exposing = new Cadence(ExposuresPerSecond);
        private readonly Cadence headsetExposing = new Cadence(HeadsetExposuresPerSecond);
        private readonly Cadence idling = new Cadence(IdlePhotosPerSecond);
        private readonly Cadence refreshing = new Cadence(LivePhotosPerSecond);
        private StudioCamera? camera;
        private LookShoot? shoot;
        private LookSubject? favourite;
        private Pose? view;
        private Vector3 chosenAt;
        private float lastWanted = float.NegativeInfinity;

        internal const float Aspect = (float)StudioCamera.Width / StudioCamera.Height;

        protected override void Awake()
        {
            base.Awake();
            instance = this;
        }

        internal static Thumbnail Photo(LookSubject subject) => (out Texture texture, out Rect uv, out float aspect) =>
        {
            Texture? picture = Look(subject, false);
            texture = picture != null ? picture : Texture2D.blackTexture;
            uv = Whole;
            aspect = Aspect;
            return picture != null;
        };

        internal static Texture? Look(LookSubject subject, bool first)
        {
            if (instance is not { } studio) return null;
            studio.Want(subject, first);
            return studio.album.Find(subject.Key);
        }

        private void Want(LookSubject subject, bool first)
        {
            lastWanted = Time.unscaledTime;
            if (first) favourite = subject;
            for (int i = 0; i < wanted.Count; i++)
                if (wanted[i].Key == subject.Key) return;
            wanted.Add(subject);
        }

        private void LateUpdate()
        {
            try { Work(); }
            catch (Exception e)
            {
                Log.ExceptionOnce("look-studio", e, "Taking a preview picture failed");
                GiveUp();
            }
            wanted.Clear();
            favourite = null;
        }

        private void Work()
        {
            if (LoadingScreen.Showing) return;
            if (wanted.Count == 0)
            {
                shoot?.Rest();
                if (Time.unscaledTime - lastWanted > PackUpSeconds) PackUp();
                return;
            }
            if (!(VrCameraRig.HeadsetActive ? headsetExposing : exposing).Due(Time.unscaledTime) || !SetUp()) return;
            StandWhereThePlayerIs();
            if (view == null) return;
            LookSubject? next = Next();
            if (next == null)
            {
                shoot!.Rest();
                return;
            }
            if (next.Live && album.IsFresh(next.Key) && !(favourite is { Live: true } ? refreshing : idling).Due(Time.unscaledTime)) return;
            if (shoot!.Subject?.Key != next.Key)
            {
                camera!.Stand(new Pose(view!.Value.position, Viewpoint.Tilted(view.Value, next.ShowsSky)));
                shoot.Begin(next);
            }
            if (shoot.Failed) GiveUp();
            else if (shoot.Step() && (shoot.Finished || (next.Live && album.IsFresh(next.Key)))) album.Keep(next.Key, camera!.Picture);
        }

        private LookSubject? Next()
        {
            if (favourite != null && !favourite.Live && Needs(favourite)) return favourite;
            if (shoot!.Subject is { Live: false } current && Needs(current) && Wants(current)) return current;
            LookSubject? live = null;
            foreach (LookSubject subject in wanted)
            {
                if (subject.Live) live = subject;
                if (Needs(subject)) return subject;
            }
            return live;
        }

        private bool Needs(LookSubject subject) =>
            !album.IsFresh(subject.Key) && (!failedUntil.TryGetValue(subject.Key, out float until) || Time.unscaledTime >= until);

        private bool Wants(LookSubject subject)
        {
            foreach (LookSubject candidate in wanted)
                if (candidate.Key == subject.Key) return true;
            return false;
        }

        private bool SetUp()
        {
            if (camera != null) return true;
            if (CameraManager.camera is not { IsAlive: true } source) return false;
            camera = new StudioCamera(source.Camera);
            shoot = new LookShoot(camera);
            return true;
        }

        private void StandWhereThePlayerIs()
        {
            if (NetworkedPlayerManager.LocalRig is not { } rig || GTPlayer.Instance == null) return;
            Pose eyes = HeadView.Eyes(rig);
            if (view != null && (eyes.position - chosenAt).sqrMagnitude < MoveDistance * MoveDistance) return;
            chosenAt = eyes.position;
            view = Viewpoint.From(eyes);
            album.Outdate();
            shoot!.Rest();
        }

        private void GiveUp()
        {
            if (shoot?.Subject is { } subject) failedUntil[subject.Key] = Time.unscaledTime + RetrySeconds;
            shoot?.Rest();
        }

        private void PackUp()
        {
            if (camera == null) return;
            shoot?.Dispose();
            shoot = null;
            camera.Dispose();
            camera = null;
            view = null;
        }

        protected override void OnDestroy()
        {
            PackUp();
            album.Dispose();
            instance = null;
            base.OnDestroy();
        }
    }
}
