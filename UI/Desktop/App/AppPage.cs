// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal abstract class AppPage
    {
        protected AppPage(AppContext context) => Context = context;

        protected AppContext Context { get; }

        internal virtual bool ShowsScreen(AppView view) => false;

        internal virtual bool HasSide(AppView view) => false;

        internal virtual void Seek(AppForm form)
        {
        }

        internal virtual void Actions(AppView view, List<AppAction> actions)
        {
            if (AppMap.ResetOf(view) is { } panel) AddReset(actions, panel);
        }

        protected void AddReset(List<AppAction> actions, PanelId panel)
        {
            if (Context.Reset(panel) is { } reset) actions.Add(new AppAction("Reset", () => Context.Ask(reset.Question), enabled: reset.Changed));
        }

        internal virtual void Draw(AppCanvas canvas, AppView view)
        {
            if (AppMap.FormOf(view) is { } panel) canvas.Form(Context.Form(panel));
        }

        internal virtual void DrawSide(AppCanvas canvas, AppView view)
        {
        }
    }
}
