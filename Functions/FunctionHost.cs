// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.UI.Loading;

namespace Zetori.Functions
{
    internal sealed class FunctionHost : ObjectComponent
    {
        private bool changed;

        protected override void Awake()
        {
            base.Awake();
            foreach (ConfigEntry<bool> function in CasterConfig.Functions) WatchSetting(function, () => changed = true);
            if (!FunctionLoader.IsLoaded(FunctionId.VrCamera)) HeadsetPreparation.Current.SkipTablet();
        }

        private void Update()
        {
            if (!changed) return;
            changed = false;
            ComponentHost.Sync();
        }
    }
}
