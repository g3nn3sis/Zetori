// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Vr;
using Zetori.UI.Sections;

namespace Zetori.Functions
{
    internal static class FunctionLoader
    {
        internal static FunctionReach Current => VrCameraRig.HeadsetActive ? FunctionReach.Headset : FunctionReach.Desktop;

        internal static bool Runs(FunctionReach reach) => (reach & Current) != 0;

        internal static bool Shows(SectionId section) => Runs(SectionCatalog.Reach(section));
    }
}
