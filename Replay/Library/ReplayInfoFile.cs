// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Library
{
    internal static class ReplayInfoFile
    {
        internal const uint Magic = 0x4F464E49;
        internal const int FormatVersion = 2;
        private const int FirstWithHighlightTimes = 2;
        private const int MaxHighlightTimes = 4096;
        private const int MaxPlayerNames = 1024;
        private const int MaxNameLength = 64;
        private const int MaxMapLength = 64;

        internal static SidecarState Read(string path, out ReplayInfo? info)
        {
            ReplayInfo? loaded = null;
            SidecarState state = SidecarFile.Read(path, Magic, FormatVersion, (reader, version) => loaded = Decode(reader, version));
            info = loaded;
            return state;
        }

        internal static bool Write(string path, ReplayInfo info) =>
            SidecarFile.Write(path, Magic, FormatVersion, writer => Encode(writer, info), (reader, version) => Decode(reader, version));

        private static void Encode(BinaryWriter writer, ReplayInfo info)
        {
            ReplayFacts facts = info.Facts;
            writer.Write(facts.Length);
            writer.Write(facts.WriteTicks);
            writer.Write(facts.Duration);
            writer.Write(facts.Version);
            writer.Write(facts.PlayerCount);
            int names = Math.Min(facts.PlayerNames.Count, MaxPlayerNames);
            writer.Write(names);
            for (int i = 0; i < names; i++) writer.Write(ReplayNotes.Clip(facts.PlayerNames[i], MaxNameLength));
            writer.Write(ReplayNotes.Clip(facts.Map, MaxMapLength));
            writer.Write(facts.HasVoice);
            writer.Write(facts.HighlightCount);
            writer.Write(facts.Complete);

            ReplayNotes notes = info.Notes;
            writer.Write(notes.Favourite);
            writer.Write(notes.Description);
            writer.Write(notes.Tags.Count);
            foreach (string tag in notes.Tags) writer.Write(tag);
            writer.Write(notes.LastOpenedTicks);

            int times = Math.Min(facts.HighlightTimes.Count, MaxHighlightTimes);
            writer.Write(times);
            for (int i = 0; i < times; i++) writer.Write(facts.HighlightTimes[i]);
        }

        private static ReplayInfo Decode(BinaryReader reader, int format)
        {
            long length = reader.ReadInt64();
            long writeTicks = reader.ReadInt64();
            float duration = reader.ReadSingle();
            int recorded = reader.ReadInt32();
            int playerCount = ReadCount(reader, int.MaxValue);
            var names = new string[ReadCount(reader, MaxPlayerNames)];
            for (int i = 0; i < names.Length; i++) names[i] = ReadText(reader, MaxNameLength);
            string map = ReadText(reader, MaxMapLength);
            bool voice = reader.ReadBoolean();
            int highlights = ReadCount(reader, int.MaxValue);
            bool complete = reader.ReadBoolean();

            var notes = new ReplayNotes { Favourite = reader.ReadBoolean(), Description = ReadText(reader, ReplayNotes.MaxDescriptionLength) };
            int tags = ReadCount(reader, ReplayNotes.MaxTags);
            for (int i = 0; i < tags; i++) notes.AddTag(ReadText(reader, ReplayNotes.MaxTagLength));
            notes.LastOpenedTicks = reader.ReadInt64();
            float[] times = format >= FirstWithHighlightTimes ? ReadTimes(reader) : Array.Empty<float>();
            return new ReplayInfo(new ReplayFacts(length, writeTicks, duration, recorded, playerCount, names, map, voice, highlights, complete, times), notes);
        }

        private static float[] ReadTimes(BinaryReader reader)
        {
            var times = new float[ReadCount(reader, MaxHighlightTimes)];
            for (int i = 0; i < times.Length; i++) times[i] = reader.ReadSingle();
            return times;
        }

        private static int ReadCount(BinaryReader reader, int max)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > max) throw new InvalidDataException($"Implausible count {count}.");
            return count;
        }

        private static string ReadText(BinaryReader reader, int max)
        {
            string text = reader.ReadString();
            if (text.Length > max) throw new InvalidDataException($"Implausible text length {text.Length}.");
            return text;
        }
    }
}
