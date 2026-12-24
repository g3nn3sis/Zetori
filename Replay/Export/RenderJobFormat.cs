// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;
using Zetori.Shared.Geometry;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Replay.Export
{
    internal static class RenderJobFormat
    {
        private const int NoOverride = -1;

        internal static void Write(BinaryWriter writer, RenderJob job)
        {
            writer.Write(job.ReplayName);
            Write(writer, job.Camera);
            writer.Write(job.Width);
            writer.Write(job.Height);
            writer.Write(job.Fps);
            writer.Write((int)job.Format);
            writer.Write(job.Rate.UsesBitrate);
            writer.Write((int)job.Rate.Level);
            writer.Write(job.Rate.Kbps);
            writer.Write((int)job.Encoder);
            writer.Write(job.Audio.IncludeVoices);
            writer.Write(job.Audio.IncludeEffects);
            writer.Write(job.Audio.UseMixer);
            writer.Write(job.Audio.AacKbps);
            writer.Write(job.Ranges.Count);
            foreach (RenderRange range in job.Ranges)
            {
                writer.Write(range.Start);
                writer.Write(range.End);
            }
            writer.Write(job.OutputDirectory);
            writer.Write(job.FileName);
            writer.Write((int)job.Options);
            writer.Write(job.ZfxQualityOverride is ZfxQuality quality ? (int)quality : NoOverride);
            writer.Write(job.Supersampling);
            writer.Write(job.MotionBlurSamples);
            job.Capture.Write(writer);
        }

        internal static RenderJob Read(BinaryReader reader)
        {
            string replayName = reader.ReadString();
            var builder = new RenderJobBuilder(replayName, ReadCamera(reader))
            {
                Width = reader.ReadInt32(),
                Height = reader.ReadInt32(),
                Fps = reader.ReadInt32(),
                Format = Defined((RenderFormat)reader.ReadInt32())
            };
            bool usesBitrate = reader.ReadBoolean();
            RenderQuality level = Defined((RenderQuality)reader.ReadInt32());
            int kbps = reader.ReadInt32();
            builder.Rate = usesBitrate ? RateControl.Bitrate(kbps) : RateControl.Quality(level);
            builder.Encoder = Defined((EncoderPreference)reader.ReadInt32());
            builder.Audio = new AudioOptions(reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadInt32());
            int ranges = ReplayCount.Read(reader);
            for (int i = 0; i < ranges; i++) builder.Ranges.Add(new RenderRange(reader.ReadDouble(), reader.ReadDouble()));
            builder.OutputDirectory = reader.ReadString();
            builder.FileName = reader.ReadString();
            builder.Options = (RenderOptions)reader.ReadInt32();
            int quality = reader.ReadInt32();
            builder.ZfxQualityOverride = quality == NoOverride ? null : Defined((ZfxQuality)quality);
            builder.Supersampling = reader.ReadSingle();
            builder.MotionBlurSamples = reader.ReadInt32();
            builder.Capture = RenderCapture.Read(reader);
            return builder.Build();
        }

        private static void Write(BinaryWriter writer, CameraSource camera)
        {
            writer.Write((int)camera.Kind);
            writer.Write(camera.ActorId);
            writer.Write(camera.Shot.Position.X);
            writer.Write(camera.Shot.Position.Y);
            writer.Write(camera.Shot.Position.Z);
            writer.Write(camera.Shot.Rotation.X);
            writer.Write(camera.Shot.Rotation.Y);
            writer.Write(camera.Shot.Rotation.Z);
            writer.Write(camera.Shot.Rotation.W);
            writer.Write(camera.Shot.FieldOfView);
            writer.Write(camera.Name);
            writer.Write(camera.FieldOfView);
            writer.Write(camera.Distance);
            writer.Write(camera.Yaw);
            writer.Write(camera.Pitch);
            writer.Write(camera.Node);
        }

        private static CameraSource ReadCamera(BinaryReader reader)
        {
            CameraSourceKind kind = Defined((CameraSourceKind)reader.ReadInt32());
            int actorId = reader.ReadInt32();
            var position = new Float3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            var rotation = new FloatQuaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            var shot = new CameraShot(position, rotation, reader.ReadSingle());
            return new CameraSource(
                kind, actorId, shot, reader.ReadString(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadInt32());
        }

        private static T Defined<T>(T value) where T : struct, Enum =>
            Enum.IsDefined(typeof(T), value) ? value : throw new InvalidDataException($"Unknown {typeof(T).Name} {value}.");
    }
}
