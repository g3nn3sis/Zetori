// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Zfx.Shaders.Grading
{
    internal sealed class GradeTexture : IDisposable
    {
        private readonly byte[] texels = new byte[GradeLut.ByteCount];
        private readonly ZfxLook baking = new ZfxLook();
        private readonly Texture2D texture = new Texture2D(GradeLut.Width, GradeLut.Size, TextureFormat.RGBA32, false, false)
        {
            name = "_Zetori Grade",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        private Task? work;
        private bool stale = true;

        internal Texture2D Texture => texture;

        internal bool Ready { get; private set; }

        internal bool Settled => Ready && !stale && work == null;

        internal void Invalidate() => stale = true;

        internal void Tick(ZfxLook look)
        {
            if (work != null)
            {
                if (!work.IsCompleted) return;
                Upload(work);
                work = null;
            }
            if (!stale) return;
            stale = false;
            baking.CopyFrom(look);
            work = Task.Run(() => GradeLut.Bake(baking, texels));
        }

        private void Upload(Task finished)
        {
            if (finished.IsFaulted)
            {
                Log.ExceptionOnce("zfx-grade", finished.Exception!.GetBaseException(), "Preparing the ZFX colours failed");
                return;
            }
            texture.LoadRawTextureData(texels);
            texture.Apply(false);
            Ready = true;
        }

        public void Dispose()
        {
            work?.Wait();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
