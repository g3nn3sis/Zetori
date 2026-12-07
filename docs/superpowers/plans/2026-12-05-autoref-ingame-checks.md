# AutoRef in-game checklist

Setup: you need the referee account running Zetori, with Volume above zero, and it must be master of the room (create the room yourself, do not join one someone else made). Bring at least four player accounts in two colours, two per team. One player account runs on a second machine so you can hear the calls come through the referee's microphone, not from the referee's own speakers. Keep a stream view open with the Scoreboard overlay so you can read the clock and score. For the timecap, replay and grace checks, temporarily set Timecap to 30 s and Grace Period to 2 min on the AutoRef Rules panel, then set them back to 3 min and 5 min afterwards.

### Desktop panel

- [ ] Press Test Voice. The second machine hears "This is AutoRef. Can everyone hear me?" through the referee's gorilla.
- [ ] Right after that line, push to talk on the referee account. The second machine hears your live voice, so the microphone was restored.
- [ ] A Quest player hears every call through at least two full rounds. During a match the referee's own live voice is not sent; after Stop or the match winner call it is back.
- [ ] After launch the small AutoRef panel reads "AutoRef is off." with an Enable AutoRef button, and the AutoRef Match, Teams, Rules and Flags & Warnings panels are hidden.
- [ ] Press Enable AutoRef. The four panels open expanded along the bottom of the screen without overlapping: Match and Teams wide, Rules narrow, Flags & Warnings wide. The small panel's button becomes Disable AutoRef.
- [ ] Drag any panel so the layout is saved, then press Disable and Enable AutoRef a few times while the panels expand and collapse. The game never freezes, and the wide AutoRef panels stack beside each other without overlapping.
- [ ] Press Disable AutoRef. All four panels close, any running match ends, tagging returns to Tag Manager, and the button reads Enable AutoRef again.
- [ ] Search for "Flag Rules" with AutoRef off. Revealing it turns AutoRef on and opens all four panels.
- [ ] Check the slider units: Timecap and Head Start read in s, Grace Period in min, Volume as a percentage.
- [ ] Hover Grace Period. The help says the time is set in minutes.
- [ ] Match shows the status, the match buttons, the corrections, the warnings and New Scrim. Teams shows the detected teams, Team Source, Even Teams, the source's settings, the player picks, the team names and Runs First. Rules shows Timecap, Head Start, Grace Period, First To, Tie Window, Show Bounds, the voice settings and Test Voice. Flags & Warnings shows Warnings, the warning settings, False Starts and the flag rules.
- [ ] Each of Teams, Rules and Flags & Warnings has a Reset Panel button that resets only its own settings.

### Zones

The Forest zones are built in: the table (Tagger Zone) and the Concrete (Runner Zone).

- [ ] Outside Forest, Start Match stays disabled and the panel says "AutoRef only works in Forest."
- [ ] A tagger on the table is in place and gets no call. A tagger off the table hears "<name>, go to the table".
- [ ] A runner standing on the table hears "<name>, go to the concrete", because the table does not count as the Runner Zone even though it sits on the Concrete.
- [ ] A runner anywhere on the Concrete away from the table is in place, including each of its corners. A runner off the Concrete hears "<name>, go to the concrete".
- [ ] A tagger standing on the Concrete right beside the table with neither hand in the red box does NOT count as on the table and hears "<name>, go to the table".
- [ ] Turn on Show Bounds. A red box outlines the table and a green box outlines the Concrete, lined up with both. Turning it off, disabling AutoRef or leaving Forest hides them.
- [ ] A player in place who drops out for less than 2 seconds gets no call and no false start.
- [ ] A tagger in the yellow box (Show Bounds) with either hand in the red box is in place and gets no false start. With neither hand in the red box, or outside the yellow box, for 2 seconds they are not.
- [ ] New Scrim ends any match and clears the phase, round, scores, scoreboard names and clock, and Runs First goes back to team A.
- [ ] Players near and far hear the whole of short calls such as "Timecap", with no clipped first or last word.

### Teams and start

- [ ] With two colours of two players each, the panel lists each team on one line, its colour name then its player names, with a colour swatch.
- [ ] The referee is not listed on either team.
- [ ] A player in a third colour is listed under Spectating and is not counted.
- [ ] With one team holding two players and the other only one, Start Match stays disabled and the panel says why.
- [ ] With just two players in two colours, the panel lists one on each team and a 1v1 match can be started and played.
- [ ] With two teams in two shades that read as the same colour name (for example two blues), Start Match stays disabled and the panel says "Both teams read as blue. Ask one team to change colour."
- [ ] Runs First shows the detected colour names (for example "Runs First: White"), and "Team A" / "Team B" only while the teams are not detected yet. Change it between the two colours. The chosen team is the one named as running in the first call.
- [ ] Press Start Match. The Roles call is spoken as "<colour> team runs, <colour> team tags", and the Teams panel reads "Teams are locked until the match ends. Changes here apply to the next match."
- [ ] The scoreboard shows the colour names as team names, with both scores at 0 when the match starts.
- [ ] Change a player's colour mid-match. They stay on their locked team.
- [ ] During a match, Runs First, the team names and the pick buttons are locked. Timecap, Head Start, First To, the warning settings and the flag rules stay editable: lower Timecap mid-half and the half ends at the new cap.

### Picking teams

- [ ] Team Source Colour: the teams come from colours as before, and Color Tolerance shows only for this source.
- [ ] Each player in the room is listed with their team and how they got it, for example "Red by colour". Press a team button: the player shows "picked for <team>" and joins that team at once, whatever their colour. Auto puts them back.
- [ ] Sit Out on a player lists them under Spectating; they are left out of the match.
- [ ] Reset Teams clears every pick and sit out at once, and every player goes back to the team source. It is greyed out with no picks, and once the match has locked the teams.
- [ ] Team Source Manual: nobody is on a team until picked. With Even Teams on, picking three for one team and two for the other keeps Start Match waiting with the uneven-teams line; turning Even Teams off lets it start.
- [ ] Team Source Conditions: add "Name starts with [AX]" for Team A and "Platform is Meta" for Team B. Players sort accordingly; a player matching both is named in the problem line, and a player matching neither spectates.
- [ ] Cycle a condition's property and comparison with click and right-click: the value control changes to a choice button for Colour, Platform and Zetori user, a slider for Cheat signals and a text field for Name and Cosmetic.
- [ ] Give both teams the same custom name. The panel says "Both teams are called <name>. Give the teams different names."
- [ ] In the in-game panel's AutoRef page, each part is drawn under its title, and picks and conditions work with finger presses and holds.

### Flags and warnings

- [ ] The default rule is "Far tag", Off, Tag distance above 5. Set it to Note and tag from a stretched arm: "Far tag from <distance> units, <name>" is spoken; a close tag is not called. Set it to Block: the far tag does not count.
- [ ] A tag at the game's own limit reads at most 6 units, with the referee and both players at normal size.
- [ ] Set the far tag rule to Warn with Warnings on, limit 2, scope Team, penalty Forfeit. The third warning for one team ends the match: "<other team> team wins by forfeit".
- [ ] Penalty Round: the third warning gives the other team a round and the score updates; it can win the match.
- [ ] Scope Player, penalty Sit Out: the warned player's third warning makes them sit out for the rest of the match: they are held, cannot tag and cannot be tagged. On the Match panel, Return <name> brings them back with "<name> may play again from the next half".
- [ ] Reset Each Round on: a new round starts with no warnings counted.
- [ ] The Match panel lists every warning, newest first, with Take Back. Taking one back says "Warning taken back from <name>", marks it "(taken back)", and the count drops.
- [ ] Warn <name> on the Match panel gives a "Referee warning" that counts like any other.
- [ ] Add a rule "Cheat signals above 0", Note. A player with cheat signals is called once per match, not repeatedly.
- [ ] Turn Warnings off: Warn rules and false starts are still called out, but nobody gets a warning and the Warn buttons disappear.
- [ ] Rules and settings survive a restart and are saved in presets.

### Master

- [ ] With the referee not master, Start Match is still available and starts the match. The panel then reads "Waiting for master: everyone leave and rejoin", and "Everyone leave and rejoin the room so the referee can control tagging" is spoken and repeats every 30 seconds.
- [ ] Lose master mid-match (a player leaves and the referee drops master). The call "Everyone leave and rejoin the room so the referee can control tagging" is spoken and repeats on an interval, and the panel reads "Waiting for master: everyone leave and rejoin".
- [ ] Get master back. The half restarts from positions and the panel reads "Getting into position".

### Positioning and Runners Run

- [ ] While players are out of place, the panel reads "Getting into position" and each out-of-place player is named with their go-to call. Calls for one player repeat on an interval, not every frame, and a player's go-to call is never queued twice.
- [ ] A player who reaches their place while their go-to call is still waiting to be spoken does not hear it, and "Runners Run" is not held back by it.
- [ ] Once the voice has finished and everyone is in place, you hear "3, 2, 1" a second apart, then "Runners Run" as the panel changes to the head start. The head start ends with "3, 2, 1, Taggers Tag". Leaving your place during the first count stops it.
- [ ] The scoreboard clock counts down from 10 seconds during the head start.
- [ ] A runner who leaves the Runner Zone during the head start gets no call.
- [ ] A tagger who leaves the Tagger Zone during the head start hears "False start, <name>. Warning 1 of 2 for <team> team" and the match returns to positioning.
- [ ] Set False Starts to Note: the call is "False start, <name>" with no warning. Set it to Off: no call, and the head start carries on.
- [ ] After 10 seconds, "Taggers Tag" is spoken with no go-to call before it, the panel reads "Live: taggers tag", and the scoreboard clock reads 0:00 and then counts up.
- [ ] At Taggers Tag the taggers and the referee are tagged and every runner is untagged, even if someone's tag state changed during the head start.

### Tagging during a live half

- [ ] A tagger tags a runner: the runner is out and listed as tagged.
- [ ] A tagger tags a teammate: nothing happens.
- [ ] A runner tags a tagger or another runner: nothing happens.
- [ ] The referee's gorilla touches a runner: no tag, and the referee is never tagged out.
- [ ] While AutoRef referees, the Tag Manager panel reads "AutoRef is refereeing." and Take Control is greyed out. If Take Control was on, Me First Each Round, Also Tag A Random, Only Me Tagged, Player Tags, Tag Me, Tag Random, Clear Tags and the player toggles are greyed out. If Take Control was off, those controls are hidden, not greyed out.

### Half end and timecap

- [ ] Tag the last runner. The half ends, the clock stops, and "<team> team ran for <time>" is spoken right away, with the time in whole seconds (for example "35 seconds").
- [ ] With a runner still free at 30 s, "Timecap" and then "<team> team ran for 30 seconds" are spoken right away, the half ends, and the time recorded is 30 seconds. The scoreboard clock stops there.

### Round result and two-second rule

- [ ] When one half's time is longer than the other's by more than 2 seconds, "<team> team wins round 1" is spoken and the winner's score goes up by one.
- [ ] If both halves reach the 30 s timecap, "Times within two seconds, round 1 is replayed" is spoken, the scores do not change, and the same team runs first again.
- [ ] Roles swap every half, across rounds too: the team that tagged in the second half of round 1 runs in the first half of round 2, and the Roles call names it.

### Players leaving and grace

- [ ] During a live half, a locked player leaves the room. The timer keeps running and tagging still works until the remaining runners are tagged or the timecap.
- [ ] When that half ends, nobody but the referee is tagged, tags are blocked, and "<name> left, 2 minutes to rejoin" is spoken with the 2 min test grace.
- [ ] A player leaves during positions. The wait starts at once and everyone but the referee is untagged.
- [ ] A tagger, and separately a tagged runner, leaves and rejoins before the half ends. Each is tagged again.
- [ ] The panel counts down "Paused: waiting for players to rejoin". "1 minute left to rejoin" is spoken once, when one minute remains. The remaining time is announced only on whole minutes, so a grace under a minute has no such announcement.
- [ ] A second player leaves during that wait. The first player's countdown is not restarted or extended.
- [ ] The player rejoins within the grace period. The half restarts from positions and they are back on their original team.
- [ ] Let the grace period run out. "Grace period over, playing short-handed" is spoken, and the next half restarts from positions with the remaining players.
- [ ] Remove every player from one team and let the grace period run out. Only "<team> team wins by forfeit" is spoken, with no "playing short-handed" line before it, and the match ends.

### Match win

- [ ] After each won round AutoRef names the round winner, then the score (for example "3 to blue, 1 to red"), then "blue is winning" or "The match is tied".
- [ ] First To 3: when a team reaches 3 round wins, the score and "<team> team wins the match" are spoken, the panel reads "Match over: <team> wins", and AutoRef stops.
- [ ] Start Match is available again after the match ends.

- [ ] In a private room, a player who joins mid-match hears "<name>, the match has already started, please leave" once, is tagged, cannot move until the match ends or is stopped, and cannot tag anyone.

### Stop

- [ ] Press Disable AutoRef on the small panel mid-round while a call is queued or playing. The referee stops speaking at once, tagging returns to Tag Manager and its controls unlock.
- [ ] Leave the room while AutoRef is speaking. The match stops and nothing more is spoken in the next room.
- [ ] Before starting, note the values of Take Control, Me First Each Round, Only Me Tagged and Player Tags. After Stop they are unchanged.

### Replays

- [ ] While a match is running, the saved replays on the Replay panel are greyed out, the panel says "Replays cannot be played while AutoRef is refereeing a match. Stop the match first.", and hovering a replay shows the same reason. No replay starts, and no "Everyone leave and rejoin" call is made.
- [ ] After the match ends or is stopped, a replay plays again.

### In-game VR panel

- [ ] On the in-game AutoRef controls, each + and - on First To changes it by 1, between 1 and 10.
- [ ] Each + or - on Voice Rate moves by 1, within -5 to 5.
- [ ] Change Voice Rate while players get into position. "Runners Run" and "Taggers Tag" still play at once, not about a second late.
- [ ] Each + or - on Timecap moves by about 11 seconds: the larger of 1 second and 2% of the 30–600 s range.
- [ ] Each + or - on Head Start moves by 1 second.
- [ ] Each + or - on Grace Period moves by 0.5 minutes.
