// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using UnityEngine;

namespace Zetori.Shared.Assets
{
    internal static class AudioClipSamples
    {
        private static readonly MethodInfo ReadClip = typeof(AudioClip).GetMethod(nameof(AudioClip.GetData), new[] { typeof(float[]), typeof(int) });

        internal static bool TryRead(AudioClip clip, float[] samples) => ReadClip.Invoke(clip, new object[] { samples, 0 }) is true;
    }
}
