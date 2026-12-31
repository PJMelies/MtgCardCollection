using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Scryfall;

internal static class ScryfallCardMapper
{
    public static Card ToCard(ScryfallCardDto dto, DateTime syncedUtc)
    {
        var faces = dto.CardFaces ?? [];
        var front = faces.FirstOrDefault();

        // A reversible card is one card printed on both sides, named "X // X".
        var reversible = dto.Layout == "reversible_card" && front is not null;
        var name = reversible ? front!.Name : dto.Name;

        return new Card
        {
            OracleId = dto.OracleId ?? front?.OracleId
                ?? throw new Core.Scryfall.ScryfallException($"Scryfall returned no oracle id for {dto.Name}."),
            Name = name,
            FrontName = CardNames.FrontFace(name),
            TypeLine = dto.TypeLine ?? Join(faces.Select(f => f.TypeLine), " // "),
            ManaCost = dto.ManaCost ?? (reversible ? front!.ManaCost : Join(faces.Select(f => f.ManaCost), " // ")),
            OracleText = dto.OracleText ?? Join(faces.Select(f => f.OracleText), "\n"),
            VintageLegality = LegalityOf(dto, "vintage"),
            LegacyLegality = LegalityOf(dto, "legacy"),
            PremodernLegality = LegalityOf(dto, "premodern"),
            SyncedUtc = syncedUtc,
        };
    }

    private static Legality LegalityOf(ScryfallCardDto dto, string format) =>
        dto.Legalities?.GetValueOrDefault(format) switch
        {
            "legal" => Legality.Legal,
            "restricted" => Legality.Restricted,
            "banned" => Legality.Banned,
            _ => Legality.NotLegal,
        };

    private static string? Join(IEnumerable<string?> values, string separator)
    {
        var parts = values.Where(v => !string.IsNullOrEmpty(v)).ToList();
        return parts.Count == 0 ? null : string.Join(separator, parts);
    }
}
