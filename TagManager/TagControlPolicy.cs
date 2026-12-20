// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.TagManager
{
    internal readonly struct TagControlPolicy
    {
        private readonly bool replaying;
        private readonly bool inRoom;
        private readonly bool privateRoom;
        private readonly bool master;
        private readonly bool infectionRoom;
        private readonly bool takeControl;
        private readonly bool refereed;
        private readonly bool localFirst;
        private readonly bool refereeOnly;
        private readonly bool playerTags;

        public TagControlPolicy(
            bool replaying,
            bool inRoom,
            bool privateRoom,
            bool master,
            bool infectionRoom,
            bool takeControl,
            bool refereed,
            bool localFirst,
            bool refereeOnly,
            bool playerTags)
        {
            this.replaying = replaying;
            this.inRoom = inRoom;
            this.privateRoom = privateRoom;
            this.master = master;
            this.infectionRoom = infectionRoom;
            this.takeControl = takeControl;
            this.refereed = refereed;
            this.localFirst = localFirst;
            this.refereeOnly = refereeOnly;
            this.playerTags = playerTags;
        }

        public bool CanControl => !replaying && inRoom && privateRoom && master && infectionRoom;

        public bool Active => (refereed || takeControl) && CanControl;

        public bool HoldsTags => Active && (refereed || !localFirst);

        public bool BlocksPlayerTags => HoldsTags && (refereeOnly || !playerTags);

        public bool BlocksLocalTags => BlocksPlayerTags || (HoldsTags && refereed);

        public bool HandlesPlayerLeaving => HoldsTags;

        public bool PicksLocalFirst => localFirst && Active;
    }
}
