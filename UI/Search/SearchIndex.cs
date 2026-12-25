// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Functions;
using Zetori.UI.Panels;

namespace Zetori.UI.Search
{
    internal sealed class SearchIndex
    {
        private readonly SearchCatalog<PanelId> index = new SearchCatalog<PanelId>();

        internal SearchIndex(PanelContent content)
        {
            for (int i = 0; i < (int)PanelId.Count; i++)
            {
                var id = (PanelId)i;
                if (!FunctionLoader.Shows(id) || !PanelVisibility.InMode(id)) continue;
                try { index.Add(id, PanelCatalog.Title(id), PanelCatalog.Description(id), content.Content(id)); }
                catch (Exception e) { Log.ExceptionOnce($"search-index-{id}", e, $"Indexing the {PanelCatalog.Title(id)} panel for search failed"); }
            }
        }

        internal SearchEntry<PanelId>[] Find(string query, int limit) => index.Find(query, limit);
    }
}
