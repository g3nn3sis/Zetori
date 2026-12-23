// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.UI;

namespace Zetori.Functions
{
    internal static class FunctionLoader
    {
        private static readonly Func<FunctionId, bool> Loaded = IsLoaded;

        internal static int LoadedCount
        {
            get
            {
                int count = 0;
                foreach (FunctionInfo function in FunctionCatalog.All)
                    if (IsLoaded(function.Id)) count++;
                return count;
            }
        }

        internal static Experience? Experience => Experiences.Current(Loaded);

        internal static int HeldCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < CasterConfig.Functions.Length; i++)
                    if (!CasterConfig.Functions[i].Value && Hold((FunctionId)i) != null) count++;
                return count;
            }
        }

        internal static bool IsLoaded(FunctionId id) => CasterConfig.Functions[(int)id].Value || Hold(id) != null;

        internal static bool Shows(PanelId panel) => FunctionCatalog.Shows(panel, Loaded);

        internal static string? Hold(FunctionId id) => id switch
        {
            FunctionId.Replay when ReplaySession.IsReplaying => "Close the replay first.",
            FunctionId.Replay when ReplaySession.IsRecording => "Stop recording first.",
            FunctionId.Replay when ReplaySession.IsSaving => "A replay is still saving.",
            FunctionId.Replay when ReplaySession.IsLoading => "A replay is still loading.",
            FunctionId.Referee when AutoRefController.IsRunning => "Stop the match first.",
            _ => null
        };

        internal static void Set(FunctionId id, bool load) => CasterConfig.Functions[(int)id].Value = load;

        internal static void LoadFor(PanelId panel)
        {
            if (Shows(panel)) return;
            foreach (FunctionInfo function in FunctionCatalog.All)
            {
                if (Array.IndexOf(function.Panels, panel) < 0) continue;
                Set(function.Id, true);
                return;
            }
        }

        internal static void Use(Experience experience)
        {
            foreach (FunctionInfo function in FunctionCatalog.All) Set(function.Id, experience.Loads(function.Id));
        }
    }
}
