// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Xml;
using System.Xml.Linq;

namespace Zetori.UI.Icons
{
    internal static class SvgReader
    {
        internal static IconGraphic Read(string svg)
        {
            if (svg == null) throw new ArgumentNullException(nameof(svg));
            var settings = new XmlReaderSettings
            {
                XmlResolver = null,
                DtdProcessing = DtdProcessing.Prohibit,
                MaxCharactersInDocument = 262144
            };
            XElement root;
            try
            {
                using var input = new StringReader(svg);
                using var reader = XmlReader.Create(input, settings);
                root = XElement.Load(reader);
            }
            catch (XmlException error)
            {
                throw new FormatException("Malformed SVG.", error);
            }
            if (root.Name.LocalName != "svg") throw new FormatException("Expected SVG root.");
            IconGraphic graphic;
            if (root.Attribute("viewBox") is XAttribute box)
            {
                var values = new SvgPathData(box.Value);
                graphic = new IconGraphic(values.Read(), values.Read(), values.Read(), values.Read());
                if (values.More) throw new FormatException("Invalid viewBox.");
            }
            else graphic = new IconGraphic(0, 0, Value(root, "width", 24), Value(root, "height", 24));
            Visit(root, graphic, new Dictionary<string, string>(), 0);
            return graphic;
        }

        private static double Numeric(string number)
        {
            number = number.Trim();
            if (number.EndsWith("px", StringComparison.Ordinal)) number = number.Substring(0, number.Length - 2);
            var data = new SvgPathData(number);
            double value = data.Read();
            if (data.More) throw new FormatException("Invalid SVG dimension.");
            return value;
        }

        private static double Value(XElement node, string key, double fallback = 0) =>
            node.Attribute(key) is XAttribute attr ? Numeric(attr.Value) : fallback;

        private static void Visit(XElement node, IconGraphic graphic, Dictionary<string, string> inherited, int depth)
        {
            if (depth > 48) throw new FormatException("SVG group depth exceeded.");
            var style = new Dictionary<string, string>(inherited);
            foreach (var attribute in node.Attributes())
            {
                string key = attribute.Name.LocalName;
                if (IsStyle(key) && attribute.Value != "inherit") style[key] = attribute.Value.Trim();
            }
            foreach (var item in ((string?)node.Attribute("style") ?? "").Split(';'))
            {
                int split = item.IndexOf(':');
                if (split < 0) continue;
                string key = item.Substring(0, split).Trim();
                string value = item.Substring(split + 1).Trim();
                if (IsStyle(key) && value != "inherit") style[key] = value;
            }
            string Get(string key, string fallback = "") => style.TryGetValue(key, out var v) ? v : fallback;
            bool Painted(string key, string fallback) =>
                Get(key, fallback) is not ("none" or "transparent") && Numeric(Get(key + "-opacity", "1")) > 0;

            if (Get("display") == "none" || Numeric(Get("opacity", "1")) <= 0) return;
            string kind = node.Name.LocalName;
            if (kind == "svg" || kind == "g")
            {
                foreach (var child in node.Elements()) Visit(child, graphic, style, depth + 1);
                return;
            }
            var path = new IconPathBuilder(graphic, Painted("fill", "black"), Get("fill-rule") == "evenodd",
                Painted("stroke", "none") ? Numeric(Get("stroke-width", "1")) : 0, Get("stroke-linecap") == "round");
            double N(string key) => Value(node, key);
            switch (kind)
            {
                case "path":
                    new SvgPathData((string?)node.Attribute("d") ?? "").Draw(path);
                    break;
                case "line":
                    path.Move(new Point(N("x1"), N("y1")));
                    path.Line(new Point(N("x2"), N("y2")));
                    break;
                case "polyline":
                case "polygon":
                    var points = new SvgPathData((string?)node.Attribute("points") ?? "");
                    if (points.More) path.Move(points.Pair());
                    while (points.More) path.Line(points.Pair());
                    break;
                case "circle":
                case "ellipse":
                    double rx = N(kind == "circle" ? "r" : "rx");
                    double ry = N(kind == "circle" ? "r" : "ry");
                    if (rx <= 0 || ry <= 0) return;
                    Point center = new Point(N("cx"), N("cy"));
                    Point side = new Point(rx, 0);
                    path.Move(center - side);
                    path.Arc(rx, ry, 0, false, true, center + side);
                    path.Arc(rx, ry, 0, false, true, center - side);
                    break;
                case "rect":
                    double w = N("width"), h = N("height");
                    if (w <= 0 || h <= 0) return;
                    Rectangle(path, N("x"), N("y"), w, h, Math.Min(w / 2, Value(node, "rx", N("ry"))),
                        Math.Min(h / 2, Value(node, "ry", N("rx"))));
                    break;
            }
            path.Finish(kind is "rect" or "circle" or "ellipse" or "polygon");
        }

        private static bool IsStyle(string key) => key is "fill" or "fill-rule" or "stroke" or "stroke-width"
            or "stroke-linecap" or "display" or "opacity" or "fill-opacity" or "stroke-opacity";

        private static void Rectangle(IconPathBuilder path, double x, double y, double w, double h, double rx, double ry)
        {
            void Corner(double a, double b) => path.Arc(rx, ry, 0, false, true, new Point(a, b));
            path.Move(new Point(x + rx, y));
            path.Line(new Point(x + w - rx, y));
            Corner(x + w, y + ry);
            path.Line(new Point(x + w, y + h - ry));
            Corner(x + w - rx, y + h);
            path.Line(new Point(x + rx, y + h));
            Corner(x, y + h - ry);
            path.Line(new Point(x, y + ry));
            Corner(x + rx, y);
        }
    }
}
