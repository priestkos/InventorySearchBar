# Inventory Search Bar — private build

<img src="InventorySearchBar/Media/icon.png" width="96">

> ## ⚠️ Do not use this repository
> **This is a private-use fork. It is published only so I can install it on my own machines. Do not use it, do not add
> it as a plugin repository, and do not report issues with it.**
>
> The upstream plugin is maintained by Caitlyn (originally by Tischel) and ships in the official Dalamud plugin
> repository as **Inventory Search Bar**. Use that instead; its issues live at
> https://github.com/caitlyn-gg/InventorySearchBar/issues.

Fork of Inventory Search Bar 1.9.8.0 (upstream: https://github.com/caitlyn-gg/InventorySearchBar, commit `44129b2`, the
commit the official repository ships as 1.9.8.0), plus the fixes listed under [Changes in this fork](#changes-in-this-fork).
The only purpose of the fork is to **stop the crash on game exit** reported upstream as
[issue #1](https://github.com/caitlyn-gg/InventorySearchBar/issues/1). Author of this build: PriestKos. The plugin is
Tischel's and Caitlyn's; this is only a private carry-over of it.

`/isb` · Dalamud API 15 · .NET 10

> **No support will be provided. This software is to be used as is, without warranty of any kind.**

## What it does

Adds a search bar to the inventory windows and dims every item that does not match the search, so the matches stand
out. Tabs that contain a match can be highlighted too.

![example](https://github.com/caitlyn-gg/InventorySearchBar/blob/master/Images/example_1.gif)

Supported inventories: character inventory (all three layouts), chocobo saddlebags, retainer inventory (both layouts),
armoury chest.

### Filters

| Filter | Default tags | Matches when | Example |
|---|---|---|---|
| Name | `name`, `n` | the item name contains the term (no tag needed by default) | `name:Materia` |
| Type | `type`, `t` | the item type contains the term | `type:Ingredient` |
| Job | `job`, `j` | the term is a job abbreviation that can equip the item | `job:BLM` |
| Level | `level`, `l` | the item's level requirement satisfies the term | `level:70` (70 or lower), `level:>80`, `level:=90`, `level:>=80` |
| Tradable | `tradable`, `trade` | tradability matches `true`/`1`/`yes`/`y` or `false`/`0`/`no`/`n` | `trade:y` |

Filters combine: `j:blm t:neck` finds necklaces a Black Mage can wear, and `t:ingredient n:tomato` finds ingredients
with "tomato" in the name. Any filter can be set to work without its tag.

## Changes in this fork

**Crash on game exit (the reason for the fork).** When the game closes, Dalamud stops raising `Framework.Update`
(`UnloadDalamud()` sets `DispatchUpdateEvents = false`) and only then disposes plugins. The plugin refreshes its cached
inventory-window pointer only in `Framework.Update`, and its `Dispose()` cleared the search highlights through that
pointer. By then the window had been torn down, so the read hit freed memory and the game died with an
`AccessViolationException`, which .NET cannot catch. The upstream "speculative fix" (`5c2a06d`) only added null checks,
which a stale pointer passes.

- `Dispose()` skips clearing highlights while the game is closing (`IFramework.IsFrameworkUnloading`): the windows are
  going away, so there is nothing to restore.
- Clearing highlights at any other time (disabling or reloading the plugin, turning tab highlighting off) looks the
  window up again by name first instead of trusting the cached pointer.

**Bounds and null checks.**

- Every node-list guard was off by one: code checked `NodeListCount < N` and then read `NodeList[N]`, one slot past the
  end when the count is exactly `N`. All of them now require the count to exceed the index read (normal, large,
  chocobo, retainer, large retainer and armoury inventories, plus the shared tab helpers).
- The grid highlighter now checks that the grid holds every slot it is about to write, and skips null nodes.
- Window-focus and tab checks skip null nodes and null components instead of dereferencing them.

**Build.** CriticalCommonLib is moved from `6e4756b` to `420f688`: the old pin uses `Lumina.Text.SeString`, which the
Lumina shipped with Dalamud 15.0.4 no longer has, so the untouched upstream tree does not compile against the current
Dalamud. `packages.lock.json` moves with it.

Other differences: version 1.9.8.1, manifest author and icon URL, CI workflows, this README.

## How it works

Each frame the plugin looks up the inventory windows by name, finds the one that is visible and focused, and draws an
ImGui search bar on it. Items come from CriticalCommonLib's inventory monitor; each search term is run through the
enabled filters, and every grid slot whose item does not match is dimmed by lowering its node colour multipliers.

## Commands

| Command | Action |
|---|---|
| `/isb` | Open the settings window |
| `/inventorysearchbar` | Same as `/isb` |

## Settings

Search behaviour (auto-focus, auto-clear, tab highlighting), the keybind that opens the bar (default Ctrl+F, with
"keybind only" and passthrough options), search bar width and colours, a horizontal offset per inventory layout, the tag
and search-term separator characters, and per filter: enabled, tag required, full tag and short tag.

Config file: `%APPDATA%\XIVLauncher\pluginConfigs\InventorySearchBar.json` — the same file the official build uses, so
settings carry over.

## Build

Requires the .NET 10 SDK and a Dalamud dev distrib at `%APPDATA%\XIVLauncher\addon\Hooks\dev` (or `DALAMUD_HOME`).
CriticalCommonLib is a submodule:

```sh
git clone --recurse-submodules <this repo>
dotnet build InventorySearchBar/InventorySearchBar.csproj -c Release
```

Output: `InventorySearchBar/bin/Release/InventorySearchBar.dll` and its manifest next to it.

Releases are published automatically on each push to `main` that changes the plugin (not docs-only paths); the version
is the next four-part number above the latest GitHub release.

## Install (dev plugin)

1. Disable or uninstall the official **Inventory Search Bar** first: both builds share the internal name and the
   config file.
2. Copy `InventorySearchBar.dll` **and** `InventorySearchBar.json` into
   `%APPDATA%\XIVLauncher\devPlugins\InventorySearchBar\`.
3. `/xlsettings` → Experimental → Dev Plugin Locations: add that folder.
4. `/xlplugins` → Dev Tools → enable **Inventory Search Bar**.

## Limits

- Not reviewed or supported upstream. The fixes are checked by reading the code and by building it; this fork has not
  been run in a live client, and the exit crash was intermittent upstream, so one clean exit would prove little.
- No automated tests: every change is a guard on game UI memory, which cannot be exercised without the game.
- Shares its internal name with the official plugin. Dalamud also offers official-repository updates for an installed
  plugin, so if upstream ships a version above this fork's, Dalamud will offer to replace this build with it.

## Licence

AGPL-3.0, as upstream. Original plugin © Tischel and Caitlyn; this fork's changes are released under the same licence.
