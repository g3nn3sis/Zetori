// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Unity.Collections;
using UnityEngine.Rendering;
using Zetori.GameCamera.Framing;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderFrameSlot
    {
        internal RenderFrameSlot(byte[] pixels)
        {
            Pixels = pixels;
            Received = Receive;
        }

        internal byte[] Pixels { get; }
        internal Action<AsyncGPUReadbackRequest> Received { get; }
        internal PictureLayout Layout { get; private set; }
        internal bool Ready { get; private set; }
        internal bool Failed { get; private set; }

        internal void Expect(PictureLayout layout)
        {
            Layout = layout;
            Ready = false;
            Failed = false;
        }

        private void Receive(AsyncGPUReadbackRequest request)
        {
            if (request.hasError) Failed = true;
            else
            {
                NativeArray<byte> pixels = request.GetData<byte>();
                if (pixels.Length == Pixels.Length) pixels.CopyTo(Pixels);
                else Failed = true;
            }
            Ready = true;
        }
    }
}
