// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.Highlights;
using Zetori.Replay.Storage;

namespace Zetori.Replay.Library
{
    internal sealed partial class ReplayLibrary
    {
        internal static void CaptureForSave(string name) => thumbnails?.CaptureForSave(name);

        internal static void Saved(string name, bool succeeded)
        {
            thumbnails?.Saved(name, succeeded);
            rescan = true;
        }

        internal static void WriteDetails(string name, ReplayRecording recording)
        {
            try
            {
                var file = new FileInfo(files.PathOf(name));
                int highlights = HighlightFinder.Find(recording).Count;
                store.Record(name, RecordingFacts.Of(recording, ReplayFormat.CurrentVersion, highlights, file.Length, file.LastWriteTimeUtc.Ticks));
            }
            catch (Exception e) { Log.Exception(e, $"Saving the details of replay '{name}' failed"); }
        }

        internal static void Opened(LoadedReplay loaded)
        {
            try
            {
                var file = new FileInfo(files.PathOf(loaded.Name));
                ReplayFacts? known = store.Read(loaded.Name)?.Facts;
                if (loaded.Recording.Map.Length == 0) loaded.Recording.Map = known?.Map ?? string.Empty;
                int version = known != null && known.Version > 0 ? known.Version : ReplayFormat.CurrentVersion;
                ReplayFacts facts = RecordingFacts.Of(loaded.Recording, version, loaded.Highlights.Count, file.Length, file.LastWriteTimeUtc.Ticks);
                ReplayInfo info = store.Record(loaded.Name, facts, notes => notes.LastOpenedTicks = DateTime.UtcNow.Ticks);
                edits++;
                catalog.Update(loaded.Name, info);
            }
            catch (Exception e) { Log.Exception(e, $"Noting that replay '{loaded.Name}' was opened failed"); }
        }
    }
}
