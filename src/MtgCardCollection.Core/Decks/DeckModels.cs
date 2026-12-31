using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Decks;

public sealed record DeckSummary(
    int Id, string Name, DeckFormat Format, int MainCount, int SideboardCount, bool IsLegal, DateTime LegalityCheckedUtc);

public sealed record DeckCardRow(string Name, string? ManaCost, string? TypeLine, DeckSection Section, int Quantity);

/// <param name="Problems">What was wrong at the last legality check; empty if the deck was legal.</param>
public sealed record DeckDetail(DeckSummary Summary, IReadOnlyList<string> Problems, IReadOnlyList<DeckCardRow> Cards);

/// <param name="DeckId">Null if the deck was rejected.</param>
public sealed record UploadResult(int? DeckId, IReadOnlyList<string> Problems);

/// <summary>A deck change that can't be made. The message is suitable for showing to the user.</summary>
public sealed class DeckException(string message) : Exception(message);
