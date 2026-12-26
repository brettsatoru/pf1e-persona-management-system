using Persona.Engine.Formulas;

namespace Persona.Engine.Checks;

/// <summary>
/// Rules for one kind of check (Operation Check, and later Persona Development), from the rule set.
/// </summary>
/// <param name="NaturalOneAutoFails">A natural 1 always fails.</param>
/// <param name="NaturalTwentyAutoSucceeds">A natural 20 always succeeds.</param>
/// <param name="AgentBonus">The bonus from agents; receives <c>committedAgents</c>. As written: <c>committedAgents</c>.</param>
/// <param name="RiskyFailBy">A Risky check that fails by this much or more suggests losing all agents sent. As written: 5.</param>
public sealed record CheckRules(
    bool NaturalOneAutoFails,
    bool NaturalTwentyAutoSucceeds,
    Formula AgentBonus,
    int RiskyFailBy);