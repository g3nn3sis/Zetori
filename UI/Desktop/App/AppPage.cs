// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App
{
    internal abstract class AppPage : IDisposable
    {
        private const float FormTop = 6;

        protected AppPage(AppContext context) => Context = context;

        protected AppContext Context { get; }

        internal virtual bool ShowsScreen(AppView view) => false;

        internal virtual bool HasSide(AppView view) => false;

        internal virtual float SideWidth(AppView view) => 296;

        internal virtual void Tick()
        {
        }

        internal virtual void Rest()
        {
        }

        internal virtual void Seek(AppForm form)
        {
        }

        internal virtual void Actions(AppView view, List<AppAction> actions)
        {
            if (AppMap.ResetOf(view) is { } section) AddReset(actions, section);
        }

        protected void AddReset(List<AppAction> actions, SectionId section)
        {
            if (Context.Reset(section) is { } reset) actions.Add(new AppAction("Reset", () => Context.Ask(reset.Question), enabled: reset.Changed));
        }

        internal virtual void Draw(AppCanvas canvas, AppView view)
        {
            if (AppMap.FormOf(view) is not { } section) return;
            canvas.Space(FormTop);
            canvas.Form(Context.Form(section));
        }

        internal virtual void DrawSide(AppCanvas canvas, AppView view)
        {
        }

        public virtual void Dispose()
        {
        }
    }
}
