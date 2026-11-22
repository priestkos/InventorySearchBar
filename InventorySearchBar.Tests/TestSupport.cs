using InventorySearchBar.Filters;
using Lumina.Excel.Sheets;
using Xunit;

// Plugin.Settings is static and every filter reads it, so tests must not run side by side.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace InventorySearchBar.Tests;

internal static class TestSupport
{
    /// <summary>Installs a fresh default <see cref="Settings"/> (or the one given) as Plugin.Settings.</summary>
    public static Settings UseSettings(Settings? settings = null)
    {
        settings ??= new Settings();
        // The setter is private: the plugin sets it from Settings.Load() in its constructor, which needs Dalamud.
        typeof(Plugin).GetProperty(nameof(Plugin.Settings))!.SetValue(null, settings);
        return settings;
    }

    /// <summary>The shipped filter instance from Plugin.Filters, found by its display name.</summary>
    public static Filter FilterNamed(string name) => Plugin.Filters.Single(f => f.Name == name);

    /// <summary>
    /// Runs one search term through one filter. Inventory.ApplyFilters upper-cases the whole search text before it
    /// calls the filters, so tests pass upper-case terms as the real caller does.
    /// </summary>
    public static bool Matches(string filter, Item item, string term) => FilterNamed(filter).FilterItem(item, term);
}
