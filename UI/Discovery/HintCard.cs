// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.Base.Config;

namespace Zetori.UI.Discovery
{
    internal static class HintCard
    {
        internal static HintCard<PanelId> Create(PanelOrchestrator panels) => new HintCard<PanelId>(
            () => new PromptPanel("Tip", true),
            panels.Reveal,
            PanelCatalog.Title,
            () => CasterConfig.FeatureHints.Value = false,
            "Turn off tips and the dots on unopened panels. Feature Hints in the Interface panel turns them back on.");
    }
}
