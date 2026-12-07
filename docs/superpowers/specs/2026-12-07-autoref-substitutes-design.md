# AutoRef substitutes

## Intent

Scrims lose players mid-match and carry on with someone else. Today AutoRef's roster is fixed at kickoff: a
leaver can only come back as themselves, and anyone joining mid-match is held tagged and frozen as a late joiner
for the rest of the match. The caster needs to bring subs in, and to swap out players who are still in the room
(a tired player, a griefer).

## Goals

- The caster subs a present non-roster player (late joiner or spectator) in for any roster player.
- Filling a leaver's spot during the grace pause resumes the match without waiting out the grace period.
- Swaps never change who is on the field mid-chase.

## Non-goals

- AutoRef never fills a spot by itself (someone is always watching the panel).
- No per-half history of who played (no slot model).

## Anti-goals

- A sub must not cancel a penalty: a benched player cannot be swapped out.
- Existing match behaviour (grace, short-handed play, forfeits, warnings) is unchanged when no sub is made.

## Approaches

1. **Swap in place (chosen).** `Match.Substitute(inKey, outKey)` gives the incoming player the outgoing player's
   side and roster place; the outgoing player becomes a spectator. Fits the existing `ReturnPlayer` /
   `IssueWarning` path (Match → RefereeSession → AutoRefController → AutoRefPanel) and stays keyed by player key.
2. Slot-based roster: positions with an occupant history. Rejected: rewrites roughly fifteen key-based lookups in
   `Match`, a large unverifiable change.
3. Reuse team pins and re-detect teams mid-match. Rejected: pins only apply before kickoff, and re-detection
   could reshuffle other players.

## Behaviour

- **Who can come in:** any present player not on the roster (late joiners and kickoff spectators).
- **Who can go out:** any roster player (present or missing) who is not benched or held by a penalty.
- **Timing:**
  - Paused (grace wait, referee pause) or between halves: applied at once. If no roster player is missing any more,
    the half begins as it does when a leaver rejoins.
  - Positioning: applied at once and positioning restarts with the new roster *(my call)*.
  - Head start or live: queued and applied when the next half begins. If the outgoing player leaves while queued,
    the swap still applies when the half ends, since a live departure already waits for the half to end *(my call)*. If the incoming player leaves before it applies, the swap is dropped
    *(my call)*.
- **Announcement:** "Kai subs in for Rex, red team". A queued swap is announced when queued and again when it applies
  *(my call)*.
- **Warnings:** a sub starts with no warnings of their own; team-scope counts are untouched; the leaver's entries
  stay on the ledger under their name. Falls out of the key-based ledger with no change.
- **Leaver returning:** a leaver whose spot was filled is a spectator, like any swapped-out player, and the caster
  can sub them back in for anyone. A leaver whose spot was not filled rejoins their team as today.

## Panel

In the running match section of the AutoRef panel, through `IPanelSurface` only: one "Sub in" button per eligible
incoming player; choosing one lists the outgoing candidates ("for Rex", missing players first) and Cancel. Each
button gets a `panel.Hint`. A queued swap shows with a Cancel button.

## Left to the builder

- Exact names of the new members, the queued-swap store, and the panel selection state.
- Preparing the sub's voice lines (`LinesToPrepare` covers roster names).
- Unit tests in `Tests/Zetori.Tests` for `Match.Substitute` across paused, positioning, live and benched cases.
