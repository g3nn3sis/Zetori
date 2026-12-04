// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Zetori.Base.Config
{
    internal static class KeyBinds
    {
        private const int NotListening = -1;

        private static KeyBind[]? all;
        private static int listening = NotListening;
        private static int capturedFrame = -1;

        internal static KeyBind[] All => all ??= new[]
        {
            new KeyBind("Menu", CasterConfig.MenuKey),
            new KeyBind("Search", CasterConfig.SearchKey),
            new KeyBind("Next Player", CasterConfig.NextPlayerKey),
            new KeyBind("Previous Player", CasterConfig.PreviousPlayerKey),
            new KeyBind("Hold To Talk", CasterConfig.PushToTalkKey),
            new KeyBind("Orbit Left", CasterConfig.OrbitLeftKey, KeyScope.SpectatorCamera),
            new KeyBind("Orbit Right", CasterConfig.OrbitRightKey, KeyScope.SpectatorCamera),
            new KeyBind("Orbit Up", CasterConfig.OrbitUpKey, KeyScope.SpectatorCamera),
            new KeyBind("Orbit Down", CasterConfig.OrbitDownKey, KeyScope.SpectatorCamera),
            new KeyBind("Reset Orbit", CasterConfig.OrbitResetKey, KeyScope.SpectatorCamera),
            new KeyBind("Web Next Node", CasterConfig.WebNextNodeKey, KeyScope.WebCamera),
            new KeyBind("Web Previous Node", CasterConfig.WebPreviousNodeKey, KeyScope.WebCamera),
            new KeyBind("Web Place Node", CasterConfig.WebPlaceNodeKey, KeyScope.WebCamera),
            new KeyBind("Web Remove Node", CasterConfig.WebRemoveNodeKey, KeyScope.WebCamera),
            new KeyBind("Fly Forward", CasterConfig.FlyForwardKey, KeyScope.Flying),
            new KeyBind("Fly Back", CasterConfig.FlyBackKey, KeyScope.Flying),
            new KeyBind("Fly Left", CasterConfig.FlyLeftKey, KeyScope.Flying),
            new KeyBind("Fly Right", CasterConfig.FlyRightKey, KeyScope.Flying),
            new KeyBind("Fly Up", CasterConfig.FlyUpKey, KeyScope.Flying),
            new KeyBind("Fly Down", CasterConfig.FlyDownKey, KeyScope.Flying),
            new KeyBind("No Clip", CasterConfig.NoClipKey, KeyScope.Flying),
            new KeyBind("Replay Pause", CasterConfig.ReplayPauseKey, KeyScope.Replay),
            new KeyBind("Replay Timeline", CasterConfig.ReplayTimelineKey, KeyScope.Replay),
            new KeyBind("Frame Back", CasterConfig.FrameBackKey, KeyScope.Replay),
            new KeyBind("Frame Forward", CasterConfig.FrameForwardKey, KeyScope.Replay),
            new KeyBind("Clip", CasterConfig.ClipKey),
            new KeyBind("Marker", CasterConfig.MarkerKey),
            new KeyBind("Photo", CasterConfig.PhotoKey),
            new KeyBind("Timer Start", CasterConfig.ScoreboardStartKey),
            new KeyBind("Timer Pause", CasterConfig.ScoreboardPauseKey),
            new KeyBind("Timer Reset", CasterConfig.ScoreboardResetKey),
            new KeyBind("Team A Score Up", CasterConfig.ScoreboardTeamAUpKey),
            new KeyBind("Team A Score Down", CasterConfig.ScoreboardTeamADownKey),
            new KeyBind("Team B Score Up", CasterConfig.ScoreboardTeamBUpKey),
            new KeyBind("Team B Score Down", CasterConfig.ScoreboardTeamBDownKey)
        };

        internal static bool Capturing => listening != NotListening || Time.frameCount <= capturedFrame || Typing;

        internal static bool Typing { get; set; }

        internal static bool IsListening(int index) => listening == index;

        internal static void ToggleListening(int index) => listening = listening == index ? NotListening : index;

        internal static void ResetAll()
        {
            listening = NotListening;
            foreach (KeyBind bind in All) bind.Entry.Value = (Key)bind.Entry.DefaultValue;
        }

        internal static void Tick()
        {
            if (listening == NotListening) return;
            Keyboard? keyboard = Keyboard.current;
            if (keyboard == null) return;
            foreach (KeyControl control in keyboard.allKeys)
            {
                if (control == null || !control.wasPressedThisFrame) continue;
                All[listening].Entry.Value = control.keyCode;
                listening = NotListening;
                capturedFrame = Time.frameCount;
                return;
            }
        }
    }
}
