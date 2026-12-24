// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal interface ISceneBrush
    {
        void Disc(float x, float y, float depth, float width, float height, SceneColor color);

        void Bar(float x, float y, float depth, float width, float height, float degrees, SceneColor color);

        void Peak(float x, float y, float depth, float width, float height, SceneColor color);
    }
}
