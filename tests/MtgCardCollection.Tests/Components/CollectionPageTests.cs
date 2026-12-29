using System.Security.Claims;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using MtgCardCollection.Core.Collections;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;
using MtgCardCollection.Tests.TestSupport;
using MtgCardCollection.Web.Auth;
using CollectionComponent = MtgCardCollection.Web.Components.Pages.Collection;

namespace MtgCardCollection.Tests.Components;

public sealed class CollectionPageTests : BunitContext
{
    private readonly FakeCollectionService _collections = new();

    public CollectionPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose; // QuickGrid loads a script for its column popups
        Services.AddSingleton<ICollectionService>(_collections);
        Services.AddSingleton<IScryfallClient>(new FakeScryfallClient());
        this.AddAuthorization().SetAuthorized("Me").SetClaims(new Claim(AppClaimTypes.UserId, "7"));
    }

    [Fact]
    public async Task Loads_newest_first_and_does_not_keep_reloading()
    {
        _collections.Rows.Add(Row(1, quantity: 2));

        var page = Render<CollectionComponent>();
        page.WaitForAssertion(() => Assert.Contains("2 copies · 1 printing", page.Markup));
        var loads = _collections.Queries.Count;
        await Task.Delay(200);

        Assert.Equal(loads, _collections.Queries.Count);
        Assert.InRange(loads, 1, 3);
        Assert.Equal(new CollectionQuery(null, CollectionSort.Added, true, 0, 25), _collections.Queries[^1]);
    }

    [Fact]
    public void Plus_and_minus_change_quantity_at_once()
    {
        _collections.Rows.Add(Row(1, quantity: 2));
        var page = Render<CollectionComponent>();

        Click(page, "+");
        Click(page, "−");

        page.WaitForAssertion(() => Assert.Equal(["change 1 by 1, user 7", "change 1 by -1, user 7"], _collections.Changes));
    }

    [Fact]
    public void Minus_on_the_last_copy_asks_first()
    {
        _collections.Rows.Add(Row(1, quantity: 1));
        var page = Render<CollectionComponent>();

        Click(page, "−");
        Assert.Empty(_collections.Changes);
        Click(page, "Cancel");
        Assert.Empty(_collections.Changes);

        Click(page, "−");
        Click(page, "Yes");
        page.WaitForAssertion(() => Assert.Equal(["remove 1, user 7"], _collections.Changes));
    }

    [Fact]
    public void Second_click_while_saving_is_ignored()
    {
        _collections.Rows.Add(Row(1, quantity: 2));
        var gate = new TaskCompletionSource();
        _collections.Gate = gate.Task;
        var page = Render<CollectionComponent>();

        Click(page, "−");
        page.WaitForState(() => _collections.Changes.Count == 1);
        Assert.True(Button(page, "−").HasAttribute("disabled"));
        page.InvokeAsync(() => Button(page, "−").Click());
        gate.SetResult();

        page.WaitForAssertion(() => Assert.False(Button(page, "−").HasAttribute("disabled")));
        Assert.Single(_collections.Changes);
    }

    [Fact]
    public void Edit_applies_to_the_chosen_number_of_copies_and_reports_a_merge()
    {
        _collections.Rows.Add(Row(1, quantity: 4));
        _collections.EditResult = new EditResult(true, 3);
        var page = Render<CollectionComponent>();

        Click(page, "Edit");
        Change(page, "select[aria-label=Condition]", "LP");
        Change(page, "select[aria-label=Language]", "ja");
        Change(page, "input[type=number]", "1");
        Click(page, "Save");

        page.WaitForAssertion(() => Assert.Equal(["edit 1 Nonfoil LP ja x1, user 7"], _collections.Changes));
        page.WaitForAssertion(() => Assert.Contains("Merged into your LP nonfoil entry (now 3).", page.Markup));
    }

    [Fact]
    public void Edit_offers_only_the_printings_finishes()
    {
        _collections.Rows.Add(Row(1, quantity: 1) with { AvailableFinishes = [Finish.Nonfoil, Finish.Etched] });
        var page = Render<CollectionComponent>();

        Click(page, "Edit");
        page.WaitForElement("select[aria-label=Finish]");

        Assert.Equal(["Nonfoil", "Etched"], page.FindAll("select[aria-label=Finish] option").Select(o => o.TextContent));
        Assert.Empty(page.FindAll("input[type=number]")); // only one copy, so nothing to choose
    }

    [Fact]
    public void Shows_why_a_change_failed()
    {
        _collections.Rows.Add(Row(1, quantity: 2));
        _collections.Failure = new CollectionException("That entry is no longer in your collection.");
        var page = Render<CollectionComponent>();

        Click(page, "+");

        page.WaitForAssertion(() =>
            Assert.Equal("That entry is no longer in your collection.", page.Find(".alert-warning").TextContent));
    }

    [Fact]
    public void Filter_waits_for_a_pause_in_typing()
    {
        _collections.Rows.Add(Row(1, quantity: 1));
        var page = Render<CollectionComponent>();

        foreach (var text in new[] { "b", "bo", "bolt" })
        {
            page.InvokeAsync(() => { _ = page.Find("input.filter").InputAsync(text); });
        }

        page.WaitForAssertion(() => Assert.Equal("bolt", _collections.Queries[^1].Filter), TimeSpan.FromSeconds(3));
        Assert.DoesNotContain(_collections.Queries, q => q.Filter is "b" or "bo");
    }

    private static CollectionRow Row(int id, int quantity) => new(
        id, "Lightning Bolt", "lea", "Alpha", "161", null, "en", [Finish.Nonfoil, Finish.Foil],
        Finish.Nonfoil, Condition.NM, "en", quantity, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

    private static void Click(IRenderedComponent<CollectionComponent> page, string text)
    {
        page.WaitForAssertion(() => Assert.False(Button(page, text).HasAttribute("disabled")));
        page.InvokeAsync(() => Button(page, text).Click());
    }

    // Finding and firing in one dispatcher call keeps a re-render from replacing the element in between.
    private static void Change(IRenderedComponent<CollectionComponent> page, string selector, string value)
    {
        page.WaitForElement(selector);
        page.InvokeAsync(() => page.Find(selector).Change(value));
    }

    private static IElement Button(IRenderedComponent<CollectionComponent> page, string text) =>
        page.FindAll("tbody button").Single(b => b.TextContent.Trim() == text);
}
