// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions
{
    internal interface ICompanionView
    {
        float Height { get; }

        void Draw(InGameSurface surface);

        void Present(InGameModel model, float deltaTime);

        void Conceal();
    }
}
