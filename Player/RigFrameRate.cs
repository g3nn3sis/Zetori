// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace Zetori.Player
{
    internal static class RigFrameRate
    {
        private static readonly FieldInfo? FpsField = AccessTools.Field(typeof(VRRig), "fps");
        private static readonly AccessTools.FieldRef<VRRig, int>? FpsCounter = FpsField?.FieldType == typeof(int) ? AccessTools.FieldRefAccess<VRRig, int>(FpsField) : null;

        internal static int Read(VRRig rig)
        {
            if (FpsCounter != null) return FpsCounter(rig);
            object? value = FpsField?.GetValue(rig);
            return value is IConvertible convertible ? Mathf.RoundToInt(convertible.ToSingle(CultureInfo.InvariantCulture)) : 0;
        }
    }
}
