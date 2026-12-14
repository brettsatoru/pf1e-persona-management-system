using Shouldly;

using Persona.Engine.Derived;
using Persona.Engine.Personas;
using Persona.Engine.Rules;
using Persona.Engine.Tests.Support;
using Persona.Engine.Personas.Events;

namespace Persona.Engine.Tests.StartingRanks;

public class StartingRankTests
{
    private static readonly RuleParameters Rules = TestRuleSets.AsWritten;

    private static PersonaState Create(Facet mental, Facet chosen, int level = 1, string? note = "Saved the Princess") =>
        PersonaState.Create(new PersonaCreated(level, mental, chosen, note));

    // ---- ST-01 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "ST-01")]
    [InlineData(Facet.Genius)]
    [InlineData(Facet.Sagacity)]
    [InlineData(Facet.Charm)]
    public void Create_MentalFacet_GetsOneRank(Facet mental)
    {
        var state = Create(mental, chosen: Facet.Heroism);

        state.Ranks[mental].ShouldBe(1);
    }

    [Fact]
    [Trait("TestId", "ST-01")]
    public void Create_NonMentalFacetInMentalSlot_IsAccepted()
    {
        // The engine does not check the mental slot; "mental" is a client-side label.
        var state = Create(mental: Facet.Subterfuge, chosen: Facet.Heroism);

        state.Ranks[Facet.Subterfuge].ShouldBe(1);
    }

    // ---- ST-02 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "ST-02")]
    [InlineData(Facet.Heroism)]
    [InlineData(Facet.Subterfuge)]
    [InlineData(Facet.Sacrifice)]
    [InlineData(Facet.Sagacity)]
    [InlineData(Facet.Charm)]
    public void Create_ChosenFacet_GetsOneRank(Facet chosen)
    {
        var state = Create(mental: Facet.Genius, chosen);

        state.Ranks[chosen].ShouldBe(1);
        state.Ranks.Total.ShouldBe(2);
    }

    // ---- ST-03 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "ST-03")]
    public void Create_NewPersona_HasFourAgentsAllAvailable()
    {
        var state = Create(Facet.Genius, Facet.Heroism);

        PersonaDerivations.MaximumAgents(state, Rules).ShouldBe(4);
        PersonaDerivations.Available(state, Rules).ShouldBe(4);
        state.Committed.ShouldBe(0);
        state.Missing.ShouldBe(0);
    }

    // ---- ST-04 -------------------------------------------------------------

    [Theory]
    [Trait("TestId", "ST-04")]
    [InlineData("Saved the Princess")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_AnyJustification_StoredUnvalidated(string? note)
    {
        var state = Create(Facet.Genius, Facet.Heroism, note: note);

        state.Justification.ShouldBe(note);
    }

    // ---- ST-06 -------------------------------------------------------------

    [Fact]
    [Trait("TestId", "ST-06")]
    public void Create_SameFacetTwice_GivesRankTwo()
    {
        var state = Create(Facet.Charm, Facet.Charm, level: 2);

        state.Ranks[Facet.Charm].ShouldBe(2);
        state.Ranks.Total.ShouldBe(2);
        PersonaDerivations.CheckCaps(state, Rules, []).ShouldBeEmpty();
    }

    [Fact]
    [Trait("TestId", "ST-06")]
    public void Create_SameFacetTwiceAtLevelOne_ReportedNotRejected()
    {
        var state = Create(Facet.Charm, Facet.Charm, level: 1);

        state.Ranks[Facet.Charm].ShouldBe(2);
        PersonaDerivations.CheckCaps(state, Rules, [])
            .ShouldBe([new FacetRankAboveCap(Facet.Charm, Rank: 2, Cap: 1, Level: 1)]);
    }
}
