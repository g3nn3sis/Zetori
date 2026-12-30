// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal sealed class WholeMapLight : IDisposable
    {
        private const float RedrawSeconds = 20f;
        private const int FirstPictureRounds = 24;

        private readonly MapBlocks blocks;
        private readonly MapProbes probes;
        private readonly MapGrid grid = new MapGrid();
        private Vector4 start;
        private float drawnAt;
        private bool moves;
        private bool fresh;
        private bool stale;

        internal WholeMapLight(Shader blockShader, ComputeShader lightShader)
        {
            blocks = new MapBlocks(blockShader);
            probes = new MapProbes(lightShader);
        }

        internal void Refresh() => stale = true;

        internal void Forget()
        {
            grid.Forget();
            blocks.Forget();
            moves = false;
        }

        internal bool Redraws(Vector3 viewer, float time)
        {
            if (blocks.Drawing) return true;
            bool moved = grid.Follow(viewer.x, viewer.y, viewer.z);
            if (!moved && !stale && time - drawnAt < RedrawSeconds) return false;
            stale = false;
            drawnAt = time;
            moves = moved;
            blocks.Begin();
            return true;
        }

        internal void Draw(int layers, IReadOnlyList<Renderer> excluded)
        {
            bool complete = blocks.Advance(grid.Origin, layers, excluded);
            while (PictureClock.Paced && !complete) complete = blocks.Advance(grid.Origin, layers, excluded);
            if (!complete) return;
            start = MapBlocks.StartOf(grid.Origin);
            if (moves) probes.Move(grid.Shift, grid.Jumped);
            fresh = moves;
            moves = false;
            probes.Choose(blocks.Colour!);
        }

        internal void Light(ref ZfxEnvironment environment, int rays, float glow)
        {
            if (blocks.Colour is not { } colour) return;
            int rounds = PictureClock.Paced && fresh ? FirstPictureRounds : 1;
            fresh = false;
            for (int round = 0; round < rounds; round++) probes.Advance(colour, start, environment, rays, glow);
            environment.MapBlocks = colour;
            environment.MapProbes = probes.Light;
            environment.MapStart = start;
        }

        public void Dispose()
        {
            blocks.Dispose();
            probes.Dispose();
        }
    }
}
