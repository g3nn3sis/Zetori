// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player;
using Zetori.Player.Wardrobe;
using Zetori.Replay;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Panels
{
    internal sealed class WardrobePanel : IDisposable
    {
        internal const float Width = 846f;
        private const float MirrorWidth = 214f;
        private const float YouWidth = 160f;
        private const float RoomyMirrorWidth = 330f;
        private const float RoomyMirrorShare = 0.36f;
        private const float RoomyYouWidth = 190f;
        private const float LeastHeight = 250f;
        private const float TabGrowth = 4f;
        private const float DesktopTileWidth = 84f;
        private const float DesktopTileHeight = 110f;
        private const float DesktopTabWidth = 84f;
        private const float DesktopGap = 5f;
        private const int HeadsetColumns = 4;
        private const float HeadsetPreviewHeight = InGameMetrics.SideWidth / InGameMirror.AspectRatio;
        private const int CarouselRows = 2;
        private const float CarouselTileWidth = 0.0965f;
        private const float CategoryWidth = 0.088f;
        private const int LongestQuery = 48;
        private const string WearingCategory = "Wearing";
        private const string ReplayingNotice = "Exit replay to change cosmetics.";
        private const string NothingMatches = "No matching cosmetics.";
        private const string NothingOwned = "No owned cosmetics loaded yet.";
        private const string SearchHint = "Find an owned cosmetic by name or category.";
        private const string OutfitHint = "Wear another of your saved outfits. Each one keeps its own cosmetics and colour.";
        private const string MirrorHint = "Drag to turn your player. Double-click to face forward.";
        private readonly InGameMirror mirror = new InGameMirror();
        private readonly MirrorTurn turn = new MirrorTurn();
        private readonly WardrobeFilter<Tile> filter = new WardrobeFilter<Tile>();
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly Action drawSearch;
        private readonly Action drawOutfit;
        private readonly Action drawHeadsetRow;
        private readonly Action drawHands;
        private readonly Action drawMirror;
        private readonly Action drawShelf;
        private readonly Action drawYou;
        private readonly Shelf headset = new Shelf(
            new SwipeStrip(1, CategoryWidth, InGameMetrics.RailTabHeight, InGameMetrics.ColumnGap, InGameMetrics.RowGap),
            new SwipeStrip(CarouselRows, CarouselTileWidth, InGameMetrics.TileHeight, InGameMetrics.ColumnGap, InGameMetrics.RowGap));
        private readonly Shelf desktop = new Shelf(
            new SwipeStrip(1, DesktopTabWidth, DesktopTileHeight, DesktopGap, DesktopGap),
            new SwipeStrip(CarouselRows, DesktopTileWidth, DesktopTileHeight, DesktopGap, DesktopGap));
        private Texture? preview;
        private IPanelSurface? drawing;
        private IReadOnlyList<Tile>? headsetItems;
        private int headsetFirst;
        private bool drawingWearing;
        private int revision = -1;
        private int lastHeadsetFrame = -2;
        private int lastOutfit = -1;
        private int mirroredOutfit;
        private string outfit = string.Empty;
        private string query = string.Empty;
        private string appliedQuery = string.Empty;
        private bool active;
        private bool shownOnDesktop;
        private Vector2 orbit;
        private float desktopHeight = LeastHeight;
        private float shelfWidth;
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

        private sealed class Shelf
        {
            private readonly Dictionary<string, Action> choose = new Dictionary<string, Action>(StringComparer.Ordinal);

            internal readonly SwipeStrip Categories;
            internal readonly SwipeStrip Items;
            internal string Category = WearingCategory;
            internal Tile? Sided;
            internal bool SidedWearing;

            internal Shelf(SwipeStrip categories, SwipeStrip items)
            {
                Categories = categories;
                Items = items;
            }

            internal Action Chooser(string category, WardrobePanel owner)
            {
                if (!choose.TryGetValue(category, out Action? chosen))
                {
                    chosen = () => owner.ShowCategory(this, category);
                    choose[category] = chosen;
                }
                return chosen;
            }

            internal void Reset()
            {
                Categories.Reset();
                Items.Reset();
            }
        }

        internal bool InHeadset { get; private set; }

        internal float Room { get; set; }

        internal static bool MirrorsBesidePanel => CasterConfig.InGamePreviewPanel.Value;

        internal WardrobePanel()
        {
            drawOutfit = DrawOutfit;
            drawSearch = DrawSearch;
            drawHeadsetRow = DrawHeadsetRow;
            drawHands = DrawHands;
            drawMirror = DrawMirror;
            drawShelf = DrawShelf;
            drawYou = DrawYou;
        }

        internal void OpenHeadset()
        {
            InHeadset = true;
            headset.Sided = null;
            WardrobeInventory.Refresh();
        }

        internal void CloseHeadset()
        {
            if (!InHeadset) return;
            InHeadset = false;
            headset.Sided = null;
            if (!PanelVisibility.IsShown(PanelId.Wardrobe)) WardrobeInventory.CancelPending();
        }

        internal void Tick(bool onDesktop)
        {
            bool visible = onDesktop || (InHeadset && Time.frameCount - lastHeadsetFrame <= 1);
            if (!visible || ReplaySession.IsReplaying)
            {
                if (!active) return;
                active = false;
                shownOnDesktop = false;
                desktop.Sided = null;
                headset.Sided = null;
                WardrobeThumbnail.Clear();
                WardrobeInventory.CancelPending();
                Conceal();
                return;
            }
            active = true;
            WardrobeModelPreview.Trim();
            WardrobeInventory.Refresh();
            if (!onDesktop) desktop.Sided = null;
            else if (!shownOnDesktop) Arrive();
            shownOnDesktop = onDesktop;
            VRRig? rig = NetworkedPlayerManager.LocalRig;
            if (rig == null || (!onDesktop && MirrorsBesidePanel))
            {
                Conceal();
                return;
            }
            if (onDesktop) TurnMirror();
            bool sharedWithHeadset = InHeadset && !MirrorsBesidePanel;
            try { preview = mirror.Follow(rig, onDesktop ? orbit + turn.Orbit : orbit, onDesktop && !sharedWithHeadset); }
            catch (Exception e)
            {
                Conceal();
                Log.ExceptionOnce("wardrobe-preview", e, "Wardrobe preview unavailable");
            }
        }

        private void Arrive()
        {
            mirroredOutfit = WardrobeOutfits.Number;
            desktop.Reset();
            if (ReducedMotion) return;
            desktop.Items.Enter(true);
            turn.Twirl();
        }

        private void TurnMirror()
        {
            turn.Step(Time.unscaledDeltaTime);
            if (mirroredOutfit == WardrobeOutfits.Number) return;
            mirroredOutfit = WardrobeOutfits.Number;
            if (!ReducedMotion) turn.Twirl();
        }

        private static bool ReducedMotion => DesktopHost.Instance.Theme.ReducedMotion;

        private void Conceal()
        {
            mirror.Conceal();
            preview = null;
        }

        internal void CloseDesktop()
        {
            desktop.Sided = null;
            shownOnDesktop = false;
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
                else if (panel is Panel window) DrawDesktop(window);
            }
            finally { drawing = null; }
        }

        private void DrawDesktop(Panel panel)
        {
            Event current = Event.current;
            if (desktop.Sided != null && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                desktop.Sided = null;
                current.Use();
            }
            bool roomy = Room > 0f;
            float mirrorWidth = roomy ? Mathf.Min(RoomyMirrorWidth, panel.ContentWidth * RoomyMirrorShare) : MirrorWidth, youWidth = roomy ? RoomyYouWidth : YouWidth;
            shelfWidth = Mathf.Max(DesktopTileWidth, panel.ContentWidth - mirrorWidth - youWidth - Panel.Gutter * 2f);
            using (Panel.Columns())
            {
                panel.Column(mirrorWidth, drawMirror);
                Panel.NextColumn();
                panel.Column(shelfWidth, drawShelf);
                Panel.NextColumn();
                float height = panel.Column(youWidth, drawYou);
                if (height > 0f) desktopHeight = Mathf.Max(LeastHeight, height, Room);
            }
        }

        private float HeightLeft(Panel panel, int lines) => desktopHeight - lines * panel.LineStep - panel.ControlGap;

        private void DrawMirror()
        {
            var panel = (Panel)drawing!;
            MirrorTouch touch = panel.Mirror(preview, HeightLeft(panel, 1), WardrobeInventory.Items.Count > 0 ? WardrobeInventory.Status : string.Empty);
            panel.Hint(MirrorHint);
            if (touch.Held) turn.Drag(touch.Moved, Time.unscaledDeltaTime);
            if (touch.Faced) FaceForward();
            DrawClearOutfit(panel);
        }

        private void FaceForward()
        {
            orbit = Vector2.zero;
            turn.Face();
        }

        private void DrawShelf()
        {
            var panel = (Panel)drawing!;
            if (ReplaySession.IsReplaying)
            {
                panel.Notice(ReplayingNotice, HeightLeft(panel, 0));
                return;
            }
            if (WardrobeInventory.Items.Count == 0)
            {
                panel.Notice(WardrobeInventory.Status.Length > 0 ? WardrobeInventory.Status : NothingOwned, HeightLeft(panel, 0));
                return;
            }
            query = panel.SearchField(query, LongestQuery, "Search your cosmetics");
            panel.Hint(SearchHint);
            RefreshStaleGroups();
            desktop.Categories.Fit(shelfWidth, panel.LineStep + TabGrowth);
            float itemsHeight = HeightLeft(panel, 3) - panel.ControlGap - TabGrowth;
            desktop.Items.Fit(shelfWidth, itemsHeight, Room > 0f ? SwipeStrip.RowsIn(itemsHeight, DesktopTileHeight, DesktopGap) : CarouselRows);
            DrawCarousel(panel, desktop);
        }

        private void DrawYou()
        {
            var panel = (Panel)drawing!;
            int step = panel.Stepper(OutfitLabel(), !ReplaySession.IsReplaying && WardrobeOutfits.CanSwitch);
            panel.Hint(OutfitHint);
            if (step != 0) WardrobeInventory.SwitchOutfit(step > 0);
            SetupPanels.DrawIdentity(panel);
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
            if (MirrorsBesidePanel) DrawCarousel(surface, headset);
            else DrawCollection();
        }

        private void DrawCarousel(IStripSurface surface, Shelf shelf)
        {
            if (filter.Categories.Count == 0)
            {
                DrawEmpty(surface, shelf, NothingMatches, 1);
                return;
            }
            if (!IsListed(shelf.Category)) shelf.Category = filter.Searching ? filter.Categories[0] : WearingCategory;
            surface.BeginStrip(shelf.Categories);
            if (!filter.Searching) DrawCategoryTab(surface, shelf, WearingCategory);
            for (int i = 0; i < filter.Categories.Count; i++) DrawCategoryTab(surface, shelf, filter.Categories[i]);
            surface.EndStrip();
            bool wearing = shelf.Category == WearingCategory;
            IReadOnlyList<Tile> items = wearing ? filter.Wearing : filter.Items(shelf.Category);
            drawingWearing = wearing;
            if (items.Count == 0)
            {
                DrawEmpty(surface, shelf, "Nothing equipped. Swipe the tabs above to browse what you own.", 0);
                return;
            }
            surface.BeginStrip(shelf.Items);
            for (int i = 0; i < items.Count; i++) DrawTile(surface, shelf, items[i]);
            surface.EndStrip();
            if (shelf.Sided != null && items.Contains(shelf.Sided)) surface.HorizontalArea(drawHands);
            else surface.StripScroller(shelf.Items);
        }

        private static void DrawEmpty(IStripSurface surface, Shelf shelf, string text, int linesAbove)
        {
            if (surface is Panel panel) panel.Notice(text, shelf.Items.Height + panel.LineStep * (linesAbove + 1) + (panel.ControlGap + TabGrowth) * linesAbove);
            else surface.Label(text);
        }

        private bool IsListed(string category)
        {
            if (category == WearingCategory) return !filter.Searching;
            for (int i = 0; i < filter.Categories.Count; i++)
                if (filter.Categories[i] == category) return true;
            return false;
        }

        private void DrawCategoryTab(IStripSurface surface, Shelf shelf, string category) =>
            surface.Tab(category, (int)IconOf(category), category == shelf.Category, shelf.Chooser(category, this));

        private static IconGlyph IconOf(string category) => category switch
        {
            WearingCategory => IconGlyph.Person,
            "Hats" => IconGlyph.Crown,
            "Badge" => IconGlyph.Badge,
            "Back" => IconGlyph.Bag,
            "Hands" => IconGlyph.Paw,
            "Fur" => IconGlyph.Palette,
            "Tag effects" => IconGlyph.Burst,
            _ => IconGlyph.Shirt
        };

        private void ShowCategory(Shelf shelf, string category)
        {
            if (category == shelf.Category) return;
            bool forward = CategoryIndex(category) > CategoryIndex(shelf.Category);
            shelf.Category = category;
            shelf.Sided = null;
            if (shelf == desktop && ReducedMotion) shelf.Items.Reset();
            else shelf.Items.Enter(forward);
            shelf.Categories.Reveal(CategoryIndex(category));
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
            if (WardrobeInventory.Status.Length == 0) panel.Label(NothingOwned);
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
            panel.Button("Previous", PreviousOutfit);
            panel.Hint("Wear your previous in-game outfit.");
            panel.Label(OutfitLabel());
            panel.Button("Next", NextOutfit);
            panel.Hint("Wear your next in-game outfit.");
        }

        private string OutfitLabel()
        {
            if (lastOutfit == WardrobeOutfits.Number) return outfit;
            lastOutfit = WardrobeOutfits.Number;
            return outfit = $"Outfit {lastOutfit}";
        }

        private static void PreviousOutfit() => WardrobeInventory.SwitchOutfit(false);

        private static void NextOutfit() => WardrobeInventory.SwitchOutfit(true);

        private void DrawSearch()
        {
            IPanelSurface panel = drawing!;
            panel.Label("Search");
            query = panel.TextField(query, LongestQuery);
            panel.Hint(SearchHint);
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
            if (query != appliedQuery)
            {
                desktop.Reset();
                headset.Reset();
            }
            desktop.Sided = null;
            headset.Sided = null;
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
                panel.Label(NothingMatches);
                return;
            }
            if (!filter.Searching && panel.Fold(WearingCategory)) DrawWearing();
            for (int i = 0; i < filter.Categories.Count; i++)
            {
                drawingCategory = filter.Categories[i];
                if (filter.Searching)
                {
                    panel.Label(drawingCategory);
                    DrawCategory();
                }
                else if (panel.Fold(drawingCategory)) DrawCategory();
            }
        }

        private void DrawCategory() => DrawItems(filter.Items(drawingCategory), false);

        private void DrawWearing()
        {
            if (filter.Wearing.Count == 0) drawing!.Label("Nothing equipped.");
            else DrawItems(filter.Wearing, true);
        }

        private void DrawItems(IReadOnlyList<Tile> items, bool wearing)
        {
            drawingWearing = wearing;
            if (drawing == null) return;
            headsetItems = items;
            for (headsetFirst = 0; headsetFirst < items.Count; headsetFirst += HeadsetColumns)
            {
                drawing.HorizontalArea(drawHeadsetRow);
                if (headset.Sided == null || headset.SidedWearing != wearing) continue;
                for (int i = headsetFirst; i < Math.Min(items.Count, headsetFirst + HeadsetColumns); i++)
                {
                    if (items[i] != headset.Sided) continue;
                    drawing.Label(headset.Sided.Item.Name);
                    drawing.HorizontalArea(drawHands);
                    break;
                }
            }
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
                DrawTile(surface, headset, items[i]);
            }
        }

        private static void DrawTile(IStripSurface surface, Shelf shelf, Tile tile)
        {
            surface.Tile(tile.Item.Name, tile.Item.Equipped, tile.Thumbnail, tile.Select, !WardrobeInventory.Busy);
            surface.Hint(tile.Hint);
            if (tile == shelf.Sided && surface is Panel panel) panel.OutlineLast();
        }

        private void Select(Tile tile)
        {
            Shelf shelf = CurrentShelf;
            if (!tile.Item.Sided)
            {
                shelf.Sided = null;
                WardrobeInventory.Toggle(tile.Item, false);
                return;
            }
            shelf.Sided = shelf.Sided == tile && shelf.SidedWearing == drawingWearing ? null : tile;
            shelf.SidedWearing = drawingWearing;
        }

        private Shelf CurrentShelf => drawing is InGameSurface ? headset : desktop;

        private static string LeftLabel(WardrobeItem item) => item.EquippedLeft ? "Remove Left" : "Equip Left";

        private static string RightLabel(WardrobeItem item) => item.EquippedRight ? "Remove Right" : "Equip Right";

        private void DrawHands()
        {
            WardrobeItem item = CurrentShelf.Sided!.Item;
            drawing!.Button(LeftLabel(item), SelectLeft);
            drawing.Hint("Change this item on your left side.");
            drawing.Button(RightLabel(item), SelectRight);
            drawing.Hint("Change this item on your right side.");
        }

        private void SelectLeft() => SelectHand(true);

        private void SelectRight() => SelectHand(false);

        private void SelectHand(bool left)
        {
            Shelf shelf = CurrentShelf;
            if (shelf.Sided == null) return;
            WardrobeInventory.Toggle(shelf.Sided.Item, left);
            shelf.Sided = null;
        }
    }
}
