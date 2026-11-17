// Sample data + a JS copy of the plugin's search logic, shared by every scene and the walkthrough.
// Mirrors Filters/Filter.cs (FilterItem), the five Execute() bodies, Inventory.cs ApplyFilters and the
// default Settings.cs values. Item names/categories are illustrative samples, not game data.

const ISB = {
  tagSep: ":", // Settings.TagSeparatorCharacter
  termSep: " ", // Settings.SearchTermsSeparatorCharacter
  // Plugin.Filters order: Name, Job, Type, Level, Tradable
  filters: [
    { name: "Name", enabled: true, needsTag: false, tag: "name", abbr: "n", exec: (it, t) => it.name.toUpperCase().includes(t) },
    { name: "Job", enabled: true, needsTag: true, tag: "job", abbr: "j", exec: (it, t) => it.job.toUpperCase().includes(t) },
    { name: "Type", enabled: true, needsTag: true, tag: "type", abbr: "t", exec: (it, t) => it.cat.toUpperCase().includes(t) },
    { name: "Level", enabled: true, needsTag: true, tag: "level", abbr: "l", exec: levelExec },
    {
      name: "Tradable", enabled: true, needsTag: true, tag: "tradable", abbr: "trade",
      exec: (it, t) => it.trade === ["y", "1", "true", "yes"].includes(t.toLowerCase()),
    },
  ],
};

function levelExec(it, term) {
  const ops = [["<=", "le"], [">=", "ge"], ["<", "lt"], ["=", "eq"], [">", "gt"]];
  let cmp = "le";
  let rest = term;
  for (const [op, c] of ops) {
    if (term.startsWith(op)) { cmp = c; rest = term.slice(op.length); break; }
  }
  if (!/^\d+$/.test(rest) || Number(rest) > 255) return false; // byte.Parse failure -> false
  const v = Number(rest);
  return { lt: it.lvl < v, le: it.lvl <= v, eq: it.lvl === v, ge: it.lvl >= v, gt: it.lvl > v }[cmp];
}

function filterItem(f, item, term) {
  if (!f.enabled) return true;
  const T = f.tag.toUpperCase() + ISB.tagSep;
  const A = f.abbr.toUpperCase() + ISB.tagSep;
  const hasAnyTag = term.includes(ISB.tagSep);
  const hasTag = term.startsWith(T) || term.startsWith(A);
  if (f.needsTag && !hasTag) return false;
  if (!hasTag && hasAnyTag) return false;
  let t = term;
  if (hasTag) t = t.split(T).join("").split(A).join("");
  if (t.length === 0) return true;
  return f.exec(item, t);
}

// null = no filtering (text shorter than 2 characters); otherwise true/false per item
function itemMatches(item, text) {
  if (text.length < 2) return null;
  if (!item) return false; // empty slots start false in GetEmptyFilter() and are dimmed too
  const terms = text.toUpperCase().split(ISB.termSep);
  let ok = 0;
  for (const term of terms) {
    for (const f of ISB.filters) {
      if (filterItem(f, item, term)) { ok++; break; }
    }
  }
  return ok === terms.length;
}

const CAT_COLOURS = {
  Medicine: "#3f8f5a", Ingredient: "#a0702c", Crystal: "#4f6fb0", Necklace: "#9a4fb0",
  Ring: "#b04f7a", Earrings: "#7a5fc0", Material: "#6f6f5a", Seafood: "#2f8fa0", Meal: "#b08a2f",
};

const it = (name, cat, job, lvl, trade, icon) => ({ name, cat, job, lvl, trade, icon });

// Bag 1 (shown) — 35 slots, null = empty
const BAG1 = [
  it("Hi-Potion", "Medicine", "", 1, true, "HP"),
  it("Hi-Ether", "Medicine", "", 1, true, "HE"),
  it("Fire Shard", "Crystal", "", 1, true, "FS"),
  it("Ice Shard", "Crystal", "", 1, true, "IS"),
  it("Ruby Tomato", "Ingredient", "", 1, true, "RT"),
  it("Sample Choker of Casting", "Necklace", "BLM SMN RDM PCT", 90, true, "NK"),
  it("Sample Ring of Casting", "Ring", "BLM SMN RDM PCT", 90, true, "RG"),
  it("Sample Choker of Healing", "Necklace", "WHM SCH AST SGE", 90, true, "NK"),
  it("Wild Onion", "Ingredient", "", 1, true, "WO"),
  it("Potion of Mind", "Medicine", "", 1, true, "PM"),
  null,
  it("Sample Earrings of Casting", "Earrings", "BLM SMN RDM PCT", 80, false, "ER"),
  it("Raw Gemstone", "Material", "", 1, true, "RG"),
  it("Lightning Shard", "Crystal", "", 1, true, "LS"),
  it("Tomato Pie", "Meal", "", 1, true, "TP"),
  null,
  it("Sample Choker of Fending", "Necklace", "PLD WAR DRK GNB", 70, false, "NK"),
  it("Silver Trout", "Seafood", "", 1, true, "ST"),
  null,
  it("Elixir", "Medicine", "", 1, false, "EL"),
  it("Wind Shard", "Crystal", "", 1, true, "WS"),
  null,
  it("Sample Choker of Casting", "Necklace", "BLM SMN RDM PCT", 70, false, "NK"),
  it("Sample Ring of Healing", "Ring", "WHM SCH AST SGE", 80, true, "RG"),
  null, null,
  it("Rock Salt", "Ingredient", "", 1, true, "RS"),
  null, null, null, null, null, null, null, null,
];

// Bags 2-4 (not shown) — only used for the tab highlight
const OTHER_BAGS = [
  [it("Mega-Potion", "Medicine", "", 1, true), it("Sample Ring of Fending", "Ring", "PLD WAR DRK GNB", 90, true)],
  [it("Earth Shard", "Crystal", "", 1, true), it("Sample Choker of Casting", "Necklace", "BLM SMN RDM PCT", 80, true)],
  [it("Water Shard", "Crystal", "", 1, true)],
];

// Builds the inventory stand-in. opts: { left, top, text, showBar, caret, highlightTabs }
function renderInventory(host, opts) {
  const o = Object.assign({ text: "", showBar: true, caret: false, highlightTabs: true }, opts);
  const bags = [BAG1, ...OTHER_BAGS];
  const lit = bags.map((b) => o.highlightTabs && o.text.length >= 2 && b.some((x) => x && itemMatches(x, o.text)));
  const win = document.createElement("div");
  win.className = "inv-window";
  win.style.left = o.left + "px";
  win.style.top = o.top + "px";
  let html = '<div class="inv-titlebar">Inventory';
  if (o.showBar) {
    // x = inv.X + width/2 - SearchBarWidth/2 + OffsetX (NormalInventoryOffset 20), drawn at 1.5x
    html += `<div class="isb-bar" style="left:${210 - 75 + 30}px">${escapeHtml(o.text)}${o.caret ? '<span class="caret"></span>' : ""}</div>`;
  }
  html += '</div><div class="inv-tabs">';
  for (let i = 0; i < 4; i++) {
    html += `<div class="inv-tab${i === 0 ? " active" : ""}${lit[i] ? " lit" : ""}">${["I", "II", "III", "IV"][i]}</div>`;
  }
  html += '</div><div class="inv-grid">';
  for (const item of BAG1) {
    const m = itemMatches(item, o.text);
    html += `<div class="inv-slot${m === false ? " dim" : ""}">`;
    if (item) html += `<div class="inv-icon" style="background:${CAT_COLOURS[item.cat]}">${item.icon}</div>`;
    html += "</div>";
  }
  html += "</div>";
  win.innerHTML = html;
  host.appendChild(win);
  return win;
}

function countMatches(text) {
  return BAG1.filter((x) => x && itemMatches(x, text)).length;
}

function escapeHtml(s) {
  return s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

// Self-check of the copied logic against the plugin's documented examples
(function selfCheck() {
  const choker = BAG1[5];
  const tomato = BAG1[4];
  const checks = [
    [itemMatches(choker, "j:blm t:neck"), true],
    [itemMatches(BAG1[7], "j:blm t:neck"), false],
    [itemMatches(tomato, "t:ingredient n:tomato"), true],
    [itemMatches(BAG1[14], "t:ingredient n:tomato"), false],
    [itemMatches(choker, "l:>=90"), true],
    [itemMatches(BAG1[16], "l:>=90"), false],
    [itemMatches(BAG1[16], "trade:n"), true],
    [itemMatches(tomato, "x"), null],
    [itemMatches(tomato, "q:tomato"), false],
  ];
  checks.forEach(([got, want], i) => {
    if (got !== want) throw new Error(`mock.js self-check ${i} failed: ${got} !== ${want}`);
  });
})();

// ---- ImGui windows (Windows/SettingsWindow.cs, Windows/FiltersWindow.cs, Filters/Filter.cs Draw) ----

const chk = (on, label) => `<div class="imgui-row"><div class="imgui-check${on ? " on" : ""}"></div>${label}</div>`;
const inp = (w, val, label) => `<div class="imgui-row"><div class="imgui-input" style="width:${w}px">${escapeHtml(val)}</div>${label}</div>`;
const swatch = (c, label) => `<div class="imgui-row"><div class="imgui-swatch" style="background:${c}"></div>${label}</div>`;

// innerHTML here only ever receives the static strings in this file (search text goes through escapeHtml)
function imguiWindow(host, title, tabs, active, w, h, body, left, top, scale) {
  const win = document.createElement("div");
  win.className = "imgui";
  win.style.cssText = `left:${left}px;top:${top}px;width:${w}px;height:${h}px;transform:scale(${scale})`;
  const tabHtml = tabs.map((t) => `<div class="imgui-tab${t === active ? " active" : ""}">${t}</div>`).join("");
  win.innerHTML = `<div class="imgui-title">${title}<span class="x">×</span></div>
    <div class="imgui-body"><div class="imgui-tabs">${tabHtml}</div>${body}</div>`;
  host.appendChild(win);
  return win;
}

const SETTINGS_TITLE = "Inventory Search Bar v1.9.8.1"; // "Inventory Search Bar v" + assembly version (csproj 1.9.8.1)
const SETTINGS_TABS = ["General", "Keybind", "Style", "Offsets"];
const SETTINGS_SIZE = { General: 196, Keybind: 148, Style: 148, Offsets: 254 }; // width is always 236

function settingsBody(tab) {
  switch (tab) {
    case "General":
      return `<div style="height:4px"></div>` +
        chk(true, "Automatically clear search") +
        chk(false, "Automatically focus search bar") +
        chk(true, "Highlight tabs") +
        `<div style="height:16px"></div><div class="imgui-button" style="width:220px">Edit Filters</div>`;
    case "Keybind":
      return `<div style="height:4px"></div>` +
        inp(100, "Ctrl + F", "Keybind") + chk(true, "Keybind only") + chk(false, "Keybind Passthrough");
    case "Style":
      return `<div style="height:4px"></div>` +
        inp(80, "100", "Search Bar Width") +
        swatch("#1a1a1a", "Search Bar Background Color") +
        swatch("#ffffff", "Search Bar Text Color");
    case "Offsets":
      return `<div style="height:4px"></div>` + [
        ["20", "Normal Inventory"], ["0", "Large Inventory"], ["0", "Largest Inventory"],
        ["0", "Chocobo Saddle"], ["18", "Retainer Inventory"], ["0", "Large Retainer Inventory"], ["30", "Armoury"],
      ].map(([v, l]) => inp(50, v, l)).join("");
  }
}

function renderSettings(host, tab, left, top, scale) {
  return imguiWindow(host, SETTINGS_TITLE, SETTINGS_TABS, tab, 236, SETTINGS_SIZE[tab], settingsBody(tab), left, top, scale);
}

const FILTERS_TITLE = "Inventory Search Bar Filters";
const FILTERS_TABS = ["General", ...ISB.filters.map((f) => f.name)];

// Filter tab tooltips = each filter's HelpText with the default tags filled in
const FILTER_HELP = {
  Name: "Allow to filter items by checking if their name contains the search term.\nExamples: 'name:Materia', 'n:token'.",
  Job: "Allow to filter items by checking if they are usable by a specific job.\nExamples: 'job:BLM', 'j:war'.",
  Type: "Allow to filter items by checking if their type contains the search term.\nExamples: 'type:Medicine', 't:ingredient', 'type:necklace'.",
  Level: "Allow to filter items by checking if their level requirement.\nExamples: 'level:60', 'l:>=70', 'level:=90'.",
  Tradable: "Allow to filter items by checking if they're tradable.\nExamples: 'tradable:true', 'tradable:y', 'trade:1'.",
};

function filtersBody(tab) {
  if (tab === "General") {
    return inp(20, " ", "Search terms separator") + inp(20, ":", "Filter tag separator");
  }
  const f = ISB.filters.find((x) => x.name === tab);
  return chk(f.enabled, "Enabled") + chk(f.needsTag, "Requires Tag") + inp(100, f.tag, "Tag") + inp(100, f.abbr, "Abbreviated tag");
}

function renderFilters(host, tab, left, top, scale) {
  return imguiWindow(host, FILTERS_TITLE, FILTERS_TABS, tab, 236, 175, filtersBody(tab), left, top, scale);
}
