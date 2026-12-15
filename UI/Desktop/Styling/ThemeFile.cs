// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Zetori.Shared;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class ThemeFile
    {
        private readonly XElement root;

        private ThemeFile(XElement root)
        {
            this.root = root;
        }

        internal XAttribute this[string key] => root.Attribute(key) ?? throw new InvalidDataException("Missing theme property " + key);

        internal static void Save(string path, params XAttribute[] attributes)
        {
            var root = new XElement("theme", new XAttribute("version", 1), attributes);
            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full)!;
            Directory.CreateDirectory(directory);
            AtomicFile.Write(full, stream => root.Save(stream));
        }

        internal static ThemeFile Read(string path)
        {
            using var file = File.OpenRead(path);
            using var reader = XmlReader.Create(file, new XmlReaderSettings
            {
                MaxCharactersInDocument = 16384,
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });
            var root = XElement.Load(reader);
            if (root.Name != "theme" || (string?)root.Attribute("version") != "1")
                throw new InvalidDataException("Unsupported theme format.");

            return new ThemeFile(root);
        }

        internal (byte Red, byte Green, byte Blue, byte Alpha) Color(string key)
        {
            string text = this[key].Value;
            if (text.Length != 8 || !uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgba))
                throw new InvalidDataException("Expected an eight-digit RGBA colour.");
            return ((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }
    }
}
