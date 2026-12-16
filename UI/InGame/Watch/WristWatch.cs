// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Mic.Soundboard;
using Zetori.Music;
using Zetori.Shared.Vr;
using Zetori.UI.Sounds;

namespace Zetori.UI.InGame.Watch
{
    internal sealed class WristWatch : IDisposable
    {
        private readonly WatchTouch touch = new WatchTouch();
        private readonly Action<PanelId> open;
        private VRRig? wearer;
        private GorillaIK? ik;
        private InGameModel? model;
        private WatchFace? face;
        private bool failed;
        private bool right;

        internal WristWatch(Action<PanelId> open) => this.open = open;

        internal void Tick(GorillaTagger tagger, GTPlayer player, HandGrip grip, float now)
        {
            if (!CasterConfig.WristWatch.Value)
            {
                if (model != null) Dispose();
                failed = false;
                return;
            }
            if (failed) return;
            try
            {
                if (face != null && face.Sport != CasterConfig.WatchSportCase.Value) Dispose();
                if (wearer != tagger.offlineVRRig)
                {
                    wearer = tagger.offlineVRRig;
                    ik = wearer.GetComponent<GorillaIK>();
                }
                if (right != CasterConfig.WatchRightHand.Value) Hide();
                right = CasterConfig.WatchRightHand.Value;
                VrHand hand = right ? grip.Right : grip.Left;
                VrHand other = right ? grip.Left : grip.Right;
                if (grip.Holder != null || !Position(player, hand, out Pose pose))
                {
                    Hide();
                    return;
                }
                model ??= InGameModel.CreateSurface("_Zetori Watch");
                face ??= new WatchFace(model);
                if (!model.Shown)
                {
                    touch.Reset(now);
                    model.Show();
                }
                model.Root.SetPositionAndRotation(pose.position, pose.rotation);
                model.Root.localScale = Vector3.one * (player.scale * CasterConfig.WatchSize.Value);
                if (face.Current == WatchFace.Page.Music && !CasterConfig.MusicEnabled.Value) face.Change(WatchFace.Page.Clock);
                face.Refresh(now);
                Vector3 finger = model.Root.InverseTransformPoint(other.Finger.position);
                int hit = touch.Press(finger.x, finger.y, finger.z, now);
                if (hit == WatchTouch.None || !face.Enabled(hit)) return;
                face.Flash(hit, now);
                InteractionSounds.Play(InteractionCue.Tap);
                if (CasterConfig.InGamePanelHaptics.Value) tagger.StartVibration(other.IsLeft, 0.15f, 0.03f);
                Activate(face, hit);
            }
            catch (Exception e)
            {
                failed = true;
                Dispose();
                Log.ExceptionOnce("vr-watch", e, "Displaying the wristwatch failed");
            }
        }

        private bool Position(GTPlayer player, VrHand hand, out Pose pose)
        {
            pose = default;
            Transform head = player.mainCamera != null ? player.mainCamera.transform : player.headCollider.transform;
            Transform? elbow = ik == null ? null : right ? ik.rightLowerArm : ik.leftLowerArm;
            Transform? joint = ik == null ? null : right ? ik.rightHand : ik.leftHand;
            Vector3 wrist = joint == null ? hand.Palm.position : joint.position;
            Vector3 toWrist = wrist - head.position;
            float scale = player.scale;
            if (scale <= 0f || toWrist.y < -0.5f * scale || toWrist.sqrMagnitude < 0.035f * scale * scale
                || Vector3.Dot(toWrist.normalized, head.forward) < 0.67f) return false;
            Vector3 across = elbow != null ? (wrist - elbow.position).normalized : head.right * (right ? -1f : 1f);
            Vector3 axis = right ? -across : across;
            if (Vector3.Dot(axis, head.right) < 0.32f) return false;
            Vector3 center = wrist - across * (0.096f * scale);
            Vector3 forward = Vector3.ProjectOnPlane(center - head.position, axis);
            if (forward.sqrMagnitude < 0.025f * scale * scale) return false;
            forward.Normalize();
            pose = new Pose(center - forward * (0.084f * scale * CasterConfig.WatchSize.Value),
                Quaternion.LookRotation(forward, Vector3.Cross(forward, axis)));
            return true;
        }

        private void Activate(WatchFace view, int button)
        {
            if (view.Current == WatchFace.Page.Music)
            {
                switch (button)
                {
                    case 0: WindowsMusic.Previous(); break;
                    case 1: WindowsMusic.Toggle(); break;
                    case 2: WindowsMusic.Next(); break;
                    case 3: WindowsMusic.Softer(); break;
                    case 4: view.Change(WatchFace.Page.Clock); break;
                    case 5: WindowsMusic.Louder(); break;
                }
                return;
            }
            if (view.Current == WatchFace.Page.Sounds)
            {
                if (button < 3)
                {
                    string file = WatchFace.Sound(button);
                    if (Array.IndexOf(SoundLibrary.Files, file) >= 0) SoundboardPlayer.Play(file);
                }
                else if (button == 3) SoundboardPlayer.Stop();
                else if (button == 4) view.Change(WatchFace.Page.Clock);
                else open(PanelId.Watch);
            }
            else if (button == 3)
            {
                if (CasterConfig.MusicEnabled.Value) view.Change(WatchFace.Page.Music);
                else open(PanelId.Watch);
            }
            else if (button == 4) view.Change(view.Current == WatchFace.Page.Clock ? WatchFace.Page.Apps : WatchFace.Page.Clock);
            else if (view.Current == WatchFace.Page.Clock) open(PanelId.Main);
            else if (button == 2) view.Change(WatchFace.Page.Sounds);
            else open(button switch
            {
                0 => PanelId.Main,
                1 => PanelId.Community,
                _ => PanelId.Watch
            });
        }

        internal void SetHiddenFromView(bool hidden)
        {
            if (model != null && model.Shown) model.SetHiddenFromView(hidden);
        }

        internal void Hide()
        {
            if (model == null || !model.Shown) return;
            model.Hide();
            face?.Change(WatchFace.Page.Clock);
        }

        public void Dispose()
        {
            model?.Dispose();
            model = null;
            face = null;
            wearer = null;
            ik = null;
        }
    }
}
