// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal static class PathSetCodec
    {
        internal const uint Magic = 0x53544750;
        internal const int FormatVersion = 1;

        private const int MaximumKeyframes = 20000;

        internal static SidecarState Read(string path, out PathSet set)
        {
            PathSet? read = null;
            SidecarState state = SidecarFile.Read(path, Magic, FormatVersion, (reader, _) => read = Decode(reader));
            set = read ?? new PathSet();
            return state;
        }

        internal static bool Write(string path, PathSet set) =>
            SidecarFile.Write(path, Magic, FormatVersion, writer => Encode(writer, set), (reader, _) => Decode(reader));

        private static void Encode(BinaryWriter writer, PathSet set)
        {
            writer.Write(set.ActiveIndex);
            writer.Write(set.Paths.Count);
            foreach (PathTrack track in set.Paths) WriteTrack(writer, track);
        }

        internal static void WriteTrack(BinaryWriter writer, PathTrack track)
        {
            writer.Write(track.Name);
            writer.Write(track.ConstantSpeed);
            writer.Write(track.Loop);
            writer.Write(track.LoopStart);
            writer.Write(track.LoopEnd);
            writer.Write(track.Speed);
            writer.Write(track.Keyframes.Count);
            foreach (PathKeyframe keyframe in track.Keyframes) Encode(writer, keyframe);
        }

        private static void Encode(BinaryWriter writer, PathKeyframe keyframe)
        {
            CameraShot shot = keyframe.Shot;
            writer.Write(keyframe.Time);
            Encode(writer, shot.Position);
            writer.Write(shot.Rotation.X);
            writer.Write(shot.Rotation.Y);
            writer.Write(shot.Rotation.Z);
            writer.Write(shot.Rotation.W);
            writer.Write(shot.FieldOfView);
            writer.Write((int)keyframe.Interpolation);
            writer.Write((int)keyframe.Easing);
            Encode(writer, keyframe.InHandle);
            Encode(writer, keyframe.OutHandle);
            writer.Write(keyframe.Smoothing);
            writer.Write(keyframe.LookAtActor);
            Encode(writer, keyframe.LookAtOffset);
        }

        private static void Encode(BinaryWriter writer, Float3 value)
        {
            writer.Write(value.X);
            writer.Write(value.Y);
            writer.Write(value.Z);
        }

        private static PathSet Decode(BinaryReader reader)
        {
            int active = reader.ReadInt32();
            var tracks = new PathTrack[Count(reader, PathSet.MaximumPaths)];
            for (int i = 0; i < tracks.Length; i++) tracks[i] = ReadTrack(reader);
            return new PathSet(tracks, active);
        }

        internal static PathTrack ReadTrack(BinaryReader reader)
        {
            var track = new PathTrack(reader.ReadString())
            {
                ConstantSpeed = reader.ReadBoolean(),
                Loop = reader.ReadBoolean(),
                LoopStart = Number(reader),
                LoopEnd = Number(reader),
                Speed = Number(reader)
            };
            int keyframes = Count(reader, MaximumKeyframes);
            for (int k = 0; k < keyframes; k++) Decode(reader, track);
            return track;
        }

        private static void Decode(BinaryReader reader, PathTrack track)
        {
            float time = Number(reader);
            Float3 position = Vector(reader);
            var rotation = new FloatQuaternion(Number(reader), Number(reader), Number(reader), Number(reader));
            var shot = new CameraShot(position, rotation.Normalized, Number(reader));
            var keyframe = new PathKeyframe(0, time, shot)
            {
                Interpolation = Known<PathInterpolation>(reader.ReadInt32()),
                Easing = Known<PathEasing>(reader.ReadInt32()),
                InHandle = Vector(reader),
                OutHandle = Vector(reader),
                Smoothing = Number(reader),
                LookAtActor = reader.ReadInt32(),
                LookAtOffset = Vector(reader)
            };
            track.Insert(keyframe, time);
        }

        private static int Count(BinaryReader reader, int maximum)
        {
            int count = reader.ReadInt32();
            if (count < 0 || count > maximum) throw new InvalidDataException($"Implausible count {count}.");
            return count;
        }

        private static float Number(BinaryReader reader)
        {
            float value = reader.ReadSingle();
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("A camera path value is not a number.");
            return value;
        }

        private static Float3 Vector(BinaryReader reader) => new Float3(Number(reader), Number(reader), Number(reader));

        private static T Known<T>(int value) where T : struct, Enum =>
            Enum.IsDefined(typeof(T), value) ? (T)Enum.ToObject(typeof(T), value) : default;
    }
}
