using System.Text.RegularExpressions;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Decks;

/// <param name="LineNumber">1-based, for error messages.</param>
public sealed record DeckListLine(int LineNumber, int Quantity, string Name, DeckSection Section);

/// <param name="Problems">Lines that couldn't be read.</param>
public sealed record DeckList(IReadOnlyList<DeckListLine> Lines, IReadOnlyList<string> Problems)
{
    public int CountOf(DeckSection section) => Lines.Where(l => l.Section == section).Sum(l => l.Quantity);
}

/// <summary>
/// Reads an MTGO text deck: "4 Lightning Bolt" lines. The sideboard starts at a "SIDEBOARD" or "SB" line (any case,
/// colon optional) or at a blank line after the main deck. "SB: 4 Name" puts that one card in the sideboard.
/// </summary>
public static partial class DeckListParser
{
    public static DeckList Parse(string text)
    {
        var lines = new List<DeckListLine>();
        var problems = new List<string>();
        var section = DeckSection.Main;
        var number = 0;

        foreach (var raw in text.TrimStart('\uFEFF').Split('\n'))
        {
            number++;
            var line = raw.Trim();
            if (line.Length == 0)
            {
                if (lines.Count > 0)
                {
                    section = DeckSection.Sideboard;
                }

                continue;
            }

            if (SideboardHeader().IsMatch(line))
            {
                section = DeckSection.Sideboard;
                continue;
            }

            var match = CardLine().Match(line);
            if (match.Success && int.Parse(match.Groups["quantity"].ValueSpan) is > 0 and var quantity)
            {
                var target = match.Groups["sideboard"].Success ? DeckSection.Sideboard : section;
                lines.Add(new DeckListLine(number, quantity, match.Groups["name"].Value, target));
            }
            else
            {
                problems.Add($"Line {number}: can't read \"{line}\".");
            }
        }

        return new DeckList(lines, problems);
    }

    [GeneratedRegex("^(sideboard|sb) *:?$", RegexOptions.IgnoreCase)]
    private static partial Regex SideboardHeader();

    [GeneratedRegex(@"^(?<sideboard>sb *:? *)?(?<quantity>[0-9]{1,3})\s+(?<name>\S.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex CardLine();
}
