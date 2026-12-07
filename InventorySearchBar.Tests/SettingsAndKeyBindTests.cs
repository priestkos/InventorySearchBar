using Newtonsoft.Json;
using Xunit;

namespace InventorySearchBar.Tests;

/// <summary>Defaults the README documents, the keybind label, and the settings file round trip.</summary>
public class SettingsAndKeyBindTests
{
        [Fact]
        public void CorruptSettingsAreNotReplacedByDefaults()
        {
            var dir = Path.Combine(Path.GetTempPath(), "isb-settings-" + Guid.NewGuid());
            Directory.CreateDirectory(dir);
            try
            {
                var path = Path.Combine(dir, "Settings.json");
                File.WriteAllText(path, "{broken");
                Assert.ThrowsAny<Exception>(() => Settings.LoadFromPath(path));
                Assert.Equal("{broken", File.ReadAllText(path));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void FailedSaveDoesNotTruncateOldSettings()
        {
            var dir = Path.Combine(Path.GetTempPath(), "isb-settings-" + Guid.NewGuid());
            Directory.CreateDirectory(dir);
            try
            {
                var path = Path.Combine(dir, "Settings.json");
                File.WriteAllText(path, "original");
                Assert.Throws<IOException>(() => Settings.WriteAtomic(path, stream => { stream.WriteByte(42); throw new IOException("disk error"); }));
                Assert.Equal("original", File.ReadAllText(path));
            }
            finally { Directory.Delete(dir, true); }
        }

        [Fact]
        public void CleanupAlwaysUnregistersEvenWhenAResourceThrows()
        {
            var unregistered = false;
            Assert.Throws<InvalidOperationException>(() => Plugin.RunCleanup(
                () => throw new InvalidOperationException("failed disposal"),
                () => unregistered = true));
            Assert.True(unregistered);
        }

    [Fact]
    public void Defaults_match_the_README()
    {
        var s = new Settings();

        // General
        Assert.True(s.AutoClear);
        Assert.False(s.AutoFocus);
        Assert.True(s.HightlightTabs);
        // Keybind
        Assert.Equal("Ctrl + F", s.Keybind.ToString());
        Assert.True(s.KeybindOnly);
        Assert.False(s.KeybindPassthrough);
        // Style and offsets
        Assert.Equal(100, s.SearchBarWidth);
        Assert.Equal(20, s.NormalInventoryOffset);
        Assert.Equal(18, s.RetainerInventoryOffset);
        Assert.Equal(30, s.ArmouryInventoryOffset);
        Assert.Equal(0, s.LargeInventoryOffset);
        Assert.Equal(0, s.LargestInventoryOffset);
        Assert.Equal(0, s.ChocoboInventoryOffset);
        Assert.Equal(0, s.LargeRetainerInventoryOffset);
        // Filters window
        Assert.Equal(" ", s.SearchTermsSeparatorCharacter);
        Assert.Equal(":", s.TagSeparatorCharacter);
        Assert.Equal(("name", "n", false), (s.NameFilterTag, s.NameFilterAbbreviatedTag, s.NameFilterRequireTag));
        Assert.Equal(("type", "t", true), (s.TypeFilterTag, s.TypeFilterAbbreviatedTag, s.TypeFilterRequireTag));
        Assert.Equal(("job", "j", true), (s.JobFilterTag, s.JobFilterAbbreviatedTag, s.JobFilterRequireTag));
        Assert.Equal(("level", "l", true), (s.LevelFilterTag, s.LevelFilterAbbreviatedTag, s.LevelFilterRequireTag));
        Assert.Equal(("tradable", "trade", true), (s.TradableFilterTag, s.TradableFilterAbbreviatedTag, s.TradableFilterRequireTag));
        Assert.True(s.NameFilterEnabled && s.TypeFilterEnabled && s.JobFilterEnabled && s.LevelFilterEnabled && s.TradableFilterEnabled);
    }

    [Theory]
    [InlineData(70, true, false, false, "Ctrl + F")]
    [InlineData(65, true, true, true, "Ctrl + Alt + Shift + A")]
    [InlineData(65, false, true, false, "Alt + A")]
    [InlineData(48, false, false, true, "Shift + D0")]
    [InlineData(0, false, false, false, "None")]
    public void Keybind_label_lists_modifiers_in_a_fixed_order(int key, bool ctrl, bool alt, bool shift, string expected)
    {
        Assert.Equal(expected, new KeyBind(key, ctrl, alt, shift).ToString());
    }

    [Fact]
    public void Keybind_reset_clears_key_and_modifiers()
    {
        var bind = new KeyBind(65, true, true, true);
        bind.Reset();
        Assert.Equal("None", bind.ToString());
        Assert.Equal((0, false, false, false), (bind.Key, bind.Ctrl, bind.Alt, bind.Shift));
    }

    [Fact]
    public void Settings_survive_the_save_and_load_round_trip()
    {
        // Same serializer settings as Settings.Save (which writes $type metadata) and the plain
        // DeserializeObject<Settings> that Settings.Load uses. Save/Load themselves need Dalamud's config directory.
        var saved = new Settings
        {
            Keybind = new KeyBind(65, ctrl: false, alt: true, shift: true),
            KeybindPassthrough = true,
            TagSeparatorCharacter = "#",
            LevelFilterRequireTag = false,
            NameFilterTag = "item",
        };
        var json = JsonConvert.SerializeObject(saved, Formatting.Indented, new JsonSerializerSettings
        {
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
            TypeNameHandling = TypeNameHandling.Objects,
        });

        var loaded = JsonConvert.DeserializeObject<Settings>(json)!;

        Assert.Equal("Alt + Shift + A", loaded.Keybind.ToString());
        Assert.True(loaded.KeybindPassthrough);
        Assert.Equal("#", loaded.TagSeparatorCharacter);
        Assert.False(loaded.LevelFilterRequireTag);
        Assert.Equal("item", loaded.NameFilterTag);
        Assert.Equal(new Settings().SearchBarBackgroundColor, loaded.SearchBarBackgroundColor);
    }

    [Fact]
    public void A_settings_file_missing_newer_keys_keeps_their_defaults()
    {
        // An older Settings.json (e.g. from before the Tradable filter) must load with that filter's defaults.
        var loaded = JsonConvert.DeserializeObject<Settings>("{\"AutoFocus\": true, \"NameFilterTag\": \"item\"}")!;
        Assert.True(loaded.AutoFocus);
        Assert.Equal("item", loaded.NameFilterTag);
        Assert.Equal(("tradable", "trade", true), (loaded.TradableFilterTag, loaded.TradableFilterAbbreviatedTag, loaded.TradableFilterRequireTag));
        Assert.Equal("Ctrl + F", loaded.Keybind.ToString());
    }
}
