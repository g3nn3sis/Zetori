// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI
{
    internal sealed class PanelFolds
    {
        internal const float SlideSeconds = 0.18f;

        private readonly HashSet<string> open = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> revealed = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<string> opened = new List<string>();

        internal bool IsOpen(string title) => open.Contains(title);

        internal float Revealed(string title) => revealed.TryGetValue(title, out float amount) ? amount : 0f;

        internal bool IsShown(string title) => IsOpen(title) || Revealed(title) > 0f;

        internal void Flip(string title)
        {
            if (!open.Remove(title)) Open(title);
        }

        internal void Open(string title)
        {
            open.Add(title);
            if (revealed.ContainsKey(title)) return;
            revealed.Add(title, 0f);
            opened.Add(title);
        }

        internal void Advance(float deltaTime)
        {
            foreach (string title in opened)
                revealed[title] = Easing.MoveTowards(revealed[title], IsOpen(title) ? 1f : 0f, deltaTime / SlideSeconds);
        }
    }
}
