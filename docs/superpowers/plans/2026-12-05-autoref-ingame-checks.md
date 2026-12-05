# AutoRef in-game checklist

Setup: you need the referee account running Zetori, with Speech on and Volume above zero, and it must be master of the room (create the room yourself, do not join one someone else made). Bring at least four player accounts in two colours, two per team. One player account runs on a second machine so you can hear the calls come through the referee's microphone, not from the referee's own speakers. Keep a stream view open with the Scoreboard overlay so you can read the clock and score. For the timecap, replay and grace checks, temporarily set Timecap to 30 s and Grace Period to 2 min on the AutoRef panel, then set them back to 3 min and 5 min afterwards.

### Desktop panel

- [ ] Press Test Voice. The second machine hears "This is AutoRef. Can everyone hear me?" through the referee's gorilla.
- [ ] Right after that line, push to talk on the referee account. The second machine hears your live voice, so the microphone was restored.
- [ ] After launch the small AutoRef panel reads "AutoRef is off." with an Enable AutoRef button, and the AutoRef Match panel is hidden.
- [ ] Press Enable AutoRef. The AutoRef Match panel opens expanded and in front of the other panels, and the small panel's button becomes Disable AutoRef.
- [ ] Press Disable AutoRef. The AutoRef Match panel closes, any running match ends, tagging returns to Tag Manager, and the button reads Enable AutoRef again.
- [ ] Check the slider units: Timecap and Head Start read in s, Grace Period in min, Volume as a percentage.
- [ ] Hover Grace Period. The help says the time is set in minutes.

### Zones

- [ ] Before anything is set, Tagger Zone and Runner Zone both read "not set", and the small panel says why AutoRef cannot start.
- [ ] Stand on the table under the gazebo and press Set Tagger Zone Here. Tagger Zone reads "set".
- [ ] Stand in the middle of the concrete slab and press Set Runner Zone Here. Runner Zone reads "set".
- [ ] A tagger on the table is in place and gets no call. A tagger off the table hears "<name>, go to the table".
- [ ] A runner standing on the table hears "<name>, go to the slab", because the table does not count as the Runner Zone even though it sits on the slab.
- [ ] A runner on the slab away from the table is in place. A runner off the slab hears "<name>, go to the slab".
- [ ] A tagger standing on the slab right beside the table does NOT count as on the table and hears "<name>, go to the table".
- [ ] With both zones already set, change Tagger Radius or Runner Radius (in m) without pressing Set … Here again. The saved zone on this map takes the new size at once, it is still there after a restart, and a player just outside the new edge gets the go-to call.
- [ ] Reset Panel on the AutoRef Match panel, and loading a preset, also resize the zones already set: a player just outside the default 1.5 m table edge now gets the go-to call.

### Teams and start

- [ ] With two colours of two players each, the panel lists Team A and Team B, each with its colour name, a colour swatch and player names.
- [ ] The referee is not listed on either team.
- [ ] A player in a third colour is listed under Unassigned and is not counted.
- [ ] With one team holding only one player, Start Match stays disabled and the panel says why.
- [ ] With two teams in two shades that read as the same colour name (for example two blues), Start Match stays disabled and the panel says "Both teams read as blue. Ask one team to change colour."
- [ ] Runs First shows the detected colour names (for example "Runs First: White"), and "Team A" / "Team B" only while the teams are not detected yet. Change it between the two colours. The chosen team is the one named as running in the first call.
- [ ] Press Start Match. The Roles call is spoken as "<colour> team runs, <colour> team tags", and the team lists show "Teams are locked until the match ends."
- [ ] The scoreboard shows the colour names as team names, with both scores at 0 when the match starts.
- [ ] Change a player's colour mid-match. They stay on their locked team.
- [ ] During a match, Runs First, Set Tagger Zone Here, Set Runner Zone Here, Tagger Radius, Runner Radius, Timecap, Head Start, Grace Period and Best Of are greyed out, and the panel says "Match rules are locked until the match ends." They unlock when the match ends or is stopped.

### Master

- [ ] With the referee not master, Start Match is still available and starts the match. The panel then reads "Waiting for master: everyone leave and rejoin", and "Everyone leave and rejoin the room so the referee can control tagging" is spoken and repeats every 30 seconds.
- [ ] Lose master mid-match (a player leaves and the referee drops master). The call "Everyone leave and rejoin the room so the referee can control tagging" is spoken and repeats on an interval, and the panel reads "Waiting for master: everyone leave and rejoin".
- [ ] Get master back. The half restarts from positions and the panel reads "Getting into position".

### Positioning and Runners Run

- [ ] While players are out of place, the panel reads "Getting into position" and each out-of-place player is named with their go-to call. Calls for one player repeat on an interval, not every frame, and a player's go-to call is never queued twice.
- [ ] A player who reaches their place while their go-to call is still waiting to be spoken does not hear it, and "Runners Run" is not held back by it.
- [ ] Runners Run is never called while the referee is still speaking: once the last queued line has finished and everyone has then stayed in place for 2 seconds, "Runners Run" is heard straight away and the panel reads "Head start: runners run" at the same moment.
- [ ] The scoreboard clock counts down from 10 seconds during the head start.
- [ ] A runner who leaves the Runner Zone during the head start gets no call.
- [ ] A tagger who leaves the Tagger Zone during the head start hears "False start, <name>" and the match returns to positioning.
- [ ] After 10 seconds, "Taggers Tag" is spoken with no go-to call before it, the panel reads "Live: taggers tag", and the scoreboard clock reads 0:00 and then counts up.
- [ ] At Taggers Tag the taggers and the referee are tagged and every runner is untagged, even if someone's tag state changed during the head start.

### Tagging during a live half

- [ ] A tagger tags a runner: the runner is out and listed as tagged.
- [ ] A tagger tags a teammate: nothing happens.
- [ ] A runner tags a tagger or another runner: nothing happens.
- [ ] The referee's gorilla touches a runner: no tag, and the referee is never tagged out.
- [ ] While AutoRef referees, the Tag Manager panel reads "AutoRef is refereeing." and Take Control is greyed out. If Take Control was on, Me First Each Round, Also Tag A Random, Only Me Tagged, Player Tags, Tag Me, Tag Random, Clear Tags and the player toggles are greyed out. If Take Control was off, those controls are hidden, not greyed out.

### Half end and timecap

- [ ] Tag the last runner. The half ends, the clock stops, and "<team> team ran for <time>" is spoken right away, with the time in tenths of a second (for example "35.2 seconds", never "35,2", even with a German Windows locale).
- [ ] With a runner still free at 30 s, "Timecap" and then "<team> team ran for 30 seconds" are spoken right away, the half ends, and the time recorded is 30 seconds. The scoreboard clock stops there.

### Round result and two-second rule

- [ ] When one half's time is longer than the other's by more than 2 seconds, "<team> team wins round 1" is spoken and the winner's score goes up by one.
- [ ] If both halves reach the 30 s timecap, "Times within two seconds, round 1 is replayed" is spoken, the scores do not change, and the same team runs first again.
- [ ] In round 2 the other team runs first, and the Roles call names the new runner team.

### Players leaving and grace

- [ ] During a live half, a locked player leaves the room. The timer stops, tags are blocked, and "<name> left, 2 minutes to rejoin" is spoken with the 2 min test grace.
- [ ] The panel counts down "Paused: waiting for players to rejoin". "1 minute left to rejoin" is spoken once, when one minute remains. The remaining time is announced only on whole minutes, so a grace under a minute has no such announcement.
- [ ] A second player leaves during that wait. The first player's countdown is not restarted or extended.
- [ ] The player rejoins within the grace period. The half restarts from positions and they are back on their original team.
- [ ] Let the grace period run out. "Grace period over, playing short-handed" is spoken, and the next half restarts from positions with the remaining players.
- [ ] Remove every player from one team and let the grace period run out. Only "<team> team wins by forfeit" is spoken, with no "playing short-handed" line before it, and the match ends.

### Match win

- [ ] Best Of 3: when a team reaches 2 round wins, "<team> team wins the match" is spoken, the panel reads "Match over: <team> wins", and AutoRef stops.
- [ ] Start Match is available again after the match ends.

### Stop

- [ ] Press Disable AutoRef on the small panel mid-round while a call is queued or playing. The referee stops speaking at once, tagging returns to Tag Manager and its controls unlock.
- [ ] Leave the room while AutoRef is speaking. The match stops and nothing more is spoken in the next room.
- [ ] Before starting, note the values of Take Control, Me First Each Round, Only Me Tagged and Player Tags. After Stop they are unchanged.

### Replays

- [ ] While a match is running, the saved replays on the Replay panel are greyed out, the panel says "Replays cannot be played while AutoRef is refereeing a match. Stop the match first.", and hovering a replay shows the same reason. No replay starts, and no "Everyone leave and rejoin" call is made.
- [ ] After the match ends or is stopped, a replay plays again.

### In-game VR panel

- [ ] On the in-game AutoRef controls, each + and - on Best Of moves to the next value (1, 3, 5, 7, 9).
- [ ] Each + or - on Voice Rate moves by 1, within -5 to 5.
- [ ] Change Voice Rate, or turn Speech off and on, while players get into position. "Runners Run" and "Taggers Tag" still play at once, not about a second late.
- [ ] Each + or - on Timecap moves by about 11 seconds: the larger of 1 second and 2% of the 30–600 s range.
- [ ] Each + or - on Head Start moves by 1 second.
- [ ] Each + or - on Grace Period moves by 0.5 minutes.
