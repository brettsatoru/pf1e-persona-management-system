using Persona.Engine.Checks;
using Persona.Engine.Formulas;
using Persona.Engine.Tests.Support;

using Shouldly;

namespace Persona.Engine.Tests.CheckResolvers;

public class CheckResolverTests
{
    private static IReadOnlyDictionary<string, decimal> Missing(int n) =>
        new Dictionary<string, decimal> { ["missingAgents"] = n };

    // One base context per fixture; each test states only what differs.
    private static readonly CheckContext Recover = new()
    {
        Definition = TestChecks.Recover,
        Rules = TestChecks.OperationRules,
        NaturalRoll = 10,
        Variables = Missing(10),
    };

    private static readonly CheckContext PersistentRisky = new()
    {
        Definition = TestChecks.PersistentRisky,
        Rules = TestChecks.OperationRules,
        NaturalRoll = 10,
        AgentsSent = 1,
    };

    private static readonly CheckContext Progressive = new()
    {
        Definition = TestChecks.Progressive,
        Rules = TestChecks.OperationRules,
        NaturalRoll = 10,
    };

    private static CheckContext HighPlaces(int spellLevel) => new()
    {
        Definition = TestChecks.HighPlaces,
        Rules = TestChecks.OperationRules,
        NaturalRoll = 10,
        Variables = new Dictionary<string, decimal> { ["spellLevel"] = spellLevel },
    };

    // ---- CR-01 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "CR-01")]
    [InlineData(9, 0, 9, 1)]
    [InlineData(9, 1, 10, 2)]
    [InlineData(10, 1, 11, 2)]
    [InlineData(12, 2, 14, 2)]
    [InlineData(11, 4, 15, 3)]
    [InlineData(14, 5, 19, 3)]
    [InlineData(13, 7, 20, 4)]
    public void Create_RecoverAtDc10_RestoresByMargin(int rolled, int bonus, int totalRolled, int restoredAgents)
    {
        var resolution = CheckResolution.Create(Recover with { NaturalRoll = rolled, EnteredBonus = bonus });

        resolution.Result.Total.ShouldBe(totalRolled);
        resolution.Effects["restoreAgents"].ShouldBe(restoredAgents);
    }

    [Fact]
    [Trait("TestId", "CR-01")]
    public void Create_BooleanEffectFormula_Throws()
    {
        var definition = TestChecks.Recover with
        {
            SuccessEffects = new Dictionary<string, Formula> { ["restoreAgents"] = FormulaAssertions.ParseOrFail("margin > 0") },
        };
        Should.Throw<Exception>(() => CheckResolution.Create(Recover with { Definition = definition, EnteredBonus = 5 }));
    }

    [Fact]
    [Trait("TestId", "CR-08")]
    public void Create_EffectUsingThreshold_Resolves()
    {
        var definition = TestChecks.Progressive with
        {
            SuccessEffects = new Dictionary<string, Formula> { ["over"] = FormulaAssertions.ParseOrFail("total - threshold") },
        };

        var resolution = CheckResolution.Create(Progressive with { Definition = definition, EnteredBonus = 7 });

        resolution.Effects["over"].ShouldBe(2);
    }

    // ---- CR-02 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "CR-02")]
    public void Create_NaturalOneAboveDc_FailsAndRestoresOne()
    {
        var resolution = CheckResolution.Create(Recover with { NaturalRoll = 1, EnteredBonus = 24 });

        resolution.Result.Total.ShouldBe(25);
        resolution.Result.SuccessLevel.ShouldBe(0);
        resolution.Effects["restoreAgents"].ShouldBe(1);
    }

    // ---- CR-03 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "CR-03")]
    public void Create_NaturalTwentyBelowDc_SucceedsAtLevelOne()
    {
        var result = CheckResult.Create(Recover with { NaturalRoll = 20, EnteredBonus = 5, DcOverride = 35 });

        result.Total.ShouldBe(25);
        result.IsSuccess.ShouldBeTrue();
        result.SuccessLevel.ShouldBe(1);
    }

    // ---- CR-04 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "CR-04")]
    public void Create_RecoverAboveMissing_CappedAtMissing()
    {
        var resolution = CheckResolution.Create(Recover with { NaturalRoll = 5, EnteredBonus = 20, Variables = Missing(2) });

        resolution.Effects["restoreAgents"].ShouldBe(2);
    }

    // ---- CR-05 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "CR-05")]
    public void Create_NaturalTwentyBelowDc_RecordsNegativeMarginAndRestoresTwo()
    {
        var resolution = CheckResolution.Create(Recover with { NaturalRoll = 20, DcOverride = 30 });

        resolution.Result.Margin.ShouldBe(-10);
        resolution.Effects["restoreAgents"].ShouldBe(2);
    }

    // ---- CR-06 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "CR-06")]
    public void Create_AnyCheck_RecordsEveryField()
    {
        var result = CheckResult.Create(Recover with
        {
            NaturalRoll = 12,
            AgentsSent = 3,
            EnteredBonus = 2,
            RolledBy = RolledBy.Gm,
            IsSecret = true,
        });

        result.ShouldBe(new CheckResult(
            RolledBy: RolledBy.Gm, NaturalRoll: 12, AgentBonus: 3, EnteredBonus: 2, DcUsed: 10, IsSecret: true, SuccessLevel: 1));
    }

    // ---- CR-07 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "CR-07")]
    [InlineData(0, 0, 0)]
    [InlineData(3, 0, 3)]
    [InlineData(0, 2, 2)]
    [InlineData(3, 2, 5)]
    public void Create_AgentsAndEnteredBonus_SummedAndKeptSeparate(int agents, int entered, int bonus)
    {
        var result = CheckResult.Create(Recover with { AgentsSent = agents, EnteredBonus = entered });

        result.AgentBonus.ShouldBe(agents);
        result.EnteredBonus.ShouldBe(entered);
        result.Bonus.ShouldBe(bonus);
        result.Total.ShouldBe(10 + bonus);
    }

    [Fact]
    [Trait("TestId", "CR-07")]
    public void Create_AgentBonusFormula_UsedForBonusAndTotal()
    {
        var rules = TestChecks.OperationRules with { AgentBonus = FormulaAssertions.ParseOrFail("floor(committedAgents / 2)") };

        var result = CheckResult.Create(Recover with { Rules = rules, AgentsSent = 5 });

        result.AgentBonus.ShouldBe(2);
        result.Total.ShouldBe(12);
    }

    [Fact]
    [Trait("TestId", "CR-07")]
    public void Create_AgentBonusFormula_DecidesSuccess()
    {
        var rules = TestChecks.OperationRules with { AgentBonus = FormulaAssertions.ParseOrFail("floor(committedAgents / 2)") };

        // Raw count would give 5 + 5 = 10 (success); the formula gives 5 + 2 = 7 vs DC 10.
        var result = CheckResult.Create(Recover with { Rules = rules, NaturalRoll = 5, AgentsSent = 5 });

        result.Total.ShouldBe(7);
        result.IsSuccess.ShouldBeFalse();
    }

    // ---- CR-08 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "CR-08")]
    [InlineData(10, 4, 0)]    // 14 vs DC 15
    [InlineData(10, 5, 1)]    // 15, meets the DC
    [InlineData(12, 7, 1)]    // 19, just under the first step
    [InlineData(11, 9, 2)]    // 20, first step
    [InlineData(13, 12, 3)]   // 25, second step
    public void Create_ProgressiveCheck_SuccessLevelFromTotal(int natural, int bonus, int level)
    {
        var result = CheckResult.Create(Progressive with { NaturalRoll = natural, EnteredBonus = bonus });

        result.SuccessLevel.ShouldBe(level);
    }

    [Fact]
    [Trait("TestId", "CR-08")]
    public void Create_ProgressiveNaturalTwentyBelowDc_LevelOne()
    {
        var result = CheckResult.Create(Progressive with { NaturalRoll = 20, DcOverride = 30 });

        result.SuccessLevel.ShouldBe(1);
    }

    [Fact]
    [Trait("TestId", "CR-08")]
    public void Create_ProgressiveNaturalOneAboveDc_LevelZero()
    {
        var result = CheckResult.Create(Progressive with { NaturalRoll = 1, EnteredBonus = 30 });

        result.SuccessLevel.ShouldBe(0);
    }

    [Fact]
    [Trait("TestId", "CR-08")]
    public void Create_SuccessFormulaBelowOne_FlooredToOne()
    {
        var definition = TestChecks.Progressive with
        {
            SuccessLevel = FormulaAssertions.ParseOrFail("floor((total - threshold) / 5)"),
        };

        // Total 15 equals the threshold, so the formula gives 0 on a success.
        var result = CheckResult.Create(Progressive with { Definition = definition, EnteredBonus = 5 });

        result.SuccessLevel.ShouldBe(1);
    }

    [Fact]
    [Trait("TestId", "CR-08")]
    public void Create_SuccessFormulaNegative_FlooredToOne()
    {
        var definition = TestChecks.Progressive with { SuccessLevel = FormulaAssertions.ParseOrFail("0 - 1") };

        var result = CheckResult.Create(Progressive with { Definition = definition, EnteredBonus = 5 });

        result.SuccessLevel.ShouldBe(1);
    }

    // ---- CR-09 to CR-12: Risky ---------------------------------------------

    [Fact]
    [Trait("TestId", "CR-09")]
    public void Create_RiskyFailByFive_SuggestsLosingAllSent()
    {
        // 5 + 3 agents + 4 = 12 vs DC 17
        var resolution = CheckResolution.Create(PersistentRisky with { NaturalRoll = 5, AgentsSent = 3, EnteredBonus = 4 });

        resolution.Result.Margin.ShouldBe(-5);
        resolution.RiskyLossSuggested.ShouldBe(3);
    }

    [Fact]
    [Trait("TestId", "CR-10")]
    public void Create_RiskyFailByFour_NoLossSuggested()
    {
        // 5 + 3 agents + 5 = 13 vs DC 17
        var resolution = CheckResolution.Create(PersistentRisky with { NaturalRoll = 5, AgentsSent = 3, EnteredBonus = 5 });

        resolution.Result.IsSuccess.ShouldBeFalse();
        resolution.RiskyLossSuggested.ShouldBeNull();
    }

    [Fact]
    [Trait("TestId", "CR-11")]
    public void Create_RiskyNaturalOne_SuggestsLosingAllSent()
    {
        var resolution = CheckResolution.Create(PersistentRisky with { NaturalRoll = 1, AgentsSent = 3, EnteredBonus = 30 });

        resolution.RiskyLossSuggested.ShouldBe(3);
    }

    [Fact]
    [Trait("TestId", "CR-12")]
    public void Create_RiskyNaturalTwentyFarBelowDc_NoLossSuggested()
    {
        // 20 + 3 agents = 23 vs DC 40
        var resolution = CheckResolution.Create(PersistentRisky with { NaturalRoll = 20, AgentsSent = 3, DcOverride = 40 });

        resolution.RiskyLossSuggested.ShouldBeNull();
    }

    // ---- CR-13 to CR-18: Persistent ----------------------------------------

    [Fact]
    [Trait("TestId", "CR-13")]
    public void Create_PersistentTotalSixteen_NotEstablished()
    {
        var resolution = CheckResolution.Create(PersistentRisky with { EnteredBonus = 5 });   // 10 + 1 agent + 5

        resolution.Result.Total.ShouldBe(16);
        resolution.PersistentEstablished.ShouldBeFalse();
    }

    [Fact]
    [Trait("TestId", "CR-14")]
    public void Create_PersistentTotalSeventeen_Established()
    {
        var resolution = CheckResolution.Create(PersistentRisky with { EnteredBonus = 6 });   // 10 + 1 agent + 6

        resolution.Result.Total.ShouldBe(17);
        resolution.PersistentEstablished.ShouldBeTrue();
    }

    [Fact]
    [Trait("TestId", "CR-15")]
    public void Create_PersistentNaturalOneTotalTwenty_NotEstablished()
    {
        var resolution = CheckResolution.Create(PersistentRisky with { NaturalRoll = 1, EnteredBonus = 18 });

        resolution.Result.Total.ShouldBe(20);
        resolution.PersistentEstablished.ShouldBeFalse();
    }

    [Fact]
    [Trait("TestId", "CR-16")]
    public void Create_DcOverride_UsedAndRecorded()
    {
        // Total 13 would beat the default DC 10, but not the changed DC 14.
        var result = CheckResult.Create(Recover with { EnteredBonus = 3, DcOverride = 14 });

        result.DcUsed.ShouldBe(14);
        result.IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [Trait("TestId", "CR-16")]
    [InlineData(7, false)]    // 10 + 1 agent + 7 = 18 vs DC 20
    [InlineData(9, true)]     // 10 + 1 agent + 9 = 20 vs DC 20
    public void Create_PersistentWithRaisedDc_FollowsDcUsed(int bonus, bool established)
    {
        var resolution = CheckResolution.Create(PersistentRisky with { EnteredBonus = bonus, DcOverride = 20 });

        resolution.PersistentEstablished.ShouldBe(established);
    }

    [Fact]
    [Trait("TestId", "CR-16")]
    public void Create_BooleanDcFormula_Throws()
    {
        var definition = TestChecks.Recover with { Dc = FormulaAssertions.ParseOrFail("missingAgents > 1") };

        Should.Throw<Exception>(() => CheckResult.Create(Recover with { Definition = definition }));
    }

    [Fact]
    [Trait("TestId", "CR-17")]
    public void Create_PersistentZeroAgentsOnSuccess_NotEstablished()
    {
        var resolution = CheckResolution.Create(PersistentRisky with { AgentsSent = 0, EnteredBonus = 10 });

        resolution.Result.IsSuccess.ShouldBeTrue();
        resolution.PersistentEstablished.ShouldBeFalse();
    }

    [Fact]
    [Trait("TestId", "CR-18")]
    public void Create_PersistentNaturalTwentyBelowDc_Established()
    {
        // 20 + 1 agent = 21 vs DC 30
        var resolution = CheckResolution.Create(PersistentRisky with { NaturalRoll = 20, DcOverride = 30 });

        resolution.PersistentEstablished.ShouldBeTrue();
    }

    // ---- CR-20 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "CR-20")]
    [InlineData(17, 3, false)]   // 17 vs DC 18
    [InlineData(18, 3, true)]
    [InlineData(20, 9, true)]    // natural 20 vs DC 24
    public void Create_HighPlaces_DcFromSpellLevelWithDefaultBonus(int natural, int spellLevel, bool success)
    {
        // AgentsSent and EnteredBonus are left unset on purpose: both default to 0.
        var result = CheckResult.Create(HighPlaces(spellLevel) with { NaturalRoll = natural });

        result.DcUsed.ShouldBe(15 + spellLevel);
        result.AgentBonus.ShouldBe(0);
        result.EnteredBonus.ShouldBe(0);
        result.IsSuccess.ShouldBe(success);
    }

    [Fact]
    [Trait("TestId", "CR-20")]
    public void Create_HighPlacesNaturalOne_FailsAboveDc()
    {
        var result = CheckResult.Create(HighPlaces(1) with { NaturalRoll = 1, EnteredBonus = 30 });

        result.IsSuccess.ShouldBeFalse();
    }
}