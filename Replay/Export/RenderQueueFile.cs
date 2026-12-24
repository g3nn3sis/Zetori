// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Export
{
    internal static class RenderQueueFile
    {
        internal const uint Magic = 0x5152465A;
        internal const int FormatVersion = 1;

        internal static SidecarState Read(string path, out RenderQueue queue)
        {
            List<RenderQueueItem>? loaded = null;
            SidecarState state = SidecarFile.Read(path, Magic, FormatVersion, (reader, _) => loaded = Decode(reader));
            queue = state == SidecarState.Loaded && loaded != null ? new RenderQueue(loaded) : new RenderQueue();
            return state;
        }

        internal static bool Write(string path, RenderQueue queue) =>
            SidecarFile.Write(path, Magic, FormatVersion, writer => Encode(writer, queue), (reader, _) => Decode(reader));

        private static void Encode(BinaryWriter writer, RenderQueue queue)
        {
            writer.Write(queue.Items.Count);
            foreach (RenderQueueItem item in queue.Items)
            {
                writer.Write(item.Id);
                writer.Write((int)item.State);
                writer.Write(item.Error);
                RenderJobFormat.Write(writer, item.Job);
            }
        }

        private static List<RenderQueueItem> Decode(BinaryReader reader)
        {
            int count = ReplayCount.Read(reader);
            var items = new List<RenderQueueItem>();
            var ids = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                int id = reader.ReadInt32();
                var state = (RenderItemState)reader.ReadInt32();
                if (!ids.Add(id) || !Enum.IsDefined(typeof(RenderItemState), state))
                    throw new InvalidDataException($"Invalid render queue item {id}.");
                string error = reader.ReadString();
                items.Add(new RenderQueueItem(id, RenderJobFormat.Read(reader), state, error));
            }
            return items;
        }
    }
}
