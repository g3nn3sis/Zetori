// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.CameraPaths;
using Zetori.Replay.Mixer;
using Zetori.Replay.Storage;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export
{
    internal sealed class RenderCapture
    {
        private readonly byte[] mixer;
        private readonly byte[] path;
        private readonly Float3[] webNodes;

        private RenderCapture(string settings, byte[] mixer, byte[] path, Float3[] webNodes)
        {
            Settings = settings;
            this.mixer = mixer;
            this.path = path;
            this.webNodes = webNodes;
        }

        internal static RenderCapture Empty { get; } =
            new RenderCapture(string.Empty, Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<Float3>());

        internal string Settings { get; }
        internal IReadOnlyList<Float3> WebNodes => Array.AsReadOnly(webNodes);

        internal static RenderCapture Of(string settings, MixerState? mixer, PathTrack? path, IReadOnlyList<Float3>? webNodes) =>
            new RenderCapture(
                settings,
                mixer == null ? Array.Empty<byte>() : Bytes(writer => MixerFile.Encode(writer, mixer)),
                path == null ? Array.Empty<byte>() : Bytes(writer => PathSetCodec.WriteTrack(writer, path)),
                webNodes == null ? Array.Empty<Float3>() : webNodes.ToArray());

        internal MixerState Mixer()
        {
            var state = new MixerState();
            if (mixer.Length == 0) return state;
            using var reader = new BinaryReader(new MemoryStream(mixer));
            MixerFile.Decode(reader, state);
            return state;
        }

        internal PathTrack? Path()
        {
            if (path.Length == 0) return null;
            using var reader = new BinaryReader(new MemoryStream(path));
            return PathSetCodec.ReadTrack(reader);
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Settings);
            Write(writer, mixer);
            Write(writer, path);
            writer.Write(webNodes.Length);
            foreach (Float3 node in webNodes)
            {
                writer.Write(node.X);
                writer.Write(node.Y);
                writer.Write(node.Z);
            }
        }

        internal static RenderCapture Read(BinaryReader reader)
        {
            string settings = reader.ReadString();
            byte[] mixer = Block(reader);
            byte[] path = Block(reader);
            int count = ReplayCount.Read(reader);
            var nodes = new List<Float3>();
            for (int i = 0; i < count; i++) nodes.Add(new Float3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
            var capture = new RenderCapture(settings, mixer, path, nodes.ToArray());
            capture.Mixer();
            capture.Path();
            return capture;
        }

        private static void Write(BinaryWriter writer, byte[] block)
        {
            writer.Write(block.Length);
            writer.Write(block);
        }

        private static byte[] Block(BinaryReader reader)
        {
            int length = ReplayCount.Read(reader);
            byte[] block = reader.ReadBytes(length);
            if (block.Length != length) throw new EndOfStreamException("A render capture is cut short.");
            return block;
        }

        private static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream)) write(writer);
            return stream.ToArray();
        }
    }
}
