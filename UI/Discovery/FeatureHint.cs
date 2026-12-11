// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Discovery
{
    internal sealed class FeatureHint
    {
        internal string Id { get; }
        internal string SeenLine { get; }
        internal Func<string> Text { get; }
        internal PanelId? Target { get; }
        internal Func<bool> Ready { get; }
        internal Func<bool> Retired { get; }
        internal float HoldSeconds { get; }
        internal bool Immediate { get; }

        internal FeatureHint(string id, Func<string> text, PanelId? target, Func<bool> ready, Func<bool> retired, float holdSeconds, bool immediate = false)
        {
            Id = id;
            SeenLine = HintCatalog.SeenLine(id);
            Text = text;
            Target = target;
            Ready = ready;
            Retired = retired;
            HoldSeconds = holdSeconds;
            Immediate = immediate;
        }
    }
}
