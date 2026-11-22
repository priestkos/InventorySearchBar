using Xunit;
using static InventorySearchBar.Tests.TestSupport;

namespace InventorySearchBar.Tests;

/// <summary>What the Name, Level and Tradable filters match once the tag is stripped (README "Filters" table).</summary>
public class FilterExecuteTests
{
    [Theory]
    [InlineData("Grade 8 Tempered Materia", "N:MATERIA", true)]
    [InlineData("Grade 8 Tempered Materia", "N:8 TEMP", true)] // contains, not starts-with
    [InlineData("Grade 8 Tempered Materia", "N:MATERIAL", false)]
    [InlineData("Hi-Potion", "HI-POT", true)]
    [InlineData("", "N:X", false)]
    public void Name_is_a_case_blind_contains(string name, string term, bool expected)
    {
        UseSettings();
        Assert.Equal(expected, Matches("Name", FakeItem.Create(name), term));
    }

    [Theory]
    // README: `level:70` (70 or lower), `level:<70`, `level:<=70`, `level:=90`, `level:>=80`, `level:>80`
    [InlineData("L:60", true)]
    [InlineData("L:59", false)]
    [InlineData("L:<60", false)]
    [InlineData("L:<61", true)]
    [InlineData("L:<=60", true)] // '<=' must win over '<' (would parse "=60" and fail)
    [InlineData("L:<=59", false)]
    [InlineData("L:=60", true)]
    [InlineData("L:=61", false)]
    [InlineData("L:>=60", true)] // '>=' must win over '>'
    [InlineData("L:>=61", false)]
    [InlineData("L:>59", true)]
    [InlineData("L:>60", false)]
    [InlineData("LEVEL:>=60", true)]
    public void Level_compares_the_equip_level(string term, bool expected)
    {
        UseSettings();
        Assert.Equal(expected, Matches("Level", FakeItem.Create("Ring", level: 60), term));
    }

    [Theory]
    [InlineData("L:ABC")]
    [InlineData("L:256")] // beyond a byte
    [InlineData("L:-1")]
    [InlineData("L:>")]
    [InlineData("L:6 0")]
    public void Level_refuses_what_it_cannot_parse(string term)
    {
        UseSettings();
        Assert.False(Matches("Level", FakeItem.Create("Ring", level: 60), term));
    }

    [Theory]
    [InlineData(0, "L:0", true)]
    [InlineData(255, "L:>=255", true)]
    [InlineData(255, "L:254", false)]
    public void Level_handles_the_byte_edges(byte level, string term, bool expected)
    {
        UseSettings();
        Assert.Equal(expected, Matches("Level", FakeItem.Create("Ring", level: level), term));
    }

    [Theory]
    // README: `true`/`1`/`yes`/`y` keeps tradable items; any other value keeps untradable ones
    [InlineData("TRADE:Y", true, true)]
    [InlineData("TRADE:1", true, true)]
    [InlineData("TRADE:TRUE", true, true)]
    [InlineData("TRADABLE:YES", true, true)]
    [InlineData("TRADE:N", true, false)]
    [InlineData("TRADE:0", true, false)]
    [InlineData("TRADE:NO", true, false)]
    [InlineData("TRADE:MAYBE", true, false)]
    [InlineData("TRADE:Y", false, false)]
    [InlineData("TRADE:N", false, true)]
    [InlineData("TRADE:MAYBE", false, true)]
    public void Tradable_keeps_the_side_the_value_asks_for(string term, bool tradable, bool expected)
    {
        UseSettings();
        Assert.Equal(expected, Matches("Tradable", FakeItem.Create("Ring", tradable: tradable), term));
    }

    [Fact]
    public void Fake_item_round_trips_through_Lumina()
    {
        // Control for the fixture itself: if probing ever picked a wrong position, these reads would disagree.
        var item = FakeItem.Create("Hi-Potion", level: 42, tradable: false);
        Assert.Equal("Hi-Potion", item.Name.ToString());
        Assert.Equal(42, item.LevelEquip);
        Assert.True(item.IsUntradable);
        Assert.False(FakeItem.Create("Ether", tradable: true).IsUntradable);
    }
}
