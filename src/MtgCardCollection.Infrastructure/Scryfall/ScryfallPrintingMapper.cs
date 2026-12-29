using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Scryfall;

internal static class ScryfallPrintingMapper
{
    private const string FaceSeparator = " // ";

    public static Printing ToPrinting(ScryfallCardDto dto, string rawJson, DateTime syncedUtc)
    {
        var faces = dto.CardFaces ?? [];
        var front = faces.FirstOrDefault();

        // Multi-faced cards (transform, MDFC, reversible...) may omit top-level images, mana cost, type line and
        // oracle id; those then live on card_faces[].
        var images = dto.ImageUris ?? front?.ImageUris;

        return new Printing
        {
            ScryfallId = dto.Id,
            OracleId = dto.OracleId ?? front?.OracleId,
            Name = dto.Name,
            SetCode = dto.Set,
            SetName = dto.SetName,
            CollectorNumber = dto.CollectorNumber,
            Lang = dto.Lang,
            Rarity = dto.Rarity,
            TypeLine = dto.TypeLine ?? JoinFaces(faces.Select(f => f.TypeLine)),
            ManaCost = dto.ManaCost ?? JoinFaces(faces.Select(f => f.ManaCost)),
            Finishes = ParseFinishes(dto.Finishes),
            ImageSmallUri = images?.Small,
            ImageNormalUri = images?.Normal,
            ScryfallUri = dto.ScryfallUri,
            RawJson = rawJson,
            SyncedUtc = syncedUtc,
        };
    }

    internal static List<Finish> ParseFinishes(IEnumerable<string>? finishes) =>
        [.. (finishes ?? []).Select(ParseFinish).OfType<Finish>().Distinct()];

    private static Finish? ParseFinish(string value) => value switch
    {
        "nonfoil" => Finish.Nonfoil,
        "foil" => Finish.Foil,
        "etched" => Finish.Etched,
        _ => null,
    };

    private static string? JoinFaces(IEnumerable<string?> values)
    {
        var parts = values.Where(v => !string.IsNullOrEmpty(v)).ToList();
        return parts.Count == 0 ? null : string.Join(FaceSeparator, parts);
    }
}
