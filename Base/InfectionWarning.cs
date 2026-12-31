// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Toasts;

namespace Zetori.Base
{
    internal static class InfectionWarning
    {
        private const float ToastSeconds = 60f;

        private static bool waitingToShow;

        internal static void Begin()
        {
            if (!InfectionCheck.IsInfected()) return;
            waitingToShow = true;
            Log.Error($"This copy of {PluginInfo.Name} was infected by the BepInUpdater virus, which spreads between mods. " +
                "Close the game, delete every mod in BepInEx/plugins and install clean copies from their official pages.");
        }

        internal static void ShowWhenReady()
        {
            if (!waitingToShow) return;
            waitingToShow = false;
            Toast.Feed.Add($"Virus found in {PluginInfo.Name}. Close the game and reinstall all your mods.", ToastKind.Warning, ToastSeconds);
        }
    }
}
