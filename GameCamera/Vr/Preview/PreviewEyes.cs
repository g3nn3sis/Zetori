// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Modes;

namespace Zetori.GameCamera.Vr.Preview
{
    internal sealed class PreviewEyes
    {
        private const float FieldOfView = 90f;
        private const float NearClip = 0.01f;

        private readonly VrCameraCosmetics cosmetics = new VrCameraCosmetics();

        internal void Show(CameraWrapper output, bool listens)
        {
            GorillaTagger? tagger = GorillaTagger.Instance;
            if (tagger == null || tagger.offlineVRRig == null) return;
            output.Apply(FieldOfView, NearClip, listens);
            HeadView.Follow(output, tagger.offlineVRRig);
            cosmetics.Apply(output.Camera, true, false);
        }

        internal void Restore() => cosmetics.Restore();
    }
}
