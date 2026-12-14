using Persona.Engine.Personas.Events;

namespace Persona.Engine.Personas;

// At the moment this is a basic shell needed by the DV test suite.
// Will be filled in later.


/// <summary>
/// A snapshot of a persona's state at one point in time.
/// </summary>
public sealed record PersonaState
{
    public int Level { get; }
    public FacetRanks Ranks { get; }
    public int Missing { get; }
    public IReadOnlyList<ActiveOperation> Operations { get; }
    public string? Justification { get; private init; }

    public PersonaState(int level, FacetRanks ranks, int missing,
        IReadOnlyList<ActiveOperation> operations)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(missing);
        ArgumentNullException.ThrowIfNull(ranks);
        ArgumentNullException.ThrowIfNull(operations);

        Level = level;
        Ranks = ranks;
        Missing = missing;
        Operations = operations;
    }

    // Facts about the state alone; no rule-set needed.
    public int Committed => Operations.Sum(o => o.AgentsCommitted);

    /// <summary>
    /// Creates a new PersonaState from a PersonaCreated record.  This allows Justification to be populated.
    /// </summary>
    /// <param name="e">The PersonaCreated event</param>
    /// <returns>A fresh PersonaState</returns>
    /// <exception cref="ArgumentNullException">Throws if PersonaCreated event is null</exception>
    public static PersonaState Create(PersonaCreated e)
    {
        ArgumentNullException.ThrowIfNull(e);

        FacetRanks startingRanks = FacetRanks.Empty;

        // The engine won't ever enforce what this facet actually is, it is usually a Mental Facet.
        startingRanks = startingRanks.With(e.MentalFacet, 1);
        startingRanks = startingRanks.With(e.ChosenFacet, startingRanks[e.ChosenFacet] + 1);

        var personaState = new PersonaState(e.Level, startingRanks, 0, [])
        {
            Justification = e.Justification
        };

        return personaState;
    }
}
