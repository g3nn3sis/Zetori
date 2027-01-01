// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Sections.Export;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class ExportView
    {
        private readonly AppForm source, output, picture;
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal ExportView(AppContext context)
        {
            ExportSection section = context.Content.Export;
            source = context.Make("Camera", section.DrawSource, AppView.Export, SectionId.Export);
            output = context.Make("Output", section.DrawOutput, AppView.Export, SectionId.Export);
            picture = context.Make("Picture", ExportPictureControls.Draw, AppView.Export, SectionId.Export);
            left = () =>
            {
                canvas.Form(source);
                canvas.Form(output);
            };
            right = () => canvas.Form(picture);
        }

        internal void Draw(AppCanvas shared)
        {
            canvas = shared;
            canvas.Space(6);
            canvas.Columns(left, right);
        }
    }
}
