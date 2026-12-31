namespace MtgCardCollection.Core.Entities;

/// <summary>A card as a game object, cached from Scryfall and keyed by its oracle id.</summary>
public class Card
{
    public Guid OracleId { get; set; }

    /// <summary>The full name, e.g. "Fire // Ice".</summary>
    public required string Name { get; set; }

    /// <summary>The first face's name, which is what Scryfall looks cards up by.</summary>
    public required string FrontName { get; set; }

    public string? TypeLine { get; set; }

    public string? ManaCost { get; set; }

    /// <summary>All faces.</summary>
    public string? OracleText { get; set; }

    public Legality VintageLegality { get; set; }

    public Legality LegacyLegality { get; set; }

    public Legality PremodernLegality { get; set; }

    public DateTime SyncedUtc { get; set; }

    public Legality LegalityIn(DeckFormat format) => format switch
    {
        DeckFormat.Vintage => VintageLegality,
        DeckFormat.Legacy => LegacyLegality,
        DeckFormat.Premodern => PremodernLegality,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };
}
