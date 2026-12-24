// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using UnityEngine;

namespace Zetori.Replay.Library
{
    internal sealed partial class ReplayLibrary
    {
        private static readonly HashSet<string> copying = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        internal static string? Status { get; private set; }

        internal static void Open(string name)
        {
            if (!ReplaySession.CanPlay)
            {
                Status = "Stop the current replay, recording or AutoRef match before opening a replay.";
                return;
            }
            Status = null;
            ReplaySession.Play(name);
        }

        internal static bool Permits(string name)
        {
            string? refusal = Refusal(name);
            if (refusal != null) Status = refusal;
            return refusal == null;
        }

        internal static void SetFavourite(IReadOnlyList<string> names, bool favourite)
        {
            foreach (string name in names) Annotate(name, notes => notes.Favourite = favourite);
        }

        internal static void SetDescription(string name, string description) => Annotate(name, notes => notes.Description = description);

        internal static bool AddTag(string name, string tag)
        {
            bool added = false;
            bool saved = Annotate(name, notes => added = notes.AddTag(tag));
            if (saved && !added) Status = $"\"{name}\" already has that tag or has {ReplayNotes.MaxTags} tags.";
            return saved && added;
        }

        internal static void RemoveTag(string name, string tag) => Annotate(name, notes => notes.RemoveTag(tag));

        internal static bool Rename(string name, string newName)
        {
            if (newName.Length == 0 || newName == name || !Permits(name)) return false;
            if (!store.Exclusive(() => ReplaySession.Rename(name, newName)))
            {
                Status = $"Could not rename \"{name}\". Another replay may already be called \"{newName}\".";
                return false;
            }
            edits++;
            catalog.Rename(name, newName);
            thumbnails?.Forget(name);
            Status = null;
            return true;
        }

        internal static void Delete(IReadOnlyList<string> names)
        {
            int deleted = 0;
            var problems = new List<string>();
            foreach (string name in names)
            {
                if (Refusal(name) is string refusal)
                {
                    problems.Add(refusal);
                    continue;
                }
                if (store.Exclusive(() => ReplaySession.Delete(name))) deleted++;
                else problems.Add($"\"{name}\" could not be fully deleted. See the log.");
                if (File.Exists(files.PathOf(name))) continue;
                catalog.Remove(name);
                thumbnails?.Forget(name);
            }
            edits++;
            rescan = true;
            Status = Summary(deleted, problems);
        }

        internal static void Duplicate(string name)
        {
            if (!copying.Add(name))
            {
                Status = $"\"{name}\" is still being copied.";
                return;
            }
            Status = $"Duplicating \"{name}\"...";
            worker.Run(() => ReplaySession.Reserve(files.CopyName(name), copy => files.CopyAs(name, copy)),
                copy => Duplicated(name, $"Made \"{copy}\"."),
                e =>
                {
                    Log.Exception(e, $"Duplicating replay '{name}' failed");
                    Duplicated(name, $"Could not duplicate \"{name}\".");
                });
        }

        internal static void Export(IReadOnlyList<string> names)
        {
            string[] batch = names.Where(copying.Add).ToArray();
            if (batch.Length == 0) return;
            Status = $"Exporting {Counted(batch.Length)}...";
            worker.Run(() => CopyOut(batch),
                exported => Exported(batch, exported),
                e =>
                {
                    Log.Exception(e, "Exporting replays failed");
                    Exported(batch, 0);
                });
        }

        internal static Thumbnail Picture(string name) => thumbnails?.Picture(name) ?? NoPicture;

        internal static bool HasThumbnail(string name) => thumbnails?.Has(name) == true;

        internal static bool CanPhotograph(string name) => string.Equals(ReplaySession.Player?.Name, name, StringComparison.OrdinalIgnoreCase);

        internal static void TakeThumbnail(string name)
        {
            if (!CanPhotograph(name)) return;
            thumbnails?.Capture(name);
            Status = null;
        }

        internal static void ResetThumbnail(string name)
        {
            try { thumbnails?.Remove(name); }
            catch (Exception e)
            {
                Log.Exception(e, $"Removing the thumbnail of replay '{name}' failed");
                Status = $"Could not remove the thumbnail of \"{name}\".";
                return;
            }
            if (CanPhotograph(name)) thumbnails?.Capture(name);
            else Status = $"A new thumbnail is taken the next time \"{name}\" plays.";
        }

        private static string? Refusal(string name) =>
            ReplaySession.Blocked(name) ?? (copying.Contains(name) ? $"\"{name}\" is still being copied." : null);

        private static bool Annotate(string name, Action<ReplayNotes> change)
        {
            if (catalog.Find(name) is not ReplayEntry entry) return false;
            try
            {
                ReplayInfo info = store.Annotate(name, entry.Info.Facts, change, out bool saved);
                if (!saved)
                {
                    Status = $"The details of \"{name}\" could not be saved. They may come from a newer Zetori.";
                    return false;
                }
                edits++;
                catalog.Update(name, info);
                Status = null;
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Saving the details of replay '{name}' failed");
                Status = $"Could not save the details of \"{name}\".";
                return false;
            }
        }

        private static void Duplicated(string name, string status)
        {
            copying.Remove(name);
            rescan = true;
            Status = status;
        }

        private static int CopyOut(string[] names)
        {
            int exported = 0;
            foreach (string name in names)
            {
                try
                {
                    files.CopyTo(name, DataFolders.ReplayExports);
                    exported++;
                }
                catch (Exception e) { Log.Exception(e, $"Exporting replay '{name}' failed"); }
            }
            return exported;
        }

        private static void Exported(string[] batch, int exported)
        {
            foreach (string name in batch) copying.Remove(name);
            Status = exported == batch.Length
                ? $"Exported {Counted(exported)} to the export folder."
                : $"Exported {exported} of {Counted(batch.Length)}. See the log.";
        }

        private static string Counted(int count) => count == 1 ? "1 replay" : $"{count} replays";

        private static string Summary(int deleted, IReadOnlyList<string> problems)
        {
            string done = $"Deleted {Counted(deleted)}.";
            if (problems.Count == 0) return done;
            string first = $"{done} {problems[0]}";
            return problems.Count == 1 ? first : $"{first} Others with problems: {problems.Count - 1}.";
        }

        private static bool NoPicture(out Texture texture, out Rect uv, out float aspect)
        {
            texture = null!;
            uv = default;
            aspect = 1f;
            return false;
        }
    }
}
