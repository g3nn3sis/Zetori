// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.History.Profile
{
    internal sealed class PlayHistory
    {
        private const int Version = 1;
        private const int RecentLimit = 5;

        internal SessionRecord Lifetime { get; }
        internal IReadOnlyList<SessionRecord> Recent { get; }

        internal PlayHistory() : this(default, Array.Empty<SessionRecord>()) { }

        private PlayHistory(SessionRecord lifetime, SessionRecord[] recent)
        {
            Lifetime = lifetime;
            Recent = recent;
        }

        internal PlayHistory WithSession(SessionRecord current)
        {
            if (current.Seconds <= 0) return this;
            var recent = new SessionRecord[Math.Min(Recent.Count + 1, RecentLimit)];
            recent[0] = current;
            for (int i = 1; i < recent.Length; i++) recent[i] = Recent[i - 1];
            return new PlayHistory(Lifetime.Combine(current), recent);
        }

        internal static PlayHistory Load(string path)
        {
            if (!File.Exists(path)) return new PlayHistory();
            using var reader = new BinaryReader(File.OpenRead(path));
            if (reader.ReadInt32() != Version) throw new InvalidDataException("Unknown profile version.");
            var lifetime = SessionRecord.Read(reader);
            int count = reader.ReadInt32();
            if (count < 1 || count > RecentLimit) throw new InvalidDataException("Invalid profile history length.");
            var recent = new SessionRecord[count];
            for (int i = 0; i < count; i++) recent[i] = SessionRecord.Read(reader);
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Unexpected profile data.");
            return new PlayHistory(lifetime, recent);
        }

        internal static PlayHistory Clear(string path)
        {
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            File.Delete(path);
            return new PlayHistory();
        }

        internal void Save(string path)
        {
            if (Recent.Count == 0) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary = path + ".tmp";
            try
            {
                using (var writer = new BinaryWriter(File.Create(temporary)))
                {
                    writer.Write(Version);
                    Lifetime.Write(writer);
                    writer.Write(Recent.Count);
                    foreach (var session in Recent) session.Write(writer);
                }
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
