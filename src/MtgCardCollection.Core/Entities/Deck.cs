namespace MtgCardCollection.Core.Entities;

public class Deck
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public AppUser User { get; set; } = default!;

    public required string Name { get; set; }

    public DeckFormat Format { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime UpdatedUtc { get; set; }

    public DateTime LegalityCheckedUtc { get; set; }

    /// <summary>One problem per line as of the last check, or null if the deck was legal.</summary>
    public string? LegalityProblems { get; set; }

    public List<DeckCard> Cards { get; set; } = [];
}
