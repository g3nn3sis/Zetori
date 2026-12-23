// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace.Headers
{
    internal static class HeaderLayout
    {
        private const float ReadableTitle = 64;

        internal static HeaderFit Fit(float available, float title, float button, bool alwaysMenu, bool offersMenu,
            bool close, bool maximize, bool pin)
        {
            int free = Math.Max(0, (int)((available - Math.Min(title, ReadableTitle)) / button));
            int wanted = (close ? 1 : 0) + (maximize ? 1 : 0) + (pin ? 1 : 0);
            var fit = new HeaderFit { Menu = Claim(alwaysMenu || offersMenu || wanted > free), Close = Claim(close) };
            fit.Maximize = Claim(maximize);
            fit.Pin = Claim(pin);
            return fit;

            bool Claim(bool needed)
            {
                if (!needed || free == 0) return false;
                free--;
                return true;
            }
        }
    }
}
