// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Player.Training
{
    internal sealed class TrainingRoute
    {
        internal const float MinimumLength = 6f;
        private const int Version = 2;

        private static string FileName => Path.Combine(DataFolders.Root, "TrainingRoute.bin");

        internal Vector3 Start { get; }
        internal Vector3 Finish { get; }
        internal float Length { get; }
        internal RouteTimer Timer { get; } = new RouteTimer();
        internal PaceTrack BestTrack { get; private set; } = new PaceTrack();
        private PaceTrack attempt = new PaceTrack();

        internal TrainingRoute(Vector3 start, Vector3 finish)
        {
            Start = start;
            Finish = finish;
            Length = Vector3.Distance(start, finish);
        }

        internal static TrainingRoute? Load()
        {
            if (!File.Exists(FileName)) return null;
            using var reader = new BinaryReader(File.OpenRead(FileName));
            int version = reader.ReadInt32();
            if (version != 1 && version != Version) throw new InvalidDataException();
            var route = new TrainingRoute(ReadPoint(reader), ReadPoint(reader));
            if (!(route.Length >= MinimumLength) || float.IsInfinity(route.Length)) throw new InvalidDataException();
            float previous = 0f;
            for (int i = 0; i < RouteTimer.Stages; i++)
            {
                float split = reader.ReadSingle();
                if (!(split >= previous) || float.IsInfinity(split)) throw new InvalidDataException();
                route.Timer.Best[i] = previous = split;
            }
            if (version == Version) route.BestTrack.Read(reader, route.Timer.BestTime);
            return route;
        }

        internal void Capture(Vector3 position, bool finished)
        {
            if (Timer.Ready) attempt.Reset();
            if (Timer.Ready || Timer.Running || finished)
                attempt.Add(Timer.Elapsed, position.x, position.y, position.z, finished);
            if (finished && Timer.Record) (BestTrack, attempt) = (attempt, BestTrack);
        }

        internal void Save()
        {
            Directory.CreateDirectory(DataFolders.Root);
            string path = FileName;
            string temporary = path + ".tmp";
            using (var writer = new BinaryWriter(File.Create(temporary)))
            {
                writer.Write(Version);
                WritePoint(writer, Start);
                WritePoint(writer, Finish);
                foreach (float split in Timer.Best) writer.Write(split);
                BestTrack.Write(writer);
            }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        private static Vector3 ReadPoint(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

        private static void WritePoint(BinaryWriter writer, Vector3 point)
        {
            writer.Write(point.x);
            writer.Write(point.y);
            writer.Write(point.z);
        }
    }
}
