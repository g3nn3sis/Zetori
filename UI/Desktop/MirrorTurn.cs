// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.InGame.Companions.Figures;

namespace Zetori.UI.Desktop
{
    internal sealed class MirrorTurn
    {
        private const float WidthRadius = 1f / Mathf.PI;
        private const float LevelRate = 3f;
        private readonly FigureSpin spin = new FigureSpin(false);
        private float tilt;
        private bool facing;

        internal Vector2 Orbit => new Vector2(-spin.Degrees, tilt);

        internal void Drag(Vector2 fraction, float deltaTime)
        {
            if (facing && fraction == Vector2.zero) return;
            facing = false;
            spin.Drag(fraction.x, WidthRadius, deltaTime);
            tilt = PreviewOrbit.Drag(new Vector2(0f, tilt), 0f, fraction.y).y;
        }

        internal void Face()
        {
            facing = true;
            spin.Face();
        }

        internal void Twirl() => spin.Twirl();

        internal void Step(float deltaTime)
        {
            spin.Step(deltaTime);
            if (facing) tilt = Easing.Approach(tilt, 0f, LevelRate, deltaTime);
        }
    }
}
