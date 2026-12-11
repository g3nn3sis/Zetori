// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules.Zones
{
    internal static class ForestZones
    {
        private const float TableLeeway = 1f;

        public static readonly SquareZone Table = SquareZone.FromDiagonal((-63.36f, 2.04f, -61.94f), (-63.92f, 4.41f, -64.95f));
        public static readonly SquareZone Concrete = SquareZone.FromDiagonal((-66.33f, 2.10f, -66.16f), (-57.65f, 5.17f, -58.74f));

        public static readonly SquareZone TableLimit = Table.Expanded(TableLeeway);

        public static bool InTaggerZone((float X, float Y, float Z) body, (float X, float Y, float Z) leftHand, (float X, float Y, float Z) rightHand) =>
            Holds(TableLimit, body) && (Holds(Table, leftHand) || Holds(Table, rightHand));

        public static bool InRunnerZone((float X, float Y, float Z) body) => Holds(Concrete, body) && !Holds(Table, body);

        private static bool Holds(SquareZone zone, (float X, float Y, float Z) point) => zone.Contains(point.X, point.Y, point.Z);
    }
}
