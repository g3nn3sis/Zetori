// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal readonly struct DeckLayout
    {
        internal const float Height = 84, FoldedWidth = 1120, Margin = 12, Gap = 16;
        internal const float Monitor = 117, Record = 36;
        private const float NameRoom = 112, ModeRoom = 74, RecordRoom = 56, UsualText = 13;
        private const float MonitorGap = 14, RecordGap = 10, Microphone = 34, MicrophoneText = 90;
        private const float FrameRate = 64, Ping = 58, People = 64, Unfold = 36;
        private const float TightFace = 34, RoomyFace = 40;

        private DeckLayout(float text, int faces, float face, bool named, bool recordNamed, bool monitored, bool microphoneNamed, int facts) =>
            (Name, Mode, RecordText, Faces, Face, Named, RecordNamed, Monitored, MicrophoneNamed, Facts) = (NameRoom * text, ModeRoom * text, RecordRoom * text, faces, face, named, recordNamed, monitored, microphoneNamed, facts);

        internal float Name { get; }

        internal float Mode { get; }

        internal float RecordText { get; }

        internal int Faces { get; }

        internal float Face { get; }

        internal bool Named { get; }

        internal bool RecordNamed { get; }

        internal bool Monitored { get; }

        internal bool MicrophoneNamed { get; }

        internal int Facts { get; }

        internal static DeckLayout Fit(float width, int players, int modes, bool folded, bool monitored, int textSize)
        {
            float text = Math.Max(1, textSize / UsualText);
            float room = width - Margin * 2 - modes * ModeRoom * text - Record - Microphone - Gap * 3 - (folded ? Unfold : 0);
            int faces = Math.Min(players, Math.Max(1, (int)(room / TightFace)));
            room -= faces * TightFace;
            bool named = Take(ref room, NameRoom * text + Gap);
            bool recordNamed = Take(ref room, RecordRoom * text + RecordGap);
            monitored = monitored && Take(ref room, Monitor + MonitorGap);
            bool microphoneNamed = Take(ref room, MicrophoneText * text);
            int facts = Take(ref room, FrameRate * text) ? Take(ref room, Ping * text) ? Take(ref room, People * text) ? 3 : 2 : 1 : 0;
            float face = faces > 0 ? Math.Min(RoomyFace, TightFace + Math.Max(0, room) / faces) : TightFace;
            return new DeckLayout(text, faces, face, named, recordNamed, monitored, microphoneNamed, facts);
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
