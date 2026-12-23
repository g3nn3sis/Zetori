// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Functions;
using Zetori.GameCamera.Vr;
using Zetori.UI.InGame;

namespace Zetori.UI.Panels
{
    internal static class FunctionsPanel
    {
        private const int Columns = 2;

        internal static void Draw(IPanelSurface panel)
        {
            panel.Label(Status());
            DrawExperiences(panel);
            if (panel is InGameSurface) DrawFunctions(panel);
            else if (panel.Fold("Single Functions")) panel.Indented(() => DrawFunctions(panel));
        }

        internal static string Summary() => FunctionLoader.Experience?.Name ?? $"{FunctionLoader.LoadedCount} loaded";

        private static string Status() => FunctionLoader.Experience is Experience experience
            ? $"Loaded: {experience.Name}"
            : $"Loaded: {FunctionLoader.LoadedCount} of {FunctionCatalog.All.Count} functions";

        private static void DrawExperiences(IPanelSurface panel)
        {
            IReadOnlyList<Experience> experiences = Experiences.All;
            Experience? current = FunctionLoader.Experience;
            for (int first = 0; first < experiences.Count; first += Columns)
            {
                using (panel.Row())
                {
                    for (int i = first; i < first + Columns; i++)
                    {
                        if (i < experiences.Count) DrawExperience(panel, experiences[i], experiences[i] == current);
                        else if (panel is InGameSurface surface) surface.Spacer();
                    }
                }
            }
        }

        private static void DrawExperience(IPanelSurface panel, Experience experience, bool current)
        {
            if (panel is InGameSurface surface) surface.Card(experience.Name, current ? "Loaded" : string.Empty, (int)experience.Icon, () => FunctionLoader.Use(experience), current);
            else panel.Button(experience.Name, () => FunctionLoader.Use(experience), !current);
            panel.Hint(experience.Description);
        }

        private static void DrawFunctions(IPanelSurface panel)
        {
            FunctionReach here = VrCameraRig.HeadsetActive ? FunctionReach.Both : FunctionReach.Desktop;
            foreach (FunctionInfo function in FunctionCatalog.All)
            {
                if ((function.Reach & here) == 0) continue;
                bool loaded = FunctionLoader.IsLoaded(function.Id);
                string? hold = loaded ? FunctionLoader.Hold(function.Id) : null;
                bool load = panel.Toggle(function.Name, loaded, "Loaded", "Off", hold == null);
                panel.Hint(hold ?? function.Description);
                if (load != loaded) FunctionLoader.Set(function.Id, load);
            }
        }
    }
}
