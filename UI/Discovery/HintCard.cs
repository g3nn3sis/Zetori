// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.Base.Config;
using Zetori.UI.Sections;

namespace Zetori.UI.Discovery
{
    internal static class HintCard
    {
        internal static HintCard<SectionId> Create(DesktopApp app) => new HintCard<SectionId>(
            () => new DesktopPrompt("Tip", true),
            app.Reveal,
            SectionCatalog.Title,
            () => CasterConfig.FeatureHints.Value = false,
            "Turn off tips and the dots on unopened headset pages. Feature Hints in Settings turns them back on.");
    }
}
