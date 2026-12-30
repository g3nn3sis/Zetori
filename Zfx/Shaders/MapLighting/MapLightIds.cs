// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.MapLighting
{
    internal static class MapLightIds
    {
        internal static readonly int Written = Shader.PropertyToID("_ZfxProbesWritten");
        internal static readonly int Found = Shader.PropertyToID("_ZfxProbesFound");
        internal static readonly int List = Shader.PropertyToID("_ZfxProbeList");
        internal static readonly int Count = Shader.PropertyToID("_ZfxProbeCount");
        internal static readonly int Groups = Shader.PropertyToID("_ZfxProbeGroups");
        internal static readonly int Cells = Shader.PropertyToID("_ZfxCells");
        internal static readonly int CellsWritten = Shader.PropertyToID("_ZfxCellsWritten");
        internal static readonly int Part = Shader.PropertyToID("_ZfxProbePart");
        internal static readonly int Shift = Shader.PropertyToID("_ZfxProbeShift");
        internal static readonly int Gather = Shader.PropertyToID("_ZfxGather");
    }
}
