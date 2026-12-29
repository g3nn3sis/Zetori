// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Shared.Assets;

namespace Zetori.Zfx.Effects.Engine.Skins
{
    internal sealed class TaggedSkins : IDisposable
    {
        private readonly Dictionary<Renderer, DressedBody> bodies = new Dictionary<Renderer, DressedBody>();
        private readonly List<DressedBody> worn = new List<DressedBody>();

        internal IReadOnlyList<DressedBody> Worn => worn;

        internal bool IsWorn => worn.Count > 0;

        internal void Step(float deltaTime, in EffectTuning tuning)
        {
            foreach (DressedBody body in worn) body.Wanted = TaggedSkin.None;
            if (tuning.Shown && tuning.Realistic) FindTagged();
            for (int i = worn.Count - 1; i >= 0; i--)
            {
                DressedBody body = worn[i];
                if (!body.IsGone) body.Step(deltaTime, tuning);
                if (body.IsGone || body.IsBare && body.Wanted == TaggedSkin.None) Undress(body);
            }
        }

        public void Dispose()
        {
            foreach (DressedBody body in worn) body.Dispose();
            worn.Clear();
            bodies.Clear();
        }

        private void FindTagged()
        {
            if (ReplaySession.Player is { } replay)
            {
                for (int i = 0; i < replay.Puppets.Count; i++)
                    if (replay.Puppets[i].Visible) Dress(replay.Puppets[i].Skin, Of(replay.Puppets[i].Current.Tag));
                return;
            }
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) Dress(local);
            IReadOnlyList<VRRig> rigs = VRRigCache.ActiveRigs;
            for (int i = 0; i < rigs.Count; i++)
                if (rigs[i] != null && rigs[i] != local && rigs[i].isActiveAndEnabled) Dress(rigs[i]);
        }

        private void Dress(VRRig rig)
        {
            TaggedSkin skin = Of(rig);
            if (skin != TaggedSkin.None) Dress(RigAppearance.ActiveBody(rig), skin);
        }

        private void Dress(Renderer? renderer, TaggedSkin skin)
        {
            if (skin == TaggedSkin.None || renderer == null) return;
            if (!bodies.TryGetValue(renderer, out DressedBody? body))
            {
                if (ShaderLibrary.Find(ShaderLibrary.TaggedSkin) is not { } shader) return;
                body = new DressedBody(renderer, shader);
                bodies.Add(renderer, body);
                worn.Add(body);
            }
            body.Wanted = skin;
        }

        private void Undress(DressedBody body)
        {
            worn.Remove(body);
            bodies.Remove(body.Body);
            body.Dispose();
        }

        private static TaggedSkin Of(ReplayTagState tag) => tag switch
        {
            ReplayTagState.Lava => TaggedSkin.Molten,
            ReplayTagState.Rock => TaggedSkin.Stone,
            _ => TaggedSkin.None
        };

        private static TaggedSkin Of(VRRig rig)
        {
            if (Plays(rig.lavaParticleSystem)) return TaggedSkin.Molten;
            if (Plays(rig.rockParticleSystem)) return TaggedSkin.Stone;
            return Plays(rig.iceParticleSystem) ? TaggedSkin.Ice : TaggedSkin.None;
        }

        private static bool Plays(ParticleSystem? system) => system != null && system.gameObject.activeInHierarchy && system.isEmitting;
    }
}
