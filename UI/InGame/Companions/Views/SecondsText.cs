// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay.Timeline;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class SecondsText
    {
        private int shown = -1;
        private string text = string.Empty;

        internal string Of(float seconds)
        {
            int whole = Mathf.Max(0, Mathf.FloorToInt(seconds));
            if (whole == shown) return text;
            shown = whole;
            return text = ReplayTimeline.Format(whole);
        }
    }
}
