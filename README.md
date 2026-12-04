# Zetori

Zetori is a free, open-source spectating mod for Gorilla Tag, built for casters. It turns the desktop view into a broadcast camera with first-person and orbit spectating, a freecam, nametags, a minimap, a player leaderboard, a closest-lava readout, a two-team scoreboard with a match timer, and Discord Rich Presence showing your map, camera mode, game mode, public or private lobby and player count (never the room code), with a Get Zetori button linking to [zetori.dev](https://zetori.dev). Every feature is configured from in-game panels and saved between sessions, and whole setups can be stored as named presets.

Zetori is a fan-made mod. It is not affiliated with or endorsed by Another Axiom.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into your Gorilla Tag folder and start the game once so BepInEx creates its folders.
2. Download `Zetori-<version>.dll` from the [releases page](https://github.com/g3nn3sis/Zetori/releases).
3. Install it into the BepInEx plugins folder, it should end up at `Gorilla Tag\BepInEx\plugins\Zetori-<version>.dll`.
4. Start the game on PC. The Zetori panel opens in the top-left corner; `Esc` shows or hides the panels. In VR, double-press `X` on your left controller to open the in-game panel; until you have, a reminder floats in your headset every 90 seconds.

Each release is built against the Gorilla Tag version that was current when it was published. If a game update breaks the mod, check for a newer release.

## Features

| Panel | What it configures |
| --- | --- |
| Zetori | Join a room by code, join a public room, leave the room, see your connection status, and reset the panel layout. **Save This Room** (or **Save Code** for a typed code) keeps up to 20 codes in a list you tap to join, and `x` removes one |
| WASD | Fly your own player with WASD, mouse click, movement speed, mouse sensitivity |
| Freecam | Movement speed and rotation sensitivity of the Freecam camera (also used while editing a camera web), and Teleport Here, which moves your own player to where the Freecam camera is. Teleport works in Freecam mode in any room, but not in replay mode |
| Replay | Record the match — every player's body and hand movement, the cosmetics they wear and hold (with their moving parts, particle and light effects, colour changes and sounds) and their skins, time of day and rain, joins, leaves and tags, and other players' voice chat — for up to 60 minutes; stopping saves it to a file, and saved replays are listed to play or delete. In replay mode every panel stays available so you can change camera, nametag, theme and other casting settings while you watch; the panels move down under a timeline bar across the top, with the Replay panel first in its column. Drag the bar by its clock or edges to move it; on release it snaps to whichever of the top or bottom edge is closer, and the panels only move down while it sits at the top. The bar has play/pause, drag to scrub, event markers (tags orange, joins green, leaves grey, time/weather blue) with hover details, and the spectated player's voice activity under the track. Spectate any recorded player (orbit or first person), fly a FreeCam, or watch through the Web camera while they move. Recording never changes what you see live: alongside each player's body it stores their raw networked position, head and hands (the highest rig lerp), so you can keep adjusting Rig Interpolation while casting. In replay mode the Replay panel's Rig Lerp slider (0.01 to 1, starting at your live interpolation) re-applies the lerp locally to those raw targets, where 1 is raw and lower values are smoother, and the head and arms are re-posed to follow them. The Leaderboard, Closest Lava and Kill Feed overlays and the Scoreboard keep working in replay mode, showing the recorded players, distances and tags at the current point in the replay (the MiniMap is hidden). Recorded players get the same nametags as live casting (font, player or tag color, FPS and platform icon as they were at that moment); Stop leaves replay mode and restores the live game. **Add Marker** (or `F7`) while recording drops a numbered yellow marker on the timeline. The **0.25x**, **0.5x**, **1x** and **2x** buttons, or the speed button on the timeline that cycles through them, change the playback speed, with voices and cosmetic sounds pitched to match; **Frame Back** and **Frame Forward** (or `,` and `.`) pause the replay and step one recorded frame (1/20 of a second). **Highlights** are found when a replay loads, so they work on replays saved before this version too, and show as pink markers on the timeline and as a list in the Replay panel: close escapes (a runner comes within 1 metre of a tagger and gets 3 metres away without being tagged), long runs (a runner stays untagged for 45 seconds or more while at least half the players are tagged), tag streaks (one tagger makes 3 or more tags with no more than 10 seconds between them, where the tagger is taken to be the nearest tagged player), and cheat signals (speed, teleports, arm reach, tag reach, hand motion, low gravity, tag bursts or network spam first raised on a player during the recording; these are only in replays recorded with this version). Click a highlight, or **Previous Highlight** and **Next Highlight**, to jump to 3 seconds before it and spectate that player. For cinematic shots, put the camera where you want it (with FreeCam, the spectator camera or the web), then **Add Keyframe** stores its position, direction and field of view at the current replay time; keyframes show as purple squares under the timeline and in a list where clicking one jumps to it and **x** removes it. The **Path** camera flies smoothly through the keyframes as the replay plays, easing in from the first and out to the last. |
| Capture | **Instant Replay** keeps the last moments of play in memory while you are not recording (off by default, since it records everyone all the time), and **Clip Last 30 s** (or `F8`) saves them as a replay named `Clip` and the date, which plays like any other replay. **Clip Length** sets how much a clip keeps, from 10 to 120 seconds; while a recording runs, Clip saves its last moments without stopping it. **Record**, **Stop Recording** and **Add Marker** work as in the Replay panel, and markers dropped while Instant Replay runs land in clips. **Take Photo** (or `F9`) saves a 3840x2160 PNG of what the camera sees, without the panels, overlays or the in-game panel, after the **Photo Timer** (0 to 10 seconds, 3 by default; the left controller ticks each second in VR). The background buttons pick what the photo shows: **Scene** is everything the camera sees, **Cutout** is only the spectated player on a transparent background (worked out from one shot over black and one over white, so soft edges keep their see-through parts), and **Green** and **Blue** put only that player on a solid green-screen or blue-screen colour for chroma keying. With nobody spectated, the photo falls back to the whole scene. **Thirds Grid** draws rule-of-thirds lines over the game window to help frame a shot; they are never in the photo |
| Camera | Camera mode (Default, Spectator, Freecam, Web, Camera), field of view, near clip, first person or orbit distance, orbit speed, position and rotation smoothing, auto orbit, and one-tap FOV and view presets |
| Camera Web | A web of fixed camera positions (nodes) for Web camera mode: the camera sits on a node and turns to watch the best action near it — a chase first, then taggers, then lone runners — without locking onto one player. **Selection** is Dynamic (the node is picked from how close players are to it, whether a runner is being chased, and who is a tagger) or Manual (step through nodes with the arrow keys or the Previous/Next buttons). **Edit Nodes** flies the camera like Freecam and shows every node as a numbered marker, with the one nearest the camera in white; add a node where the camera is, remove the nearest, or clear them all. Save the web under a name, and load or delete saved webs from the list. Web mode also works in replay mode, where it watches the recorded players, and nodes can be edited there too |
| MiniMap | Top-down minimap in the top-right (default), bottom-left or bottom-right corner; corner position, size, camera height, dragging, position reset |
| NameTags | Nametags, size (0.5x to 2x), font, player color, FPS, platform icon (Steam or Meta) left of the name, and a Zetori icon right of the name for other players running Zetori (live rooms only) |
| Leaderboard | Stack of rounded pills in the bottom-left (default), bottom-right or top-right corner, each showing the keyboard number that spectates that player, their name, an optional FPS readout and their Steam/Meta icon; tagged names are orange, others white, and the spectated player is bold. Enable, position, scale, position offset, platform icons, FPS, font |
| Scoreboard | Two-team scoreboard with a central match timer, all under the same theme, shown top-center (default) or in the bottom-left, bottom-right or top-right corner. You set the team names and scores from its panel; the timer runs a 10 second pre-roll (orange, shown negative) then counts up in white and stops at 3:00, with start/pause and reset. Enable, position, scale, position offset, font |
| Closest Lava | Bottom-center rounded box with the distance from the spectated player to the nearest tagged (lava) player; 0 when spectating a tagged player. Enable, scale, position offset, font |
| Kill Feed | Stack of rounded pills in the top-right (default), bottom-left or bottom-right corner that announces each player the moment they are tagged — their name in orange next to a `TAGGED` label — with the newest nearest the screen edge, up to five at once, each fading in and out after a few seconds. Enable, position, scale, position offset, font |
| Cheat Alerts | Turn the alerts on, and choose where they show: **On Screen** with Screen Scale and Screen X/Y (the top of the alerts in 1080p pixels from the screen centre, 150 below it by default), and **In Headset** (placed and styled on the in-game panel's **Notifications** page). One toggle per signal picks which ones alert: Game Reports, Mod Data, Quest Tweaks (ADB), Far Tags, Network Spam, Took Master, Property Tampering and Lag Tricks. Players are not remembered between rooms or sessions. **Show Test Alert** puts up a sample to check the placement and **Reset Placement** restores the default sizes and positions |
| Time | Morning, day, evening, night, rain; **-** and **+** step the time by 15 in-game minutes; **Stick Time** holds the time and rain where they are (off, the game moves the time and changes the weather by itself); **Save Time Preset** stores the time and rain under a name, and clicking a saved preset loads them |
| Maps | Load any map |
| Tag Manager | While you are master of a private (join by code) standard infection tag room, take control of the room's tag game. In public rooms it does nothing and the game runs normally. The room follows the game's own rule: with fewer than 4 players it is tag, where one player is tagged at a time (the rock look), and with 4 or more it is infection, where several players can be tagged at once (the red lava look); when the room crosses 4 players the tagged player carries over. **Take Control** turns the Tag Manager on, with these options under it. **Me First Each Round** keeps the normal game running but makes you the first tagged player whenever it would pick one at random: at the start of every infection round, when the room switches between tag and infection, and when the tagged player leaves (only while you are taking part in the game). With Me First Each Round off, the game stops changing who is tagged on its own: whoever is tagged when you take control stays tagged, nobody else is tagged until you or the players do, an infection round never ends by itself, and players who leave are untagged. **Only Me Tagged** keeps you as the only tagged player; **Player Tags** lets players tag each other normally (off by default, so only the panel changes who is tagged); both are off while Me First Each Round is on. **Tag Me** tags you, **Clear Tags** untags everyone, and the player list shows everyone as Tagged or Runner, where clicking a player tags or untags them; in infection several players can be tagged from the list. Turning Take Control off hands the room back to the normal game. Not available in replay mode |
| Your Player | Your name and color, with a preview, and your microphone mode: all chat, or push to talk with the Hold To Talk key |
| General | Audio from the spectator camera, player list updates, Discord presence, **Hide Room Codes**, VSync, AFK kick, rig interpolation, and Rig Exaggeration, which multiplies the spectated player's arm movements from 1x to 3x on your screen only, live and in replays (paused while recording or keeping an instant replay). Hide Room Codes shows `Hidden` wherever Zetori would show a room code (panels, the in-game panel and its footer, and saved rooms) and stars in the room code field, so codes stay off stream |
| Keybinds | Every key the mod uses: click a row, then press the new key (click the row again to cancel); **Reset Keys** restores the defaults. When two actions that can happen at the same time share a key, a warning above the list names the key and the actions. The number keys that pick a player are fixed |
| Interface | UI Scale, Panel Snapping, **Hover Help**, **Compact Panels** (shorter rows and smaller text), **Panel Opacity**, **Auto Hide** (fade the panels out after a set number of seconds without mouse movement, and back in when the mouse moves), **Undo** (the last setting change, also `Ctrl` + `Z`), and the accent color of every panel and the minimap: pick a preset theme, or **Custom** for red, green and blue sliders |
| Presets | Save the current settings as named presets and load or delete them later; choose which preset loads at startup on desktop and in VR; give up to four presets a key that loads them at any time (**Key 1** to **Key 4**: click the left button to pick the preset, click the right one and press a key, right-click it to clear the key; kept in `Gorilla Tag\Zetori\PresetKeys.txt`, so loading a preset never changes them); toggle autosave and save settings on demand. Settings left over from removed features are deleted from the Default config and every preset at startup |

**Cheat Alerts** (off by default) puts a short notice just below the centre of the screen the moment another player raises one of the cheat and mod signals listed under the in-game Players page, such as `NAME  flagged: Network spam, Far tags`. Each signal alerts once per player per room, up to four notices stack at a time, and each fades out after six seconds. With a headset on, the same notices also float just below the centre of your view, drawn over the world and seen only by your headset. Mod data does not alert in modded lobbies, where mods are allowed. Turn it on, place it and pick which signals alert in the **Cheat Alerts** panel. In VR, the in-game panel's **Notifications** page sets where notifications sit in your view (Height, Sideways, Size) and how they look: an optional Background with or without Rounded Corners, coloured with your UI colour or a custom colour, and the font and text colour.

The Leaderboard, Closest Lava, Scoreboard and Kill Feed overlays are Unity canvases loaded from an asset bundle Zetori downloads at launch, so they render at the same size on any resolution. They all share one font, picked from the game's fonts with the Previous/Next Font buttons in any of their panels. The Leaderboard, Scoreboard, Kill Feed and MiniMap each have a **Position** button that steps through their spots. Only one of them can use a corner at a time: the button skips corners that are in use, and turning one on in a corner that is already used moves it to a free corner. If all three corners are needed, the Scoreboard steps back to top-center.

Every panel is a thin title bar with an arrow. Click the bar or its arrow to slide the panel open or closed. The bars stack themselves into columns grouped by purpose (room, camera, overlays, match and world, setup) and slide to make room as panels open. Drag a bar to move it: the other panels slide apart as you go, and it settles into the column and place where you let go, so panels never overlap. Turn **Panel Snapping** off in the Interface panel to leave panels exactly where you drop them instead, where they are free to overlap. The arrangement is saved, and the **Reset Layout** button in the Zetori panel puts every panel back. The interface scales with your resolution, and the **UI Scale** buttons in the Interface panel add your own multiplier on top, from 0.75x to 1x in 0.05 steps.

## VR camera

When a headset is active, the panels start closed (`Esc` still opens them) and Zetori switches to **Camera** mode, which gives you a camera tablet you can hold in the game. It rises in front of you shortly after the game opens, and again whenever you switch back to Camera mode. Switch to Default, Spectator or Web from the Camera panel and the tablet disappears, so you can keep casting other players from the keyboard while you play. Camera mode is only available with a headset, and Freecam and WASD only without one; when a VR Default preset is set, it decides the starting mode instead. Its accents and lit buttons follow the panel theme. Other players cannot see it. The desktop window shows what the camera sees, including the tablet when it is in view.

| VR input | Action |
| --- | --- |
| Double-press the right primary button (`A`) | Raise the tablet out of the ground with a fade in, or fade it away if it is out; from Follower, raise it and return to Handheld |
| Grip either side bar | Hold it; let go and it stays in the air |
| Touch `FIRST`, `THIRD`, `FOLLOW` or `HAND` beside the screen | Choose First Person, Third Person, Follower or Handheld; the tablet disappears while following you |
| Touch `FOV -` or `FOV +` under the screen | Change the field of view in steps of 5, from 30 to 130 |
| Touch the flip button under the screen (Handheld) | Switch between the rear view and the view from the screen side |
| Touch `COSMETICS` right of the flip button (First Person) | Show or hide your own face and cosmetics in the first-person view; the button is lit while they are shown |

## In-game panel

With a headset active, double-press the left primary button (`X`) and a panel pops up in front of you that you work with your fingers. Its home page shows the Zetori watermark in the theme colour, two rows of live cards — **Room** (the room code), **Players** (the player count), **VR Camera** (the shot, and whether it is live), **Capture** (recording time, photo countdown or instant replay), **Session Stats** (your tags and best run) and **Host** (the room type and whether you host it) — and icon tiles for every other desktop panel, grouped under Room, Camera, Overlays, Match & World and Setup. With **Tips** on (the default, in the Panel page), each page starts with a line saying what it does. These pages are made for playing:

- **Players**: everyone in the room with their FPS, platform and tag state. Toggle **Mute** or press **Report** for the game's Hate Speech, Cheating and Toxicity reports (the same mute and report as the game's scoreboard). Tap a name to open the player: a live view of their rig with its colour and cosmetics on the left, which eases round to stay in front of them as they turn, and their name, platform, FPS (with their refresh rate, or "uncapped" for a desktop player with no frame cap), ping, colour code, tag state, speed, distance, voice, time in room, Zetori and host status on the right, with **cheat and mod signals** under that info, then Spectate, **Film**, Mute and Report and a **Volume** slider (0 to 200%) that changes how loud they are for you only, kept until the game closes. Recordings and clips hear them at the volume you set.

  During a replay, Players lists the players in the recording instead, with the recorder first: each one who is there at that moment, with their recorded FPS, platform and tag state and a **Spectate** button. Tapping a name opens their recorded body in the live view beside their name, platform, FPS, colour code, tag state, distance from the recorder, when they are in the replay and whether they are the recorder. Ping, cheat signals, volume, mute and report are for live players only, and an open live player's page says to look in Players until the replay ends.

  The signals are hints for deciding whether to report someone, not proof. Zetori watches every other player from the moment they are in your room (the heading says how long), raises a signal in orange when it trips, and shows the count next to their name in the Players list. The heading also says when the room is a modded lobby, where mods are allowed.

  | Signal | Raised when |
  | --- | --- |
  | Game reports | The game's own cheat checks, which run on your headset, report them: network calls sent too fast, data the game rejects (cosmetics, hand taps, size, sound effects, projectiles), kick attempts, tags from far away and names that dodge the name filter. The panel shows the reason |
  | Mod data | Their player data holds entries the game never sets itself, which mods add (Zetori's own entry is left out; it shows as Zetori above) |
  | Name | Their name has a word the game bans in names, or has symbols or is over 12 letters, which the game's keyboard cannot type |
  | Quest tweaks | Their Quest headset reports headset settings changed with developer tools (such as SideQuest or adb): CPU level, GPU level, half refresh rate, swap interval, prediction time, headlock and its X/Y/Z translation, and phase sync with its padding, delay and prediction. A changed refresh rate is not flagged. The game sends only whether each one is changed, not its value, and only Quest headsets report them |
  | Cosmetics | They have cosmetics equipped that they do not own, in two checks two seconds apart; the game hides those items, so you do not see them |
  | Speed | They stay above 14 m/s for 1.5 seconds, or, in Infection and Tag, they push off about five times in quick succession (counted over roughly the last 30 seconds) faster than 1.5 times the jump speed the game gives their role, survivor or tagger, measured on the second and third network updates after each push. The push check is paused for players on a hoverboard, rope or another player's hand, frozen, or in Super Infection, Super Casual and custom maps, for 3 seconds after any of these, and while a glider, zip line, wind, cannon, gravity zone or Monke Blocks speed booster is loaded; surfaces that boost jumps raise the limit to match |
  | Teleports | Their position jumps over 6 m faster than 60 m/s three times without the game marking the jump as one of its own teleports |
  | Arm reach | A hand touching a surface stays more than 1.3 m from their head for a second in total; the game itself stops arms at 1 m. A hand in the air counts against a looser 1.6 m for 1.5 seconds in total, only while they move under 6 m/s and outside the places that pause the speed push check, since a disconnected controller can drift away from the body |
  | Hand motion | Their hands move in ways a real arm cannot, as a hand prediction cheat makes them: measured against their body, a hand moves over 10 m/s for a third of a second, jerks to speed twice, or is still flinging outward fast when already 1.3 m from their head for a third of a second, each counted over roughly the last 30 seconds. None of 22 legit players measured from replays reached these limits |
  | Tag reach | Two of their tags land 2.5 m or more from the tagged player, measured against the larger of the two players' sizes. Each tag counts the closest either of their hands came to the tagged player's body or head during the second before the room's master announced it, comparing moments up to a quarter of a second apart, so lag between the touch and the announcement does not add distance |
  | Tag bursts | They tag three players within half a second twice, or four or more in one half second, as tag-all cheats do |
  | Gravity | In open air, with nothing within 0.8 m of their body or 0.3 m of their hands and their own game reporting no contact, gravity pulls them down at under 40% of its normal strength, or they speed up upward, for 1.5 seconds in total over roughly the last 30 seconds. Each reading spans 0.6 s of their own network timestamps, so head bobbing barely moves it. Paused in the same places as the speed push check, and in water |
  | Network | For 2.5 seconds in total over roughly the last 30 seconds, they send network messages at over 4 times the room's typical player and over 5 times the game's update rate (the room's master gets twice that), as lag, crash and sound spam cheats do. Players are only counted from 10 seconds after they or you join |
  | Through walls | Their body passes straight through a solid wall at least 0.2 m thick between two network updates three times (counted over roughly the last minute), with the game not marking a teleport. Moving platforms, portals and the places that pause the speed push check are left out; a door that is shut for you but open for them can trip it |
  | Under the map | They stay below the map for 3 seconds in total over roughly the last 30 seconds: there is ground above them and nothing below for 100 m |
  | Head turning | Their head turns over 1080 degrees a second (more than one and a half turns in half a second) for a second in total over roughly the last 30 seconds, as spin cheats make it |
  | Colour and name | They send 8 colour changes within 2 seconds twice, or change their name four times over roughly the last minute, as rainbow and name changer cheats do |
  | Projectiles | They launch 15 projectiles within 3 seconds twice |
  | Master client | They make themselves the room's master client; the game never does this itself |
  | Properties | Twice over roughly the last 2 minutes, while not master client, they change the room's properties or another player's |
  | Timing | Four times over roughly the last minute their network updates stop for over a second while other players' keep coming and then jump 3 m or more, run backwards in time, or arrive over a second out of step with the room's typical player (checked each second, from 10 seconds after you join, with at least three players to compare), as lag switches do; a bad connection can trip it |

  Speeds and distances are scaled to the player's size. The checks that test the map around a player (gravity, through walls and under the map) are skipped while that player is in a zone your game has not loaded, has no ground within 30 m, or is drawn shifted from where they really are by the game, and for a second after that ends, since there is no map there to test against.
- **VR Camera**: stream from the camera tablet, pick its shot, show your cosmetics in first person and set the field of view. **Film Me** (or **Film** on a player's page) makes a Hand shot tablet you have let go of turn to keep that player in frame, so it works as a tripod camera operator; **Stop Filming** ends it. **Save Spot** remembers where the tablet is, and tapping a saved spot puts the tablet back there in the Hand shot (`x` deletes it).
- **Capture**: the same as the desktop panel.
- **Session Stats**: since the game started: time in rooms, rooms joined, players met, tags you made, times you were tagged, your current and longest run (time spent untagged while someone is tagged), distance moved and top speed. A tag counts when the room's master confirms you made it. **Reset** starts the counts again.
- **Host**: for running your own matches. Shows whether the room is private and who hosts it, turns the scoreboard on, changes the team scores and starts, pauses or resets the match timer, and has the full Tag Manager below.
- **Panel**: size, haptics, **Show On Stream**, **Hide Room Codes** and **Tips** (the line atop each page and the headset reminder), plus **Bring Here** and **Close**. The VR camera's view always shows the panel; **Show On Stream** also shows it in Spectator, Freecam and Web (off by default).

The panel stays where you open or leave it; double-press again or use **Bring Here** to bring it back in front of you. The footer shows the room, player count, ping, frame rate and time. Other players cannot see the panel.

While a replay plays, your own body is hidden so it does not overlap the recorded one. In VR your own body shows as a glowing wireframe of your gorilla in your player colour (lightened if it is very dark), leaving out your head so it never crosses your view, so you can still see your arms and aim at the panel, and the panel header gets an **Exit Replay** button. Only your headset sees the wireframe. If your body mesh cannot be read, your hands show as glowing markers (palm, fingertip and the line between them) in the theme colour instead.

| VR input | Action |
| --- | --- |
| Double-press the left primary button (`X`) | Open the panel in front of you, or close it |
| Touch a button | Press it; hold it to do its desktop right-click action, such as renaming a preset or replay |
| Touch and slide along a slider | Set its value; the `-` and `+` beside it step in small increments |
| Touch a text field | Type on the keyboard that appears below the panel, in front of it and tilted up toward you; `Done` closes it |
| Touch and slide the bar on the right | Scroll a page that does not fit |
| Grip either side handle | Move the panel; let go and it stays there |

Panels with settings end in a **Reset Panel** button that puts only that panel's settings back to their defaults; click it twice within three seconds to confirm. With **Hover Help** on (the default, in the Interface panel), resting the mouse on a setting for a moment shows what it does, and on the in-game panel the bottom bar explains whatever your finger hovers over. On desktop sliders, scroll the mouse wheel over a slider to nudge it, right-click it to type an exact value (`Enter` to apply, `Esc` to cancel), and double-click it to put that setting back to its default.

**Edit HUD Layout** (in the Leaderboard, Scoreboard, Kill Feed, Closest Lava, MiniMap and Cheat Alerts panels, or `F6`) hides the panels and draws a box over each overlay that is turned on, even when it has nothing to show yet: drag a box to move that overlay, scroll over it to resize it, right-click it to put it back. The minimap is dragged, scrolled and right-clicked the same way while it is on screen. **Done**, `F6` or `Esc` finishes and brings the panels back.

The first time Zetori runs, a short **Getting Started** tour at the bottom of the screen walks through hiding the panels, picking a camera mode, turning on an overlay and saving a preset, opening each panel it mentions. Each step moves on when you do it, or with **Next**; **Skip Tour** ends it. After an update, a **What's New** window shows that version's release notes once. When a newer release is out, an **Update Available** window offers it, and the panels wait until you answer. Like the tour and What's New, it folds to its title bar with its arrow or a click on the title, which moves it to the top of the screen and brings up the panels; drag its title bar to put it anywhere.

## Controls

| Input | Action |
| --- | --- |
| `Esc` | Show or hide the panels (configurable) |
| `Ctrl` + `Z` | Undo the last setting change (configurable) |
| `F6` | Start or finish moving and resizing the overlays with the mouse (configurable) |
| `/` | Search for any panel or setting by name: type, then click a result or press `Enter` to open that panel; `Esc` closes the search. Other Zetori keys are paused while the search box is open (configurable) |
| `0` | Spectate the local player (yourself); in replay mode, your recorded player |
| `1` to `9` | Spectate the first nine other players; in replay mode, the recorded players with those leaderboard numbers |
| `]` and `[` | Spectate the next or previous player (configurable); in replay mode, the next or previous recorded player |
| `P` | Pause and unpause the replay in replay mode (configurable) |
| `,` and `.` | Pause the replay and step back or forward one recorded frame in replay mode (configurable) |
| `F1` | Show or hide the replay timeline in replay mode; `Esc` hides only the panels (configurable) |
| `F7` | Drop a marker while recording or keeping an instant replay (configurable) |
| `F8` | Save a clip of the last moments (configurable) |
| `F9` | Take a photo after the Photo Timer (configurable) |
| `V` (held) | Hold to talk in all chat; release returns to the Microphone setting (configurable) |
| `B` `N` `M` | Scoreboard timer: start, pause, reset (configurable) |
| `H` `J` / `K` `L` | Scoreboard: team A score up/down, team B score up/down (configurable) |
| Arrow keys | Orbit the spectated player when Head Distance is above 0 |
| `←` and `→` | Web camera mode with Manual selection: previous or next node (configurable) |
| `F2` and `F3` | While editing a camera web: add a node where the camera is, remove the nearest node (configurable) |
| Hold right mouse | Fly the camera in Freecam mode or while editing a camera web, or your player when WASD is on (WASD turns off in VR, in Freecam mode and while editing a web) |
| `W` `A` `S` `D` | Move while flying |
| `Space` and `Left Shift` | Move up and down while flying |
| `E` (held) | Noclip while flying |
| Left click | Press what is under the cursor with your right hand (Mouse Click must be on) |

## Configuration

Settings are saved to `Gorilla Tag\Zetori\Configs\Default.cfg` a second after you change them, and when the game closes. Turn **Autosave** off in the Presets panel to stop that; settings are then written only when you press **Save Settings** or save a preset. The file holds only section headers and `Key = value` lines, with no comments. You can edit it while the game is closed; a value outside a setting's allowed range is clamped when the game loads it.

Presets are stored as `.cfg` files next to `Default.cfg` in `Gorilla Tag\Zetori\Configs` (`Default` is reserved for the live settings). Loading one applies it immediately, including the panel theme and layout. **Desktop Default** and **VR Default** in the Presets panel pick the preset loaded when the game starts in that mode: click to step forward through the presets and None, right-click to step back. The choices are kept in `Gorilla Tag\Zetori\PresetDefaults.txt`, so loading a preset never changes them. On first launch, an existing config and presets from `BepInEx\config` are moved there automatically.

Replays are saved as compressed `.gcreplay` files in `Gorilla Tag\Zetori\Replays`, named by the date and time recording stopped. The Replay panel lists them to play or delete. A replay's camera path is saved next to it as a `.gcpath` file and is renamed and deleted with it.

Clips are saved next to the replays, named `Clip` and the date and time. Photos are saved as `.png` files in `Gorilla Tag\Zetori\Photos`, named by the date and time they were taken.

Saved VR camera spots are kept in `Gorilla Tag\Zetori\Spots.txt` (one spot per line: its name, position and rotation), and saved room codes in `SavedRooms.txt`, both in `Gorilla Tag\Zetori`. They stay on your computer and are never sent anywhere.

Camera webs are saved as `.gcweb` text files in `Gorilla Tag\Zetori\Webs`: a header line, then one node per line as `x y z`. The Camera Web panel lists them to load or delete, and the web in use is remembered in the settings (and in presets).

## Troubleshooting

- **No panel appears.** Open `BepInEx\LogOutput.log` and search for `Zetori`. If it is missing, BepInEx is not installed correctly or the DLL is not under `BepInEx\plugins`.
- **The camera does not move.** The mod takes over the game's desktop shoulder camera. The log says `The game's shoulder camera was not found` when a game update has moved it.
- **No Discord presence.** Discord must be running before the game starts, and Rich Presence must be on in the General panel.
- **Something else.** Open an [issue](https://github.com/g3nn3sis/Zetori/issues/new/choose) and attach `LogOutput.log`.

## Build from source

You need Windows, a local Gorilla Tag install with BepInEx 5, and the .NET SDK (any version that can build `net48`).

The project compiles against the assemblies in your own game install. The game path is set in `Directory.Build.props` and defaults to the standard Steam location; edit it there if your game is elsewhere.

```powershell
dotnet build .\Zetori.csproj -c Release --nologo
```

Every build drops `Zetori-<version>.dll` straight into `Gorilla Tag\BepInEx\plugins\Zetori\`. Game and BepInEx assemblies are never copied into the output.

The version lives in `Directory.Build.props` and `Base/PluginInfo.cs`; the build stops with an error if they differ. See [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## License

Zetori is released under the [Zetori Source-Available License](LICENSE): the source is public to view, but it may not be used, run, modified, or redistributed without permission. This is **not** an OSI-approved open-source license. The bundled Discord RPC source carries its own [MIT license](External/DiscordRPC/LICENSE); see [third-party notices](THIRD_PARTY_NOTICES.md).
