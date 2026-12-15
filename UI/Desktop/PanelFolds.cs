// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelFolds
    {
        public const float SlideSeconds = 0.18f;

        private readonly HashSet<string> open = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> revealed = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly List<string> opened = new List<string>();

        public bool IsOpen(string title) => open.Contains(title);

        public float Revealed(string title) => revealed.TryGetValue(title, out float amount) ? amount : 0f;

        public bool IsShown(string title) => IsOpen(title) || Revealed(title) > 0f;

        public void Flip(string title)
        {
            if (!open.Remove(title)) Open(title);
        }

        public void Open(string title)
        {
            open.Add(title);
            if (revealed.ContainsKey(title)) return;
            revealed.Add(title, 0f);
            opened.Add(title);
        }

        public void Advance(float deltaTime)
        {
            foreach (string title in opened)
                revealed[title] = Easing.MoveTowards(revealed[title], IsOpen(title) ? 1f : 0f, deltaTime / SlideSeconds);
        }
    }
}
