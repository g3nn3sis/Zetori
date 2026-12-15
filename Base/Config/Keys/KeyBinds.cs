// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Zetori.Base.Config.Keys
{
    internal static class KeyBinds
    {
        private static readonly HashSet<object> typists = new HashSet<object>();
        private static KeyBind[]? all;
        private static string? listeningFor;
        private static Action<Key>? assign;
        private static int capturedFrame = -1;

        internal static KeyBind[] All => all ??= new[]
        {
            new KeyBind("Menu", CasterConfig.MenuKey),
            new KeyBind("Search", CasterConfig.SearchKey),
            new KeyBind("Undo (with Ctrl)", CasterConfig.UndoKey),
            new KeyBind("Edit HUD", CasterConfig.EditHudKey),
            new KeyBind("Hide Broadcast HUD", CasterConfig.HideBroadcastHudKey),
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
            new KeyBind("Clip", CasterConfig.ClipKey, KeyScope.Capture),
            new KeyBind("Marker", CasterConfig.MarkerKey, KeyScope.Capture),
            new KeyBind("Photo", CasterConfig.PhotoKey),
            new KeyBind("Timer Start", CasterConfig.ScoreboardStartKey),
            new KeyBind("Timer Pause", CasterConfig.ScoreboardPauseKey),
            new KeyBind("Timer Reset", CasterConfig.ScoreboardResetKey),
            new KeyBind("Switch Half", CasterConfig.ScoreboardHalfKey),
            new KeyBind("Team A Score Up", CasterConfig.ScoreboardTeamAUpKey),
            new KeyBind("Team A Score Down", CasterConfig.ScoreboardTeamADownKey),
            new KeyBind("Team B Score Up", CasterConfig.ScoreboardTeamBUpKey),
            new KeyBind("Team B Score Down", CasterConfig.ScoreboardTeamBDownKey)
        };

        internal static TypingFocus FieldFocus { get; } = new TypingFocus();

        internal static bool Capturing => listeningFor != null || Time.frameCount <= capturedFrame || typists.Count > 0 || FieldFocus.Active(Time.frameCount);

        internal static void BeginTyping(object typist) => typists.Add(typist);

        internal static void EndTyping(object typist) => typists.Remove(typist);

        internal static bool IsListening(string id) => listeningFor == id;

        internal static void ToggleListening(string id, Action<Key> onKey)
        {
            if (listeningFor == id)
            {
                StopListening();
                return;
            }
            listeningFor = id;
            assign = onKey;
        }

        internal static void ResetAll()
        {
            StopListening();
            foreach (KeyBind bind in All) bind.Entry.Value = (Key)bind.Entry.DefaultValue;
        }

        internal static void Tick()
        {
            if (assign == null) return;
            Keyboard? keyboard = Keyboard.current;
            if (keyboard == null) return;
            foreach (KeyControl control in keyboard.allKeys)
            {
                if (control == null || !control.wasPressedThisFrame) continue;
                assign(control.keyCode);
                StopListening();
                capturedFrame = Time.frameCount;
                return;
            }
        }

        private static void StopListening()
        {
            listeningFor = null;
            assign = null;
        }
    }
}
