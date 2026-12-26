using Persona.Engine.Checks;
using Persona.Engine.Formulas;

namespace Persona.Engine.Tests.Support;

internal static class TestChecks
{
    private static Formula F(string text) => FormulaAssertions.ParseOrFail(text);
    private static readonly IReadOnlyDictionary<string, Formula> NoEffects = new Dictionary<string, Formula>();

    public static CheckRules OperationRules { get; } = new(
        NaturalOneAutoFails: true, NaturalTwentyAutoSucceeds: true,
        AgentBonus: F("committedAgents"), RiskyFailBy: 5);

    // DC 10; restores agents scaled by margin, capped at missing.
    public static CheckDefinition Recover { get; } = new(
        Dc: F("10"), SuccessLevel: F("1"), Risky: false, Persistent: false,
        SuccessEffects: new Dictionary<string, Formula>
        { ["restoreAgents"] = F("min(2 + max(0, floor(margin / 5)), missingAgents)") },
        FailureEffects: new Dictionary<string, Formula>
        { ["restoreAgents"] = F("min(1, missingAgents)") });

    public static CheckDefinition PersistentRisky { get; } =
        new(F("17"), F("1"), Risky: true, Persistent: true, NoEffects, NoEffects);

    public static CheckDefinition Progressive { get; } =
        new(F("15"), F("1 + floor((total - threshold) / 5)"), Risky: false, Persistent: false, NoEffects, NoEffects);

    public static CheckDefinition HighPlaces { get; } =
        new(F("15 + spellLevel"), F("1"), Risky: false, Persistent: false, NoEffects, NoEffects);
}
