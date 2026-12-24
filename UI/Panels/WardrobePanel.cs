// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player;
using Zetori.Player.Wardrobe;
using Zetori.Replay;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Feedback;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Panels
{
    internal sealed class WardrobePanel : IDisposable
    {
        internal const float Width = 420f;
        private const int DesktopColumns = 4;
        private const int HeadsetColumns = 4;
        private const float HeadsetPreviewHeight = InGameMetrics.SideWidth / InGameMirror.AspectRatio;
        private const int CarouselRows = 2;
        private const float CarouselTileWidth = 0.0965f;
        private const float CategoryWidth = 0.088f;
        private const string WearingCategory = "Wearing";
        private const string ReplayingNotice = "Exit replay to change cosmetics.";
        private readonly InGameMirror mirror = new InGameMirror();
        private readonly WardrobeFilter<Tile> filter = new WardrobeFilter<Tile>();
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly Dictionary<IReadOnlyList<Tile>, (float Offset, int First, int End)> grids = new();
        private readonly Action drawCollection;
        private readonly Action drawCategory;
        private readonly Action drawWearing;
        private readonly Action drawSearch;
        private readonly Action drawOutfit;
        private readonly Action drawHeadsetRow;
        private readonly Action drawHands;
        private readonly Action selectDesktopLeft;
        private readonly Action selectDesktopRight;
        private readonly InGameStrip categoryStrip = new InGameStrip(1, CategoryWidth, InGameMetrics.RailTabHeight, InGameMetrics.ColumnGap, InGameMetrics.RowGap);
        private readonly InGameStrip carousel = new InGameStrip(CarouselRows, CarouselTileWidth, InGameMetrics.TileHeight, InGameMetrics.ColumnGap, InGameMetrics.RowGap);
        private readonly Dictionary<string, Action> chooseCategory = new Dictionary<string, Action>(StringComparer.Ordinal);
        private string shownCategory = WearingCategory;
        private Texture? preview;
        private IPanelSurface? drawing;
        private IReadOnlyList<Tile>? headsetItems;
        private int headsetFirst;
        private Tile? desktopMenu;
        private Tile? headsetMenu;
        private bool desktopWearing;
        private bool headsetWearing;
        private bool drawingWearing;
        private bool dismissMenu;
        private int revision = -1;
        private int lastHeadsetFrame = -2;
        private int lastOutfit = -1;
        private string outfit = string.Empty;
        private string query = string.Empty;
        private string appliedQuery = string.Empty;
        private bool active;
        private Vector2 orbit;
        private Vector2 scroll;
        private Vector2 collectionOrigin;
        private float collectionHeight;
        private bool resetTileFocus;
        private string drawingCategory = string.Empty;

        private sealed class Tile
        {
            internal WardrobeItem Item { get; }
            internal string Hint { get; }
            internal Action Select { get; }

            internal readonly Thumbnail Thumbnail;

            internal Tile(WardrobeItem item, WardrobePanel owner)
            {
                Thumbnail = (out Texture texture, out Rect uv, out float aspect) => WardrobeThumbnail.TryGet(item, out texture, out uv, out aspect);
                Item = item;
                Select = () => owner.Select(this);
                Hint = item.Name + (item.Sided ? " - Right-click or tap to choose a hand." : " - Select to equip or remove.");
            }
        }

        internal bool InHeadset { get; private set; }

        internal static bool MirrorsBesidePanel => CasterConfig.InGamePreviewPanel.Value;

        internal WardrobePanel()
        {
            drawCollection = DrawCollection;
            drawCategory = DrawCategory;
            drawWearing = DrawWearing;
            drawOutfit = DrawOutfit;
            drawSearch = DrawSearch;
            drawHeadsetRow = DrawHeadsetRow;
            drawHands = DrawHands;
            selectDesktopLeft = () => SelectDesktopHand(true);
            selectDesktopRight = () => SelectDesktopHand(false);
        }

        internal void OpenHeadset()
        {
            InHeadset = true;
            headsetMenu = null;
            WardrobeInventory.Refresh();
        }

        internal void CloseHeadset()
        {
            if (!InHeadset) return;
            InHeadset = false;
            headsetMenu = null;
            if (!PanelVisibility.IsShown(PanelId.Wardrobe)) WardrobeInventory.CancelPending();
        }

        internal void Tick(bool desktop)
        {
            bool visible = desktop || (InHeadset && Time.frameCount - lastHeadsetFrame <= 1);
            if (!visible || ReplaySession.IsReplaying)
            {
                if (!active) return;
                active = false;
                desktopMenu = null;
                headsetMenu = null;
                WardrobeThumbnail.Clear();
                WardrobeInventory.CancelPending();
                Conceal();
                return;
            }
            active = true;
            WardrobeModelPreview.Trim();
            WardrobeInventory.Refresh();
            if (!desktop) desktopMenu = null;
            VRRig? rig = NetworkedPlayerManager.LocalRig;
            if (rig == null || (!desktop && MirrorsBesidePanel))
            {
                Conceal();
                return;
            }
            try { preview = mirror.Follow(rig, orbit); }
            catch (Exception e)
            {
                Conceal();
                Log.ExceptionOnce("wardrobe-preview", e, "Wardrobe preview unavailable");
            }
        }

        private void Conceal()
        {
            mirror.Conceal();
            preview = null;
        }

        internal void CloseDesktop()
        {
            desktopMenu = null;
            Conceal();
            WardrobeInventory.CancelPending();
        }

        public void Dispose()
        {
            WardrobeInventory.CancelPending();
            WardrobeThumbnail.Clear();
            mirror.Dispose();
        }

        internal void Draw(IPanelSurface panel)
        {
            drawing = panel;
            try
            {
                if (panel is InGameSurface surface) DrawHeadset(surface);
                else if (panel is Panel desktop) DrawDesktop(desktop);
            }
            finally { drawing = null; }
        }

        private void DrawDesktop(Panel panel)
        {
            bool outfits = !ReplaySession.IsReplaying && WardrobeOutfits.CanSwitch;
            panel.BesidePreview(preview, ref orbit, outfits ? drawOutfit : null, SetupPanels.DrawIdentity);
            Event current = Event.current;
            dismissMenu = desktopMenu != null && current.rawType == EventType.MouseDown;
            if (desktopMenu != null && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                desktopMenu = null;
                current.Use();
            }
            if (ReplaySession.IsReplaying)
            {
                panel.Label(ReplayingNotice);
                return;
            }
            DrawStatus(panel);
            if (WardrobeInventory.Items.Count == 0)
            {
                DrawNothingOwned(panel);
                return;
            }
            DrawClearOutfit(panel);
            panel.HorizontalArea(drawSearch);
            RefreshStaleGroups();
            if (resetTileFocus)
            {
                panel.ClearNavigation();
                resetTileFocus = false;
            }
            collectionHeight = Mathf.Clamp(UiScale.Height - 430f, 210f, 470f);
            Vector2 previous = scroll;
            scroll = panel.ScrollArea(scroll, collectionHeight, 32, drawCollection);
            if (previous != scroll) panel.ClearNavigation();
            if (dismissMenu || previous != scroll) desktopMenu = null;
        }

        private void DrawHeadset(InGameSurface surface)
        {
            lastHeadsetFrame = Time.frameCount;
            if (ReplaySession.IsReplaying)
            {
                surface.Label(ReplayingNotice);
                return;
            }
            if (!MirrorsBesidePanel)
            {
                surface.EnterRegion(InGameRegion.Side);
                DrawHeadsetSide(surface);
                surface.EnterRegion(InGameRegion.Body);
            }
            if (WardrobeInventory.Items.Count == 0)
            {
                DrawNothingOwned(surface);
                return;
            }
            surface.HorizontalArea(drawSearch);
            RefreshStaleGroups();
            if (MirrorsBesidePanel) DrawCarousel(surface);
            else DrawCollection();
        }

        private void DrawCarousel(InGameSurface surface)
        {
            if (filter.Categories.Count == 0)
            {
                surface.Label("No matching cosmetics.");
                return;
            }
            if (!IsListed(shownCategory)) shownCategory = filter.Searching ? filter.Categories[0] : WearingCategory;
            surface.BeginStrip(categoryStrip);
            if (!filter.Searching) DrawCategoryTab(surface, WearingCategory);
            for (int i = 0; i < filter.Categories.Count; i++) DrawCategoryTab(surface, filter.Categories[i]);
            surface.EndStrip();
            bool wearing = shownCategory == WearingCategory;
            IReadOnlyList<Tile> items = wearing ? filter.Wearing : filter.Items(shownCategory);
            drawingWearing = wearing;
            if (items.Count == 0)
            {
                surface.Label("Nothing equipped. Swipe the tabs above to browse what you own.");
                return;
            }
            surface.BeginStrip(carousel);
            for (int i = 0; i < items.Count; i++) DrawHeadsetTile(surface, items[i]);
            surface.EndStrip();
            if (headsetMenu != null && items.Contains(headsetMenu)) surface.HorizontalArea(drawHands);
            else surface.StripScroller(carousel);
        }

        private bool IsListed(string category)
        {
            if (category == WearingCategory) return !filter.Searching;
            for (int i = 0; i < filter.Categories.Count; i++)
                if (filter.Categories[i] == category) return true;
            return false;
        }

        private void DrawCategoryTab(InGameSurface surface, string category)
        {
            if (!chooseCategory.TryGetValue(category, out Action? choose))
            {
                choose = () => ShowCategory(category);
                chooseCategory[category] = choose;
            }
            surface.Tab(category, (int)(category == WearingCategory ? IconGlyph.Person : IconGlyph.Shirt), category == shownCategory, false, choose);
        }

        private void ShowCategory(string category)
        {
            if (category == shownCategory) return;
            bool forward = CategoryIndex(category) > CategoryIndex(shownCategory);
            shownCategory = category;
            headsetMenu = null;
            carousel.Enter(forward);
            categoryStrip.Reveal(CategoryIndex(category));
        }

        private int CategoryIndex(string category)
        {
            if (category == WearingCategory) return 0;
            for (int i = 0; i < filter.Categories.Count; i++)
                if (filter.Categories[i] == category) return filter.Searching ? i : i + 1;
            return 0;
        }

        internal void DrawMirrorControls(InGameSurface surface, string tip)
        {
            surface.Label(WardrobeInventory.Status.Length > 0 ? WardrobeInventory.Status : tip);
            if (WardrobeInventory.Items.Count > 0) DrawClearOutfit(surface);
        }

        private void DrawHeadsetSide(InGameSurface surface)
        {
            if (preview != null) orbit = surface.Preview(preview, HeadsetPreviewHeight, orbit);
            else surface.Block(string.Empty, HeadsetPreviewHeight);
            if (WardrobeOutfits.CanSwitch) surface.HorizontalArea(drawOutfit);
            if (WardrobeInventory.Items.Count > 0) DrawClearOutfit(surface);
            DrawStatus(surface);
        }

        private static void DrawStatus(IPanelSurface panel)
        {
            if (WardrobeInventory.Status.Length > 0) panel.Label(WardrobeInventory.Status);
        }

        private static void DrawNothingOwned(IPanelSurface panel)
        {
            if (WardrobeInventory.Status.Length == 0) panel.Label("No owned cosmetics loaded yet.");
        }

        private static void DrawClearOutfit(IPanelSurface panel)
        {
            panel.Button("Clear Outfit", () => panel.Confirm("Clear Outfit", "Every cosmetic you are wearing comes off and the change is saved to your current outfit. You still own them and can put them back on.", WardrobeInventory.ClearOutfit), WardrobeInventory.CanClear);
            panel.Hint("Remove every cosmetic you are wearing.");
        }

        private void RefreshStaleGroups()
        {
            if (revision != WardrobeInventory.Revision || query != appliedQuery) RefreshGroups();
        }

        private void DrawOutfit()
        {
            IPanelSurface panel = drawing!;
            if (lastOutfit != WardrobeOutfits.Number)
            {
                lastOutfit = WardrobeOutfits.Number;
                outfit = $"Outfit {lastOutfit}";
            }
            panel.Button("Previous", PreviousOutfit);
            panel.Hint("Wear your previous in-game outfit.");
            panel.Label(outfit);
            panel.Button("Next", NextOutfit);
            panel.Hint("Wear your next in-game outfit.");
        }

        private static void PreviousOutfit() => WardrobeInventory.SwitchOutfit(false);

        private static void NextOutfit() => WardrobeInventory.SwitchOutfit(true);

        private void DrawSearch()
        {
            IPanelSurface panel = drawing!;
            panel.Label("Search");
            query = panel.TextField(query, 48);
            panel.Hint("Find an owned cosmetic by name or category.");
            panel.Button("Clear", ClearSearch, query.Length > 0);
            panel.Hint("Remove the name filter.");
        }

        private void ClearSearch()
        {
            drawing?.FinishTyping();
            query = string.Empty;
        }

        private void RefreshGroups()
        {
            resetTileFocus = true;
            if (query != appliedQuery)
            {
                scroll = Vector2.zero;
                categoryStrip.Reset();
                carousel.Reset();
            }
            desktopMenu = null;
            headsetMenu = null;
            appliedQuery = query;
            filter.Reset(query);
            var items = WardrobeInventory.Items;
            if (tiles.Count > items.Count) tiles.RemoveRange(items.Count, tiles.Count - items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                WardrobeItem item = items[i];
                if (i == tiles.Count) tiles.Add(new Tile(item, this));
                else if (tiles[i].Item != item) tiles[i] = new Tile(item, this);
                filter.Add(tiles[i], item.Name, item.Category, item.Equipped);
            }
            filter.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Item.Name, b.Item.Name));
            revision = WardrobeInventory.Revision;
        }

        private void DrawCollection()
        {
            IPanelSurface panel = drawing!;
            if (filter.Categories.Count == 0)
            {
                panel.Label("No matching cosmetics.");
                return;
            }
            if (panel is Panel desktop)
            {
                desktop.TrackCollection(scroll, collectionHeight);
                collectionOrigin = GUIUtility.GUIToScreenPoint(scroll);
            }
            if (!filter.Searching && panel.Fold("Wearing")) Unfold(drawWearing);
            for (int i = 0; i < filter.Categories.Count; i++)
            {
                drawingCategory = filter.Categories[i];
                if (filter.Searching)
                {
                    panel.Label(drawingCategory);
                    DrawCategory();
                }
                else if (panel.Fold(drawingCategory)) Unfold(drawCategory);
            }
        }

        private void DrawCategory() => DrawItems(filter.Items(drawingCategory), false);

        private void Unfold(Action draw)
        {
            if (drawing is Panel desktop) desktop.Indented(draw);
            else draw();
        }

        private void DrawWearing()
        {
            if (filter.Wearing.Count == 0) drawing!.Label("Nothing equipped.");
            else DrawItems(filter.Wearing, true);
        }

        private void DrawItems(IReadOnlyList<Tile> items, bool wearing)
        {
            drawingWearing = wearing;
            if (drawing is Panel desktop)
            {
                DrawGrid(desktop, items);
                return;
            }
            if (drawing == null) return;
            headsetItems = items;
            for (headsetFirst = 0; headsetFirst < items.Count; headsetFirst += HeadsetColumns)
            {
                drawing.HorizontalArea(drawHeadsetRow);
                if (headsetMenu == null || headsetWearing != wearing) continue;
                for (int i = headsetFirst; i < Math.Min(items.Count, headsetFirst + HeadsetColumns); i++)
                {
                    if (items[i] != headsetMenu) continue;
                    drawing.Label(headsetMenu.Item.Name);
                    drawing.HorizontalArea(drawHands);
                    break;
                }
            }
        }

        private void DrawGrid(Panel panel, IReadOnlyList<Tile> items)
        {
            int rows = (items.Count + DesktopColumns - 1) / DesktopColumns;
            float pitch = panel.TilePitch;
            var (first, end) = VisibleRows(items, rows, pitch);
            if (first > 0) Panel.TileSpace(first * pitch);
            for (int row = first; row < end; row++)
            {
                using (panel.Row())
                {
                    for (int column = 0; column < DesktopColumns; column++)
                    {
                        int index = row * DesktopColumns + column;
                        GUILayout.BeginVertical();
                        try
                        {
                            if (index < items.Count) DrawTile(panel, items[index], pitch);
                            else Panel.TileSpace(pitch);
                        }
                        finally { GUILayout.EndVertical(); }
                    }
                }
            }
            if (end < rows) Panel.TileSpace((rows - end) * pitch);
        }

        private (int First, int End) VisibleRows(IReadOnlyList<Tile> items, int rows, float pitch)
        {
            Rect start = Panel.TileSpace(0f);
            bool measured = grids.TryGetValue(items, out var grid);
            if (Event.current.type == EventType.Layout && measured)
            {
                float top = scroll.y - grid.Offset;
                int first = Mathf.Clamp(Mathf.FloorToInt(top / pitch), 0, rows);
                int end = Mathf.Clamp(Mathf.CeilToInt((top + collectionHeight) / pitch), 0, rows);
                if (first != grid.First || end != grid.End) resetTileFocus = true;
                grids[items] = grid = (grid.Offset, first, end);
            }
            if (Event.current.type == EventType.Repaint)
            {
                grid.Offset = scroll.y + start.y - GUIUtility.ScreenToGUIPoint(collectionOrigin).y;
                grids[items] = grid;
            }
            return (Math.Min(rows, grid.First), Math.Min(rows, grid.End));
        }

        private void DrawTile(Panel panel, Tile tile, float pitch)
        {
            WardrobeItem item = tile.Item;
            if (desktopMenu != tile || desktopWearing != drawingWearing)
            {
                panel.ItemTile(pitch, item.Name, tile.Hint, item.Equipped, item.Sided, !WardrobeInventory.Busy, tile.Thumbnail, tile.Select);
                return;
            }
            if (panel.TileMenu(pitch, item.Name)) dismissMenu = false;
            panel.Button(LeftLabel(item), selectDesktopLeft, !WardrobeInventory.Busy);
            panel.Hint(item.Name);
            panel.Button(RightLabel(item), selectDesktopRight, !WardrobeInventory.Busy);
            panel.Hint(item.Name);
        }

        private void SelectDesktopHand(bool left)
        {
            if (desktopMenu == null) return;
            WardrobeInventory.Toggle(desktopMenu.Item, left);
            desktopMenu = null;
            resetTileFocus = true;
        }

        private void DrawHeadsetRow()
        {
            var surface = (InGameSurface)drawing!;
            var items = headsetItems!;
            for (int i = headsetFirst; i < headsetFirst + HeadsetColumns; i++)
            {
                if (i >= items.Count)
                {
                    surface.Spacer();
                    continue;
                }
                DrawHeadsetTile(surface, items[i]);
            }
        }

        private static void DrawHeadsetTile(InGameSurface surface, Tile tile)
        {
            surface.Tile(tile.Item.Name, tile.Item.Equipped, tile.Thumbnail, tile.Select, !WardrobeInventory.Busy);
            surface.Hint(tile.Hint);
        }

        private void Select(Tile tile)
        {
            if (drawing is Panel && tile.Item.Sided)
            {
                desktopMenu = tile;
                desktopWearing = drawingWearing;
                dismissMenu = false;
                return;
            }
            if (!tile.Item.Sided)
            {
                if (drawing is InGameSurface) headsetMenu = null;
                WardrobeInventory.Toggle(tile.Item, false);
                return;
            }
            headsetMenu = headsetMenu == tile && headsetWearing == drawingWearing ? null : tile;
            headsetWearing = drawingWearing;
        }

        private static string LeftLabel(WardrobeItem item) => item.EquippedLeft ? "Remove Left" : "Equip Left";

        private static string RightLabel(WardrobeItem item) => item.EquippedRight ? "Remove Right" : "Equip Right";

        private void DrawHands()
        {
            WardrobeItem item = headsetMenu!.Item;
            drawing!.Button(LeftLabel(item), SelectLeft);
            drawing.Hint("Change this item on your left side.");
            drawing.Button(RightLabel(item), SelectRight);
            drawing.Hint("Change this item on your right side.");
        }

        private void SelectLeft() => SelectHand(true);

        private void SelectRight() => SelectHand(false);

        private void SelectHand(bool left)
        {
            if (headsetMenu == null) return;
            WardrobeInventory.Toggle(headsetMenu.Item, left);
            headsetMenu = null;
        }
    }
}
