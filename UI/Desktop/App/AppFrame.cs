// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.UI.Desktop.Workspace.Docking;

namespace Zetori.UI.Desktop.App
{
    internal readonly struct AppFrame
    {
        internal const float LeastWidth = 860, LeastHeight = 560;
        private const float UsualWidth = 1260, UsualHeight = 850;

        internal AppFrame(float x, float y, float width, float height) => (X, Y, Width, Height) = (x, y, width, height);

        internal float X { get; }

        internal float Y { get; }

        internal float Width { get; }

        internal float Height { get; }

        internal static AppFrame Centred(in AppFrame room)
        {
            float width = Math.Min(UsualWidth, room.Width), height = Math.Min(UsualHeight, room.Height);
            return new AppFrame(room.X + (room.Width - width) / 2, room.Y + (room.Height - height) / 2, width, height);
        }

        internal static AppFrame AtFoot(in AppFrame room, float width, float height)
        {
            float fitting = Math.Min(width, room.Width);
            return new AppFrame(room.X + (room.Width - fitting) / 2, room.Y + room.Height - height, fitting, height);
        }

        internal AppFrame Held(in AppFrame room) =>
            new AppFrame(Limit(X, room.X, room.X + room.Width - Width), Limit(Y, room.Y, room.Y + room.Height - Height), Width, Height);

        internal AppFrame Within(in AppFrame room)
        {
            float width = Math.Min(room.Width, Math.Max(LeastWidth, Width)), height = Math.Min(room.Height, Math.Max(LeastHeight, Height));
            return new AppFrame(Limit(X, room.X, room.X + room.Width - width), Limit(Y, room.Y, room.Y + room.Height - height), width, height);
        }

        internal AppFrame Rescaled(float by)
        {
            float x = X + Width / 2, y = Y + Height / 2;
            return new AppFrame(x * by - Width / 2, y * by - Height / 2, Width, Height);
        }

        internal static AppFrame Between(in AppFrame from, in AppFrame to, float share)
        {
            float Mix(float first, float second) => first + (second - first) * share;
            return new AppFrame(Mix(from.X, to.X), Mix(from.Y, to.Y), Mix(from.Width, to.Width), Mix(from.Height, to.Height));
        }

        internal bool Matches(in AppFrame other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;

        internal AppFrame Moved(float across, float down) => new AppFrame(X + across, Y + down, Width, Height);

        internal AppFrame Resized(WindowEdge edges, float across, float down, in AppFrame room)
        {
            float left = X, top = Y, right = X + Width, bottom = Y + Height;
            if ((edges & WindowEdge.Left) != 0) left = Limit(left + across, room.X, right - LeastWidth);
            if ((edges & WindowEdge.Right) != 0) right = Limit(right + across, left + LeastWidth, room.X + room.Width);
            if ((edges & WindowEdge.Top) != 0) top = Limit(top + down, room.Y, bottom - LeastHeight);
            if ((edges & WindowEdge.Bottom) != 0) bottom = Limit(bottom + down, top + LeastHeight, room.Y + room.Height);
            return new AppFrame(left, top, right - left, bottom - top);
        }

        internal string Format() => string.Join(",", Text(X), Text(Y), Text(Width), Text(Height));

        internal static bool TryParse(string text, out AppFrame frame)
        {
            frame = default;
            string[] parts = text.Split(',');
            if (parts.Length != 4) return false;
            var numbers = new float[4];
            for (int i = 0; i < numbers.Length; i++)
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i]) ||
                    float.IsNaN(numbers[i]) || float.IsInfinity(numbers[i])) return false;
            if (numbers[2] <= 0 || numbers[3] <= 0) return false;
            frame = new AppFrame(numbers[0], numbers[1], numbers[2], numbers[3]);
            return true;
        }

        private static string Text(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        private static float Limit(float value, float least, float most) => Math.Max(least, Math.Min(most, value));
    }
}
