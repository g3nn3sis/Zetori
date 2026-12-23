// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;

namespace Zetori.Functions
{
    internal sealed class FunctionHost : ObjectComponent
    {
        private FunctionReach loaded;

        protected override void Awake()
        {
            base.Awake();
            loaded = FunctionLoader.Current;
            Log.Info($"Loading the {loaded} features.");
        }

        private void Update()
        {
            FunctionReach current = FunctionLoader.Current;
            if (current == loaded) return;
            loaded = current;
            Log.Info($"Switching to the {loaded} features.");
            ComponentHost.Sync();
        }
    }
}
