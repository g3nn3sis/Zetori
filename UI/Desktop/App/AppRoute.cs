// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppRoute
    {
        private readonly AppView[] remembered = new AppView[AppMap.PageCount];
        private AppView before;

        internal AppRoute()
        {
            for (int i = 0; i < remembered.Length; i++) remembered[i] = AppMap.Views((AppPageId)i)[0];
        }

        internal AppView View { get; private set; }

        internal AppPageId Page => AppMap.PageOf(View);

        internal int Changes { get; private set; }

        internal void Open(AppPageId page) => Open(remembered[(int)page]);

        internal void Open(AppView view)
        {
            Changes++;
            if (view == View) return;
            if (View != AppView.Search) before = View;
            View = view;
            remembered[(int)Page] = view;
        }

        internal void Leave() => Open(before == View ? AppView.Home : before);

        internal void KeepWithin(Func<AppView, bool> available)
        {
            for (int i = 0; i < remembered.Length; i++)
                if (!available(remembered[i])) remembered[i] = AppMap.Views((AppPageId)i).Where(available).DefaultIfEmpty(AppView.Home).First();
            if (!available(View)) Open(Page);
        }

        internal string Format() => (View switch
        {
            AppView.Wardrobe => AppView.Home,
            AppView.Search => before,
            _ => View
        }).ToString();

        internal void Restore(string saved) =>
            Open(Enum.TryParse(saved, out AppView view) && Enum.IsDefined(typeof(AppView), view) && view != AppView.Search ? view : AppView.Home);
    }
}
