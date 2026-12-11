// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules.Colors
{
    internal static class ColorNames
    {
        private readonly struct Reference
        {
            public Reference(string name, int red, int green, int blue)
            {
                Name = name;
                Lab = LabColor.From(new RefColor(red / 255f, green / 255f, blue / 255f));
            }

            public string Name { get; }

            public LabColor Lab { get; }
        }

        private static readonly string[] Names =
        {
            "white", "black", "grey", "red", "orange", "yellow", "green", "cyan", "blue", "purple", "pink", "brown"
        };

        private static readonly Reference[] References =
        {
            new Reference("white", 255, 255, 255),
            new Reference("white", 255, 255, 224),
            new Reference("white", 245, 255, 250),
            new Reference("white", 230, 230, 250),
            new Reference("white", 250, 240, 230),
            new Reference("white", 253, 245, 230),
            new Reference("white", 255, 245, 238),
            new Reference("black", 0, 0, 0),
            new Reference("grey", 128, 128, 128),
            new Reference("grey", 192, 192, 192),
            new Reference("grey", 80, 80, 80),
            new Reference("grey", 40, 40, 40),
            new Reference("red", 255, 0, 0),
            new Reference("red", 180, 0, 0),
            new Reference("red", 123, 0, 0),
            new Reference("red", 128, 0, 0),
            new Reference("red", 205, 92, 92),
            new Reference("red", 220, 20, 60),
            new Reference("red", 178, 34, 34),
            new Reference("red", 255, 99, 71),
            new Reference("red", 255, 69, 0),
            new Reference("orange", 255, 165, 0),
            new Reference("orange", 255, 140, 0),
            new Reference("orange", 255, 127, 80),
            new Reference("orange", 255, 128, 0),
            new Reference("orange", 255, 218, 185),
            new Reference("yellow", 255, 255, 0),
            new Reference("yellow", 255, 215, 0),
            new Reference("yellow", 255, 250, 205),
            new Reference("yellow", 240, 230, 140),
            new Reference("yellow", 238, 232, 170),
            new Reference("yellow", 250, 250, 210),
            new Reference("yellow", 128, 128, 0),
            new Reference("green", 0, 204, 0),
            new Reference("green", 0, 128, 0),
            new Reference("green", 0, 255, 0),
            new Reference("green", 0, 100, 0),
            new Reference("green", 34, 139, 34),
            new Reference("green", 46, 139, 87),
            new Reference("green", 60, 179, 113),
            new Reference("green", 143, 188, 143),
            new Reference("green", 102, 205, 170),
            new Reference("green", 144, 238, 144),
            new Reference("green", 152, 251, 152),
            new Reference("green", 127, 255, 127),
            new Reference("green", 127, 255, 0),
            new Reference("green", 0, 255, 127),
            new Reference("green", 50, 205, 50),
            new Reference("cyan", 0, 255, 255),
            new Reference("cyan", 127, 255, 212),
            new Reference("cyan", 224, 255, 255),
            new Reference("cyan", 0, 139, 139),
            new Reference("cyan", 0, 128, 128),
            new Reference("blue", 0, 0, 255),
            new Reference("blue", 0, 0, 160),
            new Reference("blue", 0, 0, 128),
            new Reference("blue", 65, 105, 225),
            new Reference("blue", 30, 144, 255),
            new Reference("blue", 8, 90, 177),
            new Reference("blue", 0, 191, 255),
            new Reference("blue", 135, 206, 235),
            new Reference("blue", 70, 130, 180),
            new Reference("blue", 173, 216, 230),
            new Reference("purple", 153, 0, 204),
            new Reference("purple", 123, 3, 252),
            new Reference("purple", 75, 0, 130),
            new Reference("purple", 186, 85, 211),
            new Reference("purple", 106, 90, 205),
            new Reference("purple", 72, 61, 139),
            new Reference("purple", 221, 160, 221),
            new Reference("purple", 238, 130, 238),
            new Reference("purple", 139, 0, 139),
            new Reference("pink", 255, 0, 255),
            new Reference("pink", 255, 192, 203),
            new Reference("pink", 255, 105, 180),
            new Reference("pink", 255, 20, 147),
            new Reference("pink", 255, 102, 178),
            new Reference("pink", 255, 153, 204),
            new Reference("pink", 255, 182, 193),
            new Reference("pink", 250, 128, 114),
            new Reference("pink", 255, 160, 122),
            new Reference("pink", 233, 150, 122),
            new Reference("pink", 240, 128, 128),
            new Reference("pink", 255, 228, 225),
            new Reference("brown", 165, 42, 42),
            new Reference("brown", 139, 69, 19),
            new Reference("brown", 160, 82, 45),
            new Reference("brown", 205, 133, 63),
            new Reference("brown", 184, 134, 11),
            new Reference("brown", 244, 164, 96),
            new Reference("brown", 210, 105, 30),
            new Reference("brown", 222, 184, 135),
            new Reference("brown", 210, 180, 140),
            new Reference("brown", 188, 143, 143),
            new Reference("brown", 128, 64, 26)
        };

        public static IReadOnlyList<string> All => Names;

        public static string Of(RefColor color)
        {
            var target = LabColor.From(color);
            var best = References[0];
            var bestDistance = double.MaxValue;
            foreach (var reference in References)
            {
                var distance = reference.Lab.DistanceTo(target);
                if (distance < bestDistance)
                {
                    best = reference;
                    bestDistance = distance;
                }
            }

            return best.Name;
        }
    }
}
