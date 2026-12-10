namespace MtgCardCollection.Core.Scryfall;

/// <summary>Scryfall returned an error, was unreachable, or is rate-limiting us.</summary>
public sealed class ScryfallException(string message, int? statusCode = null, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int? StatusCode { get; } = statusCode;
}
