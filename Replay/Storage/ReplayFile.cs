// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.Cosmetics;
using Zetori.Shared;
using Zetori.Shared.Importing;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Zetori.Replay.Storage
{
    internal static class ReplayFile
    {
        internal const string Extension = ReplayFiles.ReplayExtension;
        private const int GZipFirstByte = 0x1F;
        private const int GZipSecondByte = 0x8B;

        private static ReplayFiles Files => new ReplayFiles(DataFolders.Replays, DataFolders.Thumbnails);

        internal static string NewName() => NameFor(DateTime.Now);

        internal static string NameFor(DateTime time) => time.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);

        internal static bool Exists(string name) => Files.Exists(name);

        internal static string[] Names()
        {
            string folder = DataFolders.Replays;
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            try
            {
                return Directory.GetFiles(folder, "*" + Extension)
                    .Select(Path.GetFileNameWithoutExtension)
                    .OrderByDescending(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch (Exception e)
            {
                Log.Exception(e, "Listing replays failed");
                return Array.Empty<string>();
            }
        }

        internal static void Save(ReplayRecording recording, string name, Action progressed)
        {
            Directory.CreateDirectory(DataFolders.Replays);
            bool saved = AtomicFile.Write(PathOf(name), file => Write(file, recording, progressed), overwrite: false);
            if (!saved) throw new IOException($"Replay '{name}' already exists.");
        }

        internal static ReplayRecording Load(string name)
        {
            using var file = new FileStream(PathOf(name), FileMode.Open, FileAccess.Read);
            return Read(file);
        }

        internal static void Write(Stream target, ReplayRecording recording, Action progressed)
        {
            using var zip = new GZipStream(target, System.IO.Compression.CompressionLevel.Fastest);
            using var writer = new BinaryWriter(zip, Encoding.UTF8);
            Write(writer, recording, progressed);
        }

        internal static ReplayRecording Read(Stream source)
        {
            using var zip = new GZipStream(source, CompressionMode.Decompress);
            using var reader = new BinaryReader(zip, Encoding.UTF8);
            return Read(reader);
        }

        internal static bool Rename(string name, string newName)
        {
            if (newName.Length == 0) return false;
            if (newName == name) return true;
            try
            {
                if (!Files.Rename(name, newName)) return false;
                Log.Info($"Renamed replay '{name}' to '{newName}'.");
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Renaming replay '{name}' failed");
                return false;
            }
        }

        internal static bool Delete(string name)
        {
            try
            {
                var failures = Files.Delete(name);
                foreach ((string file, Exception error) in failures)
                    Log.Exception(error, $"Deleting '{Path.GetFileName(file)}' of replay '{name}' failed");
                if (failures.Count == 0) Log.Info($"Deleted replay '{name}'.");
                return failures.Count == 0;
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Deleting replay '{name}' failed");
                return false;
            }
        }

        internal static string Import(string source, ReplaySaveQueue saves)
        {
            ImportedFile.RequireExtension(source, Extension);
            CheckReplay(source);
            string name = Path.GetFileNameWithoutExtension(source);
            if (ImportedFile.IsIn(source, DataFolders.Replays)) return name;
            Directory.CreateDirectory(DataFolders.Replays);
            name = saves.Import(name, target => MoveIn(source, target));
            Log.Info($"Imported replay '{name}' from '{source}'.");
            return name;
        }

        private static void MoveIn(string source, string name)
        {
            if (!Files.MoveIn(source, name))
                throw new IOException($"Replay '{name}' could not be moved into the Replays folder.");
        }

        private static void CheckReplay(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read);
            if (file.ReadByte() != GZipFirstByte || file.ReadByte() != GZipSecondByte) throw new InvalidDataException(ReplayFormat.NotAReplayMessage);
            file.Position = 0;
            using var zip = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new BinaryReader(zip, Encoding.UTF8);
            try { ReplayFormat.ReadVersion(reader); }
            catch (EndOfStreamException) { throw new InvalidDataException(ReplayFormat.NotAReplayMessage); }
        }

        private static string PathOf(string name) => Files.PathOf(name);

        private static void Write(BinaryWriter writer, ReplayRecording recording, Action progressed)
        {
            writer.Write(ReplayFormat.Magic);
            writer.Write(ReplayFormat.CurrentVersion);
            writer.Write(recording.Duration);
            writer.Write(recording.Environment.Count);
            foreach ((float time, EnvironmentState state) in recording.Environment)
            {
                writer.Write(time);
                writer.Write(state.TimeIndex);
                writer.Write(state.Raining);
            }
            writer.Write(recording.Events.Count);
            foreach (ReplayEvent e in recording.Events)
            {
                writer.Write(e.Time);
                writer.Write((int)e.Kind);
                writer.Write(e.ActorId);
                writer.Write(e.Value);
            }
            writer.Write(recording.Actors.Count);
            foreach (ReplayActor actor in recording.Actors) WriteActor(writer, actor, progressed);
        }

        private static void WriteActor(BinaryWriter writer, ReplayActor actor, Action progressed)
        {
            writer.Write(actor.Name);
            writer.Write(actor.Color.r);
            writer.Write(actor.Color.g);
            writer.Write(actor.Color.b);
            writer.Write(actor.Color.a);
            writer.Write(actor.IsLocal);
            writer.Write(actor.Platform);
            actor.Skeleton.Write(writer);
            actor.WriteCosmetics(writer);
            writer.Write(actor.Frames.Count);
            foreach (ActorFrame frame in actor.Frames)
            {
                frame.Write(writer);
                progressed();
            }
            actor.Voice.Write(writer);
            progressed();
            actor.WriteSounds(writer);
            actor.WriteHandTaps(writer);
        }

        private static ReplayRecording Read(BinaryReader reader)
        {
            int version = ReplayFormat.ReadVersion(reader);
            var recording = new ReplayRecording { Duration = reader.ReadSingle() };
            int environments = ReplayCount.Read(reader);
            for (int i = 0; i < environments; i++)
                recording.Environment.Add((reader.ReadSingle(), new EnvironmentState(reader.ReadInt32(), reader.ReadBoolean())));
            int events = ReplayCount.Read(reader);
            for (int i = 0; i < events; i++)
                recording.Events.Add(new ReplayEvent(reader.ReadSingle(), (ReplayEventKind)reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
            int actors = ReplayCount.Read(reader);
            bool hasCosmetics = version != ReplayFormat.LastVersionWithoutCosmetics;
            bool hasHandTaps = version == ReplayFormat.CurrentVersion || version == ReplayFormat.LastVersionWithoutHandTapSounds;
            bool hasHandTapSounds = version == ReplayFormat.CurrentVersion;
            for (int i = 0; i < actors; i++) recording.Actors.Add(ReadActor(reader, i, hasCosmetics, hasHandTaps, hasHandTapSounds));
            return recording;
        }

        private static ReplayActor ReadActor(BinaryReader reader, int id, bool hasCosmetics, bool hasHandTaps, bool hasHandTapSounds)
        {
            string name = reader.ReadString();
            var color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            bool isLocal = reader.ReadBoolean();
            int platform = reader.ReadInt32();
            var actor = new ReplayActor(id, name, color, RigSkeleton.Read(reader), isLocal) { Platform = platform };
            if (hasCosmetics) actor.ReadCosmetics(reader);
            int frames = ReplayCount.Read(reader);
            actor.Frames.Capacity = frames;
            var scratch = new List<CosmeticNodeChange>();
            for (int i = 0; i < frames; i++) actor.Frames.Add(ActorFrame.Read(reader, actor, hasCosmetics, scratch));
            actor.Voice.Read(reader);
            if (hasCosmetics) actor.ReadSounds(reader);
            if (hasHandTaps) actor.ReadHandTaps(reader, hasHandTapSounds);
            return actor;
        }
    }
}
