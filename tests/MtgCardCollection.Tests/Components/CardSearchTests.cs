using System.Security.Claims;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using MtgCardCollection.Core.Collections;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;
using MtgCardCollection.Tests.TestSupport;
using MtgCardCollection.Web.Auth;
using MtgCardCollection.Web.Components;

namespace MtgCardCollection.Tests.Components;

public sealed class CardSearchTests : BunitContext
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3); // covers the typing delay

    private readonly FakeCollectionService _collections = new();
    private readonly FakeScryfallClient _scryfall = new();
    private int _addedEvents;

    public CardSearchTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ICollectionService>(_collections);
        Services.AddSingleton<IScryfallClient>(_scryfall);
        this.AddAuthorization().SetAuthorized("Me").SetClaims(new Claim(AppClaimTypes.UserId, "7"));

        _scryfall.Names.AddRange(["Opt", "Optimus Prime"]);
        _scryfall.Printings.AddRange(
        [
            NewPrinting("war", "War of the Spark", "97★", "ja", Finish.Foil),
            NewPrinting("war", "War of the Spark", "97", "en", Finish.Nonfoil, Finish.Foil),
            NewPrinting("xln", "Ixalan", "65", "en", Finish.Nonfoil),
        ]);
    }

    [Fact]
    public void Searches_only_after_a_pause_and_two_characters()
    {
        var search = RenderSearch();
        Assert.Empty(_scryfall.Calls);

        Type(search, "o");
        Type(search, "op");
        Type(search, "opt");
        search.WaitForElement(".suggestions button", Patience);

        Assert.Equal(["names opt"], _scryfall.Calls);
        Assert.Equal(["Opt", "Optimus Prime"], search.FindAll(".suggestions button").Select(b => b.TextContent));
    }

    [Fact]
    public async Task One_character_never_searches()
    {
        var search = RenderSearch();

        Type(search, " o ");
        await Task.Delay(400);

        Assert.Empty(_scryfall.Calls);
    }

    [Fact]
    public void Enter_picks_the_first_name()
    {
        var search = RenderSearch();
        Type(search, "opt");
        search.WaitForElement(".suggestions button", Patience);

        search.InvokeAsync(() => search.Find("input.search").KeyDown("Enter"));

        search.WaitForElement(".printing");
        Assert.Equal("printings Opt", _scryfall.Calls[^1]);
        Assert.Empty(search.FindAll(".suggestions"));
    }

    [Fact]
    public void A_slow_older_search_does_not_replace_a_newer_one()
    {
        var slow = new TaskCompletionSource();
        _scryfall.Gate = query => query == "Opt" ? slow.Task : null;
        var search = RenderSearch();
        Type(search, "opt");
        Click(search, ".suggestions button");
        search.WaitForState(() => _scryfall.Calls.Contains("printings Opt"));

        Type(search, "prime");
        search.WaitForElement(".suggestions button", Patience);
        slow.SetResult();
        search.InvokeAsync(() => { });

        Assert.Empty(search.FindAll(".printing"));
        Assert.NotEmpty(search.FindAll(".suggestions button"));
        Assert.DoesNotContain("Searching", search.Markup);
    }

    [Fact]
    public void Set_filter_narrows_the_printings()
    {
        var search = RenderWithPrintings();
        Assert.Equal(3, search.FindAll(".printing").Count);

        Change(search, "select[aria-label=Set]", "xln");

        search.WaitForAssertion(() => Assert.Contains("Ixalan", Assert.Single(search.FindAll(".printing")).TextContent));
    }

    [Fact]
    public void Form_starts_from_the_printing()
    {
        var search = RenderWithPrintings();

        Click(search, ".printing"); // the Japanese, foil-only one

        search.WaitForElement("form");
        Assert.Equal(["Foil"], search.FindAll("select[name=finish] option").Select(o => o.TextContent));
        Assert.Equal("ja", search.Find("select[name=language]").GetAttribute("value"));
        Assert.Equal("NM", search.Find("select[name=condition]").GetAttribute("value"));
        Assert.Equal("1", search.Find("input[name=quantity]").GetAttribute("value"));
    }

    [Fact]
    public void Adding_clears_the_search_and_keeps_only_the_condition()
    {
        _collections.QuantityAfterAdd = 5;
        var search = RenderWithPrintings();
        Click(search, ".printing:nth-child(2)");
        Change(search, "select[name=finish]", "Foil");
        Change(search, "select[name=condition]", "LP");
        Change(search, "select[name=language]", "de");
        Change(search, "input[name=quantity]", "2");
        search.InvokeAsync(() => search.Find("form").Submit());

        search.WaitForAssertion(() => Assert.Equal(1, _addedEvents));
        Assert.Equal(["add war 97 Foil LP de x2, user 7"], _collections.Changes);
        Assert.Contains("Added 2× Opt (now 5).", search.Markup);
        Assert.Empty(search.FindAll(".printing"));
        Assert.Equal("", search.Find("input.search").GetAttribute("value"));
        JSInterop.VerifyFocusAsyncInvoke();

        PickOpt(search);
        Click(search, ".printing:nth-child(2)");
        search.WaitForElement("form");
        Assert.Equal("LP", search.Find("select[name=condition]").GetAttribute("value"));
        Assert.Equal("Nonfoil", search.Find("select[name=finish]").GetAttribute("value"));
        Assert.Equal("en", search.Find("select[name=language]").GetAttribute("value"));
        Assert.Equal("1", search.Find("input[name=quantity]").GetAttribute("value"));
    }

    [Fact]
    public void Submitting_twice_adds_once()
    {
        var gate = new TaskCompletionSource();
        _collections.Gate = gate.Task;
        var search = RenderWithPrintings();
        Click(search, ".printing");
        search.WaitForElement("form");

        search.InvokeAsync(() => search.Find("form").Submit());
        search.InvokeAsync(() => search.Find("form").Submit());
        gate.SetResult();

        search.WaitForAssertion(() => Assert.Equal(1, _addedEvents));
        Assert.Single(_collections.Changes);
    }

    [Fact]
    public void Scryfall_failure_shows_a_message()
    {
        _scryfall.Failure = new ScryfallException("boom", 503);
        var search = RenderSearch();

        Type(search, "opt");

        search.WaitForAssertion(
            () => Assert.StartsWith("Scryfall isn't answering", search.Find(".alert-warning").TextContent), Patience);
    }

    [Fact]
    public void Says_so_when_there_are_no_paper_printings()
    {
        _scryfall.Printings.Clear();
        var search = RenderSearch();
        PickOpt(search);

        search.WaitForAssertion(() => Assert.Equal("Opt has no paper printings.", search.Find(".alert-warning").TextContent));
    }

    private IRenderedComponent<CardSearch> RenderSearch() =>
        Render<CardSearch>(p => p.Add(c => c.OnAdded, () => _addedEvents++));

    private IRenderedComponent<CardSearch> RenderWithPrintings()
    {
        var search = RenderSearch();
        PickOpt(search);
        search.WaitForElement(".printing");
        return search;
    }

    private static void PickOpt(IRenderedComponent<CardSearch> search)
    {
        Type(search, "opt");
        Click(search, ".suggestions button");
    }

    // Finding and firing in one dispatcher call keeps a re-render from replacing the element in between.
    private static void Type(IRenderedComponent<CardSearch> search, string text) =>
        search.InvokeAsync(() => { _ = search.Find("input.search").InputAsync(text); });

    private static void Click(IRenderedComponent<CardSearch> search, string selector)
    {
        search.WaitForElement(selector, Patience);
        search.InvokeAsync(() => search.Find(selector).Click());
    }

    private static void Change(IRenderedComponent<CardSearch> search, string selector, string value)
    {
        search.WaitForElement(selector);
        search.InvokeAsync(() => search.Find(selector).Change(value));
    }

    private static Printing NewPrinting(string set, string setName, string number, string lang, params Finish[] finishes) => new()
    {
        ScryfallId = Guid.NewGuid(),
        Name = "Opt",
        SetCode = set,
        SetName = setName,
        CollectorNumber = number,
        Lang = lang,
        Rarity = "common",
        Finishes = [.. finishes],
        ScryfallUri = "https://scryfall.com/",
        RawJson = "{}",
    };
}
