// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.UI.Desktop.Workspace.Layouts
{
    internal sealed class LayoutRecord
    {
        private const string Row = "@panel";
        private const float Automatic = -1;
        internal bool? Closed, Pinned;
        internal (float X, float Y)? Free;
        internal float? Width, Height;
        internal string? Host, Selected;
        internal int? Order;

        internal bool IsEmpty => Format("") == Row + "\t";

        internal static LayoutRecord From(in PanelSnapshot now, PanelSnapshot? standard)
        {
            var record = new LayoutRecord();
            bool all = standard == null;
            PanelSnapshot before = standard ?? default;
            if (all || now.Closed != before.Closed) record.Closed = now.Closed;
            if (all || now.Pinned != before.Pinned) record.Pinned = now.Pinned;
            if (now.Free != before.Free) record.Free = now.Free;
            if (all || now.Width != before.Width) record.Width = now.Width;
            if (all || now.Height != before.Height) record.Height = now.Height ?? Automatic;
            if (all || now.Host != before.Host) record.Host = now.Host;
            if (all || now.Order != before.Order) record.Order = now.Order;
            if (all || now.Selected != before.Selected) record.Selected = now.Selected;
            return record;
        }

        internal PanelSnapshot Over(PanelSnapshot standard, float standardWidth)
        {
            standard.Closed = Closed ?? standard.Closed;
            standard.Pinned = Pinned ?? standard.Pinned;
            standard.Free = Free ?? standard.Free;
            if (Width is { } width) standard.Width = width < 0 ? standardWidth : width;
            if (Height is { } height) standard.Height = height < 0 ? null : height;
            standard.Host = Host ?? standard.Host;
            standard.Order = Order ?? standard.Order;
            standard.Selected = Selected ?? standard.Selected;
            return standard;
        }

        internal static bool TryParse(string[] fields, out string id, out LayoutRecord record)
        {
            record = new LayoutRecord();
            id = fields.Length > 1 ? fields[1] : "";
            if (fields.Length < 3 || fields[0] != Row || !Identifiers.IsValid(id)) return false;
            bool any = false;
            for (int i = 2; i < fields.Length; i++)
            {
                int split = fields[i].IndexOf('=');
                if (split <= 0) continue;
                any = true;
                record.Read(fields[i].Substring(0, split), fields[i].Substring(split + 1));
            }
            return any;
        }

        private void Read(string key, string value)
        {
            switch (key)
            {
                case "closed":
                    if (bool.TryParse(value, out bool closed)) Closed = closed;
                    break;
                case "pinned":
                    if (bool.TryParse(value, out bool pinned)) Pinned = pinned;
                    break;
                case "free":
                    string[] place = value.Split(',');
                    if (place.Length == 2 && Number(place[0], out float x) && Number(place[1], out float y)) Free = (x, y);
                    break;
                case "width":
                    if (value.Length == 0) Width = Automatic;
                    else if (Number(value, out float width) && width is >= 120 and <= 2048) Width = width;
                    break;
                case "height":
                    if (value.Length == 0) Height = Automatic;
                    else if (Number(value, out float height) && height >= 0) Height = height;
                    break;
                case "host":
                    if (value.Length == 0 || Identifiers.IsValid(value)) Host = value;
                    break;
                case "order":
                    if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int order)) Order = order;
                    break;
                case "selected":
                    if (Identifiers.IsValid(value)) Selected = value;
                    break;
            }
        }

        internal static bool Number(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            value >= float.MinValue && value <= float.MaxValue;

        internal string Format(string id)
        {
            var fields = new List<string> { Row, id };
            if (Closed is { } closed) Add("closed", closed ? "true" : "false");
            if (Pinned is { } pinned) Add("pinned", pinned ? "true" : "false");
            if (Free is { } free) Add("free", NumericText.Format(free.X) + "," + NumericText.Format(free.Y));
            if (Width is { } width) Add("width", Size(width));
            if (Height is { } height) Add("height", Size(height));
            if (Host != null) Add("host", Host);
            if (Order is { } order) Add("order", NumericText.Format(order));
            if (Selected != null) Add("selected", Selected);
            return string.Join("\t", fields);

            void Add(string key, string value) => fields.Add(key + "=" + value);

            static string Size(float size) => size < 0 ? "" : NumericText.Format(size);
        }
    }
}
