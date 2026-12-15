// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Conditions;
using Zetori.AutoRef.Rules.Flagging;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Warnings;

namespace Zetori.Tests.AutoRef.Rules.Flagging
{
    public sealed class FlagRuleTests
    {
        private static readonly RefColor White = new RefColor(1f, 1f, 1f);
        private static readonly RefColor Yellow = new RefColor(1f, 1f, 0f);
        private static readonly FlagRule FarTagWarn = FlagRule.FarTag.WithAction(FlagAction.Warn);
        private static readonly FlagRule FarTagBlock = FlagRule.FarTag.WithAction(FlagAction.BlockTag);

        private readonly SpokenOutput output = new SpokenOutput();

        [Fact]
        public void FarTagDefaultsToFiveUnitsAndOff()
        {
            Assert.True(FlagRule.FarTag.Step.IsOff);
            Assert.True(FlagRule.FarTag.Condition.Matches(Player("x"), 5.1f));
            Assert.False(FlagRule.FarTag.Condition.Matches(Player("x"), 5f));
            Assert.False(FlagRule.FarTag.Condition.Matches(Player("x")));
        }

        [Fact]
        public void TextConditionsIgnoreCase()
        {
            var sam = Player("[AX] Sam");

            Assert.True(new PlayerCondition(PlayerProperty.Name, Comparison.StartsWith, "[ax]").Matches(sam));
            Assert.True(new PlayerCondition(PlayerProperty.Name, Comparison.Contains, "sam").Matches(sam));
            Assert.True(new PlayerCondition(PlayerProperty.Name, Comparison.Lacks, "kim").Matches(sam));
            Assert.False(new PlayerCondition(PlayerProperty.Name, Comparison.Is, "sam").Matches(sam));
        }

        [Fact]
        public void EmptyValueNeverMatches()
        {
            Assert.False(new PlayerCondition(PlayerProperty.Name, Comparison.Lacks, " ").Matches(Player("Sam")));
        }

        [Fact]
        public void ComparisonThePropertyDoesNotOfferNeverMatches()
        {
            Assert.False(new PlayerCondition(PlayerProperty.Platform, Comparison.Contains, "Steam").Matches(Player("Sam", new PlayerTraits("Steam", Array.Empty<string>(), false, 0))));
        }

        [Fact]
        public void TraitConditionsReadThePlayersTraits()
        {
            var traits = new PlayerTraits("Steam", new[] { "Party Hat", "Banana" }, true, 2);
            var player = Player("Sam", traits);

            Assert.True(new PlayerCondition(PlayerProperty.Platform, Comparison.Is, "steam").Matches(player));
            Assert.True(new PlayerCondition(PlayerProperty.Cosmetic, Comparison.Contains, "hat").Matches(player));
            Assert.True(new PlayerCondition(PlayerProperty.Cosmetic, Comparison.IsNot, "Crown").Matches(player));
            Assert.True(new PlayerCondition(PlayerProperty.ZetoriUser, Comparison.Is, PlayerProperties.Yes).Matches(player));
            Assert.True(new PlayerCondition(PlayerProperty.CheatSignals, Comparison.Above, "1").Matches(player));
            Assert.False(new PlayerCondition(PlayerProperty.CheatSignals, Comparison.Above, "two").Matches(player));
            Assert.True(new PlayerCondition(PlayerProperty.Colour, Comparison.Is, "white").Matches(player));
        }

        [Fact]
        public void RulesSurviveTheConfigCodec()
        {
            var rules = new[]
            {
                FarTagWarn,
                new FlagRule("Odd; name, with % signs", FlagAction.BlockTag, new PlayerCondition(PlayerProperty.Name, Comparison.Contains, "a,b;c"))
            };

            var decoded = RuleCodec.DecodeRules(RuleCodec.Encode(rules));

            Assert.Equal(2, decoded.Count);
            Assert.Equal("Odd; name, with % signs", decoded[1].Name);
            Assert.Equal(FlagStep.Of(FlagAction.BlockTag), decoded[1].Step);
            Assert.Equal("a,b;c", decoded[1].Condition.Value);
            Assert.Equal(PlayerProperty.TagDistance, decoded[0].Condition.Property);
        }

        [Fact]
        public void BrokenRulesAreSkipped()
        {
            var decoded = RuleCodec.DecodeRules("Far,Warn,TagDistance,Above,5;Bad,Shout,Name,Is,x;Short,Note;Number,9,Name,Is,x");

            Assert.Equal("Far", Assert.Single(decoded).Name);
        }

        [Fact]
        public void ConditionsSurviveTheConfigCodec()
        {
            var conditions = new[] { new PlayerCondition(PlayerProperty.Colour, Comparison.IsNot, "red"), new PlayerCondition(PlayerProperty.Name, Comparison.StartsWith, "[AX]") };

            var decoded = RuleCodec.DecodeConditions(RuleCodec.Encode(conditions));

            Assert.Equal(new[] { "Colour is not red", "Name starts with [AX]" }, decoded.Select(condition => condition.Describe()));
        }

        [Fact]
        public void BlockedTagDoesNotCountAndIsNotAnnounced()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagBlock } });
            var said = output.Said.Count;

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 21f, 6f)));

            Assert.Equal(said, output.Said.Count);
            Assert.Contains(RefereeMarks.Encode(RefereeMark.TagBlocked, 1), output.Marks);
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 22f, 1f)));
        }

        [Fact]
        public void BlockedTagStaysBlockedWhileTheSameContactKeepsReporting()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagBlock } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20.5f, 1f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 21.2f, 1f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b2", 21.2f, 1f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 22.5f, 1f)));
        }

        [Fact]
        public void BlockRuleOnAPlayerPropertyStopsTheirTags()
        {
            var cheater = new FlagRule("Cheat signals", FlagAction.BlockTag, new PlayerCondition(PlayerProperty.Name, Comparison.Is, "b1"));
            var match = Live(new MatchSettings { FlagRules = new[] { cheater } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 1f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b2", 20f, 1f)));
        }

        [Fact]
        public void BlockPlayerRuleHoldsThePlayerTaggedAndFrozenWhileItMatches()
        {
            var blocked = new FlagRule("Blocked name", FlagAction.BlockPlayer, new PlayerCondition(PlayerProperty.Name, Comparison.Is, "b1"));
            var match = Live(new MatchSettings { FlagRules = new[] { blocked } });

            match.Observe(new[] { Player("b1"), Player("b2") });
            match.Tick(Field(16f));

            Assert.Contains(RefLines.PlayerBlocked("Blocked name", "b1"), output.Said);
            Assert.Contains(RefereeMarks.Encode(RefereeMark.PlayerBlocked, 1), output.Marks);
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 16f, 1f)));
            Assert.Contains("b1", output.Tagged);
            Assert.Contains("b1", output.Frozen);
            Assert.False(match.IsBenched("b1"));

            match.UpdateSettings(new MatchSettings());
            match.Observe(new[] { Player("b1"), Player("b2") });

            Assert.Contains(RefLines.PlayerReturns("b1"), output.Said);
        }

        [Fact]
        public void BlockPlayerTagRuleRefusesTheTagAndHoldsTheTaggerForTheMatch()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FlagRule.FarTag.WithAction(FlagAction.BlockPlayer) } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            match.Tick(Field(21f));

            Assert.Contains(RefLines.PlayerBlocked(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b1"), output.Said);
            Assert.Contains("b1", output.Frozen);
            Assert.False(match.IsTagAllowed(new TagAttempt("a2", "b1", 22f, 1f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a2", "b2", 22f, 1f)));
        }

        [Fact]
        public void PlayerHeldForTheMatchByATagRuleCanBeReturned()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FlagRule.FarTag.WithAction(FlagAction.BlockPlayer) } });
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.Contains("b1", match.Benched);
            Assert.True(match.IsBenched("b1"));

            match.ReturnPlayer("b1");

            Assert.DoesNotContain("b1", match.Benched);
            Assert.False(match.IsBenched("b1"));
            Assert.Contains(RefLines.PlayerReturns("b1"), output.Said);
        }

        [Fact]
        public void RepeatedReportsOfOneRefusedTagCountAsOneOffence()
        {
            var steps = new[] { FlagAction.BlockTag, FlagAction.BlockTag, FlagAction.SitOut };
            var match = Live(new MatchSettings { FlagRules = new[] { new FlagRule(FlagRule.FarTagName, steps, PlayerCondition.For(PlayerProperty.TagDistance)) } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20.5f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 21f, 6f)));

            Assert.Empty(match.Benched);
        }

        [Fact]
        public void SitOutRuleBenchesThePlayerOnce()
        {
            var steam = new FlagRule("Steam player", FlagAction.SitOut, new PlayerCondition(PlayerProperty.Platform, Comparison.Is, "Steam"));
            var match = Live(new MatchSettings { FlagRules = new[] { steam } });
            var players = new[] { Player("b1", new PlayerTraits("Steam", Array.Empty<string>(), false, 0)), Player("b2") };

            match.Observe(players);
            match.ReturnPlayer("b1");
            match.Observe(players);

            Assert.Empty(match.Benched);
            Assert.Single(output.Said, RefLines.SitsOut("b1"));
            Assert.Contains(RefLines.Noted("Steam player", "b1"), output.Said);
            Assert.Contains(RefereeMarks.Encode(RefereeMark.PlayerFlagged, 1), output.Marks);
        }

        [Fact]
        public void SitOutTagRuleRefusesTheTagAndBenchesTheTagger()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FlagRule.FarTag.WithAction(FlagAction.SitOut) } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));

            Assert.Contains("b1", match.Benched);
            Assert.Contains(RefLines.SitsOut("b1"), output.Said);
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b2", 21f, 1f)));
        }

        [Fact]
        public void CombinedStepsSurviveTheConfigCodec()
        {
            var steps = new[] { new FlagStep(new[] { FlagAction.Warn, FlagAction.BlockTag }), new FlagStep(new[] { FlagAction.TimePenalty, FlagAction.SitOutHalf }) };
            var rule = new FlagRule(FlagRule.FarTagName, steps, PlayerCondition.For(PlayerProperty.TagDistance));

            var decoded = Assert.Single(RuleCodec.DecodeRules(RuleCodec.Encode(new[] { rule })));

            Assert.Equal(steps, decoded.Steps);
        }

        [Fact]
        public void SavedSingleActionStepsStillDecode()
        {
            var decoded = Assert.Single(RuleCodec.DecodeRules("Far%20tag,Note>Block>SitOut,TagDistance,Above,5"));

            Assert.Equal(new[] { FlagStep.Of(FlagAction.Note), FlagStep.Of(FlagAction.BlockTag), FlagStep.Of(FlagAction.SitOut) }, decoded.Steps);
        }

        [Fact]
        public void OffStepSurvivesTheConfigCodec()
        {
            var rule = FlagRule.FarTag.WithAction(FlagAction.Warn).WithStepAdded().WithStep(1, FlagStep.Off);

            var decoded = Assert.Single(RuleCodec.DecodeRules(RuleCodec.Encode(new[] { rule })));

            Assert.Equal(2, decoded.Steps.Count);
            Assert.True(decoded.Steps[1].IsOff);
        }

        [Fact]
        public void StepDropsOffAndDuplicatesAndCapsItsActions()
        {
            var step = new FlagStep(new[] { FlagAction.Off, FlagAction.Warn, FlagAction.Warn, FlagAction.Note, FlagAction.BlockTag, FlagAction.SitOut });

            Assert.Equal(new[] { FlagAction.Warn, FlagAction.Note, FlagAction.BlockTag }, step.Actions);
            Assert.Equal(FlagAction.BlockTag, step.Strongest);
            Assert.True(new FlagStep(new[] { FlagAction.Off }).IsOff);
            Assert.Equal("Warn + Note + BlockTag", step.ToString());
        }

        [Fact]
        public void StepAddsAndRemovesActions()
        {
            var step = FlagStep.Of(FlagAction.Note);

            var added = step.WithActionAdded();
            var full = added.WithActionAdded().WithActionAdded();

            Assert.Equal(new[] { FlagAction.Note, FlagAction.Warn }, added.Actions);
            Assert.Equal(FlagStep.MaxActions, full.Actions.Count);
            Assert.Same(FlagStep.Off, FlagStep.Off.WithActionAdded());
            Assert.Equal(new[] { FlagAction.Warn }, added.WithActionRemoved(0).Actions);
            Assert.Same(step, step.WithActionRemoved(0));
        }

        [Fact]
        public void WarnWithBlockTagRefusesTheTagAndWarns()
        {
            var rule = FlagRule.FarTag.WithStep(0, new FlagStep(new[] { FlagAction.Warn, FlagAction.BlockTag }));
            var match = Live(new MatchSettings { FlagRules = new[] { rule } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));

            Assert.Contains(RefereeMarks.Encode(RefereeMark.TagBlocked, 1), output.Marks);
            Assert.Single(match.Warnings);
            Assert.Contains(RefLines.TeamWarning(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b1", "yellow", 1, 2), output.Said);
        }

        [Fact]
        public void WarnWithBlockPlayerOnAPlayerPropertyHoldsAndWarnsOnce()
        {
            var rule = new FlagRule("Blocked name", new[] { new FlagStep(new[] { FlagAction.Warn, FlagAction.BlockPlayer }) }, new PlayerCondition(PlayerProperty.Name, Comparison.Is, "b1"));
            var match = Live(new MatchSettings { FlagRules = new[] { rule } });
            var players = new[] { Player("b1"), Player("b2") };

            match.Observe(players);
            match.Observe(players);
            match.Tick(Field(16f));

            Assert.Contains("b1", output.Frozen);
            Assert.Contains(RefLines.PlayerBlocked("Blocked name", "b1"), output.Said);
            Assert.Single(match.Warnings);
        }

        [Fact]
        public void TimePenaltyWithNoteIsOneCallAndAPenalty()
        {
            var rule = FlagRule.FarTag.WithStep(0, new FlagStep(new[] { FlagAction.TimePenalty, FlagAction.Note }));
            var match = Live(new MatchSettings { FlagRules = new[] { rule } });

            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));

            Assert.Single(output.Said, RefLines.Noted(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b1"));
            Assert.Contains(RefereeMarks.Encode(RefereeMark.Penalty, 1), output.Marks);
            Assert.Equal(10f, match.TimePenaltyAgainst(TeamSide.B));
        }

        [Fact]
        public void SavedBlockRuleReadsAsBlockTag()
        {
            var decoded = RuleCodec.DecodeRules("Far%20tag,Block,TagDistance,Above,5");

            Assert.Equal(FlagStep.Of(FlagAction.BlockTag), Assert.Single(decoded).Step);
        }

        [Fact]
        public void RepeatedReportOfOneFlaggedTagFlagsOnce()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn } });

            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20.1f, 6f)));

            Assert.Single(output.Marks, RefereeMarks.Encode(RefereeMark.TagFlagged, 1));
        }

        [Fact]
        public void AnotherTaggersFlaggedTagOnTheSameRunnerIsFlagged()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn } });

            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b2", 20.5f, 6f)));

            Assert.Equal(2, output.Marks.Count(mark => mark == RefereeMarks.Encode(RefereeMark.TagFlagged, 1)));
        }

        [Fact]
        public void FlaggedTagCountsAndWarnsTheTaggersTeam()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn } });

            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));

            Assert.Contains(RefLines.TeamWarning(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b1", "yellow", 1, 2), output.Said);
            Assert.Contains(RefereeMarks.Encode(RefereeMark.TagFlagged, 1), output.Marks);
            Assert.Equal(1, match.WarningsAgainst(TeamSide.B, "b1"));
        }

        [Fact]
        public void RepeatedReportOfTheSameTagIsNotWarnedAgain()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn } });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));
            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20.1f, 6f)));

            Assert.Single(match.Warnings);
        }

        [Fact]
        public void NoteOnlyCallsTheFlag()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FlagRule.FarTag.WithAction(FlagAction.Note) } });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));

            Assert.Contains(RefLines.Noted(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b1"), output.Said);
            Assert.Empty(match.Warnings);
        }

        [Fact]
        public void WarnWithWarningsOffOnlyCallsTheFlag()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn }, WarningsEnabled = false, Warnings = 0 });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));
            match.IsTagAllowed(new TagAttempt("a2", "b2", 21f, 6f));

            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Empty(match.Warnings);
            Assert.Contains(RefLines.Noted(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b2"), output.Said);
        }

        [Fact]
        public void TeamWarningsBeyondTheLimitForfeit()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn }, Warnings = 1 });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));
            match.IsTagAllowed(new TagAttempt("a2", "b2", 21f, 6f));

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Contains(RefLines.TooManyWarnings("yellow"), output.Said);
            Assert.Contains(RefereeMarks.Encode(RefereeMark.Penalty, 1), output.Marks);
        }

        [Fact]
        public void PlayerScopeCountsEachPlayerApart()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FarTagWarn }, Warnings = 1, WarningScope = WarningScope.Player });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));
            match.IsTagAllowed(new TagAttempt("a2", "b2", 21f, 6f));

            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Contains(RefLines.PlayerWarning(RefLines.TagDistance(FlagRule.FarTagName, 6f), "b2", 1, 1), output.Said);
        }

        [Fact]
        public void PenaltyRoundGoesToTheOtherTeam()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningPenalty = WarningPenalty.PenaltyRound });

            match.IssueWarning("b1");

            Assert.Equal(1, match.ScoreA);
            Assert.Equal(MatchPhase.Live, match.Phase);
            Assert.Contains(RefLines.PenaltyRound("white"), output.Said);
        }

        [Fact]
        public void PenaltyRoundCanWinTheMatch()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningPenalty = WarningPenalty.PenaltyRound, FirstTo = 1 });

            match.IssueWarning("b1");

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
        }

        [Fact]
        public void SittingOutPlayerCannotTagAndIsHeldTagged()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningScope = WarningScope.Player, WarningPenalty = WarningPenalty.SitOut });

            match.IssueWarning("b1");
            match.Tick(Field(16f));

            Assert.Contains("b1", match.Benched);
            Assert.Contains(RefLines.SitsOut("b1"), output.Said);
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 16f, 1f)));
            Assert.Contains("b1", output.Tagged);
            Assert.Contains("b1", output.Frozen);
        }

        [Fact]
        public void TeamWithEveryoneSittingOutForfeits()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningScope = WarningScope.Player, WarningPenalty = WarningPenalty.SitOut });

            match.IssueWarning("b1");
            match.IssueWarning("b2");

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
        }

        [Fact]
        public void ReturnedPlayerMayPlayAgain()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningScope = WarningScope.Player, WarningPenalty = WarningPenalty.SitOut });

            match.IssueWarning("b1");
            match.ReturnPlayer("b1");

            Assert.Empty(match.Benched);
            Assert.Contains(RefLines.PlayerReturns("b1"), output.Said);
        }

        [Fact]
        public void RevokedWarningNoLongerCounts()
        {
            var match = Live(new MatchSettings());

            match.IssueWarning("a1");
            match.RevokeWarning(match.Warnings[0].Id);

            Assert.Equal(0, match.WarningsAgainst(TeamSide.A, "a1"));
            Assert.True(match.Warnings[0].Revoked);
            Assert.True(match.Warnings[0].ByReferee);
            Assert.Contains(RefLines.WarningRevoked("a1"), output.Said);
        }

        [Fact]
        public void LedgerCountsByScopeAndRound()
        {
            var ledger = new WarningLedger();
            ledger.Add(1, TeamSide.A, "a1", "a1", RefLines.FalseStartReason, false);
            ledger.Add(2, TeamSide.A, "a2", "a2", RefLines.FalseStartReason, false);

            Assert.Equal(2, ledger.Count(WarningScope.Team, TeamSide.A, "a1", null));
            Assert.Equal(1, ledger.Count(WarningScope.Team, TeamSide.A, "a1", 2));
            Assert.Equal(1, ledger.Count(WarningScope.Player, TeamSide.A, "a1", null));
            Assert.Equal(0, ledger.Count(WarningScope.Team, TeamSide.B, "b1", null));
        }

        [Fact]
        public void RefereeCannotWarnWithWarningsOff()
        {
            var match = Live(new MatchSettings { WarningsEnabled = false });

            match.IssueWarning("a1");

            Assert.False(match.CanWarn);
            Assert.Empty(match.Warnings);
        }

        [Fact]
        public void PlayerFlagIsRaisedOncePerMatch()
        {
            var steam = new FlagRule("Steam player", FlagAction.Warn, new PlayerCondition(PlayerProperty.Platform, Comparison.Is, "Steam"));
            var match = Live(new MatchSettings { FlagRules = new[] { steam } });
            var players = new[] { Player("a1", new PlayerTraits("Steam", Array.Empty<string>(), false, 0)), Player("b1") };

            match.Observe(players);
            match.Observe(players);

            Assert.Single(match.Warnings);
            Assert.Contains(RefLines.TeamWarning("Steam player", "a1", "white", 1, 2), output.Said);
            Assert.Contains(RefereeMarks.Encode(RefereeMark.PlayerFlagged, 1), output.Marks);
        }

        [Fact]
        public void SameNamedPlayerRulesApplyIndependentlyAndSurviveReload()
        {
            var condition = new PlayerCondition(PlayerProperty.Name, Comparison.Is, "b1");
            var rules = new[] { new FlagRule("Check", FlagAction.Note, condition), new FlagRule("Check", FlagAction.Warn, condition) };
            var match = Live(new MatchSettings { FlagRules = rules });
            var players = new[] { Player("b1") };

            match.Observe(players);
            Assert.Single(match.Warnings);
            Assert.Single(output.Said, RefLines.Noted("Check", "b1"));
            match.UpdateSettings(new MatchSettings { FlagRules = RuleCodec.DecodeRules(RuleCodec.Encode(rules)) });
            match.Observe(players);
            Assert.Single(match.Warnings);
            Assert.Single(output.Said, RefLines.Noted("Check", "b1"));
        }

        [Fact]
        public void SameNamedDistanceRulesEscalateSeparatelyAcrossReloads()
        {
            var condition = new PlayerCondition(PlayerProperty.TagDistance, Comparison.Above, "5");
            var rule = new FlagRule("Distance", new[] { FlagAction.Note, FlagAction.BlockTag }, condition);
            var rules = new[] { rule, rule.WithCondition(condition.WithComparison(Comparison.Below)) };
            var match = Live(new MatchSettings { FlagRules = rules });

            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a2", "b1", 21f, 2f)));
            match.UpdateSettings(new MatchSettings { FlagRules = RuleCodec.DecodeRules(RuleCodec.Encode(rules)) });
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 22f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a2", "b1", 23f, 2f)));
        }

        [Fact]
        public void LiveSettingsChangeTheRules()
        {
            var match = Live(new MatchSettings());

            match.UpdateSettings(new MatchSettings { FlagRules = new[] { FarTagBlock } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
        }

        [Fact]
        public void EscalatingTagRuleGetsStricterForTheSamePlayer()
        {
            var noteThenBlock = new FlagRule(FlagRule.FarTagName, new[] { FlagAction.Note, FlagAction.BlockTag }, PlayerCondition.For(PlayerProperty.TagDistance));
            var match = Live(new MatchSettings { FlagRules = new[] { noteThenBlock } });

            Assert.True(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a2", "b1", 21f, 6f)));
            Assert.False(match.IsTagAllowed(new TagAttempt("a2", "b1", 30f, 6f)));
            Assert.True(match.IsTagAllowed(new TagAttempt("a2", "b2", 31f, 6f)));
        }

        [Fact]
        public void EscalationStepsSurviveSaving()
        {
            var rule = FlagRule.FarTag.WithAction(FlagAction.Note).WithStepAdded().WithStep(1, FlagAction.TimePenalty).WithStepAdded().WithStep(2, FlagAction.SitOutHalf);

            var decoded = Assert.Single(RuleCodec.DecodeRules(RuleCodec.Encode(new[] { rule })));

            Assert.Equal(new[] { FlagStep.Of(FlagAction.Note), FlagStep.Of(FlagAction.TimePenalty), FlagStep.Of(FlagAction.SitOutHalf) }, decoded.Steps);
            Assert.Equal(FlagStep.Of(FlagAction.SitOutHalf), decoded.StepAt(5));
            Assert.Single(rule.WithStepAdded().WithStepRemoved(0).WithStepRemoved(0).WithStepRemoved(0).Steps);
        }

        [Fact]
        public void TimePenaltyTakesSecondsOffTheTeamsRun()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningPenalty = WarningPenalty.TimePenalty, PenaltySeconds = 30f, TieWindow = 0f });

            match.IssueWarning("a1");
            match.EndHalfNow(Field(45f));
            RunHalf(match, 50f, SwappedField);
            match.EndHalfNow(SwappedField(85f));

            Assert.Equal(1, match.ScoreB);
            Assert.Contains(RefLines.TimePenalty("white", 30f), output.Said);
            Assert.Equal(0f, match.TimePenaltyAgainst(TeamSide.A));
        }

        [Fact]
        public void SitOutHalfReturnsThePlayerWhenTheHalfEnds()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningScope = WarningScope.Player, WarningPenalty = WarningPenalty.SitOutHalf });

            match.IssueWarning("b1");

            Assert.Contains("b1", match.Benched);
            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 16f, 1f)));
            Assert.Contains(RefLines.SitsOutHalf("b1"), output.Said);

            match.EndHalfNow(Field(30f));

            Assert.Empty(match.Benched);
            Assert.Contains(RefLines.BackIn("b1"), output.Said);
        }

        [Fact]
        public void SittingOutEveryTaggerForTheHalfGivesTheRunnersTheTimecap()
        {
            var match = Live(new MatchSettings { Warnings = 0, WarningScope = WarningScope.Player, WarningPenalty = WarningPenalty.SitOutHalf });

            match.IssueWarning("b1");
            match.IssueWarning("b2");
            match.Tick(Field(16f));

            Assert.Contains(RefLines.NobodyLeftThisHalf("yellow"), output.Said);
            Assert.Contains(RefLines.RanFor("white", 180f), output.Said);
            Assert.Equal(TeamSide.B, match.Running);
            Assert.Empty(match.Benched);
        }

        [Fact]
        public void ReplayHalfRuleRestartsTheHalf()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FlagRule.FarTag.WithAction(FlagAction.ReplayHalf) } });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));
            match.Tick(Field(20.5f));

            Assert.Contains(RefLines.HalfRestarted(), output.Said);
            Assert.Equal(MatchPhase.Positioning, match.Phase);
            Assert.Equal(TeamSide.A, match.Running);
        }

        [Fact]
        public void ForfeitRuleEndsTheMatchForTheTaggersTeam()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { FlagRule.FarTag.WithAction(FlagAction.Forfeit) } });

            match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f));

            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
            Assert.Contains(RefLines.Forfeit("white"), output.Said);
        }

        [Fact]
        public void ForfeitCombinesWithBlockTag()
        {
            var match = Live(new MatchSettings { FlagRules = new[] { new FlagRule(FlagRule.FarTagName, new[] { new FlagStep(new[] { FlagAction.BlockTag, FlagAction.Forfeit }) }, PlayerCondition.For(PlayerProperty.TagDistance)) } });

            Assert.False(match.IsTagAllowed(new TagAttempt("a1", "b1", 20f, 6f)));
            Assert.Equal(MatchPhase.MatchOver, match.Phase);
            Assert.Equal(TeamSide.A, match.Winner);
        }

        [Fact]
        public void FalseStartCanCostTime()
        {
            var players = new[] { Player("a1", White), Player("a2", White), Player("b1", Yellow), Player("b2", Yellow) };
            var match = new Match(new MatchSettings { FalseStarts = FlagAction.TimePenalty }, TeamPicker.Pick(players, TeamRules.ByColour(0.1f)), TeamSide.A, output);
            match.Start(Field(0f));
            match.Tick(Field(0.5f));
            match.Tick(Field(4f));

            match.Tick(FieldWith(5f, new PlayerSnapshot("b1", false, false, true)));
            match.Tick(FieldWith(8f, new PlayerSnapshot("b1", false, false, true)));

            Assert.Equal(10f, match.TimePenaltyAgainst(TeamSide.B));
        }

        private static void RunHalf(Match match, float start, Func<float, FieldSnapshot> field)
        {
            match.Tick(field(start));
            match.Tick(field(start + 0.5f));
            match.Tick(field(start + 4f));
            match.Tick(field(start + 15f));
            Assert.Equal(MatchPhase.Live, match.Phase);
        }

        private static FieldSnapshot SwappedField(float now)
        {
            var players = new[]
            {
                new PlayerSnapshot("a1", true, false, true),
                new PlayerSnapshot("a2", true, false, true),
                new PlayerSnapshot("b1", false, true, false),
                new PlayerSnapshot("b2", false, true, false)
            };
            return new FieldSnapshot(now, true, false, players.ToDictionary(player => player.Key));
        }

        private static FieldSnapshot FieldWith(float now, PlayerSnapshot changed)
        {
            var players = Field(now).Present.Values.Select(player => player.Key == changed.Key ? changed : player);
            return new FieldSnapshot(now, true, false, players.ToDictionary(player => player.Key));
        }

        private Match Live(MatchSettings settings)
        {
            var players = new[] { Player("a1", White), Player("a2", White), Player("b1", Yellow), Player("b2", Yellow) };
            var match = new Match(settings, TeamPicker.Pick(players, TeamRules.ByColour(0.1f)), TeamSide.A, output);
            match.Start(Field(0f));
            match.Tick(Field(0.5f));
            match.Tick(Field(4f));
            match.Tick(Field(15f));
            Assert.Equal(MatchPhase.Live, match.Phase);
            return match;
        }

        private static Contestant Player(string key, PlayerTraits? traits = null) => new Contestant(key, key, White, traits);

        private static Contestant Player(string key, RefColor color) => new Contestant(key, key, color);

        private static FieldSnapshot Field(float now)
        {
            var players = new[]
            {
                new PlayerSnapshot("a1", false, true, false),
                new PlayerSnapshot("a2", false, true, false),
                new PlayerSnapshot("b1", true, false, true),
                new PlayerSnapshot("b2", true, false, true)
            };
            return new FieldSnapshot(now, true, false, players.ToDictionary(player => player.Key));
        }

        private sealed class SpokenOutput : IRefereeOutput
        {
            public List<string> Said { get; } = new List<string>();

            public List<int> Marks { get; } = new List<int>();

            public List<string> Tagged { get; } = new List<string>();

            public List<string> Frozen { get; } = new List<string>();

            public void Say(string line) => Said.Add(line);

            public void Direct(string line) => Said.Add(line);

            public void Call(string line) => Said.Add(line);

            public void Cue(string line) => Said.Add(line);

            public void Withdraw(string line) { }

            public void SetTagged(IReadOnlyCollection<string> keys) => Tagged.AddRange(keys);

            public void Tag(string key) => Tagged.Add(key);

            public void Freeze(string key) => Frozen.Add(key);

            public void ShowClock(float seconds) { }

            public void SetScore(int a, int b) { }

            public void Mark(RefereeMark mark, int round) => Marks.Add(RefereeMarks.Encode(mark, round));
        }
    }
}
