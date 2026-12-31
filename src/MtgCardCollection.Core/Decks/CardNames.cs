using System.Text.RegularExpressions;

namespace MtgCardCollection.Core.Decks;

public static partial class CardNames
{
    /// <summary>
    /// The first face of "Fire // Ice" or "Fire/Ice". A "//" with no spaces is part of the name ("SP//dr").
    /// </summary>
    public static string FrontFace(string name) => FaceSeparator().Split(name, 2)[0].Trim();

    [GeneratedRegex(@"\s+//\s+|(?<!/)/(?!/)")]
    private static partial Regex FaceSeparator();
}
