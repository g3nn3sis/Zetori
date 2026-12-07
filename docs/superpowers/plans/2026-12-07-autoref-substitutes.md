# AutoRef Substitutes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let the caster sub a present non-roster player in for any roster player during an AutoRef match.

**Architecture:** `Match` swaps the player in place (roster, sides, facts, spectators), immediately when no chase is
running and queued to the next half otherwise. `RefereeSession` looks the incoming player up and re-prepares voice
lines; `AutoRefController` and `AutoRefPanel` expose it through `IPanelSurface`, so it also appears in-game.

**Tech Stack:** C# net48, xunit (`Tests/Zetori.Tests`), Zetori IMGUI panel framework.

**Spec:** `docs/superpowers/specs/2026-12-07-autoref-substitutes-design.md`

## Global Constraints

- Release build stays green with zero warnings: `dotnet build Zetori.csproj -c Release` (never pass `-p:UploadRemoteAssets=false`).
- Tests: `dotnet test Tests/Zetori.Tests -c Release`.
- `AutoRef/Rules` has no Unity types. New files carry the three-line license header verbatim, one top-level type per file, `internal sealed` by default, no explanatory comments.
- Panel code only uses `IPanelSurface`; every button is followed by `panel.Hint(...)`.
- Copy uses no em-dashes or en-dashes.
- With no swap made, existing match behaviour is unchanged: every existing `MatchTests` and `RefereeSessionTests` test still passes untouched.
- **Commits:** `AutoRef/Rules/Match.cs`, `RefLines.cs`, `RefereeSession.cs`, `AutoRefController.cs` and `UI/Panels/AutoRefPanel.cs` carry uncommitted work from before this plan. Commit a task only once that earlier work is committed; until then leave the task's changes uncommitted.

## Lines (exact copy, in `RefLines`)

- `SubIn(string incoming, string outgoing, string team)` → `$"{incoming} subs in for {outgoing}, {team} team"`
- `SubNextHalf(string incoming, string outgoing)` → `$"{incoming} subs in for {outgoing} next half"`
- `SubOff(string incoming, string outgoing)` → `$"{incoming} will not sub in for {outgoing}"`

## Phase rules

| Phase | `Substitute` |
|---|---|
| `Paused`, `NeedMaster` | applies at once |
| `Positioning` | applies at once, then `BeginHalf(field)` restarts positioning |
| `HeadStart`, `Live` | queued; applied at the top of `BeginHalf` |
| `Stopped`, `MatchOver` | refused |

Live departures already wait for the half to end, and the next `BeginHalf` pauses for them, so applying queued swaps
at the top of `BeginHalf` also covers "outgoing leaves while queued".

## Review Focus

1. Incoming player leaves while their swap is queued: the swap is dropped with `SubOff`, and the player is not added to the roster.
2. Outgoing player is benched or held after their swap was queued: the swap is dropped with `SubOff` when it would apply.
3. The same player is offered twice (two swaps for the same incoming or outgoing): the second is refused.
4. The swapped-out player's name is still used later (warning list, `ReturnPlayer`, announcements): `NameOf` must not throw once they leave the roster.
5. A sub made while someone else is still missing in a grace pause: the pause continues for the other player, and the sub is not counted as missing.

---

### Task 1: Immediate substitution in `Match`

**Files:**
- Modify: `AutoRef/Rules/Match.cs`
- Modify: `AutoRef/Rules/RefLines.cs`
- Test: `Tests/Zetori.Tests/MatchTests.cs`

**Interfaces:**
- Produces:
  - `bool Match.IsOnRoster(string key)` (`sides.ContainsKey`)
  - `bool Match.CanSwapOut(string key)` (on roster, `!IsHeld(key)`, match not over; Task 2 adds "not already queued")
  - `bool Match.CanSubstitute(string incomingKey, string outgoingKey)` (`CanSwapOut(outgoing)`, incoming not on roster; Task 2 adds "incoming not already queued")
  - `void Match.Substitute(Contestant incoming, string outgoingKey, FieldSnapshot field)`
  - `string Match.NameOf(string key)` made public, reading `facts[key].Name`
  - `RefLines.SubIn`, `RefLines.SubNextHalf`, `RefLines.SubOff` (copy above)

- [ ] **Step 1: Write the failing tests** in `MatchTests` (late joiner `c1` as `new PlayerSnapshot("c1", false, false, false, "c1")`, contestant `new Contestant("c1", "c1", White)`):
  - `SubFillsLeaversSpotAndEndsGracePause`: `Start()`; tick at 1f without `a2` → Paused; `Substitute(c1, "a2", field)` at 2f; assert `RefLines.SubIn("c1", "a2", "white")` said once, `match.Roster` contains `c1` not `a2`, `SideOf("c1") == TeamSide.A`; tick at 3f with `a1, b1, b2, c1` present → `Phase == Positioning`, `GraceRemaining == 0f`, `RefLines.ShortHanded()` never said.
  - `SubDuringPositioningRestartsPositioning`: `Start()`; `Substitute(c1, "a2", field with c1 present)`; assert Phase is Positioning, `a2` not in `OutOfPlace`, `c1` in `OutOfPlace` when `c1` is placed `Elsewhere`.
  - `SwappedOutPlayerBecomesSpectator`: after a swap of present `a2`, tick with `a2` still present; assert no `JoinedLate("a2")`, `a2` not in `output.ForcedTags` or `output.Frozen`.
  - `SubStartsWithoutPlayerWarnings`: settings with `WarningScope.Player`, warn `a2` via `IssueWarning("a2")`, swap `c1` for `a2`; assert `WarningsAgainst(TeamSide.A, "c1") == 0` and `NameOf("a2") == "a2"`.
  - `BenchedPlayerCannotBeSwappedOut`: bench `a2` (warnings to the bench limit, as the existing bench tests do); assert `CanSwapOut("a2")` false and `Substitute` leaves the roster unchanged.
  - `SubDuringGraceKeepsWaitingForOtherLeaver`: two leavers `a2` and `b2`; swap `c1` for `a2`; tick with `b2` still missing → still Paused, `GraceRemaining` unchanged.

- [ ] **Step 2: Run the tests and confirm they fail to compile**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: build error, `Match` has no `Substitute`.

- [ ] **Step 3: Implement.** Add the three lines to `RefLines`. In `Match`:
  - `Substitute` returns if `!CanSubstitute(incoming.Key, outgoingKey)`. For HeadStart and Live, hand off to Task 2's queue (until Task 2 exists, return). Otherwise call `ApplySwap(incoming, outgoingKey)`, then `BeginHalf(field)` when `Phase == Positioning`.
  - `private void ApplySwap(Contestant incoming, string outgoingKey)`: replace the outgoing entry in `roster` at the same index; move the side; `facts[incoming.Key] = incoming`; `spectators.Add(outgoing)` and `Remove(incoming)`; `lateJoiners.Remove(incoming)`; `excused.Remove(outgoing)`; `WithdrawDirection` for the outgoing player; say `SubIn(incoming.Name, outgoing name, TeamName(side))`.
  - `NameOf` reads `facts[key].Name`, so it still works for players who have left the roster.

- [ ] **Step 4: Run the tests and confirm they pass**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: all tests pass, including the existing ones.

- [ ] **Step 5: Commit** (see Global Constraints)

```bash
git add AutoRef/Rules/Match.cs AutoRef/Rules/RefLines.cs Tests/Zetori.Tests/MatchTests.cs
git commit -m "Sub AutoRef players in while no chase is running"
```

### Task 2: Queued substitution during a chase

**Files:**
- Create: `AutoRef/Rules/Substitution.cs`
- Modify: `AutoRef/Rules/Match.cs`
- Test: `Tests/Zetori.Tests/MatchTests.cs`

**Interfaces:**
- Consumes: `ApplySwap`, `CanSubstitute`, `RefLines.SubNextHalf`, `RefLines.SubOff` (Task 1)
- Produces:
  - `internal sealed class Substitution` with `Contestant Incoming` and `Contestant Outgoing` (constructor takes both)
  - `IReadOnlyList<Substitution> Match.QueuedSwaps`
  - `void Match.CancelSwap(string incomingKey)` (removes the swap silently, because the caster cancelled it)

- [ ] **Step 1: Write the failing tests:**
  - `SubDuringLiveHalfWaitsForNextHalf`: `GoLive(0f)`; `Substitute(c1, "a2", ...)`; assert `SubNextHalf("c1", "a2")` said, `QueuedSwaps` has one entry, the roster still has `a2`, `Allows("a2", "b1")` is still true; finish the half (`PlayHalf`-style tick past the timecap with `c1` present) → `SubIn` said, the roster has `c1`, `QueuedSwaps` is empty.
  - `QueuedSubIsDroppedWhenIncomingLeaves`: queue during Live; tick without `c1` → `SubOff("c1", "a2")` said once, `QueuedSwaps` empty, the roster still has `a2`.
  - `QueuedSubIsDroppedWhenOutgoingIsBenched`: queue during Live, then bench `a2`; end the half → `SubOff` said, the roster still has `a2`.
  - `SecondSubForSamePlayerIsRefused`: queue `c1` for `a2`; `CanSubstitute("d1", "a2")` and `CanSubstitute("c1", "b2")` are both false.
  - `CancelledSubIsForgotten`: queue, `CancelSwap("c1")` → `QueuedSwaps` empty, no `SubOff` said; the next half keeps `a2`.

- [ ] **Step 2: Run the tests and confirm they fail to compile**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: build error, no `QueuedSwaps`.

- [ ] **Step 3: Implement.** Keep a `List<Substitution>` in `Match`. `Substitute` in HeadStart or Live appends to it and says `SubNextHalf`. In `Tick` (master path, before the phase switch), drop each queued swap whose incoming key is not in `field.Present`, saying `SubOff`. At the top of `BeginHalf`, for each queued swap: if `IsHeld(outgoing)` say `SubOff`, otherwise `ApplySwap`; then clear the queue. `Start` clears the queue.

- [ ] **Step 4: Run the tests and confirm they pass**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: all tests pass.

- [ ] **Step 5: Commit** (see Global Constraints)

```bash
git add AutoRef/Rules/Substitution.cs AutoRef/Rules/Match.cs Tests/Zetori.Tests/MatchTests.cs
git commit -m "Queue AutoRef subs made mid-chase until the next half"
```

### Task 3: Session, controller and panel

**Files:**
- Modify: `AutoRef/Rules/RefereeSession.cs`
- Modify: `AutoRef/AutoRefController.cs`
- Modify: `UI/Panels/AutoRefPanel.cs`
- Test: `Tests/Zetori.Tests/RefereeSessionTests.cs`

**Interfaces:**
- Consumes: `Match.Substitute`, `CanSubstitute`, `CanSwapOut`, `IsOnRoster`, `QueuedSwaps`, `CancelSwap`, `NameOf` (Tasks 1 and 2)
- Produces:
  - `void RefereeSession.Substitute(string incomingKey, string outgoingKey)`: finds the incoming player in `Players`, then goes through `Act` with context `"Subbing in an AutoRef player failed"`, then `PrepareLines(match)`
  - `void RefereeSession.CancelSwap(string incomingKey)`: through `Act` with context `"Cancelling an AutoRef sub failed"`
  - `internal static void AutoRefController.Substitute(string incomingKey, string outgoingKey)` and `CancelSwap(string incomingKey)`

- [ ] **Step 1: Write the failing test** `SubPreparesTheSubsVoiceLines` in `RefereeSessionTests`: `Begin()`; add `Player("c1", White)` to `host.Players` and to `host.Field`, untagged and away from both zones; `session.Substitute("c1", "a2")`; assert `session.Current!.IsOnRoster("c1")` and `host.Prepared` contains `RefLines.GoToTable("c1")`.

- [ ] **Step 2: Run the test and confirm it fails to compile**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: build error, `RefereeSession` has no `Substitute`.

- [ ] **Step 3: Implement the session and controller methods** listed under Produces.

- [ ] **Step 4: Run the tests and confirm they pass**

Run: `dotnet test Tests/Zetori.Tests -c Release`
Expected: all tests pass.

- [ ] **Step 5: Add the panel section** in `AutoRefPanel`, drawn while `AutoRefController.IsRunning`, next to the Warn and Return buttons. Keep `private static string? subIncoming`.
  - When `subIncoming` is null: one `Sub in {name}` button per `AutoRefController.Players` entry where `!match.IsOnRoster(key)` and the player isn't already queued. Hint: `"Bring this player into the match. Pick who they replace next."`
  - When it is set: one `For {name}` button per roster player where `match.CanSubstitute(subIncoming, key)`, with players missing from `AutoRefController.Players` listed first, plus `Cancel`. Hints: `"Swap this player out. During a chase the swap waits for the next half."` and `"Stop picking a sub."` Clear `subIncoming` after either button, and also when that player is no longer present.
  - For each `match.QueuedSwaps` entry: a label `{incoming} for {outgoing} next half` and a `Cancel Sub` button calling `AutoRefController.CancelSwap`. Hint: `"Call off this sub before the next half starts."`
  - Reuse `DrawPlayerButtons` for the button rows.

- [ ] **Step 6: Build the plugin**

Run: `dotnet build Zetori.csproj -c Release`
Expected: `Build succeeded`, 0 warnings, 0 errors.

- [ ] **Step 7: Commit** (see Global Constraints)

```bash
git add AutoRef/Rules/RefereeSession.cs AutoRef/AutoRefController.cs UI/Panels/AutoRefPanel.cs Tests/Zetori.Tests/RefereeSessionTests.cs
git commit -m "Sub AutoRef players in from the panel"
```
