// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay.Cosmetics;
using Zetori.Replay.Voice;
using Zetori.Replay.Storage;

namespace Zetori.Replay
{
    internal sealed class ReplayActor
    {
        internal const float MaxFrameGapFactor = 10f;
        private const float EdgeToleranceFactor = 2f;

        private readonly List<RecordedCosmetic> cosmetics = new List<RecordedCosmetic>();
        private readonly Dictionary<CosmeticKey, int> cosmeticIndices = new Dictionary<CosmeticKey, int>();
        private readonly List<RecordedSkin> skins = new List<RecordedSkin>();
        private readonly Dictionary<RecordedSkin, int> skinIndices = new Dictionary<RecordedSkin, int>();
        private readonly List<CosmeticSoundTrack> sounds = new List<CosmeticSoundTrack>();

        internal int Id { get; }
        internal string Name { get; set; }
        internal Color Color { get; set; }
        internal RigSkeleton Skeleton { get; }
        internal List<ActorFrame> Frames { get; } = new List<ActorFrame>();
        internal VoiceTrack Voice { get; private set; } = new VoiceTrack();
        internal List<HandTap> HandTaps { get; } = new List<HandTap>();
        internal bool IsLocal { get; }
        internal int Platform { get; set; }
        internal IReadOnlyList<RecordedCosmetic> Cosmetics => cosmetics;
        internal IReadOnlyList<RecordedSkin> Skins => skins;
        internal IReadOnlyList<CosmeticSoundTrack> Sounds => sounds;

        internal ReplayActor(int id, string name, Color color, RigSkeleton skeleton, bool isLocal)
        {
            Id = id;
            Name = name;
            Color = color;
            Skeleton = skeleton;
            IsLocal = isLocal;
        }

        internal int CosmeticIndex(CosmeticKey key)
        {
            if (cosmeticIndices.TryGetValue(key, out int index)) return index;
            index = cosmetics.Count;
            cosmetics.Add(new RecordedCosmetic(key));
            cosmeticIndices[key] = index;
            return index;
        }

        internal int SkinIndex(RecordedSkin skin)
        {
            if (skinIndices.TryGetValue(skin, out int index)) return index;
            if (skins.Count >= short.MaxValue) return RecordedSkin.None;
            index = skins.Count;
            skins.Add(skin);
            skinIndices[skin] = index;
            return index;
        }

        internal CosmeticSoundTrack SoundTrack(int cosmetic, int node, AudioSource source)
        {
            foreach (CosmeticSoundTrack existing in sounds)
                if (existing.Cosmetic == cosmetic && existing.Node == node) return existing;
            string mixer = source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.name : string.Empty;
            var created = new CosmeticSoundTrack(cosmetic, node, VoiceSettings.From(source), mixer);
            sounds.Add(created);
            return created;
        }

        internal void WriteCosmetics(BinaryWriter writer)
        {
            writer.Write(cosmetics.Count);
            foreach (RecordedCosmetic cosmetic in cosmetics) cosmetic.Write(writer);
            writer.Write(skins.Count);
            foreach (RecordedSkin skin in skins) skin.Write(writer);
        }

        internal void ReadCosmetics(BinaryReader reader)
        {
            int count = ReplayCount.Read(reader);
            for (int i = 0; i < count; i++)
            {
                RecordedCosmetic cosmetic = RecordedCosmetic.Read(reader);
                cosmeticIndices[cosmetic.Key] = cosmetics.Count;
                cosmetics.Add(cosmetic);
            }
            int skinCount = ReplayCount.Read(reader);
            if (skinCount > short.MaxValue) throw new InvalidDataException("Too many skins.");
            for (int i = 0; i < skinCount; i++) skins.Add(RecordedSkin.Read(reader));
        }

        internal void WriteSounds(BinaryWriter writer)
        {
            writer.Write(sounds.Count);
            foreach (CosmeticSoundTrack sound in sounds) sound.Write(writer);
        }

        internal void ReadSounds(BinaryReader reader)
        {
            int count = ReplayCount.Read(reader);
            for (int i = 0; i < count; i++) sounds.Add(CosmeticSoundTrack.Read(reader, cosmetics));
        }

        internal void WriteHandTaps(BinaryWriter writer)
        {
            writer.Write(HandTaps.Count);
            foreach (HandTap tap in HandTaps) tap.Write(writer);
        }

        internal void ReadHandTaps(BinaryReader reader, bool hasSounds)
        {
            int count = ReplayCount.Read(reader);
            HandTaps.Capacity = count;
            for (int i = 0; i < count; i++) HandTaps.Add(HandTap.Read(reader, hasSounds));
        }

        internal ReplayActor? Slice(int id, float from, float to)
        {
            int first = FirstFrameFrom(from);
            if (first >= Frames.Count || Frames[first].Time > to) return null;
            var slice = new ReplayActor(id, Name, Color, Skeleton, IsLocal) { Platform = Platform };
            slice.CopyLooks(this);
            foreach (CosmeticSoundTrack sound in sounds) slice.sounds.Add(sound.Slice(from, to));
            for (int i = first; i < Frames.Count && Frames[i].Time <= to; i++)
            {
                ActorFrame frame = Frames[i];
                frame.Time -= from;
                slice.Frames.Add(frame);
            }
            foreach (HandTap tap in HandTaps)
                if (tap.Time >= from && tap.Time <= to) slice.HandTaps.Add(tap.Shifted(from));
            slice.Voice = Voice.Slice(from, to);
            return slice;
        }

        internal ReplayActor Window(float from, float to)
        {
            var window = new ReplayActor(Id, Name, Color, Skeleton, IsLocal) { Platform = Platform, Voice = Voice.Window(from, to) };
            window.CopyLooks(this);
            foreach (CosmeticSoundTrack sound in sounds) window.sounds.Add(sound.Window(from, to));
            for (int i = FirstFrameFrom(from); i < Frames.Count && Frames[i].Time < to; i++) window.Frames.Add(Frames[i]);
            foreach (HandTap tap in HandTaps)
                if (tap.Time >= from && tap.Time < to) window.HandTaps.Add(tap);
            return window;
        }

        internal void Continue(ReplayActor next)
        {
            Color = next.Color;
            Platform = next.Platform;
            CopyLooks(next);
            for (int i = 0; i < next.sounds.Count; i++)
            {
                if (i < sounds.Count) sounds[i].Track.Continue(next.sounds[i].Track);
                else sounds.Add(next.sounds[i]);
            }
            Frames.AddRange(next.Frames);
            HandTaps.AddRange(next.HandTaps);
            Voice.Continue(next.Voice);
        }

        private void CopyLooks(ReplayActor source)
        {
            for (int i = 0; i < source.cosmetics.Count; i++)
            {
                RecordedCosmetic cosmetic = source.cosmetics[i];
                if (i < cosmetics.Count)
                {
                    cosmetics[i].Describe(cosmetic.NodeNames, cosmetic.Rest);
                    continue;
                }
                cosmeticIndices[cosmetic.Key] = cosmetics.Count;
                cosmetics.Add(cosmetic.Copy());
            }
            for (int i = skins.Count; i < source.skins.Count; i++)
            {
                skinIndices[source.skins[i]] = i;
                skins.Add(source.skins[i]);
            }
        }

        private int FirstFrameFrom(float time)
        {
            int low = 0, high = Frames.Count;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (Frames[mid].Time < time) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        internal bool TryFindSpan(float time, float sampleInterval, out int index, out float blend)
        {
            index = 0;
            blend = 0f;
            if (Frames.Count == 0) return false;
            int last = Frames.Count - 1;
            float edgeTolerance = sampleInterval * EdgeToleranceFactor;
            if (time < Frames[0].Time) return Frames[0].Time - time <= edgeTolerance;
            if (time >= Frames[last].Time)
            {
                index = last;
                return time - Frames[last].Time <= edgeTolerance;
            }
            int low = 0, high = last;
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                if (Frames[mid].Time <= time) low = mid;
                else high = mid - 1;
            }
            index = low;
            float gap = Frames[index + 1].Time - Frames[index].Time;
            if (gap > sampleInterval * MaxFrameGapFactor) return time - Frames[index].Time <= sampleInterval;
            blend = gap > 0f ? (time - Frames[index].Time) / gap : 0f;
            return true;
        }
    }
}
