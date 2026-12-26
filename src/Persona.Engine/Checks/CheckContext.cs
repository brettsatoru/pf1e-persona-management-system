namespace Persona.Engine.Checks;

/// <summary>
/// Who entered the roll. Visibility is decided elsewhere; this is recorded for the history.
/// </summary>
public enum RolledBy { Player, Gm }

public sealed record CheckContext
{
    private static readonly IReadOnlyDictionary<string, decimal> EmptyVariables =
        new Dictionary<string, decimal>();

    public required CheckDefinition Definition { get; init; }
    public required CheckRules Rules { get; init; }
    public required int NaturalRoll { get; init; }

    public RolledBy RolledBy { get; init; } = RolledBy.Player;
    public int AgentsSent { get; init; }
    public int EnteredBonus { get; init; }
    public int? DcOverride { get; init; }
    public bool IsSecret { get; init; }
    public IReadOnlyDictionary<string, decimal> Variables { get; init; } = EmptyVariables;

    public IReadOnlyDictionary<string, decimal> ContextVariables()
    {
        var finalVars = new Dictionary<string, decimal>(Variables);

        finalVars["naturalRoll"] = NaturalRoll;
        finalVars["committedAgents"] = AgentsSent;
        finalVars["enteredBonus"] = EnteredBonus;
        if (DcOverride != null)
        {
            finalVars["dcOverride"] = DcOverride.Value;
        }

        return finalVars;
    }
}
