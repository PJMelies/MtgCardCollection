using System.Security.Claims;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Tests.TestSupport;
using MtgCardCollection.Web.Auth;
using MtgCardCollection.Web.Components.Pages;
using DecksPage = MtgCardCollection.Web.Components.Pages.Decks;

namespace MtgCardCollection.Tests.Components;

public sealed class DeckPageTests : BunitContext
{
    private static readonly DateTime Checked = new(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);

    private readonly FakeDeckService _decks = new();

    public DeckPageTests()
    {
        Services.AddSingleton<IDeckService>(_decks);
        this.AddAuthorization().SetAuthorized("Me").SetClaims(new Claim(AppClaimTypes.UserId, "7"));
    }

    [Fact]
    public void Lists_decks_by_format_and_flags_illegal_ones()
    {
        _decks.Decks.AddRange(
        [
            Summary(1, "Burn", DeckFormat.Premodern),
            Summary(2, "Stax", DeckFormat.Vintage, isLegal: false),
        ]);

        var page = Render<DecksPage>();

        Assert.Equal(["Vintage", "Premodern"], page.FindAll("h2").Select(h => h.TextContent));
        Assert.Equal("Not legal (checked 2026-12-30)", page.Find(".badge").TextContent);
        Assert.Equal("decks/2", page.Find("li a").GetAttribute("href"));
    }

    [Fact]
    public void Uploads_the_chosen_file()
    {
        var page = Render<DecksPage>();

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("4 Plains", "deck.txt"));
        page.Find("#deck-format").Change("Legacy");
        page.Find("#deck-name").Change("Burn");
        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.Contains("Added Burn.", page.Markup));
        Assert.Equal(["upload Burn Legacy 4 Plains, user 7"], _decks.Changes);
    }

    [Fact]
    public void Shows_every_reason_a_deck_was_rejected()
    {
        _decks.UploadResult = new UploadResult(null, ["First.", "Second."]);
        var page = Render<DecksPage>();

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("4 Plains", "deck.txt"));
        page.Find("#deck-format").Change("Legacy");
        page.Find("form").Submit();

        page.WaitForAssertion(() =>
            Assert.Equal(["First.", "Second."], page.FindAll(".alert-warning li").Select(l => l.TextContent)));
    }

    [Theory]
    [InlineData(null, "Choose a deck file.")]
    [InlineData("deck.dek", "Choose a .txt file no larger than 64 KB.")]
    [InlineData("deck.txt", "Choose a format.")]
    public void Does_not_upload_an_incomplete_form(string? fileName, string message)
    {
        var page = Render<DecksPage>();
        if (fileName is not null)
        {
            page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("4 Plains", fileName));
        }

        page.Find("form").Submit();

        Assert.Equal(message, page.Find(".alert-warning li").TextContent);
        Assert.Empty(_decks.Changes);
    }

    [Fact]
    public void Deck_view_groups_by_type_then_sideboard()
    {
        _decks.Detail = Detail(
            Row("Urza's Saga", "Enchantment Land — Urza's Saga"),
            Row("Sea Gate Restoration", "Sorcery // Land"),
            Row("Dryad Arbor", "Land Creature — Forest Dryad"),
            Row("Golem", "Artifact Creature — Golem"),
            Row("Abeyance", "Instant", DeckSection.Sideboard));

        var page = Render<DeckView>(p => p.Add(d => d.Id, 1));

        Assert.Equal(
            ["Creatures (4)", "Spells (4)", "Lands (8)", "Sideboard (4)"],
            page.FindAll("h2").Select(h => h.TextContent));
    }

    [Fact]
    public void Delete_asks_first()
    {
        _decks.Detail = Detail();
        var page = Render<DeckView>(p => p.Add(d => d.Id, 1));

        Click(page, "Delete");
        Assert.Empty(_decks.Changes);
        Click(page, "Yes");

        Assert.Equal(["delete 1, user 7"], _decks.Changes);
    }

    [Fact]
    public void Checks_legality_and_renames()
    {
        _decks.Detail = Detail();
        var page = Render<DeckView>(p => p.Add(d => d.Id, 1));

        Click(page, "Check legality");
        Click(page, "Rename");
        page.Find("input.name").Change("Stax");
        Click(page, "Save");

        Assert.Equal(["check 1, user 7", "rename 1 Stax, user 7"], _decks.Changes);
    }

    [Fact]
    public void Says_when_a_deck_is_missing()
    {
        var page = Render<DeckView>(p => p.Add(d => d.Id, 99));

        Assert.Contains("That deck doesn't exist.", page.Markup);
    }

    private static void Click(IRenderedComponent<DeckView> page, string text) =>
        page.FindAll("button").Single(b => b.TextContent.Trim() == text).Click();

    private static DeckSummary Summary(int id, string name, DeckFormat format, bool isLegal = true) =>
        new(id, name, format, 60, 15, isLegal, Checked);

    private static DeckDetail Detail(params DeckCardRow[] cards) => new(Summary(1, "Burn", DeckFormat.Legacy), [], cards);

    private static DeckCardRow Row(string name, string typeLine, DeckSection section = DeckSection.Main) =>
        new(name, null, typeLine, section, 4);
}
