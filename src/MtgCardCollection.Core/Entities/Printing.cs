namespace MtgCardCollection.Core.Entities;

/// <summary>Local cache of one Scryfall printing.</summary>
public class Printing
{
    public Guid ScryfallId { get; set; }

    /// <summary>Null only for reversible cards, which carry oracle ids on their faces.</summary>
    public Guid? OracleId { get; set; }

    public required string Name { get; set; }

    public required string SetCode { get; set; }

    public required string SetName { get; set; }

    /// <summary>Not numeric: values like "123a" and "1638★" exist.</summary>
    public required string CollectorNumber { get; set; }

    /// <summary>
    /// The last run of digits in <see cref="CollectorNumber"/> ("10a" is 10, "MH2-186" is 186), for sorting in
    /// binder order. Computed by the database; null when there are no digits.
    /// </summary>
    public int? CollectorNumberSort { get; private set; }

    public required string Lang { get; set; }

    public required string Rarity { get; set; }

    public string? TypeLine { get; set; }

    public string? ManaCost { get; set; }

    public List<Finish> Finishes { get; set; } = [];

    /// <summary>Front face for multi-faced cards.</summary>
    public string? ImageSmallUri { get; set; }

    /// <summary>Front face for multi-faced cards.</summary>
    public string? ImageNormalUri { get; set; }

    public required string ScryfallUri { get; set; }

    /// <summary>The full Scryfall card object, for fields we don't map yet (e.g. prices).</summary>
    public required string RawJson { get; set; }

    public DateTime SyncedUtc { get; set; }
}
