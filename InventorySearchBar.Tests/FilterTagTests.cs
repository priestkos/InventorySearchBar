using Xunit;
using static InventorySearchBar.Tests.TestSupport;

namespace InventorySearchBar.Tests;

/// <summary>Filter.FilterItem: which filter a term goes to, tag stripping, and the per-filter switches.</summary>
public class FilterTagTests
{
    private static readonly string[] AllFilters = ["Name", "Job", "Type", "Level", "Tradable"];

    [Fact]
    public void Plugin_ships_the_five_filters_in_order()
    {
        Assert.Equal(AllFilters, Plugin.Filters.Select(f => f.Name));
    }

    [Theory]
    [InlineData("POTION")]
    [InlineData("NAME:POTION")]
    [InlineData("N:POTION")]
    public void Name_matches_with_or_without_its_tag(string term)
    {
        UseSettings();
        Assert.True(Matches("Name", FakeItem.Create("Hi-Potion"), term));
        Assert.False(Matches("Name", FakeItem.Create("Ether"), term));
    }

    [Theory]
    [InlineData("Job")]
    [InlineData("Type")]
    [InlineData("Level")]
    [InlineData("Tradable")]
    public void Only_Name_works_without_a_tag_by_default(string filter)
    {
        // README: "Only Name works without a tag by default."
        UseSettings();
        Assert.False(Matches(filter, FakeItem.Create("Hi-Potion", level: 1), "1"));
    }

    [Theory]
    [InlineData("NAME:", "Name")]
    [InlineData("N:", "Name")]
    [InlineData("JOB:", "Job")]
    [InlineData("J:", "Job")]
    [InlineData("TYPE:", "Type")]
    [InlineData("T:", "Type")]
    [InlineData("LEVEL:", "Level")]
    [InlineData("L:", "Level")]
    [InlineData("TRADABLE:", "Tradable")]
    [InlineData("TRADE:", "Tradable")]
    public void A_tag_is_claimed_by_its_own_filter_only(string tag, string owner)
    {
        // A bare tag leaves an empty term, which the owner accepts without reading the item; every other filter must
        // refuse it (a term carrying someone else's tag never reaches Execute, so Job/Type are safe offline here).
        // The item's name spells every tag, so Name would match a foreign tag as plain text if the guard were missing.
        UseSettings();
        var item = FakeItem.Create("name: n: job: j: type: t: level: l: tradable: trade:");
        foreach (var filter in AllFilters)
        {
            Assert.True(Matches(filter, item, tag) == (filter == owner), $"{filter} on '{tag}'");
        }
    }

    [Fact]
    public void Another_filters_tag_stops_Name_even_though_Name_needs_no_tag()
    {
        // The name contains the term as text, so only the "term carries another filter's tag" guard can refuse it.
        UseSettings();
        var item = FakeItem.Create("Lucky J:BLM Charm");
        Assert.False(Matches("Name", item, "J:BLM"));
        Assert.True(Matches("Name", item, "LUCKY")); // control: the same item is reachable by Name
    }

    [Fact]
    public void Tradable_tag_is_not_mistaken_for_the_Type_abbreviation()
    {
        // 'TRADE:' starts with 'T' but Type's abbreviated tag is 'T:' (letter plus separator), so Type refuses it.
        UseSettings();
        var item = FakeItem.Create("Hi-Potion", tradable: true);
        Assert.False(Matches("Type", item, "TRADE:Y"));
        Assert.True(Matches("Tradable", item, "TRADE:Y"));
    }

    [Fact]
    public void Filters_expect_the_caller_to_uppercase_the_term()
    {
        // Tags are compared upper-cased; Inventory.ApplyFilters upper-cases the search text first. A lower-case tag
        // reaching a filter directly is not recognised (and, carrying a separator, is refused by Name too).
        UseSettings();
        var item = FakeItem.Create("Hi-Potion");
        Assert.True(Matches("Name", item, "N:POTION"));
        Assert.False(Matches("Name", item, "n:POTION"));
    }

    [Fact]
    public void Requires_tag_off_lets_a_filter_take_bare_terms()
    {
        var settings = UseSettings();
        settings.LevelFilterRequireTag = false;
        var item = FakeItem.Create("Hi-Potion", level: 50);
        Assert.True(Matches("Level", item, ">=50"));
        Assert.False(Matches("Level", item, ">50"));
    }

    [Fact]
    public void Requires_tag_on_makes_Name_refuse_bare_terms()
    {
        var settings = UseSettings();
        settings.NameFilterRequireTag = true;
        var item = FakeItem.Create("Hi-Potion");
        Assert.False(Matches("Name", item, "POTION"));
        Assert.True(Matches("Name", item, "N:POTION"));
    }

    [Fact]
    public void Custom_tags_are_honoured_case_insensitively()
    {
        var settings = UseSettings();
        settings.NameFilterTag = "item";
        settings.NameFilterAbbreviatedTag = "i";
        var item = FakeItem.Create("Hi-Potion");
        Assert.True(Matches("Name", item, "ITEM:POTION"));
        Assert.True(Matches("Name", item, "I:POTION"));
        Assert.False(Matches("Name", item, "N:POTION"));
    }

    [Fact]
    public void Custom_tag_separator_replaces_the_colon()
    {
        var settings = UseSettings();
        settings.TagSeparatorCharacter = "#";
        var item = FakeItem.Create("Hi-Potion", level: 60);
        Assert.True(Matches("Name", item, "N#POTION"));
        Assert.True(Matches("Level", item, "L#>=60"));
        // With '#' as the separator, ':' is ordinary text: 'N:POTION' is a plain name search for "N:POTION".
        Assert.False(Matches("Name", item, "N:POTION"));
        Assert.False(Matches("Level", item, "L:>=60"));
    }

    [Fact]
    public void Disabled_filter_passes_every_term()
    {
        // Pins upstream behaviour: a disabled filter returns true for any term, and Inventory.ApplyFilters counts
        // that as a match, so switching a filter off lights every item rather than ignoring the filter. The README
        // describes "passes at least one enabled filter". Change this test deliberately if that is ever fixed.
        var settings = UseSettings();
        settings.NameFilterEnabled = false;
        var ether = FakeItem.Create("Ether");
        Assert.True(Matches("Name", ether, "POTION"));
        Assert.True(Matches("Name", ether, "J:BLM"));
    }
}
