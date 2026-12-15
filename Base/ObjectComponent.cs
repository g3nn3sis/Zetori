// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Base
{
    internal abstract class ObjectComponent : MonoBehaviour
    {
        private bool stopped;

        protected virtual void Awake() => Log.Debug($"{GetType().Name} initialized.");

        protected virtual void OnDestroy()
        {
            Shutdown();
            Log.Debug($"{GetType().Name} destroyed.");
        }

        protected void OnApplicationQuit() => Shutdown();

        protected virtual void OnShutdown() { }

        private void Shutdown()
        {
            if (stopped) return;
            stopped = true;
            OnShutdown();
        }
    }
}
