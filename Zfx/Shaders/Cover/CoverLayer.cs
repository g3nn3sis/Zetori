// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;

namespace Zetori.Zfx.Shaders.Cover
{
    internal sealed class CoverLayer : IDisposable
    {
        private readonly string name;
        private readonly CoverSpan span;
        private readonly CoverRefresh refresh;
        private CoverMap? map;

        internal CoverLayer(string name, CoverSpan span, float moveDistance, float maximumAge)
        {
            this.name = name;
            this.span = span;
            refresh = new CoverRefresh(moveDistance, maximumAge);
        }

        internal Texture? Texture => map?.Texture;

        internal Matrix4x4 WorldToMap => map != null ? map.WorldToMap : Matrix4x4.identity;

        internal void Forget() => refresh.Forget();

        internal bool Redraw(Vector3 centre, Vector3 toward, int resolution, int layers, CoverSubjects subjects, float slack)
        {
            if (!refresh.Due(centre.x, centre.y, centre.z, toward.x, toward.y, toward.z, Time.unscaledTime, slack)) return false;
            try
            {
                map ??= new CoverMap(name, span);
                map.Render(centre, toward, resolution, layers, subjects.Gather());
            }
            catch (Exception e) { Log.ExceptionOnce("zfx-cover", e, "Drawing the ZFX cover map failed"); }
            return true;
        }

        public void Dispose()
        {
            map?.Dispose();
            map = null;
        }
    }
}
