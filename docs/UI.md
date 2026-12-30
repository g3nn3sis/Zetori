# Desktop UI

Zetori's desktop windows, controls, search, themes and SVG icons are all built in house. The
window framework is in `UI/Desktop/Workspace/`.

## Panel integration

Keep panel content in `UI/Panels/`. Draw through `IPanelSurface` so the same content works with
the desktop `Panel`, the headset's `InGameSurface` and the search index's `SearchSurface`.
Search opens folds while collecting labels and hints. Wrap each fold's contents in
`panel.Indented` so a search result can reopen all its parent folds. Put actions in callbacks
and follow each setting control with `panel.Hint(entry)` to support search, hover help and
slider reset.

`Panel.Register` adds a panel to its `DockUI`. The panel stays bound to its content across Unity
GUI passes and restores the previous surface after nested draws or exceptions.
Keep theme disposal queued for the next update. Unity can run a window callback after
`DockUI.Draw` returns.

## Window framework

`DockUI` owns windows, docking, resizing, focus, keyboard navigation and help for standard
controls. Each of its panels is a `PanelWindow`, an IMGUI window and its controls. `WindowGrid`
places the windows and `ColumnLayout` holds the column rules, with no Unity types so tests can
cover them. `WindowHost` holds what the windows of one `DockUI` share.

`DesktopMenu` wraps a `DockUI` and connects it to Zetori's settings. It enables keyboard navigation
on Tab or Shift+Tab so camera and replay shortcuts keep working after mouse clicks. Search uses
`SearchCatalog<PanelId>` with Zetori's suggestions, shortcuts and nested fold paths.
Custom graphics and deferred draws that miss the workspace's tooltip pass use a separate
hover window.

The wardrobe has a separate free-floating menu so it can keep its width without
changing the main grid. It follows the headset's wardrobe: the mirror on the left, the cosmetics in the middle and
your player on the right. `IStripSurface` is what lets one method draw the category tabs and the carousel on both:
the headset lays a `SwipeStrip` out itself, and the desktop does it in `PanelWindow.Strips.cs`, where `StripView`
turns the mouse into swipes. Pictures in a strip are drawn after its shapes and captions, so a strip stays a few draw calls. Snapped panels in a column share its width
and its height: when they do not fit, the tallest ones shrink and scroll (`HeightShare`), so none slides off the screen. A row
of buttons gives long captions more width than short ones (`ButtonRow`). During
AutoRef and replay, `PanelWorkspace` uses free windows to allow two-column panels,
put Replay Studio first and reserve space for the timeline.

Zetori's layout keys remain the source of saved positions and presets.
`DesktopLayout` translates them to `DockUI` layout files, kept in `Zetori\Layouts` for the
main panels (named layouts from the Panel List live beside them) and in Unity's temporary
cache for the other menus. It alternates files because `DockUI.SwitchLayout` saves the
outgoing workspace before loading the incoming one. Zetori applies a snapshot only when
every registered panel has one valid row. The rows that start with `@` are window state: tabs,
sizes, pins and closed panels, saved as `Window State` so presets carry them. A panel closed
there is also hidden in `PanelVisibility`.

IMGUI rules the framework relies on:

- Window contents must stay the same between a Layout event and the events after it. Queue
  structural changes with `DockUI.Later`.
- Unity can give a mouse release to another window. Dragged tabs and windows also check whether
  the button is still held.
- Measuring text is slow, so `PanelWindow` caches measurements until the theme or scale changes.
- Unity rounds each texture to device pixels separately. `SkinMath.Slice` keeps the parts of a
  rounded shape on whole pixels so they stay joined.
- Each IMGUI texture is its own draw call, and hundreds of them halve the frame rate. `PanelSkin` packs its
  shapes and the panel icons into one `SkinAtlas` and draws them through `QuadBatch`. Add a shape there instead of
  calling `GUI.DrawTexture`. Shapes that repeat are kept as stamps under a `StampKey`, so everything that changes how
  one looks belongs in its key.
- While a panel draws, its shapes and captions are held back and then drawn together, captions last. Call
  `PanelWindow.Settle` before opening or closing a clip area or scroll view, and before drawing a texture or text field
  over a shape.
- All windows with the same `Theme` share one `PanelAppearance`.
- Read effect values while drawing. `Theme.SkinRevision` ignores them, so changing one does not
  rebuild textures.

## The App UI

**Interface → Desktop UI** switches between **App**, the default, and **Panels**, the separate windows in columns. The App is one
window with a sidebar of eleven places, a page for each, and the deck along the bottom: the live picture, the watched player, a face for
everyone with their number key, the camera modes, recording and the microphone.

`DeckLayout` decides what fits on the deck and drops the rest in a fixed order: people, ping, frame rate, the microphone's words, the
picture, the word beside the record button, the name. The button beside maximize folds the App down to the deck. `AppShell.Unfolded`
says when a page is on screen again, and `OpenHeight` keeps pages laid out for their full height on the way there.

`AppMap` lists the places, their tabs (`AppView`) and the tab that shows each `PanelId`. A new panel needs an entry there.
Pages in `UI/Desktop/App/Pages/` are laid out for the App with `AppCanvas`: player cards, photo strips, the live screen, the score.
Their detailed settings are a form, `canvas.Form(Context.Form(id))`, which draws the panel's own content as settings rows. In a row
the `Hint` that follows a control is its description, a fold is a heading, a row to open or a chip (`FormFolds`), and in an empty text
field it is the prompt. So a panel with labels and hints needs no other work to look right in the App.

`AppWorkspace` replaces `PanelWorkspace` while the App is on. Its `DockUI` holds a single `PanelWindow` with an `IWindowShell`:
the shell places the window and draws all of it, so keyboard navigation, menus, dialogs and help work as they do in Panels.
`AppShell` is that shell, split into its frame, sidebar, header and deck. `AppBadges` reads what the sidebar says beside a place. `AppRegion` is a scrolling part of a page. `AppRoute` holds the
open tab, `AppMap` the places, `AppFrame` the window's position and size, and `AppTurn` and `AppGlide` how pages and the window move.
These have no Unity types and are tested.

Live has the Stage, the players, the camera, framing and movement. `LivePicture` draws the player's screen inside a page and knows where
the HUD overlays are on it, so text over the picture steps aside for them and for the pointer. Stage and Players show the chosen
player beside them: `PlayerStage` films them with `InGameMirror`, as the wardrobe and the headset do, only while the
page is on screen. `AppPlayerFacts` reads the numbers, the cheat and mod signals and the recorded players of a replay. `AppPlaces`
holds the teleports shown on Home, on your own player and under Live, Movement.

The picture at the top of Home is `MapCinema`, a second camera that films the loaded map from angles `MapScout` finds as soon as the map loads. One shot fades into the next, and your own view is
never used in its place. It draws at most
40 small pictures a second, only while Home is on screen, and never with a headset on. **Map Camera** under Appearance turns it off.
Effects shows each group's effects live through `EffectStudio`, a small stage high above the map that no other camera draws.

Looks opens on Scene: look and sky as a `PhotoStrip` each under the live picture, with the time of day, saved looks and adjustments
beside them. Hold To Compare calls `ZfxController.Compare` every frame, which leaves ZFX out of the game window. Sound has `RoomMix`, a
fader for each player. Replays shows the chosen replay large with its highlights marked. Their times are in the replay's info file
since format 2, so a replay recorded before that gets its marks the next time it is played.

Settings holds only how Zetori itself looks and behaves. Presets have their own page, with `PresetCard` for the chosen one: loading,
starting by itself, its key, its name. Features sit where they are used: cheat alerts, the audio listener, the player list and the AFK
kick on Live, room codes and Discord on Broadcast.

Search is a page of the App. The field in the title bar, or `/`, opens it; Up, Down and Enter pick a result, which opens its page and
lights up the setting. `AppFinder` reads one form a frame while the App is idle, so typing never waits for it.

The marker on the chosen place, tab, chip or tile is one `SlideMark` per group: `AimMark` says where it belongs and `PaintMark` draws it
on the way there. **Animations** off in the App's settings, or reduced motion, makes every change immediate.

`AppLooks` turns the App settings into the shared `Theme` with `Gloss` on, so search, tips, dialogs, notifications and the replay
timeline match the window. `PanelSkin.Gloss.cs` and `PanelWindow.Gloss.cs` hold the shapes and controls that differ. The Panel Style,
Panel Windows and theme settings do not affect the App, and the App settings do not affect Panels, the headset or the HUD editor.

## Styles and window features

**Interface → Themes** has a **Style** picker (Ember by default) and folds for glass, light and
screen effects. Choosing a style writes its values
to the `Panel Style` settings in one undo step.

**Panel Windows** and **Panel Motion** switch on the window features (header menu,
close, maximize and pin buttons, tabs, right docking, resizing, floating menus, panel list,
snap distance) and tune panel animation. Everything is off by default. The main panel and
the AutoRef parts cannot be closed. These apply to the main desktop panels, not the headset,
wardrobe or HUD editor.

## Desktop colours

For the panel gradient, desktop panels draw a horizontal blend between the first and
last colours. **Interface → Themes** previews all colour stops and the selected direction.
The headset and HUD editor use the full gradient.

## In-game checks

- Start with an existing config. Check the loading screen, prompts,
  notification placement, icons and text at 720p, 1080p and 4K.
- Drag panels with snapping on and off, switch presets and restart. Check wide panels,
  bottom docking and both timeline positions during replay.
- In the App, open every section, search for a setting in a closed fold and open it with Enter, open the wardrobe and leave it, and
  switch back to Panels. Move, resize and maximise the window, change its **Size**, restart and check that it comes back where it was.
- With the App on, start a replay with the timeline at the top and at the bottom. Check that the window stays clear of it, and
  that WASD, Freecam and clicks on the map ignore the mouse while it is over the window.
- Fold the App down to the deck, drag it, switch players and cameras from it, press `/` to search and double-click it to open the App
  again. Restart while it is folded. Do the same during a replay with the timeline at the bottom.
- On **Live**, turn on the scoreboard, leaderboard and kill feed and check that the text over the picture steps aside for them.
- On **Looks**, hold **Hold To Compare** with ZFX on, by day and at night, and check that the picture settles when you let go.
- On **Presets**, save, load, update, rename and delete one, make it load by itself, give it a key and restart.
- On **Sound**, move each player's fader and check how loud they get.
- In a room with the App on, pick each player on **Live, Players**. Check that they move, that dragging turns them, and the numbers, voice
  ring, mute, teleports and signals. Do the same during a replay.
- Open Home in several maps, by day, at night and with ZFX on. Check the angles, the fades between them and the frame rate, and that
  changing map starts over. Open Looks, Effects and check each group's live preview while moving its sliders.
- Try every **Palette** in the App over a bright and a dark part of the map, with **Glass** on and off.
- Resize the **Edit HUD Layout** prompt over an overlay. Check that clicks and scrolling
  inside the prompt leave the overlay alone and that **Done** restores the previous
  panel visibility.
- Try each **Style** over a bright and a dark part of the map. Check that glass styles show the game
  behind the panels, that Zetori's own drawings stay readable on **Light**, and the frame rate with effects on.
- Switch on the window features: close, reopen, maximize, pin, tab and right-dock panels, then restart
  and switch presets. Start a replay with the Replay panel closed or tabbed. Turn them off and check
  every panel comes back.
- Search for a setting inside a closed fold and press Enter. Check that the fold opens. Tab to a
  different result and press Enter to open it. Check Escape in Search and verify shortcuts
  still work after hiding panels with reduced motion.
- Click a slider and orbit the camera with the arrow keys. Check the value stays put.
  Tab to a slider and check the arrows adjust it without moving the camera. Right-click
  for numeric entry and double-click the number to select it. Double-click the closed
  slider to reset it.
- Delete a replay and a preset, save over a preset and use **Reset Panel**, on desktop and in the headset. Check that
  **Cancel**, Escape and Enter on the box as it opens change nothing, that **OK** does it once, and that the headset list keeps its scroll position.
- Import a file from the desktop, cancel a second selection and check the status.
  Try the headset picker and confirm the result appears in both interfaces.
- Open the wardrobe. Check that your player stands in the frame with the panel showing behind it, that a flick keeps it turning,
  that it stays where you left it, that a double-click faces it forward and that changing outfit twirls it once.
- In the wardrobe, drag, flick and wheel through the tabs and the cosmetics. Check that a drag never equips anything, that a click
  does, that a hand item offers both hands, and that Tab brings items off the edge into view.
- Start on desktop and then in a headset. Check the log for `Loading the Desktop features` or
  `Loading the Headset features`, that WASD and Freecam only show on desktop, and that the headset
  panel's **Overlays** page switches the overlays on the game window.
- Save two looks in **Look Presets**, switch between them, then load a main preset and
  restart. Check that the last look stays. Rename, update and delete a look, in the headset too.
- Without a headset, press **F8**, then **F9** and **F10**. Click buttons, drag sliders and side handles, scroll while dragging,
  spin the figures and fly with right mouse. Press **F8** again and check that the camera mode you had comes back.
- Open the headset panel. Check that both side panels unfold beside it, that your figure waves, copies your movement and shows
  your cosmetics, and that swiping turns it. Switch outfits and check the figure twirls and changes.
- Open the in-game panel and watch your figure wave. Check that the shoulder, elbow, wrist and fingers all move, that the arm keeps its
  thickness, and that gloves and hand cosmetics stay on the hand. Repeat with the triggers held.
- Drag a colour slider on the right side panel. Check the figure changes at once and others see the colour after you stop.
- Open **Wardrobe** in the headset. Check that your figure crosses to the left, that swiping the tabs and cosmetics scrolls
  without equipping anything, and that a tap equips one item. Repeat with **Preview Panel** off.
- Point at ZFX presets, skies, effect groups and players. Check that the left side panel previews each one.
- Open **ZFX Shaders**, **Skies** and **Time**. Check that every tile and the left side panel show the Forest photo that belongs to it.
- Check that Steam and Meta logos and cosmetic pictures have no black background, on the window and in the headset.
- Open **ZFX Effects** and point at every group. Check that the effects play on the left side panel, follow the sliders and change with **Realistic**.
- Open a player with cosmetics. Check the fur banner, live tiles, cosmetic pictures and buttons.
- Open **VR Camera** in the headset and turn **Stream** on. Check that the left side panel shows the same picture as the game window, with ZFX,
  and stays dark inside itself when the camera faces it. Change shots, save a spot and go back to it. Repeat with **F8** on desktop.
- Open **Replay Studio**. Check the newest replay, then point at another one. Record, add a marker and stop. Play it back, drag the timeline,
  jump between marks and change player.
- Open **Host** in a room. Check that everyone stands on the side panel, that a tagged player walks over to the other side, and that with
  AutoRef on they stand in their teams.
- Open **Voice** and **Soundboard**. Check that the wave follows your voice, the bar follows a playing sound, and a looped sound starts over.
- Compare the headset frame rate with the side panels on and off in a full room.
- Close SteamVR while the game runs. Check that the log switches to the Desktop features and that
  WASD works.
