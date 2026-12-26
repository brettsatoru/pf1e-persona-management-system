using Persona.Engine.Formulas;

namespace Persona.Engine.Checks;

/// <summary>
/// One check an operation or ability defines, from the pack.
/// </summary>
/// <param name="Dc">The DC formula, e.g. <c>10</c> or <c>15 + spellLevel</c>. Receives the context's variables.</param>
/// <param name="SuccessLevel">The success level on a success. Receives <c>total</c>, <c>threshold</c> (the DC used), and <c>margin</c>.
/// Usually <c>1</c>; progressive checks use e.g. <c>1 + floor((total - threshold) / 5)</c>. Floored at 1.</param>
/// <param name="Risky">A bad failure suggests losing all agents sent.</param>
/// <param name="Persistent">A success with at least 1 agent establishes a persistent operation.</param>
/// <param name="SuccessEffects">Named effect formulas evaluated on a success, e.g. <c>restoreAgents</c>.</param>
/// <param name="FailureEffects">Named effect formulas evaluated on a failure.</param>
public sealed record CheckDefinition(
    Formula Dc,
    Formula SuccessLevel,
    bool Risky,
    bool Persistent,
    IReadOnlyDictionary<string, Formula> SuccessEffects,
    IReadOnlyDictionary<string, Formula> FailureEffects);
