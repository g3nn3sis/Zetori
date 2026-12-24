// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Mixer
{
    internal static class MixerFile
    {
        internal const uint Magic = 0x584D4347;
        internal const int FormatVersion = 1;
        private const int MaxPlayers = 4096;

        internal static SidecarState Read(string path, MixerState state) =>
            SidecarFile.Read(path, Magic, FormatVersion, (reader, _) => Decode(reader, state));

        internal static bool Write(string path, MixerState state) =>
            SidecarFile.Write(path, Magic, FormatVersion, writer => Encode(writer, state), (reader, _) => Decode(reader, new MixerState()));

        internal static void Encode(BinaryWriter writer, MixerState state)
        {
            writer.Write(state.Normalise);
            Encode(writer, state.Master);
            Encode(writer, state.Effects);
            writer.Write(state.Players.Count);
            foreach (KeyValuePair<int, MixerChannel> player in state.Players)
            {
                writer.Write(player.Key);
                Encode(writer, player.Value);
            }
        }

        private static void Encode(BinaryWriter writer, MixerChannel channel)
        {
            writer.Write(channel.Volume);
            writer.Write(channel.Muted);
            writer.Write(channel.Solo);
        }

        internal static void Decode(BinaryReader reader, MixerState state)
        {
            bool normalise = reader.ReadBoolean();
            (float, bool, bool) master = Values(reader);
            (float, bool, bool) effects = Values(reader);
            int count = reader.ReadInt32();
            if (count < 0 || count > MaxPlayers) throw new InvalidDataException($"Implausible count {count}.");
            var players = new (int Actor, (float, bool, bool) Values)[count];
            for (int i = 0; i < count; i++) players[i] = (reader.ReadInt32(), Values(reader));

            state.ResetAll();
            state.Normalise = normalise;
            Set(state.Master, master);
            Set(state.Effects, effects);
            foreach ((int actor, (float, bool, bool) values) in players) Set(state.Player(actor), values);
            state.CountSolos();
        }

        private static (float Volume, bool Muted, bool Solo) Values(BinaryReader reader) =>
            (reader.ReadSingle(), reader.ReadBoolean(), reader.ReadBoolean());

        private static void Set(MixerChannel channel, (float Volume, bool Muted, bool Solo) values)
        {
            channel.Volume = values.Volume;
            channel.Muted = values.Muted;
            channel.Solo = values.Solo;
        }
    }
}
