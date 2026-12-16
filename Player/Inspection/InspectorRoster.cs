// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using Photon.Realtime;
using UnityEngine;
using Zetori.TagManager;
using Zetori.UI;

namespace Zetori.Player.Inspection
{
    internal sealed class InspectorRoster
    {
        private const float RefreshInterval = 0.5f;
        private const float AimTolerance = 0.055f;
        private const float BodyRadius = 0.28f;
        private const float HeadRadius = 0.19f;

        private readonly List<VRRig> rigs = new List<VRRig>();
        private readonly List<string> names = new List<string>();
        private Room? room;
        private float nextRefresh;
        private int lastFrame = -1;
        private bool pressed;
        private string? selectedKey;
        private int selectedActor;

        internal IReadOnlyList<string> Names => names;

        internal int Selected { get; private set; }

        internal bool Missed { get; private set; }

        internal VRRig? Current
        {
            get
            {
                if (Selected < 0 || Selected >= rigs.Count || room != LiveRoom.Current) return null;
                VRRig rig = rigs[Selected];
                return rig != null && rig.Creator != null && rig.Creator.InRoom && rig.Creator.ActorNumber == selectedActor ? rig : null;
            }
        }

        internal void Refresh(bool headset)
        {
            Room? current = LiveRoom.Current;
            if (room != current || Time.unscaledTime >= nextRefresh)
            {
                if (room != current)
                {
                    room = current;
                    selectedKey = null;
                    Missed = false;
                }
                nextRefresh = Time.unscaledTime + RefreshInterval;
                rigs.Clear();
                names.Clear();
                int index = -1;
                if (current != null)
                {
                    foreach (VRRig rig in LiveRoom.PlayersLocalFirst())
                    {
                        if (PlayerKey.Of(rig) == selectedKey) index = rigs.Count;
                        rigs.Add(rig);
                        string name = TagManagerControl.NameOf(rig.Creator);
                        string title = headset ? DisplayFormat.NoParse(name) : name;
                        names.Add(rig.isOfflineVRRig ? title : $"{title}  #{rig.Creator.ActorNumber}");
                    }
                }
                if (index < 0 && selectedKey == null && rigs.Count > 0) index = 0;
                Selected = index;
                if (index >= 0) Remember(index);
            }
            if (headset) CheckPointer();
        }

        internal void Select(int index)
        {
            Missed = false;
            Remember(index);
        }

        private void Remember(int index)
        {
            if (index < 0 || index >= rigs.Count) return;
            VRRig rig = rigs[index];
            if (rig == null || rig.Creator == null || !rig.Creator.InRoom) return;
            Selected = index;
            selectedKey = PlayerKey.Of(rig);
            selectedActor = rig.Creator.ActorNumber;
        }

        private void CheckPointer()
        {
            ControllerInputPoller? input = ControllerInputPoller.instance;
            bool down = input != null && input.rightControllerTriggerButton;
            if (down && !pressed && lastFrame == Time.frameCount - 1)
            {
                int index = PointedPlayer();
                Missed = index < 0;
                if (!Missed) Select(index);
            }
            lastFrame = Time.frameCount;
            pressed = down;
        }

        private int PointedPlayer()
        {
            GTPlayer? player = GTPlayer.Instance;
            GorillaTagger? tagger = GorillaTagger.Instance;
            if (player == null || player.mainCamera == null || tagger == null || tagger.rightHandTriggerCollider == null) return -1;
            Vector3 eye = player.mainCamera.transform.position;
            Vector3 direction = (tagger.rightHandTriggerCollider.transform.position - eye).normalized;
            float best = float.PositiveInfinity;
            int result = -1;
            for (int i = 0; i < rigs.Count; i++)
            {
                VRRig rig = rigs[i];
                if (!LiveRoom.IsRemote(rig)) continue;
                float score = AimScore(eye, direction, rig.transform.position, BodyRadius * rig.scaleFactor);
                if (rig.headMesh != null) score = Mathf.Min(score, AimScore(eye, direction, rig.headMesh.transform.position, HeadRadius * rig.scaleFactor));
                if (score >= best) continue;
                best = score;
                result = i;
            }
            return result;
        }

        private static float AimScore(Vector3 eye, Vector3 direction, Vector3 position, float radius)
        {
            Vector3 offset = position - eye;
            float depth = Vector3.Dot(direction, offset);
            if (depth <= 0f) return float.PositiveInfinity;
            float miss = (offset - direction * depth).magnitude;
            if (miss > radius + depth * AimTolerance) return float.PositiveInfinity;
            if (Physics.Linecast(eye, position, GTPlayer.LocomotionEnabledLayers, QueryTriggerInteraction.Ignore)) return float.PositiveInfinity;
            return Mathf.Max(0f, miss - radius) / depth + depth * 0.0001f;
        }
    }
}
