// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Player.Movement;
using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App
{
    internal static class AppPlaces
    {
        internal const int Count = 3;
        private const int Table = 0, Stump = 1;

        internal static bool Offered => !VrCameraRig.HeadsetActive;

        internal static string Title(int place) => place switch
        {
            Table => "Table",
            Stump => "Stump",
            _ => RigTeleport.SpectatedPlayer is { } player ? PlayerNames.Of(player) : "Camera"
        };

        internal static string About(int place) => place switch
        {
            Table => "Teleport your own gorilla onto the table in Forest.",
            Stump => "Teleport your own gorilla back to where the game spawned you.",
            _ => "Teleport your own gorilla to the player you are watching, or to the camera when you aren't watching anyone."
        };

        internal static IconGraphic? Icon(int place) => place switch
        {
            Table => AppIcons.Table,
            Stump => IconLibrary.Graphic(IconGlyph.Tree),
            _ => IconLibrary.Graphic(RigTeleport.SpectatedPlayer != null ? IconGlyph.Person : IconGlyph.Camera)
        };

        internal static bool Ready(int place) => RigTeleport.Allowed && (place != Stump || LaunchSpawn.Captured);

        internal static void Go(int place)
        {
            if (place == Table) RigTeleport.ToTable();
            else if (place == Stump) RigTeleport.ToStump();
            else RigTeleport.ToView();
        }
    }
}
