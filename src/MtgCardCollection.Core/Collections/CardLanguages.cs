namespace MtgCardCollection.Core.Collections;

/// <summary>Scryfall language codes (https://scryfall.com/docs/api/languages).</summary>
public static class CardLanguages
{
    private static readonly Dictionary<string, string> Names = new()
    {
        ["en"] = "English",
        ["es"] = "Spanish",
        ["fr"] = "French",
        ["de"] = "German",
        ["it"] = "Italian",
        ["pt"] = "Portuguese",
        ["ja"] = "Japanese",
        ["ko"] = "Korean",
        ["ru"] = "Russian",
        ["zhs"] = "Simplified Chinese",
        ["zht"] = "Traditional Chinese",
        ["he"] = "Hebrew",
        ["la"] = "Latin",
        ["grc"] = "Ancient Greek",
        ["ar"] = "Arabic",
        ["sa"] = "Sanskrit",
        ["ph"] = "Phyrexian",
        ["qya"] = "Quenya",
        ["dw"] = "Dwarvish",
        ["tlh"] = "Klingon",
    };

    /// <summary>The languages cards are regularly printed in.</summary>
    public static IReadOnlyList<string> Common { get; } =
        ["en", "es", "fr", "de", "it", "pt", "ja", "ko", "ru", "zhs", "zht"];

    /// <summary>The languages a copy can have: the common ones, plus the printing's own if it's a rarer one.</summary>
    public static IReadOnlyList<string> For(string printingLanguage) =>
        Common.Contains(printingLanguage) ? Common : [.. Common, printingLanguage];

    /// <summary>English name of the language, or the code itself if it's unknown.</summary>
    public static string NameOf(string code) => Names.GetValueOrDefault(code, code);
}
