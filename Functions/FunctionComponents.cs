// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Speech;
using Zetori.Cheats;
using Zetori.GameCamera;
using Zetori.GameCamera.Photo;
using Zetori.GameCamera.Webs;
using Zetori.History;
using Zetori.Hud.Overlays;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.NameTags;
using Zetori.Player.Movement;
using Zetori.Player.Performance;
using Zetori.Replay;
using Zetori.Sky;
using Zetori.TagManager;
using Zetori.World;
using Zetori.Zfx;

namespace Zetori.Functions
{
    internal static class FunctionComponents
    {
        private static readonly Dictionary<Type, FunctionId[]> Users = new Dictionary<Type, FunctionId[]>
        {
            [typeof(CameraManager)] = new[] { FunctionId.Camera, FunctionId.VrCamera, FunctionId.Casting, FunctionId.Replay },
            [typeof(PhotoCapture)] = new[] { FunctionId.Camera, FunctionId.VrCamera, FunctionId.Replay },
            [typeof(ZfxController)] = new[] { FunctionId.Zfx },
            [typeof(SkyController)] = new[] { FunctionId.Sky },
            [typeof(TimeHold)] = new[] { FunctionId.World, FunctionId.Sky },
            [typeof(ReplaySession)] = new[] { FunctionId.Replay },
            [typeof(NameTag)] = new[] { FunctionId.NameTags },
            [typeof(MicOutput)] = new[] { FunctionId.Voice, FunctionId.Referee },
            [typeof(TypedSpeech)] = new[] { FunctionId.Voice },
            [typeof(SoundboardPlayer)] = new[] { FunctionId.Voice },
            [typeof(GorillaController)] = new[] { FunctionId.Flight },
            [typeof(WebMarkers)] = new[] { FunctionId.Casting },
            [typeof(Leaderboard)] = new[] { FunctionId.Casting },
            [typeof(Scoreboard)] = new[] { FunctionId.Casting, FunctionId.Referee },
            [typeof(KillFeed)] = new[] { FunctionId.Casting },
            [typeof(ClosestLava)] = new[] { FunctionId.Casting },
            [typeof(MiniMap)] = new[] { FunctionId.Casting },
            [typeof(TagManagerControl)] = new[] { FunctionId.Referee },
            [typeof(AutoRefController)] = new[] { FunctionId.Referee },
            [typeof(ZoneBoxes)] = new[] { FunctionId.Referee },
            [typeof(RefereeDictation)] = new[] { FunctionId.Referee },
            [typeof(RefereeVoice)] = new[] { FunctionId.Referee },
            [typeof(CheatAlerts)] = new[] { FunctionId.Safety },
            [typeof(PlayerHistory)] = new[] { FunctionId.Profile },
            [typeof(SessionStats)] = new[] { FunctionId.Profile },
            [typeof(FrameMonitor)] = new[] { FunctionId.Profile }
        };

        internal static bool Wanted(Type component)
        {
            if (!Users.TryGetValue(component, out FunctionId[]? functions)) return true;
            foreach (FunctionId function in functions)
                if (FunctionLoader.IsLoaded(function)) return true;
            return false;
        }
    }
}
