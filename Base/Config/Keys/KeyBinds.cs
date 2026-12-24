// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;

namespace Zetori.Base.Config.Keys
{
    internal static class KeyBinds
    {
        private static readonly KeyBindingManager Capture = new KeyBindingManager();
        private static KeyBind[]? all;

        internal static KeyBind[] All => all ??= new[]
        {
            new KeyBind("Menu", CasterConfig.MenuKey),
            new KeyBind("Search", CasterConfig.SearchKey),
            new KeyBind("Undo (with Ctrl)", CasterConfig.UndoKey),
            new KeyBind("Edit HUD", CasterConfig.EditHudKey),
            new KeyBind("VR Preview", CasterConfig.VrPreviewKey),
            new KeyBind("VR Tablet", CasterConfig.VrPreviewPanelKey),
            new KeyBind("Camera Tablet", CasterConfig.VrPreviewCameraKey),
            new KeyBind("Hide Broadcast HUD", CasterConfig.HideBroadcastHudKey),
            new KeyBind("Framing", CasterConfig.Framing.ToggleKey),
            new KeyBind("Framing Guides", CasterConfig.Framing.GuideKey),
            new KeyBind("Letterbox", CasterConfig.Letterbox.ToggleKey),
            new KeyBind("Ducking", CasterConfig.Ducking.ToggleKey),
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
            new KeyBind("Marker", CasterConfig.MarkerKey, KeyScope.Recording),
            new KeyBind("Timer Start", CasterConfig.ScoreboardStartKey),
            new KeyBind("Timer Pause", CasterConfig.ScoreboardPauseKey),
            new KeyBind("Timer Reset", CasterConfig.ScoreboardResetKey),
            new KeyBind("Switch Half", CasterConfig.ScoreboardHalfKey),
            new KeyBind("Team A Score Up", CasterConfig.ScoreboardTeamAUpKey),
            new KeyBind("Team A Score Down", CasterConfig.ScoreboardTeamADownKey),
            new KeyBind("Team B Score Up", CasterConfig.ScoreboardTeamBUpKey),
            new KeyBind("Team B Score Down", CasterConfig.ScoreboardTeamBDownKey)
        };

        internal static bool Capturing => Capture.Capturing || UI.DesktopHost.Instance.Typing;

        internal static bool Captures(Key key) => Capturing || UI.DesktopHost.Instance.Navigating &&
            key is Key.Tab or Key.Space or Key.Enter or Key.NumpadEnter or Key.Escape or Key.LeftArrow or Key.RightArrow or Key.UpArrow or Key.DownArrow;

        internal static bool CanNavigate(object panel) => Capture.CanNavigate(panel);

        internal static void BeginTyping(object typist) => Capture.BeginTyping(typist);

        internal static void EndTyping(object typist) => Capture.EndTyping(typist);

        internal static bool KeepListening(string id) => Capture.KeepListening(id);

        internal static void ToggleListening(string id, Action<Key> onKey) => Capture.ToggleListening(id, onKey);

        internal static void ResetAll()
        {
            Capture.StopListening();
            foreach (KeyBind bind in All) bind.Entry.Value = (Key)bind.Entry.DefaultValue;
        }

        internal static void Tick() => Capture.Tick();
    }
}
