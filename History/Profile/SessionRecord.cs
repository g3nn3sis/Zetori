// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.History.Profile
{
    internal readonly struct SessionRecord
    {
        internal DateTime StartedUtc { get; }
        internal double Seconds { get; }
        internal int Tags { get; }
        internal int Tagged { get; }
        internal double Distance { get; }
        internal float BestRun { get; }
        internal float TopSpeed { get; }
        internal double TagsPerHour => Seconds > 0 ? Tags * 3600d / Seconds : 0;

        internal SessionRecord(DateTime startedUtc, double seconds, int tags, int tagged, double distance, float bestRun, float topSpeed)
        {
            StartedUtc = startedUtc;
            Seconds = seconds;
            Tags = tags;
            Tagged = tagged;
            Distance = distance;
            BestRun = bestRun;
            TopSpeed = topSpeed;
        }

        internal SessionRecord Combine(SessionRecord next) =>
            new SessionRecord(Seconds > 0 ? StartedUtc : next.StartedUtc, Seconds + next.Seconds,
                checked(Tags + next.Tags), checked(Tagged + next.Tagged), Distance + next.Distance,
                Math.Max(BestRun, next.BestRun), Math.Max(TopSpeed, next.TopSpeed));

        internal void Write(BinaryWriter writer)
        {
            writer.Write(StartedUtc.Ticks);
            writer.Write(Seconds);
            writer.Write(Tags);
            writer.Write(Tagged);
            writer.Write(Distance);
            writer.Write(BestRun);
            writer.Write(TopSpeed);
        }

        internal static SessionRecord Read(BinaryReader reader)
        {
            var value = new SessionRecord(new DateTime(reader.ReadInt64(), DateTimeKind.Utc), reader.ReadDouble(),
                reader.ReadInt32(), reader.ReadInt32(), reader.ReadDouble(), reader.ReadSingle(), reader.ReadSingle());
            if (!(value.Seconds > 0 && value.Seconds < TimeSpan.MaxValue.TotalSeconds &&
                  value.Tags >= 0 && value.Tags <= int.MaxValue / 2 && value.Tagged >= 0 && value.Tagged <= int.MaxValue / 2 &&
                  value.Distance >= 0 && value.Distance <= float.MaxValue &&
                  value.BestRun >= 0 && value.BestRun <= value.Seconds &&
                  value.TopSpeed >= 0 && value.TopSpeed <= float.MaxValue))
                throw new InvalidDataException("Invalid profile statistics.");
            return value;
        }
    }
}
