// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal static class CameraPathFile
    {
        internal const uint Magic = 0x48544150;
        internal const int FormatVersion = 1;

        private const int KeyframeBytes = 9 * sizeof(float);

        internal static void Import(string path, PathTrack track)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(file, Encoding.UTF8);
            if (reader.ReadUInt32() != Magic || reader.ReadInt32() != FormatVersion) throw new InvalidDataException("Not a Zetori camera path.");
            int count = reader.ReadInt32();
            if (count < 0 || count > (file.Length - file.Position) / KeyframeBytes) throw new InvalidDataException($"Implausible count {count}.");
            for (int i = 0; i < count; i++)
            {
                float time = reader.ReadSingle();
                var position = new Float3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                var rotation = new FloatQuaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                track.Add(time, new CameraShot(position, rotation.Normalized, reader.ReadSingle()));
            }
        }
    }
}
