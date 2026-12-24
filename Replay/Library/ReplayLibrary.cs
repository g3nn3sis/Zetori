// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.Playback;
using Zetori.Replay.Storage;
using Zetori.Shared;
using UnityEngine;

namespace Zetori.Replay.Library
{
    internal sealed partial class ReplayLibrary : ObjectComponent
    {
        private const float CloseAfterSeconds = 0.5f;
        private const float PublishSeconds = 0.2f;
        private const float LazyThumbnailSeconds = 2f;

        private static readonly TimeSpan QuitPatience = TimeSpan.FromSeconds(10);
        private static readonly ReplayFiles files = new ReplayFiles(DataFolders.Replays, DataFolders.Thumbnails);
        private static readonly ReplayInfoStore store = new ReplayInfoStore(files);
        private static readonly ReplayCatalog catalog = new ReplayCatalog();
        private static readonly LibraryWorker worker = new LibraryWorker();
        private static readonly Queue<string> unindexed = new Queue<string>();
        private static readonly List<(string Name, ReplayFacts? Facts)> indexed = new List<(string, ReplayFacts?)>();
        private static ReplayThumbnails? thumbnails;
        private static float lastShown = float.NegativeInfinity;
        private static long thumbnailBytes;
        private static bool rescan = true;
        private static int edits;

        private readonly DiskChangeCheck folder = new DiskChangeCheck(() => DataFolders.Replays);
        private bool open;
        private float nextPublish;
        private ReplayPlayer? watched;
        private float? lazyAt;

        internal static ReplayCatalog Catalog => catalog;
        internal static long StorageBytes => catalog.TotalBytes + thumbnailBytes;

        internal static void Shown() => lastShown = Time.unscaledTime;

        internal static void Refresh() => rescan = true;

        protected override void Awake()
        {
            base.Awake();
            thumbnails = new ReplayThumbnails(new ThumbnailStore(files));
        }

        internal void Update()
        {
            try { Run(); }
            catch (Exception e) { Log.ExceptionOnce("replay-library", e, "Updating the replay library failed"); }
        }

        protected override void OnShutdown()
        {
            if (!worker.Wait(QuitPatience)) Log.Warning("The replay library was still working on quitting and was abandoned.");
            worker.Deliver();
            thumbnails?.Dispose();
            thumbnails = null;
        }

        private void Run()
        {
            worker.Deliver();
            WatchPlayback();
            thumbnails?.Tick();
            PublishIndexed();
            bool shown = Time.unscaledTime - lastShown < CloseAfterSeconds;
            if (shown != open) SetOpen(shown);
            if (!open) return;
            thumbnails?.LoadTextures();
            if (!worker.Busy) KeepCurrent();
        }

        private void SetOpen(bool value)
        {
            open = value;
            if (value)
            {
                rescan = true;
                return;
            }
            Status = null;
            thumbnails?.ReleaseTextures();
        }

        private void WatchPlayback()
        {
            ReplayPlayer? playing = ReplaySession.Player;
            if (playing != watched)
            {
                watched = playing;
                lazyAt = playing == null ? null : Time.unscaledTime + LazyThumbnailSeconds;
            }
            if (playing == null || lazyAt == null || Time.unscaledTime < lazyAt) return;
            lazyAt = null;
            thumbnails?.CaptureIfMissing(playing.Name);
        }

        private void KeepCurrent()
        {
            bool changed = unindexed.Count == 0 && indexed.Count == 0 && folder.Changed();
            if (rescan || changed) Scan();
            else if (unindexed.Count > 0) IndexNext();
        }

        private void PublishIndexed()
        {
            if (indexed.Count == 0 || unindexed.Count > 0 && Time.unscaledTime < nextPublish) return;
            nextPublish = Time.unscaledTime + PublishSeconds;
            catalog.Indexed(indexed);
            indexed.Clear();
        }

        private static void Scan()
        {
            rescan = false;
            int seen = edits;
            worker.Run(ReadFolders, found => Apply(found, seen), e => Log.Exception(e, "Listing replays failed"));
        }

        private static (List<ReplayScanRow> Rows, long ThumbnailBytes) ReadFolders()
        {
            List<ReplayScanRow> rows = ReplayScanner.Scan(DataFolders.Replays);
            foreach (ReplayScanRow row in rows) row.Info = TryRead(row.Name);
            return (rows, ReplayScanner.Bytes(DataFolders.Thumbnails));
        }

        private static ReplayInfo? TryRead(string name)
        {
            try { return store.Read(name); }
            catch (Exception e)
            {
                Log.ExceptionOnce($"replay-info-read-{name}", e, $"Reading the details of replay '{name}' failed");
                return null;
            }
        }

        private static void Apply((List<ReplayScanRow> Rows, long ThumbnailBytes) found, int seen)
        {
            if (seen != edits)
            {
                rescan = true;
                return;
            }
            var pending = new List<string>();
            var changed = new List<string>();
            indexed.Clear();
            catalog.Replace(found.Rows, pending, changed);
            unindexed.Clear();
            foreach (string name in pending) unindexed.Enqueue(name);
            foreach (string name in changed) thumbnails?.Forget(name);
            thumbnailBytes = found.ThumbnailBytes;
        }

        private static void IndexNext()
        {
            string name = unindexed.Dequeue();
            if (catalog.Find(name) is not ReplayEntry entry) return;
            ReplayFacts placeholder = entry.Info.Facts;
            worker.Run(() => Index(name, placeholder.Length, placeholder.WriteTicks), facts => indexed.Add((name, facts)), e =>
            {
                Log.ExceptionOnce($"replay-index-{name}", e, $"Reading replay '{name}' failed");
                indexed.Add((name, null));
            });
        }

        private static ReplayFacts? Index(string name, long length, long writeTicks)
        {
            ReplayFacts? facts = ReplayIndexer.Read(files.PathOf(name), length, writeTicks);
            if (facts == null) return null;
            try { return store.Record(name, facts).Facts; }
            catch (Exception e)
            {
                Log.ExceptionOnce($"replay-info-write-{name}", e, $"Saving the details of replay '{name}' failed");
                return facts;
            }
        }
    }
}
