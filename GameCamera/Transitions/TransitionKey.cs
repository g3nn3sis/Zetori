// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Transitions
{
    internal readonly struct TransitionKey : IEquatable<TransitionKey>
    {
        internal TransitionKey(int mode, int subject, int node, bool firstPerson, bool replay, int jump)
        {
            Mode = mode;
            Subject = subject;
            Node = node;
            FirstPerson = firstPerson;
            Replay = replay;
            Jump = jump;
        }

        internal int Mode { get; }
        internal int Subject { get; }
        internal int Node { get; }
        internal bool FirstPerson { get; }
        internal bool Replay { get; }
        internal int Jump { get; }

        public bool Equals(TransitionKey other) =>
            Mode == other.Mode && Subject == other.Subject && Node == other.Node
            && FirstPerson == other.FirstPerson && Replay == other.Replay && Jump == other.Jump;

        public override bool Equals(object? obj) => obj is TransitionKey other && Equals(other);

        public override int GetHashCode() => (Mode, Subject, Node, FirstPerson, Replay, Jump).GetHashCode();
    }
}
