namespace MtgCardCollection.Core.Entities;

public class CollectionEntry
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid ScryfallId { get; set; }

    public Printing Printing { get; set; } = null!;

    public Finish Finish { get; set; }

    public Condition Condition { get; set; } = Condition.NM;

    /// <summary>Scryfall <c>lang</c> code of the copy I own; may differ from the referenced printing's language.</summary>
    public string Language { get; set; } = "en";

    public int Quantity { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime UpdatedUtc { get; set; }
}
