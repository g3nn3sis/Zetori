// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text.RegularExpressions;

namespace Zetori.UI.Icons
{
    internal sealed class SvgPathData
    {
        private static readonly Regex Number = new(@"\G[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?");

        private readonly string text;

        private int index;

        internal SvgPathData(string data) => text = data;

        internal bool More
        {
            get
            {
                while (index < text.Length && (char.IsWhiteSpace(text[index]) || text[index] == ',')) index++;
                return index < text.Length;
            }
        }

        internal double Read()
        {
            if (More)
            {
                Match match = Number.Match(text, index);
                if (match.Success && double.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out double value) && Math.Abs(value) <= 1e8)
                {
                    index += match.Length;
                    return value;
                }
            }
            throw new FormatException($"Expected SVG number near {index}.");
        }

        private bool Flag()
        {
            if (!More || (text[index] != '1' && text[index] != '0')) throw new FormatException("Invalid arc flag.");
            return text[index++] == '1';
        }

        internal Point Pair() => new Point(Read(), Read());

        internal void Draw(IconPathBuilder path)
        {
            char command = ' ', previous = ' ';
            Point control = default;
            while (More)
            {
                if (char.IsLetter(text[index])) command = text[index++];
                bool relative = char.IsLower(command);
                char op = char.ToUpperInvariant(command);
                if (previous == ' ' && op != 'M') throw new FormatException("Expected SVG moveto.");
                Point now = path.Current;
                Point offset = relative ? now : default;
                Point end;
                switch (op)
                {
                    case 'M':
                        path.Move(offset + Pair());
                        command = relative ? 'l' : 'L';
                        break;
                    case 'L':
                        path.Line(offset + Pair());
                        break;
                    case 'H':
                        path.Line(new Point(offset.X + Read(), now.Y));
                        break;
                    case 'V':
                        path.Line(new Point(now.X, offset.Y + Read()));
                        break;
                    case 'C':
                    case 'S':
                        Point first = op == 'C' ? offset + Pair()
                            : previous == 'C' || previous == 'S' ? now * 2 - control : now;
                        control = offset + Pair();
                        path.Cubic(first, control, offset + Pair());
                        break;
                    case 'Q':
                    case 'T':
                        control = op == 'Q' ? offset + Pair()
                            : previous == 'Q' || previous == 'T' ? now * 2 - control : now;
                        end = offset + Pair();
                        path.Cubic((now + control * 2) * (1d / 3), (end + control * 2) * (1d / 3), end);
                        break;
                    case 'A':
                        path.Arc(Read(), Read(), Read(), Flag(), Flag(), offset + Pair());
                        break;
                    case 'Z':
                        path.Finish(true);
                        command = ' ';
                        break;
                    default:
                        throw new FormatException($"Invalid SVG command at {index}.");
                }
                previous = op;
            }
        }
    }
}
