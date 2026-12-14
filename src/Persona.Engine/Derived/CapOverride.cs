namespace Persona.Engine.Derived;

// A Violation Override
public sealed record CapOverride(CapViolation Violation, string Note)
{
    public CapViolation Violation { get; } = Violation ?? throw new ArgumentNullException(nameof(Violation));

    public string Note { get; } = !string.IsNullOrWhiteSpace(Note) ? Note :
        throw new ArgumentException("An override requires a note.", nameof(Note));

    public static CapOverrideResult Create(CapViolation violation, string note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return new CapOverrideResult(null, "An override requires a note.");
        }
        if (violation is null)
        {
            return new CapOverrideResult(null, "An override requires a violation.");
        }
        return new CapOverrideResult(new CapOverride(violation, note), null);
    }
}

public sealed record CapOverrideResult(CapOverride? Override, string? Error)
{
    public bool IsSuccess => Override is not null;
}