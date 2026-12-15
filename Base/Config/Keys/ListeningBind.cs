// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Config.Keys
{
    internal sealed class ListeningBind
    {
        private string? id;
        private int keptFrame;

        public bool Active => id != null;

        public bool Is(string candidate) => id == candidate;

        public void Start(string bind, int frame)
        {
            id = bind;
            keptFrame = frame;
        }

        public bool Keep(string candidate, int frame)
        {
            if (!Is(candidate)) return false;
            keptFrame = frame;
            return true;
        }

        public bool Abandoned(int frame) => Active && frame > keptFrame + 1;

        public void Stop() => id = null;
    }
}
