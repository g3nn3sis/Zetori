// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.InGame.Companions.Scenes;

namespace Zetori.Tests.UI.InGame.Companions.Scenes
{
    internal sealed class RecordingBrush : ISceneBrush
    {
        internal List<(float X, float Y, float Depth, float Width, float Height, SceneColor Color)> Shapes { get; } = new();

        public void Disc(float x, float y, float depth, float width, float height, SceneColor color) => Shapes.Add((x, y, depth, width, height, color));

        public void Bar(float x, float y, float depth, float width, float height, float degrees, SceneColor color) => Shapes.Add((x, y, depth, width, height, color));

        public void Peak(float x, float y, float depth, float width, float height, SceneColor color) => Shapes.Add((x, y + height * 0.5f, depth, width, height, color));
    }
}
