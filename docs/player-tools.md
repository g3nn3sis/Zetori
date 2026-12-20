# Room, inspector and music controls

## Public lobbies

Open **Zetori Home** on desktop or **Room** in VR.

- **Lobby Hop** leaves your public lobby and requests the same map, mode and queue once. Matchmaking can return the same room. If your queue or Super setting has changed, restore it first.
- **Map Selector** lists loaded public entrances and their game modes. Select both and choose **Join Selected Map**. Some maps require you to move to their entrance first. The game still controls which maps and modes you can join.
- These actions join solo. Leave your party or private room, close any replay and disable AutoRef before switching. If a request fails after you leave, you may be offline. Zetori does not keep retrying.

## Names, room codes and tagging

**Set Name** and every room code you join go through the game's own name check first. If the game refuses one or cannot check it, nothing changes and Zetori shows a notification.

You cannot tag for about a second after Zetori teleports you, while you fly with WASD faster than about 10 m/s, or while a replay is open. Other players still see you at your old position then, and the room host's game reports tags from too far away.

## Cosmetic inspector

Open **Community → Cosmetic inspector** and choose a player. In VR, line up your right fingertip with a visible player and press the right trigger while the inspector is open. You can also open the inspector on a player's **Players** page.

The list shows what the player is wearing and which items you own. **Save colour** keeps the swatch on this PC. **Apply** changes the colour other players see on your gorilla. **Community → Saved player colours** holds up to 12 swatches in `Zetori\PlayerColours.txt`.

## Windows music

Start playback in a Windows media app and enable **Windows Media** under **Music**. Windows chooses the current session. Some apps omit artwork, timing or specific playback commands.

**Volume app** defaults to automatic matching. If the volume buttons stay disabled, select the player in the list of apps on your default Windows audio output. This choice resets when the current media app changes. The buttons change the selected app's mixer volume in five percentage point steps. For a browser, this may affect multiple tabs.

While enabled, Zetori runs a local Windows PowerShell helper to read the [Windows media session](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssession) and send playback commands. It uses the player already running on your PC. No music account credentials are needed. Track information can appear in a capture of your open control panels.
