// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Player;
using Zetori.Player.Wardrobe;
using Zetori.Replay;
using Zetori.UI.InGame.Pages;
using Zetori.UI.InGame;

namespace Zetori.UI.Panels
{
    internal sealed class WardrobePanel : IDisposable
    {
        internal const float Width = 420f;
        private const int DesktopColumns = 4;
        private const int HeadsetColumns = 4;
        private const float HeadsetPreviewHeight = InGameMetrics.SideWidth / InGameMirror.AspectRatio;
        private const string ReplayingNotice = "Exit replay to change cosmetics.";
        private readonly InGameMirror mirror = new InGameMirror();
        private readonly WardrobeFilter<Tile> filter = new WardrobeFilter<Tile>();
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly Action drawCollection;
        private readonly Action drawSearch;
        private readonly Action drawOutfit;
        private readonly Action drawHeadsetRow;
        private readonly Action drawHands;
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
                Select = () => owner.SelectInHeadset(this);
                Hint = item.Name + (item.Sided ? " - Right-click or tap to choose a hand." : " - Select to equip or remove.");
            }
        }

        internal bool InHeadset { get; private set; }

        internal WardrobePanel()
        {
            drawCollection = DrawCollection;
            drawOutfit = DrawOutfit;
            drawSearch = DrawSearch;
            drawHeadsetRow = DrawHeadsetRow;
            drawHands = DrawHands;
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
            if (rig == null)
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
            bool outfits = !ReplaySession.IsReplaying && WardrobeInventory.CanSwitchOutfit;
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
            float height = Mathf.Clamp(UiScale.Height - 430f, 210f, 470f);
            Vector2 previous = scroll;
            scroll = panel.ScrollArea(scroll, height, 32, drawCollection);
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
            surface.EnterRegion(InGameRegion.Side);
            DrawHeadsetSide(surface);
            surface.EnterRegion(InGameRegion.Body);
            if (WardrobeInventory.Items.Count == 0)
            {
                DrawNothingOwned(surface);
                return;
            }
            surface.HorizontalArea(drawSearch);
            RefreshStaleGroups();
            DrawCollection();
        }

        private void DrawHeadsetSide(InGameSurface surface)
        {
            if (preview != null) orbit = surface.Preview(preview, HeadsetPreviewHeight, orbit);
            else surface.Block(string.Empty, HeadsetPreviewHeight);
            if (WardrobeInventory.CanSwitchOutfit) surface.HorizontalArea(drawOutfit);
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
            panel.Button("Clear Outfit", WardrobeInventory.ClearOutfit, WardrobeInventory.CanClear);
            panel.Hint("Remove every cosmetic you are wearing.");
        }

        private void RefreshStaleGroups()
        {
            if (revision != WardrobeInventory.Revision || query != appliedQuery) RefreshGroups();
        }

        private void DrawOutfit()
        {
            IPanelSurface panel = drawing!;
            if (lastOutfit != WardrobeInventory.OutfitNumber)
            {
                lastOutfit = WardrobeInventory.OutfitNumber;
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
            if (query != appliedQuery) scroll = Vector2.zero;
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
            if (!filter.Searching && panel.Fold("Wearing")) Unfold(DrawWearing);
            for (int i = 0; i < filter.Categories.Count; i++)
            {
                string category = filter.Categories[i];
                if (filter.Searching) panel.Label(category);
                else if (!panel.Fold(category)) continue;
                Unfold(() => DrawItems(filter.Items(category), false));
            }
        }

        private void Unfold(Action draw)
        {
            if (drawing is Panel desktop) desktop.Unfold(draw);
            else draw();
        }

        private void DrawWearing()
        {
            if (filter.Wearing.Count == 0) drawing!.Label("Nothing equipped.");
            else DrawItems(filter.Wearing, true);
        }

        private void DrawItems(IReadOnlyList<Tile> items, bool wearing)
        {
            if (drawing is Panel desktop)
            {
                DrawGrid(desktop, items, wearing);
                return;
            }
            if (drawing == null) return;
            drawingWearing = wearing;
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

        private void DrawGrid(Panel panel, IReadOnlyList<Tile> items, bool wearing)
        {
            int rows = (items.Count + DesktopColumns - 1) / DesktopColumns;
            Rect grid = panel.ItemGrid(rows, out float pitch);
            Rect view = panel.VisibleItems;
            int first = Mathf.Max(0, Mathf.FloorToInt((view.yMin - grid.y) / pitch));
            int end = Mathf.Min(rows, Mathf.CeilToInt((view.yMax - grid.y) / pitch));
            float width = (grid.width - 5f) / DesktopColumns;
            for (int index = first * DesktopColumns; index < Math.Min(end * DesktopColumns, items.Count); index++)
            {
                Rect area = new Rect(grid.x + index % DesktopColumns * width, grid.y + index / DesktopColumns * pitch, width, pitch);
                Tile tile = items[index];
                WardrobeItem item = tile.Item;
                if (desktopMenu == tile && desktopWearing == wearing)
                {
                    DrawHandMenu(panel, area, item);
                    continue;
                }
                if (panel.ItemTile(area, item.Name, item.Equipped, item.Sided, !WardrobeInventory.Busy, tile.Thumbnail))
                {
                    if (item.Sided)
                    {
                        desktopMenu = tile;
                        desktopWearing = wearing;
                        dismissMenu = false;
                    }
                    else WardrobeInventory.Toggle(item, false);
                }
                panel.Hint(tile.Hint);
            }
        }

        private void DrawHandMenu(Panel panel, Rect area, WardrobeItem item)
        {
            if (area.Contains(Event.current.mousePosition)) dismissMenu = false;
            Rect option = panel.TileMenu(area, item.Name);
            bool left = panel.TileOption(option, LeftLabel(item));
            panel.Hint(item.Name);
            option.y += option.height + 2f;
            bool right = panel.TileOption(option, RightLabel(item));
            panel.Hint(item.Name);
            if (!left && !right) return;
            desktopMenu = null;
            WardrobeInventory.Toggle(item, left);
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
                Tile tile = items[i];
                surface.Tile(tile.Item.Name, tile.Item.Equipped, tile.Thumbnail, tile.Select, !WardrobeInventory.Busy);
                surface.Hint(tile.Hint);
            }
        }

        private void SelectInHeadset(Tile tile)
        {
            if (!tile.Item.Sided)
            {
                headsetMenu = null;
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
