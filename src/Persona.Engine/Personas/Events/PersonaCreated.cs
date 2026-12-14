namespace Persona.Engine.Personas.Events;

/// <summary>
/// An event used to create a new persona.
/// </summary>
/// <param name="Level">The character's current level.</param>
/// <param name="MentalFacet">The first facet chosen, usually a Mental Facet.</param>
/// <param name="ChosenFacet">The second facet chosen.</param>
/// <param name="Justification">An Optional Justification for the Chosen Facet.</param>
public sealed record PersonaCreated(int Level, Facet MentalFacet, Facet ChosenFacet, string? Justification);
