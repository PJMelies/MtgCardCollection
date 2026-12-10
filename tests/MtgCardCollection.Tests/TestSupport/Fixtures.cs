using System.Text.Json;

namespace MtgCardCollection.Tests.TestSupport;

internal static class Fixtures
{
    public static string Read(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Scryfall", name));

    /// <summary>The raw JSON of <c>data[index]</c> in a Scryfall list fixture.</summary>
    public static string ListItem(string name, int index)
    {
        using var doc = JsonDocument.Parse(Read(name));
        return doc.RootElement.GetProperty("data")[index].GetRawText();
    }
}
