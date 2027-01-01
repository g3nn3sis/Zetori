// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal interface IHintPrompt : IDisposable
    {
        bool Expanded { get; }

        bool Hovered { get; }

        void Tick(float dt);

        void Draw(Action<IControlSurface> drawContent);
    }
}
