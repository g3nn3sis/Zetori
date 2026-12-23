// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky
{
    internal static class GameSkyLight
    {
        private static readonly Vector3 MorningSun = new Vector3(0.75f, 0.35f, 0.4f).normalized;
        private static readonly Vector3 DaySun = new Vector3(0.45f, 0.75f, 0.3f).normalized;
        private static readonly Vector3 EveningSun = new Vector3(-0.75f, 0.28f, 0.45f).normalized;
        private static readonly Vector3 Moon = new Vector3(-0.35f, 0.65f, 0.55f).normalized;

        internal static SkyLighting At(SkyMoment moment, Texture? map) => moment switch
        {
            SkyMoment.Morning => new SkyLighting(map, 0f, 1f, MorningSun, MorningSun, new Color(1f, 0.78f, 0.55f), 0.8f, new Color(0.75f, 0.66f, 0.6f), false),
            SkyMoment.Day => new SkyLighting(map, 0f, 1f, DaySun, DaySun, new Color(1f, 0.93f, 0.8f), 0.9f, new Color(0.55f, 0.68f, 0.8f), false),
            SkyMoment.Evening => new SkyLighting(map, 0f, 1f, EveningSun, EveningSun, new Color(1f, 0.6f, 0.32f), 0.9f, new Color(0.6f, 0.4f, 0.35f), false),
            _ => new SkyLighting(map, 0f, 1f, Moon, Moon, new Color(0.55f, 0.72f, 1f), 0.5f, new Color(0.04f, 0.06f, 0.12f), false, 1f)
        };
    }
}
