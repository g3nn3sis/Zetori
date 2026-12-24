// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Bookmarks
{
    internal sealed class BookmarkList
    {
        internal const int Maximum = 64;
        internal const int MaximumNameLength = 32;

        private const int Fields = 9;
        private const char Separator = '\t';
        private const string DefaultName = "Position";

        private readonly List<CameraBookmark> items = new List<CameraBookmark>();

        internal IReadOnlyList<CameraBookmark> Items => items;

        internal bool CanAdd => items.Count < Maximum;

        internal CameraBookmark? Add(string name, CameraShot shot)
        {
            if (!CanAdd) return null;
            var added = new CameraBookmark(Unique(Clean(name)), shot);
            items.Add(added);
            return added;
        }

        internal bool Remove(CameraBookmark bookmark) => items.Remove(bookmark);

        internal IEnumerable<string> ToLines() => items.Select(Line);

        internal static BookmarkList Parse(IEnumerable<string> lines)
        {
            var list = new BookmarkList();
            foreach (string line in lines)
            {
                string[] parts = line.Split(Separator);
                if (parts.Length != Fields) continue;
                var values = new float[Fields - 1];
                bool valid = true;
                for (int i = 0; valid && i < values.Length; i++)
                    valid = float.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i])
                        && !float.IsNaN(values[i]) && !float.IsInfinity(values[i]);
                if (!valid) continue;
                var rotation = new FloatQuaternion(values[3], values[4], values[5], values[6]);
                list.Add(parts[0], new CameraShot(new Float3(values[0], values[1], values[2]), rotation.Normalized, values[7]));
            }
            return list;
        }

        private static string Line(CameraBookmark bookmark)
        {
            CameraShot shot = bookmark.Shot;
            float[] values =
            {
                shot.Position.X, shot.Position.Y, shot.Position.Z,
                shot.Rotation.X, shot.Rotation.Y, shot.Rotation.Z, shot.Rotation.W, shot.FieldOfView
            };
            return bookmark.Name + Separator + string.Join(Separator.ToString(), values.Select(value => value.ToString("R", CultureInfo.InvariantCulture)));
        }

        private static string Clean(string name)
        {
            string cleaned = new string(name.Where(character => !char.IsControl(character)).ToArray()).Trim();
            return cleaned.Length <= MaximumNameLength ? cleaned : cleaned.Substring(0, MaximumNameLength).TrimEnd();
        }

        private string Unique(string name)
        {
            if (name.Length > 0 && !Taken(name)) return name;
            string stem = name.Length > 0 ? name : DefaultName;
            for (int number = name.Length > 0 ? 2 : 1; ; number++)
            {
                string suffix = " " + number.ToString(CultureInfo.InvariantCulture);
                string candidate = stem.Substring(0, Math.Min(stem.Length, MaximumNameLength - suffix.Length)).TrimEnd() + suffix;
                if (!Taken(candidate)) return candidate;
            }
        }

        private bool Taken(string name) => items.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
