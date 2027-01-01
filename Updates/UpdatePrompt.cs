// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.UI;
using UnityEngine;

namespace Zetori.Updates
{
    internal sealed class UpdatePrompt : IDisposable
    {
        private const float NotesMaximumHeight = 200f;
        private const int NotesRows = 8;
        private const string Title = "Update Available";

        private readonly ReleaseInfo release;
        private readonly DesktopPrompt prompt;
        private Vector2 notesScroll;
        private Task<bool>? install;

        internal bool Dismissed { get; private set; }

        internal bool Expanded => prompt.Expanded;

        internal UpdatePrompt(ReleaseInfo release)
        {
            this.release = release;
            prompt = new DesktopPrompt(Title);
        }

        internal void Tick(float dt) => prompt.Tick(dt);

        internal void Draw() => prompt.Draw(DrawContent);

        private void DrawContent(IControlSurface surface)
        {
            if (install == null) DrawOffer(surface);
            else if (!install.IsCompleted) surface.Label($"Downloading {PluginInfo.Name} {release.Version}.");
            else DrawOutcome(surface, install.Status == TaskStatus.RanToCompletion && install.Result);
        }

        private void DrawOffer(IControlSurface surface)
        {
            surface.Label($"{PluginInfo.Name} {release.Version} is available. You have {PluginInfo.Version}.");
            string notes = release.Notes.Length > 0 ? release.Notes : "No release notes.";
            notesScroll = surface.ScrollArea(notesScroll, NotesMaximumHeight, NotesRows, () => surface.Label(notes));
            using (surface.Row())
            {
                surface.Button("Ignore", Ignore);
                surface.Button("Update", BeginInstall);
            }
        }

        private void DrawOutcome(IControlSurface surface, bool installed)
        {
            surface.Label(installed
                ? $"{PluginInfo.Name} {release.Version} is downloaded. Restart the game for the update to apply."
                : "The update could not be downloaded. The BepInEx log has the details.");
            surface.Button("Close", Dismiss);
        }

        private void Ignore()
        {
            CasterConfig.IgnoredUpdate.Value = release.Version.ToString();
            CasterConfig.Save();
            Dismiss();
        }

        private void BeginInstall() => install ??= UpdateInstaller.Install(release);

        private void Dismiss() => Dismissed = true;

        public void Dispose() => prompt.Dispose();
    }
}
