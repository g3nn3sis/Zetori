# AutoRef design

## Intent

Competitive Gorilla Tag scrims need a referee who enforces positions, calls the start, times every
run and keeps score. AutoRef does that hands-free from a dedicated referee client running Zetori:
it speaks its calls in game so the whole lobby hears them, controls the room's tagging as master,
and keeps the stream's scoreboard current. The person running it plays on a different account in
the same lobby, so the referee client is never on a team.

## Goals

- Detect two teams from player colour, at least two players each (or one each in a 1v1), and lock the rosters when the
  match starts.
- Run each round as two halves: one team runs, the other tags, then they swap.
- Hold everyone in place until both teams stand in their zones; tell anyone out of place where to go.
- Call "Runners Run", wait 10 seconds, call "Taggers Tag", then time until every runner is tagged.
- Award the round to the team that ran longer; a half that reaches the 3:00 timecap ends there.
- Survive a player leaving: pause, wait a grace period for them to return, then continue
  short-handed (1v2, 2v3, and so on).
- Make sure the referee client is master; if it is not, ask the lobby to leave and rejoin.
- Speak every call through the referee's microphone so every player hears it.

## Non-goals

- AutoRef does not play. The referee client is never a runner or a tagger and is never counted.
- No more than two teams.
- No tournament brackets, match history files or cross-match stats.
- No new network messages: other players need no mod.

## Anti-goals

- A wrong point is worse than no point. If the state is ambiguous (team identity unclear, master
  lost mid-round), AutoRef pauses and says why rather than guessing.
- AutoRef must never leave the room in a state where the existing Tag Manager or the game's own
  tagging is broken after AutoRef stops: stopping hands tagging back exactly as Tag Manager would.
- Nothing about the scrim flow may depend on the referee pressing buttons mid-round.

## Constraints

- The game cannot be launched from the development machine; the compiler is the only check.
  Round rules therefore live in a plain logic class with no Unity types (as `PanelLayout` does), so
  they are as easy to reason about and as compiler-checked as possible.
- Release build, warnings-as-errors, zero warnings; repository code standard (no comments,
  license header, one type per file, `internal sealed`, namespaces mirror folders).
- Every user-facing setting goes in `CasterConfig`, bound in `CasterConfig.Bind`; internal timings
  that are not user settings are `private const`.
- Panel content draws only through `IPanelSurface`, so both panels also appear on the in-game panel.
- Every setting control is followed by `panel.Hint(entry)`; panels with settings list them in
  `PanelSettings.For`.
- Tagging control reuses `TagManagerControl` (it already holds tags as master, blocks player tags,
  and keeps the local player tagged first). AutoRef drives it; it does not duplicate it.

## Approaches considered

### Speech

- **Chosen: Windows voice through the referee's microphone.** Each line is rendered to audio by the
  Windows built-in voice (Windows.Media.SpeechSynthesis, male English voice preferred, via a child process, so no assembly reference is added to
  the plugin), loaded as an `AudioClip`, and sent through `GorillaTagger.Instance.myRecorder`
  (Photon Voice) in place of the microphone. One voice stream stays open for the whole match, sending
  silence between calls, because rebuilding it for every call lost players their sound; the
  microphone is restored when the match ends.
  Everyone hears it from the referee's gorilla; no install for anyone. Switching the recorder's
  source can only be confirmed in game, so if it fails AutoRef logs once, plays the line locally,
  and keeps the live microphone.
- Rejected: local speakers only (players would not hear it), Meta Wit TTS in the game files
  (needs a cloud key and network calls).

### The wide AutoRef panel

- **Chosen: wide panels in the panel system.** `PanelCatalog` gains a width per panel; a wide
  panel spans two columns, and `PanelLayout` reserves both slots when snapping is on. Search, hover
  help, reset and the in-game panel all keep working.
- Rejected: a separate floating window outside the panel system (loses search, hover help and the
  in-game panel).

## Decisions

### Who is who

- The referee client (the local player of the Zetori instance running AutoRef) is excluded from
  team detection, readiness, runner counts and scoring.
- The referee is always tagged first and stays tagged for the whole match, which keeps the room in
  infection mode.
- *(Builder's call.)* AutoRef runs Tag Manager in its hold mode (Take Control on, Me First Each Round
  off, Only Me Tagged off, Player Tags off), so the game's own round logic is switched off and cannot
  end or restart the infection round under AutoRef. AutoRef tags the referee itself. This override is
  in memory only: AutoRef never rewrites the caster's saved Tag Manager settings, and they apply
  again the moment AutoRef stops.
- *(Builder's call.)* `TagManagerControl` and its `ReportTag`/`HitPlayer` patches gain a per-tag
  check that AutoRef supplies: while it is set, a player tag goes through only when AutoRef allows it
  (a tagger tagging a runner after "Taggers Tag"). With no check set, behaviour is unchanged.
- The referee's own tags never count: the referee cannot tag a runner out.

### Master

- AutoRef runs only when the referee is master (`TagManagerControl.CanControl`).
- If not master when started, or when master is lost, AutoRef pauses and announces: everyone leave
  and rejoin the room so the referee can control tagging. It repeats the announcement on an interval
  until it is master, then resumes from where it paused (a half in progress restarts from setup).

### Teams

- Players are grouped by `VRRig.playerColor`: colours within a tolerance belong to the same team.
- The match can start only with exactly two colour groups of at least two players each, or, for a 1v1,
  exactly two players in different colours. Players
  whose colour matches neither group are listed as unassigned and ignored.
- The panel shows the two detected teams with their colour and players before the match starts.
  Team names default to the colour name (white, blue, ...) and fill the existing
  `Scoreboard` team A and B names.
- Rosters lock at match start, keyed by `PlayerKey`. A colour change mid-match does not move anyone.
  A locked player who rejoins is matched by `PlayerKey` and returns to their team.

### Zones

- Two zones, built in for Forest only: the Tagger Zone (the table under the gazebo) and the Runner
  Zone (the Concrete holding the table and gazebo). Each is a square defined by two diagonal
  corners and bounded by their heights.
- Being in the Tagger Zone does not count as being in the Runner Zone.
- A tagger is in the Tagger Zone when their body is within 0.75 m of its sides, at its heights, and
  at least one hand is inside it.
- A player who was in place counts as in place until they have been out for 2 seconds.

### A round

A match is a series of rounds. Each round has two halves; the team that ran first in round one
is chosen by the referee in the panel. Roles then swap every half, across rounds too, so no team
tags in two halves in a row.

Per half:

1. **Setup.** AutoRef tags the referee and every player of the tagging team, untags the running
   team, and blocks all player tags. It announces who runs and who tags.
2. **Positioning.** Until every tagger is in the Tagger Zone and every runner is in the Runner
   Zone, it announces, by name, each player out of place and where to go. Announcements for the same
   player repeat on an interval, not every frame.
3. **Runners Run.** When everyone is in place and the voice is idle, it counts "3, 2, 1" and says
   "Runners Run". Anyone leaving their place stops the count.
4. **Head start.** For 10 seconds runners may leave; taggers must stay in the Tagger Zone. A
   tagger leaving early is a false start: announce it, return to Positioning. The last three seconds are counted "3, 2, 1"
   before "Taggers Tag".
5. **Taggers Tag.** It says "Taggers Tag", allows tags from taggers to runners only, and starts the
   half timer. Tags between teammates and any tag on or by the referee are ignored.
6. **End of half.** The half ends when every runner is tagged, or the timer reaches the 3:00
   timecap ("Timecap" announced). The half's time is recorded and announced.

After both halves, the team with the longer time wins the round and gets the point on the
scoreboard; the result is announced.

**Two-second rule.** If the two halves' times are within 2 seconds of each other, the round is
reset: no point, it is announced, and the same round is played again with the same team running
first. This covers both teams reaching the timecap (their times are equal), so a round is never a
draw. *(Builder's call: "within 2 seconds" means a difference of 2.00 s or less.)*

A runner leaving the Runner Zone before "Runners Run" is also a false start and returns to
Positioning.

### Players joining late

- A player who is not on a locked roster is asked by name to leave, once per visit. They are kept
  tagged and, in private rooms only so strangers in a public room are never held, kept in the
  after-tag freeze until the match ends. They never count and cannot tag or be tagged.

### Players leaving

- When a locked player leaves after Runners Run, the half plays on until the runners still in the
  room are tagged or the timecap. A runner who left does not need to be tagged. A player who returns
  before the half ends gets their tag state back.
- When that half ends, or at once if the player left during Setup or Positioning, AutoRef pauses
  (tags blocked), untags everyone except the referee, and announces who left and the grace period.
  It announces the remaining time at intervals.
- If they rejoin within the grace period, the half restarts from Setup.
- If the grace period ends, AutoRef announces the team continues short-handed and restarts the half
  from Setup with the remaining players. A team with no players left forfeits the match.
- The grace period is a setting, default 5 minutes.

### Match end

- The first team to reach the First To score (a setting) wins the match. After each won round
  AutoRef announces the winner, the score and who is ahead.

### Panels

- **AutoRef** (normal width, in the "Match & World" group): status line, why it can't start if it
  can't (not master, not in Forest, teams not detected), and a "Start AutoRef" button that opens
  the wide panel.
- **AutoRef Match** (wide, two columns): hidden until opened from the small panel; a close button
  hides it again. It holds the detected teams and who runs first, settings, the live
  state (phase, who is out of place, half timer, round scores, grace countdown), and Start Match /
  Pause / Stop, and New Scrim, which clears the match, who runs first and the scoreboard.
- Every desktop panel appears on the in-game panel; the wide panel appears there when open.

### Settings (in `CasterConfig`)

- Timecap (default 3:00), head start (default 10 s), grace period (default 5 min), first-to score
  (default 2), colour tolerance, speech on/off, speech volume, voice rate.
- New sections and keys only; existing keys are never renamed.

### Scoreboard

- AutoRef writes team names to the existing `Scoreboard` config and resets both scores to 0 at
  match start, then keeps the scores current, so the stream overlay shows the match with no extra
  setup.
- *(Builder's call.)* During a match the scoreboard timer follows AutoRef rather than its fixed
  -10 s / 180 s: it counts down the head start from "Runners Run", reads 0:00 at "Taggers Tag",
  counts up the half, and stops at the end of the half or at the configured timecap.
- *(Builder's call.)* Match state (rosters, phase, half times) is runtime only, not saved config.

## Left to the builder

- Exact colour tolerance default and colour naming table.
- Settle time before "Runners Run" and announcement repeat intervals.
- Exact announcement wording beyond the calls named above.
- How the speech child process is started and how clips are cached.
- How hidden-until-opened panels are represented in the orchestrator and layout, and how a wide
  panel behaves when snapping is off or the screen has one column.
- The panel icon SVGs.
