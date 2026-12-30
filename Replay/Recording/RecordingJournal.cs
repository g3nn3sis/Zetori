// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.Storage;

namespace Zetori.Replay.Recording
{
    internal sealed class RecordingJournal
    {
        private const float IntervalSeconds = 10f;
        private const float SettleSeconds = 1f;

        private readonly string path = Path.Combine(DataFolders.UnfinishedReplays, Guid.NewGuid().ToString("N") + JournalFile.Extension);
        private JournalFile? file;
        private Task tail;
        private float savedUntil;
        private bool failed;

        internal RecordingJournal(string map) => tail = Task.Run(() => Attempt(() => file = new JournalFile(path, map)));

        internal void Tick(ReplayRecording recording, float elapsed)
        {
            float settled = elapsed - SettleSeconds;
            if (settled - savedUntil < IntervalSeconds) return;
            Append(recording.Window(savedUntil, settled));
            savedUntil = settled;
        }

        internal void Finish(ReplayRecording recording) => Append(recording.Window(savedUntil, float.PositiveInfinity));

        internal void Close()
        {
            tail.Wait();
            file?.Dispose();
            file = null;
        }

        internal void Discard()
        {
            Close();
            Delete(path);
        }

        internal static string[] Unfinished() =>
            Directory.Exists(DataFolders.UnfinishedReplays)
                ? Directory.GetFiles(DataFolders.UnfinishedReplays, "*" + JournalFile.Extension)
                : Array.Empty<string>();

        internal static ReplayRecording? Recover(string path)
        {
            IReadOnlyList<byte[]> blocks = JournalFile.Read(path, out string map);
            ReplayRecording? recording = null;
            foreach (byte[] block in blocks)
            {
                try
                {
                    ReplayRecording part = ReplayFile.Read(new MemoryStream(block));
                    if (recording == null) recording = part;
                    else recording.Continue(part);
                }
                catch (Exception e)
                {
                    Log.Exception(e, "Part of an unfinished replay is damaged; the replay ends there");
                    break;
                }
            }
            if (recording == null || recording.Actors.All(actor => actor.Frames.Count == 0)) return null;
            recording.Map = map;
            return recording;
        }

        internal static void Delete(string path)
        {
            try { File.Delete(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Exception(e, "Deleting an unfinished replay failed"); }
        }

        private void Append(ReplayRecording part) => tail = tail.ContinueWith(_ => Attempt(() => Write(part)), TaskScheduler.Default);

        private void Write(ReplayRecording part)
        {
            using var block = new MemoryStream();
            ReplayFile.Write(block, part, () => { });
            file?.Append(block.ToArray());
        }

        private void Attempt(Action write)
        {
            if (failed) return;
            try { write(); }
            catch (Exception e)
            {
                failed = true;
                Log.Exception(e, "Backing up the replay while recording failed; it is still saved when the recording stops");
            }
        }
    }
}
