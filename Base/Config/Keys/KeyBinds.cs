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
            new KeyBind("Menu", CasterConfig.MenuKey, KeyTopic.Zetori),
            new KeyBind("Search", CasterConfig.SearchKey, KeyTopic.Zetori),
            new KeyBind("Undo (with Ctrl)", CasterConfig.UndoKey, KeyTopic.Zetori),
            new KeyBind("Edit HUD", CasterConfig.EditHudKey, KeyTopic.Zetori),
            new KeyBind("VR Preview", CasterConfig.VrPreviewKey, KeyTopic.Headset),
            new KeyBind("VR Tablet", CasterConfig.VrPreviewPanelKey, KeyTopic.Headset),
            new KeyBind("Camera Tablet", CasterConfig.VrPreviewCameraKey, KeyTopic.Headset),
            new KeyBind("Hide Broadcast HUD", CasterConfig.HideBroadcastHudKey, KeyTopic.Zetori),
            new KeyBind("Framing", CasterConfig.Framing.ToggleKey, KeyTopic.Picture),
            new KeyBind("Framing Guides", CasterConfig.Framing.GuideKey, KeyTopic.Picture),
            new KeyBind("Letterbox", CasterConfig.Letterbox.ToggleKey, KeyTopic.Picture),
            new KeyBind("Ducking", CasterConfig.Ducking.ToggleKey, KeyTopic.Players),
            new KeyBind("Next Player", CasterConfig.NextPlayerKey, KeyTopic.Players),
            new KeyBind("Previous Player", CasterConfig.PreviousPlayerKey, KeyTopic.Players),
            new KeyBind("Hold To Talk", CasterConfig.PushToTalkKey, KeyTopic.Players),
            new KeyBind("Orbit Left", CasterConfig.OrbitLeftKey, KeyTopic.Orbit, KeyScope.SpectatorCamera),
            new KeyBind("Orbit Right", CasterConfig.OrbitRightKey, KeyTopic.Orbit, KeyScope.SpectatorCamera),
            new KeyBind("Orbit Up", CasterConfig.OrbitUpKey, KeyTopic.Orbit, KeyScope.SpectatorCamera),
            new KeyBind("Orbit Down", CasterConfig.OrbitDownKey, KeyTopic.Orbit, KeyScope.SpectatorCamera),
            new KeyBind("Reset Orbit", CasterConfig.OrbitResetKey, KeyTopic.Orbit, KeyScope.SpectatorCamera),
            new KeyBind("Web Next Node", CasterConfig.WebNextNodeKey, KeyTopic.Web, KeyScope.WebCamera),
            new KeyBind("Web Previous Node", CasterConfig.WebPreviousNodeKey, KeyTopic.Web, KeyScope.WebCamera),
            new KeyBind("Web Place Node", CasterConfig.WebPlaceNodeKey, KeyTopic.Web, KeyScope.WebCamera),
            new KeyBind("Web Remove Node", CasterConfig.WebRemoveNodeKey, KeyTopic.Web, KeyScope.WebCamera),
            new KeyBind("Fly Forward", CasterConfig.FlyForwardKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("Fly Back", CasterConfig.FlyBackKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("Fly Left", CasterConfig.FlyLeftKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("Fly Right", CasterConfig.FlyRightKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("Fly Up", CasterConfig.FlyUpKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("Fly Down", CasterConfig.FlyDownKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("No Clip", CasterConfig.NoClipKey, KeyTopic.Flying, KeyScope.Flying),
            new KeyBind("Replay Pause", CasterConfig.ReplayPauseKey, KeyTopic.Replays, KeyScope.Replay),
            new KeyBind("Replay Timeline", CasterConfig.ReplayTimelineKey, KeyTopic.Replays, KeyScope.Replay),
            new KeyBind("Frame Back", CasterConfig.FrameBackKey, KeyTopic.Replays, KeyScope.Replay),
            new KeyBind("Frame Forward", CasterConfig.FrameForwardKey, KeyTopic.Replays, KeyScope.Replay),
            new KeyBind("Marker", CasterConfig.MarkerKey, KeyTopic.Replays, KeyScope.Recording),
            new KeyBind("Timer Start", CasterConfig.ScoreboardStartKey, KeyTopic.Match),
            new KeyBind("Timer Pause", CasterConfig.ScoreboardPauseKey, KeyTopic.Match),
            new KeyBind("Timer Reset", CasterConfig.ScoreboardResetKey, KeyTopic.Match),
            new KeyBind("Switch Half", CasterConfig.ScoreboardHalfKey, KeyTopic.Match),
            new KeyBind("Team A Score Up", CasterConfig.ScoreboardTeamAUpKey, KeyTopic.Match),
            new KeyBind("Team A Score Down", CasterConfig.ScoreboardTeamADownKey, KeyTopic.Match),
            new KeyBind("Team B Score Up", CasterConfig.ScoreboardTeamBUpKey, KeyTopic.Match),
            new KeyBind("Team B Score Down", CasterConfig.ScoreboardTeamBDownKey, KeyTopic.Match)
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
