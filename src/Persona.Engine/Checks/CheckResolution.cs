using static Persona.Engine.Formulas.Syntax.FormulaValue;

namespace Persona.Engine.Checks;

/// <summary>
/// The outcome of resolving a check. Suggestions only; nothing here changes persona state.
/// </summary>
/// <param name="Result">The check record.</param>
/// <param name="Effects">Evaluated effect values for the success or failure branch, by name.</param>
/// <param name="RiskyLossSuggested">Agents to pre-fill in the Risky loss prompt (all agents sent); null when no loss is suggested.</param>
/// <param name="PersistentEstablished">The check established a persistent operation. The one-per-character limit is checked when applied.</param>
public sealed record CheckResolution(
    CheckResult Result,
    IReadOnlyDictionary<string, decimal> Effects,
    int? RiskyLossSuggested,
    bool PersistentEstablished)
{
    public static CheckResolution Create(CheckContext context)
    {
        var result = CheckResult.Create(context);

        // Determine how many agents get lost, if any.
        int? riskyLoss = null;
        if (context.Definition.Risky && 
            ((!result.IsSuccess && result.Total <= result.DcUsed - context.Rules.RiskyFailBy)
            || (result.NaturalRoll == 1 && context.Rules.NaturalOneAutoFails)))
        {
            riskyLoss = context.AgentsSent;
        }

        var fullVariables = new Dictionary<string, decimal>(context.Variables);
        foreach (var (name, value) in result.GetCheckVariables())
        {
            fullVariables[name] = value;
        }
        fullVariables["committedAgents"] = context.AgentsSent;

        var effects = new Dictionary<string, decimal>();
        if (result.IsSuccess)
        {
            foreach (var sEffect in context.Definition.SuccessEffects)
            {
                var effectValue = sEffect.Value.Evaluate(fullVariables);
                if (!string.IsNullOrWhiteSpace(effectValue.Error))
                {
                    throw new ArgumentException(effectValue.Error);
                }
                if (effectValue.Value is Number effectValueNumber)
                {
                    effects.Add(sEffect.Key, (int)effectValueNumber.Value);
                }
                else
                {
                    throw new InvalidOperationException($"Effect [{sEffect.Key}] value should be a number not a boolean.");
                }
            }
        }
        else
        {
            foreach (var fEffect in context.Definition.FailureEffects)
            {
                var effectValue = fEffect.Value.Evaluate(fullVariables);
                if (!string.IsNullOrWhiteSpace(effectValue.Error))
                {
                    throw new ArgumentException(effectValue.Error);
                }
                if (effectValue.Value is Number effectValueNumber)
                {
                    effects.Add(fEffect.Key, (int)effectValueNumber.Value);
                }
                else
                {
                    throw new InvalidOperationException($"Effect [{fEffect.Key}] value should be a number not a boolean.");
                }
            }
        }

        return new CheckResolution(result, effects.AsReadOnly(), riskyLoss,
            // Persistence Established
            context.Definition.Persistent && result.IsSuccess && context.AgentsSent > 0);
    }
}
