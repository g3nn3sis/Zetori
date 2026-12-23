# Desktop UI

Zetori uses [Rinoka.Source](https://www.nuget.org/packages/Rinoka.Source) for desktop
windows, controls, search, themes and SVG icons. NuGet restores the source during a normal
build. The game only needs `Zetori-<version>.dll`, which also contains `Rinoka.LICENSE`.

## Panel integration

Keep panel content in `UI/Panels/`. Draw through `Rinoka.IPanelSurface` so the same content
works with the desktop adapter, the headset's `InGameSurface` and Rinoka's search index.
Search opens folds while collecting labels and hints. Wrap each fold's contents in
`panel.Indented` so a search result can reopen all its parent folds. Put actions in callbacks
and follow each setting control with `panel.Hint(entry)` to support search, hover help and
slider reset.

Register desktop content through `SettingsMenu.AddPanel(...).Live(...)`. Each callback
receives the current Rinoka surface. The Zetori adapter keeps the callback bound across
Unity GUI passes and restores the previous surface after nested draws or exceptions.
Keep theme disposal queued for the next update. Unity can run a window callback after
`Menu.Draw` returns.

Rinoka owns windows, standard docking, resizing, focus, keyboard navigation, help for
standard controls and themes. Zetori enables keyboard navigation on Tab or Shift+Tab so
camera and replay shortcuts keep working after mouse clicks. Search uses
`SearchCatalog<PanelId>` with Zetori's suggestions, shortcuts and nested fold paths.
Custom graphics and deferred draws that miss the menu's tooltip pass use a separate
hover window.

The wardrobe has a separate free-floating menu so it can keep its width without
changing the main grid. Snapped panels in a column share its width. During
AutoRef and replay, `PanelWorkspace` uses free windows to allow two-column panels,
put Replay Studio first and reserve space for the timeline. Zetori also keeps its
stacked notifications, headset controls, player preview and variable-height wardrobe
categories.

Zetori's existing layout keys remain the source of saved positions and presets.
`DesktopLayout` translates them to Rinoka layout files, kept in `Zetori\Layouts` for the
main panels (named layouts from the Panel List live beside them) and in Unity's temporary
cache for the other menus. It alternates files because `DockUI.SwitchLayout` saves the
outgoing workspace before loading the incoming one. Zetori applies a snapshot only when
every registered panel has one valid row. Rinoka's other lines are its window state: tabs,
sizes, pins and closed panels, saved as `Window State` so presets carry them. A panel closed
there is also hidden in `PanelVisibility`. The runtime calls only public package APIs. The
test project links Unity-independent package sources to check layout compatibility
and other behavior.

When upgrading, change `RinokaVersion` in `Directory.Build.props`, check the source list in
`Tests/Zetori.Tests/Zetori.Tests.csproj` and run `python Tools/verify.py`. Keep all
integration changes in Zetori.

## Styles and window features

**Interface → Themes** has a **Style** picker (Zetori's own look plus Rinoka's other
presets, Ember by default) and folds for glass, light and screen effects. Choosing a style writes its values
to the `Panel Style` settings in one undo step.

**Panel Windows** and **Panel Motion** switch on Rinoka's window features (header menu,
close, maximize and pin buttons, tabs, right docking, resizing, floating menus, panel list,
snap distance) and tune panel animation. Everything is off by default. The main panel and
the AutoRef parts cannot be closed. These apply to the main desktop panels, not the headset,
wardrobe or HUD editor.

## Desktop colours

For the panel gradient, Rinoka draws a horizontal blend between the first and
last colours. **Interface → Themes** previews all colour stops and the selected direction.
The headset and HUD editor use the full gradient.

## In-game checks

- Start with an existing config. Check the loading screen, prompts,
  notification placement, icons and text at 720p, 1080p and 4K.
- Drag panels with snapping on and off, switch presets and restart. Check wide panels,
  bottom docking and both timeline positions during replay.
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
- Import a file from the desktop, cancel a second selection and check the status.
  Try the headset picker and confirm the result appears in both interfaces.
- Open the wardrobe, rotate the preview, scroll categories and try both hand options.
  Check that scrolling and filtering clear keyboard focus on the previous item.
- Start on desktop and then in a headset. Check the log for `Loading the Desktop features` or
  `Loading the Headset features`, that WASD and Freecam only show on desktop, and that the headset
  panel's **Overlays** page switches the overlays on the game window.
- Save two looks in **Look Presets**, switch between them, then load a main preset and
  restart. Check that the last look stays. Rename, update and delete a look, in the headset too.
- Close SteamVR while the game runs. Check that the log switches to the Desktop features and that
  WASD works.
