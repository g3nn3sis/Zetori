// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal readonly struct DeckLayout
    {
        internal const float Height = 84, FoldedWidth = 1120, Margin = 12, Gap = 16;
        internal const float Monitor = 117, Name = 112, Mode = 74, Record = 36, RecordText = 56;
        private const float MonitorGap = 14, RecordGap = 10, Microphone = 34, MicrophoneText = 90;
        private const float FrameRate = 64, Ping = 58, People = 64, Unfold = 36;
        private const float TightFace = 34, RoomyFace = 40;

        private DeckLayout(int faces, float face, bool named, bool recordNamed, bool monitored, bool microphoneNamed, int facts) =>
            (Faces, Face, Named, RecordNamed, Monitored, MicrophoneNamed, Facts) = (faces, face, named, recordNamed, monitored, microphoneNamed, facts);

        internal int Faces { get; }

        internal float Face { get; }

        internal bool Named { get; }

        internal bool RecordNamed { get; }

        internal bool Monitored { get; }

        internal bool MicrophoneNamed { get; }

        internal int Facts { get; }

        internal static DeckLayout Fit(float width, int players, int modes, bool folded, bool monitored)
        {
            float room = width - Margin * 2 - modes * Mode - Record - Microphone - Gap * 3 - (folded ? Unfold : 0);
            int faces = Math.Min(players, Math.Max(1, (int)(room / TightFace)));
            room -= faces * TightFace;
            bool named = Take(ref room, Name + Gap);
            bool recordNamed = Take(ref room, RecordText + RecordGap);
            monitored = monitored && Take(ref room, Monitor + MonitorGap);
            bool microphoneNamed = Take(ref room, MicrophoneText);
            int facts = Take(ref room, FrameRate) ? Take(ref room, Ping) ? Take(ref room, People) ? 3 : 2 : 1 : 0;
            float face = faces > 0 ? Math.Min(RoomyFace, TightFace + Math.Max(0, room) / faces) : TightFace;
            return new DeckLayout(faces, face, named, recordNamed, monitored, microphoneNamed, facts);
        }

        internal static int First(int shown, int players, int watched)
        {
            if (shown >= players) return 0;
            return Math.Max(0, Math.Min(players - shown, watched - shown / 2));
        }

        private static bool Take(ref float room, float needed)
        {
            if (room < needed) return false;
            room -= needed;
            return true;
        }
    }
}
