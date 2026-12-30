// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Speech;
using Zetori.Base.Config;
using Zetori.Cheats;
using Zetori.Cheats.Signals;
using Zetori.DiscordRichPresence;
using Zetori.Functions;
using Zetori.GameCamera;
using Zetori.GameCamera.Webs;
using Zetori.Hud.Editing;
using Zetori.Hud.Overlays;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.NameTags;
using Zetori.Player;
using Zetori.Player.Local;
using Zetori.Player.Movement;
using Zetori.Player.Performance;
using Zetori.Player.Voice;
using Zetori.Replay;
using Zetori.Replay.Library;
using Zetori.Shared.Assets;
using Zetori.Sky;
using Zetori.TagManager;
using Zetori.UI;
using Zetori.UI.Tips;
using Zetori.UI.Toasts;
using Zetori.UI.Toasts.Spatial;
using Zetori.World;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Shaders;

namespace Zetori.Base
{
    internal static class ComponentOrder
    {
        private static readonly Type[] Sequence =
        {
            typeof(FunctionHost),
            typeof(CoreUI),
            typeof(WebMarkers),
            typeof(ReplaySession),
            typeof(ReplayLibrary),
            typeof(CheatSignals),
            typeof(GorillaController),
            typeof(LocalPlayerManager),
            typeof(MicrophoneDeviceWatcher),
            typeof(NetworkedPlayerManager),
            typeof(PlayerVolume),
            typeof(VoiceJoinLog),
            typeof(RigTeleport),
            typeof(ZetoriUsers),
            typeof(AssetManager),
            typeof(CheatAlerts),
            typeof(ClosestLava),
            typeof(KillFeed),
            typeof(Leaderboard),
            typeof(MiniMap),
            typeof(NameTag),
            typeof(Scoreboard),
            typeof(TagManagerControl),
            typeof(CameraManager),
            typeof(SkyController),
            typeof(ZfxController),
            typeof(EffectController),
            typeof(DiscordRPCManager),
            typeof(DiscordRPCStateManager),
            typeof(CasterConfigSaver),
            typeof(TimeHold),
            typeof(RoomToasts),
            typeof(HeadsetToasts),
            typeof(HeadsetTip),
            typeof(FrameMonitor),
            typeof(MicOutput),
            typeof(TypedSpeech),
            typeof(SoundboardPlayer),
            typeof(HudEditor),
            typeof(AutoRefController),
            typeof(ZoneBoxes),
            typeof(RefereeDictation),
            typeof(RefereeVoice)
        };

        internal static int Of(Type component)
        {
            int index = Array.IndexOf(Sequence, component);
            return index < 0 ? Sequence.Length : index;
        }
    }
}
