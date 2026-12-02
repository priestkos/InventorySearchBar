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

## Screenshots

These images are **mock-ups** (HTML rendered to PNG). They are not real in-game captures: the inventory window is a
stand-in drawn for the mock-up, the items are samples, and the dimming follows the plugin's own filter rules.

| | |
| --- | --- |
| ![Name search mock-up](docs/screenshots/01-name-search.png) | **Name search** — `potion` with no tag goes to the Name filter; every other slot is dimmed and the bag tabs holding a match light up. |
| ![Combined filters mock-up](docs/screenshots/02-combined-filters.png) | **Combined filters** — `j:blm t:neck`: each term must pass a filter, so only necklaces a Black Mage can wear stay lit. |
| ![Keybind only mock-up](docs/screenshots/03-keybind-only.png) | **Keybind only** (default) — the bar stays hidden on the focused inventory until Ctrl + F. |
| ![Settings window mock-up](docs/screenshots/04-settings-window.png) | **Settings window** (`/isb`) — General, Keybind, Style and Offsets tabs with their default values. |
| ![Filters window mock-up](docs/screenshots/05-filters-window.png) | **Filters window** (Edit Filters) — the separators, and per filter: Enabled, Requires Tag, tag and abbreviated tag. |
| ![Level and Tradable terms mock-up](docs/screenshots/06-level-tradable.png) | **Level and Tradable terms** — `l:>=80 trade:y` keeps tradable items of equip level 80 or higher; the untradable level-80 earrings stay dim. |

### Mock-up video

A short **mock-up** walkthrough (not real gameplay) runs through the same surfaces with on-screen captions. The gold
**Mock-up** label stays visible for the whole clip.

- [mockup-walkthrough.mp4](docs/videos/mockup-walkthrough.mp4) (H.264, 1280×720, ~15 s)
- [mockup-walkthrough.gif](docs/videos/mockup-walkthrough.gif) (preview)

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
| Job | `job`, `j` | the item's job category name contains the term | `job:BLM` |
| Level | `level`, `l` | the item's level requirement satisfies the term | `level:70` (70 or lower), `level:<70`, `level:<=70`, `level:=90`, `level:>=80`, `level:>80` |
| Tradable | `tradable`, `trade` | `true`/`1`/`yes`/`y` keeps tradable items; any other value keeps untradable ones | `trade:y`, `trade:n` |

Only Name works without a tag by default. Search terms are separated by a space; an item stays lit only if every term
passes at least one enabled filter, so `j:blm t:neck` finds necklaces a Black Mage can wear, and `t:ingredient n:tomato`
finds ingredients with "tomato" in the name. Matching ignores case, and nothing is filtered until the text is at least
two characters long.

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

Other differences: version 1.9.8.1, manifest author and icon URL, CI workflows (including `sync-upstream.yml`, which
merges upstream `master` into `main` once a day and then runs Build), the `InventorySearchBar.Tests` project, this
README and its mock-up media under `docs/`.

## How it works

Each frame the plugin looks up the inventory windows by name, finds the one that is visible and focused, and draws an
ImGui search bar at the top centre of it. Items come from CriticalCommonLib's inventory monitor; each search term is
run through the enabled filters, and every grid slot without a match (empty slots included) is dimmed by lowering its
node colour multipliers from 100 to 20. With tab highlighting on, a bag tab that holds a match is raised to 250.

## Commands

| Command | Action |
|---|---|
| `/isb` | Open or close the settings window |
| `/inventorysearchbar` | Same as `/isb` |

The settings button in Dalamud's plugin installer opens the same window.

## Settings

- **General** — Automatically clear search (on: the bar empties whenever it closes), Automatically focus search bar
  (off), Highlight tabs (on), and **Edit Filters**, which opens the filters window.
- **Keybind** — the key that shows and focuses the bar (default Ctrl + F; Backspace in the field clears it),
  **Keybind only** (on: the bar stays hidden until the keybind and hides again when it is empty and unfocused) and
  **Keybind Passthrough** (off: the game does not receive the keybind).
- **Style** — search bar width (default 100, 50-500), background and text colour.
- **Offsets** — a horizontal shift per inventory layout (defaults: normal 20, retainer 18, armoury 30, others 0).
- **Filters window** — the search-term and tag separators (space and `:`), and per filter: Enabled, Requires Tag, Tag
  and Abbreviated tag.

Config file: `%APPDATA%\XIVLauncher\pluginConfigs\InventorySearchBar\Settings.json` — the same file the official build
uses, so settings carry over.

## Build

Requires the .NET 10 SDK and a Dalamud dev distrib at `%APPDATA%\XIVLauncher\addon\Hooks\dev` (or `DALAMUD_HOME`).
CriticalCommonLib is a submodule:

```sh
git clone --recurse-submodules <this repo>
dotnet build InventorySearchBar/InventorySearchBar.csproj -c Release
```

Output: `InventorySearchBar/bin/Release/InventorySearchBar.dll` with its manifest next to it, and the packaged
`InventorySearchBar/bin/Release/InventorySearchBar/latest.zip`.

Releases are published automatically on each push to `main` that changes the plugin; pushes that only touch docs,
media, the test project or the Build and upstream-sync workflows cut none. The version is the next four-part number
above the latest GitHub release, or the csproj version when that is higher.

## Install (dev plugin)

1. Disable or uninstall the official **Inventory Search Bar** first: both builds share the internal name and the
   config file.
2. Copy `InventorySearchBar.dll` **and** `InventorySearchBar.json` into
   `%APPDATA%\XIVLauncher\devPlugins\InventorySearchBar\`.
3. `/xlsettings` → Experimental → Dev Plugin Locations: add that folder.
4. `/xlplugins` → Dev Tools → enable **Inventory Search Bar**.

## Tests

```sh
dotnet test InventorySearchBar.Tests/InventorySearchBar.Tests.csproj
```

73 xUnit tests against the built plugin assembly (same Dalamud dev distrib as the build): the shipped filters from
`Plugin.Filters` (which filter claims which tag, Requires Tag, custom tags and separator, Name contains, every Level
operator and parse failure, Tradable values), the keybind label, the README's default settings, and the settings-file
round trip. Items are real Lumina `Item` rows over a hand-built page; the test finds each field's position by probing,
so a Lumina layout change is followed or fails loudly in the fixture. Build and Release run the tests before building,
and the daily upstream merge starts a Build run so upstream changes are tested too.

One test pins upstream behaviour the README's filter table does not describe: a **disabled** filter passes every term,
so switching a filter off lights every item rather than ignoring that filter.

## Limits

- Not reviewed or supported upstream. The fixes are checked by reading the code and by building it; this fork has not
  been run in a live client, and the exit crash was intermittent upstream, so one clean exit would prove little.
- The tests cover the search logic, not the game UI: the crash fixes are guards on game UI memory, which cannot be
  exercised without the game. Job and Type matching read the game's job and item-category sheets, so only their tag
  handling is tested; their matching itself is not.
- Shares its internal name with the official plugin. Dalamud also offers official-repository updates for an installed
  plugin, so if upstream ships a version above this fork's, Dalamud will offer to replace this build with it.

## Layout

```
InventorySearchBar/Plugin.cs                 entry point: commands, windows, per-frame update, Dispose
InventorySearchBar/Settings.cs               defaults and Settings.json load/save
InventorySearchBar/KeyBind.cs                keybind detection, capture and label
InventorySearchBar/Windows/                  search bar, settings and filters windows
InventorySearchBar/Filters/                  Filter base (tag routing) and the Name, Job, Type, Level, Tradable filters
InventorySearchBar/Inventories/              one class per inventory window: addon name, grid mapping, dimming, tabs
InventorySearchBar/Helpers/                  keyboard state, key names, chat-input check, tooltip helper
InventorySearchBar/InventorySearchBar.json   plugin manifest
InventorySearchBar.Tests/                    xUnit tests against the built plugin assembly
CriticalCommonLib/                           submodule: inventory monitor (brings the AllaganLib packages)
docs/                                        mock-up screenshots and walkthrough video
.github/workflows/                           Build, Release and the daily upstream sync
```

## Licence

AGPL-3.0, as upstream. Original plugin © Tischel and Caitlyn; this fork's changes are released under the same licence.
