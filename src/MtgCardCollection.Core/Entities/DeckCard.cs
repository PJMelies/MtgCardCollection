namespace MtgCardCollection.Core.Entities;

/// <summary>How many of one card a section of a deck holds.</summary>
public class DeckCard
{
    public int Id { get; set; }

    public int DeckId { get; set; }

    public Guid OracleId { get; set; }

    public Card Card { get; set; } = default!;

    public DeckSection Section { get; set; }

    public int Quantity { get; set; }

    /// <summary>Not used yet: any printing will do.</summary>
    public Guid? PreferredScryfallId { get; set; }

    public Printing? PreferredPrinting { get; set; }
}
