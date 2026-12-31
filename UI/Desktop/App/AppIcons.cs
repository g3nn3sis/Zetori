// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Desktop.App
{
    internal static class AppIcons
    {
        private const string Frame = "<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2'>";
        internal static readonly IconGraphic Home = Shape("<path d='M4 11L12 4L20 11V20H15V14H9V20H4Z'/>");
        internal static readonly IconGraphic Search = Shape("<circle cx='10.5' cy='10.5' r='6.5'/><path d='M15.5 15.5L21 21'/>");
        internal static readonly IconGraphic Previous = Shape("<path d='M15 5L8 12L15 19'/>");
        internal static readonly IconGraphic Next = Shape("<path d='M9 5L16 12L9 19'/>");
        internal static readonly IconGraphic Microphone = Shape("<rect x='9' y='3' width='6' height='11' rx='3'/><path d='M5 11V12C5 16 8 18.5 12 18.5C16 18.5 19 16 19 12V11M12 18.5V21.5'/>");
        internal static readonly IconGraphic Live = Shape("<rect x='3' y='5' width='18' height='12' rx='2'/><path d='M9 21H15M10 8.5L14.5 11L10 13.5Z'/>");
        internal static readonly IconGraphic Fold = Shape("<path d='M4 19H20M7 8L12 13L17 8'/>");
        internal static readonly IconGraphic Unfold = Shape("<path d='M4 19H20M7 13L12 8L17 13'/>");
        internal static readonly IconGraphic Table = Shape("<path d='M3 8H21M6 8V19M18 8V19M6 13H18'/>");

        internal static IconGraphic? Of(AppPageId page) => page switch
        {
            AppPageId.Home => Home,
            AppPageId.Players => IconLibrary.Graphic(IconGlyph.People),
            AppPageId.Live => Live,
            AppPageId.Camera => IconLibrary.Graphic(IconGlyph.Camera),
            AppPageId.Streaming => IconLibrary.Graphic(IconGlyph.Broadcast),
            AppPageId.Graphics => IconLibrary.Graphic(IconGlyph.Sparkles),
            AppPageId.Overlays => IconLibrary.Graphic(IconGlyph.Layers),
            AppPageId.Replays => IconLibrary.Graphic(IconGlyph.Replay),
            AppPageId.Presets => IconLibrary.Graphic(IconGlyph.Sliders),
            AppPageId.Match => IconLibrary.Graphic(IconGlyph.Whistle),
            AppPageId.Sound => IconLibrary.Graphic(IconGlyph.Speaker),
            AppPageId.Sky => IconLibrary.Graphic(IconGlyph.Cloud),
            AppPageId.Wardrobe => IconLibrary.Graphic(IconGlyph.Shirt),
            AppPageId.Movement => IconLibrary.Graphic(IconGlyph.Move),
            _ => IconLibrary.Graphic(IconGlyph.Gear)
        };

        private static IconGraphic Shape(string body) => SvgReader.Read(Frame + body + "</svg>");
    }
}
