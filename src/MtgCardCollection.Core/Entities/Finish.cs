namespace MtgCardCollection.Core.Entities;

/// <summary>Physical finish of a card. Maps to Scryfall's <c>finishes</c> values (nonfoil, foil, etched).</summary>
public enum Finish
{
    Nonfoil,
    Foil,
    Etched,
}
