// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppRoute
    {
        private readonly AppView[] remembered = Array.ConvertAll(AppMap.Pages, page => AppMap.Views(page)[0]);
        private AppView before;

        internal AppView View { get; private set; }

        internal AppPageId Page => AppMap.PageOf(View);

        internal int Changes { get; private set; }

        internal void Open(AppPageId page) => Open(remembered[(int)page]);

        internal void Open(AppView view)
        {
            Changes++;
            if (view == View) return;
            before = View;
            View = view;
            remembered[(int)Page] = view;
        }

        internal void Leave() => Open(before == View ? AppView.Home : before);

        internal void KeepWithin(Func<AppView, bool> available)
        {
            for (int i = 0; i < remembered.Length; i++)
                if (!available(remembered[i])) remembered[i] = AppMap.Views((AppPageId)i)[0];
            if (!available(View)) Open(Page);
        }

        internal string Format() => View == AppView.Wardrobe ? AppView.Home.ToString() : View.ToString();

        internal void Restore(string saved) =>
            Open(Enum.TryParse(saved, out AppView view) && Enum.IsDefined(typeof(AppView), view) ? view : AppView.Home);
    }
}
