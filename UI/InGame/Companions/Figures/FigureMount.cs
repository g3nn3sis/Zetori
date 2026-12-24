// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal readonly struct FigureMount
    {
        internal readonly Vector3 Position;
        internal readonly Quaternion Rotation;
        internal readonly float Height;

        internal FigureMount(Vector3 position, Quaternion rotation, float height)
        {
            Position = position;
            Rotation = rotation;
            Height = height;
        }

        internal static FigureMount Between(FigureMount from, FigureMount to, float amount) => new FigureMount(
            Vector3.LerpUnclamped(from.Position, to.Position, amount),
            Quaternion.SlerpUnclamped(from.Rotation, to.Rotation, amount),
            Mathf.LerpUnclamped(from.Height, to.Height, amount));
    }
}
