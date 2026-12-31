using System.Text.Json;

namespace MtgCardCollection.Infrastructure.Scryfall;

// Shapes follow https://scryfall.com/docs/api (cards, lists, catalogs, errors). Only the fields we use are
// declared; everything else is ignored on read and kept verbatim in Printing.RawJson.

/// <summary>A List object. Card JSON is kept raw so each card's original text can be stored.</summary>
internal sealed record ScryfallListDto(
    List<JsonElement> Data,
    bool HasMore,
    string? NextPage,
    int? TotalCards,
    List<string>? Warnings);

internal sealed record ScryfallCollectionDto(List<ScryfallCardDto> Data, List<ScryfallIdentifierDto>? NotFound);

internal sealed record ScryfallCollectionRequestDto(IReadOnlyList<ScryfallIdentifierDto> Identifiers);

internal sealed record ScryfallIdentifierDto(string Name);

internal sealed record ScryfallCatalogDto(int TotalValues, List<string> Data);

internal sealed record ScryfallErrorDto(int Status, string Code, string Details, string? Type, List<string>? Warnings);

internal sealed record ScryfallCardDto(
    Guid Id,
    Guid? OracleId,
    string Name,
    string Lang,
    string Layout,
    string Set,
    string SetName,
    string CollectorNumber,
    string Rarity,
    string? TypeLine,
    string? ManaCost,
    List<string>? Finishes,
    ScryfallImageUrisDto? ImageUris,
    List<ScryfallCardFaceDto>? CardFaces,
    string ScryfallUri,
    string? OracleText = null,
    Dictionary<string, string>? Legalities = null);

internal sealed record ScryfallCardFaceDto(
    string Name,
    string? ManaCost,
    string? TypeLine,
    Guid? OracleId,
    ScryfallImageUrisDto? ImageUris,
    string? OracleText = null);

internal sealed record ScryfallImageUrisDto(string? Small, string? Normal, string? Large, string? Png, string? ArtCrop, string? BorderCrop);

internal static class ScryfallJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };
}
