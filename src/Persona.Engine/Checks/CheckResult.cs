using static Persona.Engine.Formulas.Syntax.FormulaValue;

namespace Persona.Engine.Checks;

/// <summary>
/// The true record of a resolved check. Player views are derived from it elsewhere.
/// </summary>
public sealed record CheckResult(
    RolledBy RolledBy,
    int NaturalRoll,
    int AgentBonus,
    int EnteredBonus,
    int DcUsed,
    bool IsSecret,
    int SuccessLevel)
{
    public int Total => NaturalRoll + Bonus;
    public int Bonus => AgentBonus + EnteredBonus;
    public bool IsSuccess => SuccessLevel > 0;
    public int Margin => Total - DcUsed;

    public static CheckResult Create(CheckContext context)
    {
        // First, get DC
        var dcUsed = 0;
        if (context.DcOverride != null)
        {
            dcUsed = context.DcOverride.Value;
        }
        else
        {
            var dcEval = context.Definition.Dc.Evaluate(context.ContextVariables());
            if (!string.IsNullOrWhiteSpace(dcEval.Error))
            {
                throw new ArgumentException(dcEval.Error);
            }

            if (dcEval.Value is Number dcNumber)
            {
                dcUsed = (int)dcNumber.Value;
            }
            else
            {
                throw new InvalidOperationException("DC should evaluate to a number, not a boolean");
            }
        }

        var agentBonus = 0;
        var agentBonusEval = context.Rules.AgentBonus.Evaluate(context.ContextVariables());
        if (!string.IsNullOrWhiteSpace(agentBonusEval.Error))
        {
            throw new ArgumentException(agentBonusEval.Error);
        }
        if (agentBonusEval.Value is Number agentBonusNumber)
        {
            agentBonus = (int)agentBonusNumber.Value;
        }
        else
        {
            throw new InvalidOperationException("Agent Bonus should evaluate to a number, not a boolean");
        }

        var total = context.NaturalRoll + agentBonus + context.EnteredBonus;
        var margin = total - dcUsed;

        var successLevel = 0;
        if (total >= dcUsed || (context.Rules.NaturalTwentyAutoSucceeds && context.NaturalRoll == 20))
        {
            var successEval = context.Definition.SuccessLevel.Evaluate(new Dictionary<string, decimal>
            {
                {"total", total }, { "threshold", dcUsed }, {"margin", margin }
            });
            if (!string.IsNullOrWhiteSpace(successEval.Error))
            {
                throw new ArgumentException(successEval.Error);
            }

            if (successEval.Value is Number successNumber)
            {
                successLevel = (int)successNumber.Value;
            }
            else
            {
                throw new InvalidOperationException("Success level should evaluate to a number, not a boolean");
            }
        }

        if (successLevel <= 0 && total >= dcUsed)
        {
            successLevel = 1;
        }
        
        if (context.Rules.NaturalOneAutoFails && context.NaturalRoll == 1)
        {
            successLevel = 0;
        }
        
        if (context.Rules.NaturalTwentyAutoSucceeds && context.NaturalRoll == 20 && successLevel < 1)
        {
            successLevel = 1;
        }

        return new CheckResult(context.RolledBy,
            context.NaturalRoll, agentBonus, context.EnteredBonus, dcUsed,
            context.IsSecret, successLevel);
    }

    public IReadOnlyDictionary<string, decimal> GetCheckVariables()
    {
        return new Dictionary<string, decimal>
        {
            { "total", Total },
            { "margin", Margin },
            { "successLevel", SuccessLevel },
            { "threshold", DcUsed }
        }.AsReadOnly();
    }
}
