// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Replay;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.Player
{
    internal sealed class NetworkedPlayerManager : ObjectComponent
    {
        private static readonly Key[] OtherPlayerKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };
        private const int ShiftedPlayerOffset = 10;
        internal const int KeyedOtherPlayers = 19;
        private const float PollInterval = 1.5f;

        private static int selectedPlayerIndex;

        internal static RigRoster ActiveRigs { get; private set; } = RigRoster.Empty;

        internal static VRRig? SelectedPlayer { get; private set; }

        internal static bool RegisterNewRigs { get => CasterConfig.RegisterNewRigs.Value; set => CasterConfig.RegisterNewRigs.Value = value; }

        internal static float BodyLerping { get => CasterConfig.BodyLerping.Value; set => CasterConfig.BodyLerping.Value = value; }

        internal void Start()
        {
            InvokeRepeating(nameof(PollNewRigs), 0f, PollInterval);
            VRRigCache.OnActiveRigsChanged += PollNewRigs;
            WatchSetting(CasterConfig.BodyLerping, ApplyBodyLerping);
        }

        protected override void OnDestroy()
        {
            VRRigCache.OnActiveRigsChanged -= PollNewRigs;
            ActiveRigs = RigRoster.Empty;
            SelectedPlayer = null;
            selectedPlayerIndex = 0;
            base.OnDestroy();
        }

        internal void LateUpdate()
        {
            if (GTPlayer.Instance == null) return;
            RigRoster rigs = ActiveRigs;
            if (rigs.Count == 0)
            {
                SelectedPlayer = null;
                return;
            }
            if (SelectedPlayer == null) SwitchPlayerIndex(0);
            else
            {
                int position = rigs.IndexOf(SelectedPlayer);
                if (position >= 0) selectedPlayerIndex = position;
                else SwitchPlayerIndex(selectedPlayerIndex);
            }
            if (ReplaySession.IsReplaying) return;

            if (TryReadPlayerKey(out int otherIndex))
            {
                if (otherIndex == LocalPlayerKey) SelectLocalPlayer();
                else SelectOtherPlayer(otherIndex);
                return;
            }
            if (CasterConfig.KeyPressed(CasterConfig.NextPlayerKey))
            {
                SwitchPlayerIndex((selectedPlayerIndex + 1) % rigs.Count);
            }
            else if (CasterConfig.KeyPressed(CasterConfig.PreviousPlayerKey))
            {
                SwitchPlayerIndex((selectedPlayerIndex - 1 + rigs.Count) % rigs.Count);
            }
        }

        internal const int LocalPlayerKey = -1;

        internal static bool TryReadPlayerKey(out int otherIndex)
        {
            otherIndex = LocalPlayerKey;
            bool flying = Mouse.current is Mouse mouse && mouse.rightButton.isPressed;
            bool shifted = !flying && (CasterConfig.KeyHeld(Key.LeftShift) || CasterConfig.KeyHeld(Key.RightShift));
            if (CasterConfig.KeyPressed(Key.Digit0))
            {
                if (shifted) otherIndex = ShiftedPlayerOffset - 1;
                return true;
            }
            for (int i = 0; i < OtherPlayerKeys.Length; i++)
            {
                if (!CasterConfig.KeyPressed(OtherPlayerKeys[i])) continue;
                otherIndex = shifted ? ShiftedPlayerOffset + i : i;
                return true;
            }
            return false;
        }

        private void PollNewRigs()
        {
            if (!RegisterNewRigs) return;
            try
            {
                ActiveRigs = new RigRoster(VRRigCache.ActiveRigs);
                ApplyBodyLerping();
            }
            catch (Exception e) { Log.ExceptionOnce("poll-rigs", e, "Reading the active rigs failed"); }
        }

        private static void ApplyBodyLerping()
        {
            VRRig? local = LocalRig;
            if (local == null) return;
            foreach (VRRig rig in ActiveRigs)
            {
                if (rig == null || rig == local) continue;
                rig.lerpValueBody = local.lerpValueBody * BodyLerping;
                rig.lerpValueFingers = local.lerpValueFingers * BodyLerping;
            }
        }

        internal static VRRig? LocalRig => GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;

        private static void SelectLocalPlayer()
        {
            VRRig? local = LocalRig;
            if (local != null) Spectate(local);
        }

        internal static bool IsOtherPlayer(VRRig? rig) => rig != null && !rig.isOfflineVRRig;

        private static void SelectOtherPlayer(int otherIndex)
        {
            RigRoster rigs = ActiveRigs;
            int seen = 0;
            for (int i = 0; i < rigs.Count; i++)
            {
                if (!IsOtherPlayer(rigs[i])) continue;
                if (seen == otherIndex) { SwitchPlayerIndex(i); return; }
                seen++;
            }
        }

        internal static void Spectate(VRRig rig)
        {
            RigRoster rigs = ActiveRigs;
            int index = rigs.IndexOf(rig);
            if (index >= 0) SwitchPlayerIndex(index);
        }

        private static void SwitchPlayerIndex(int index)
        {
            RigRoster rigs = ActiveRigs;
            if (rigs.Count == 0) return;
            selectedPlayerIndex = Mathf.Clamp(index, 0, rigs.Count - 1);
            VRRig rig = rigs[selectedPlayerIndex];
            if (rig == SelectedPlayer) return;
            SelectedPlayer = rig;
            if (rig != null) Log.Info($"Spectating {rig.playerNameVisible}.");
        }
    }
}
