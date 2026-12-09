// Build Inspector perk panel prototype.
// Requires the original Build Inspector and UE4SSL JavaScript runtime.
// Read-only: never equips perks, changes saves, or invokes gameplay RPCs.

const LOG = "[BI-PERKS] ";
const CLASS_PATH = "/Game/_AssemblyStorm/BuildInspector/LoadoutPlayers.LoadoutPlayers_C";
const panels = new Map();
let lastSnapshot = "";
let cachedPerkAssets = [];
const cachedPerksByGuid = new Map();
const entryCache = new Map();
const rankCache = new Map();
const RANK_TTL_MS = 3000;
let localCache = { time: 0, key: "", result: null };
const LOCAL_TTL_MS = 4000;
let baseFont = null;

function log(message) { print(LOG + message); }
function read(object, property) {
    if (!object) return null;
    try { return GetProperty(object, property); } catch (_) {}
    try { return object[property]; } catch (_) { return null; }
}
function valid(object) {
    if (!object) return false;
    try { return object.IsValid(); } catch (_) { return false; }
}
function fullName(object) {
    if (!valid(object)) return "<invalid>";
    try { return object.GetFullName(); } catch (_) {}
    try { return object.GetName(); } catch (_) {}
    return String(object);
}
function invoke(object, name, ...args) {
    if (!valid(object)) return null;
    try {
        if (typeof __umgDispatchSync === "function") {
            return __umgDispatchSync(object, name, ...args);
        }
        return CallFunction(object, name, ...args);
    } catch (_) { return null; }
}
function sameGuid(a, b) {
    return a && b && a.A === b.A && a.B === b.B && a.C === b.C && a.D === b.D;
}
function widgetClass(name) {
    return StaticFindObject("/Script/UMG." + name);
}
function makeWidget(owner, name) {
    const cls = widgetClass(name);
    if (!cls) throw new Error("Missing UMG class " + name);
    const widget = NewUObject(cls, owner);
    if (!valid(widget)) throw new Error("Cannot create " + name);
    return widget;
}
function dispatch(object, name, ...args) {
    try {
        if (typeof __umgDispatchSync === "function") {
            return __umgDispatchSync(object, name, ...args);
        }
        return CallFunction(object, name, ...args);
    } catch (error) {
        log(name + " failed: " + error);
        return null;
    }
}
function rootOf(owner) {
    try { return CallFunction(owner, "GetRootWidget"); } catch (_) {}
    const tree = read(owner, "WidgetTree");
    return read(tree, "RootWidget");
}
let controllerCache = { time: 0, controller: null };
function localController() {
    const now = Date.now();
    if (controllerCache.controller && valid(controllerCache.controller)
        && now - controllerCache.time < 2000) {
        return controllerCache.controller;
    }
    const world = FindAllOf("World") || [];
    const library = StaticFindObject("/Script/Engine.Default__GameplayStatics");
    for (const item of world) {
        const pc = invoke(library, "GetPlayerController", item, 0);
        if (valid(pc)) {
            controllerCache = { time: now, controller: pc };
            return pc;
        }
    }
    const names = ["BP_PlayerController_SpaceRig_C", "BP_NetworkPlayerController_C"];
    for (const name of names) {
        const controllers = FindAllOf(name) || [];
        for (const controller of controllers) {
            if (invoke(controller, "IsLocalController")) {
                controllerCache = { time: now, controller };
                return controller;
            }
        }
    }
    return null;
}
function localSave(controller) {
    const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
    return invoke(library, "GetFSDSaveGame", controller);
}
function characterID(state) {
    const id = invoke(state, "GetSelectedCharacterID");
    if (valid(id)) return id;
    const selected = read(state, "SelectedCharacter");
    return read(selected, "CharacterID");
}
function getPerkAssets(controller) {
    if (cachedPerkAssets.length) return cachedPerkAssets;
    const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
    const gameData = invoke(library, "GetFSDGameData", controller);
    const perkData = invoke(gameData, "GetPerkData");
    const assets = read(perkData, "PerkAssets");
    cachedPerkAssets = Array.isArray(assets) ? assets.filter(asset => valid(asset)) : [];
    for (const asset of cachedPerkAssets) {
        const id = read(asset, "SavegameID");
        if (id) cachedPerksByGuid.set(guidKey(id), asset);
    }
    return cachedPerkAssets;
}
function guidKey(guid) {
    return guid ? [guid.A, guid.B, guid.C, guid.D].join(",") : "";
}
function perkFromGuid(assets, guid) {
    return cachedPerksByGuid.get(guidKey(guid)) || null;
}
function textOf(value, fallback) {
    if (typeof value === "string" && value) return value;
    if (value && typeof value.text === "string") return value.text;
    if (value && typeof value.Text === "string") return value.Text;
    try {
        const result = String(value);
        if (result && result !== "[object Object]") return result;
    } catch (_) {}
    return fallback || "Unknown perk";
}
function usageText(asset) {
    const usage = invoke(asset, "GetUsageType");
    if (usage === 1 || String(usage).includes("Active")) return "Active";
    if (usage === 0 || String(usage).includes("Passive")) return "Passive";
    return "Perk";
}
function rankOf(asset, controller) {
    const key = fullName(asset);
    const now = Date.now();
    const cached = rankCache.get(key);
    if (cached && now - cached.time < RANK_TTL_MS) return cached.rank;
    let rank = invoke(asset, "GetCurrentRank", controller);
    if (typeof rank !== "number" || rank < 0) rank = cached ? cached.rank : 0;
    rankCache.set(key, { rank, time: now });
    return rank;
}
function localPerks(controller, state, assets) {
    const save = localSave(controller);
    const id = characterID(state);
    if (!valid(save) || !valid(id)) return { source: "local", available: false, entries: [] };
    let index = invoke(save, "GetSelectedLoadoutIndex", id);
    if (typeof index !== "number" || index < 0) index = 0;
    const cacheKey = fullName(state) + "|" + fullName(id) + "|" + fullName(save) + "|" + index;
    const now = Date.now();
    if (localCache.result && localCache.key === cacheKey && now - localCache.time < LOCAL_TTL_MS) {
        return localCache.result;
    }
    const loadouts = read(save, "EquippedPerkLoadouts") || [];
    const wanted = read(id, "SavegameID");
    const containers = [];
    if (loadouts[index]) containers.push(loadouts[index]);
    const current = read(save, "EquippedPerks");
    if (current) containers.push(current);
    let result = { source: "local", available: false, entries: [] };
    for (const container of containers) {
        const characterEntries = read(container, "CharacterPerks") || [];
        const entries = [];
        for (const characterEntry of characterEntries) {
            if (!sameGuid(read(characterEntry, "characterID"), wanted)) continue;
            for (const guid of read(characterEntry, "PerkIDs") || []) {
                const asset = perkFromGuid(assets, guid);
                if (!asset) continue;
                const entry = makeEntry(asset, rankOf(asset, controller));
                if (entry) entries.push(entry);
            }
            if (entries.length) {
                result = { source: "local-save", available: true, entries };
                break;
            }
        }
        if (result.available) break;
    }
    localCache = { time: now, key: cacheKey, result };
    return result;
}
function plainDescription(value) {
    return textOf(value, "").replace(/<br\s*\/?\s*>/gi, "\n").replace(/<[^>]*>/g, "").trim();
}
function makeEntry(asset, rank) {
    const key = fullName(asset) + ":" + (rank || 0);
    if (entryCache.has(key)) return entryCache.get(key);
    if (read(asset, "bIsEquippable") === false) return null;
    const type = usageText(asset);
    if (type !== "Active" && type !== "Passive") return null;
    const entry = {
        asset,
        name: textOf(read(asset, "Title"), fullName(asset).split(".").pop()),
        rank: rank || 0,
        type,
        description: plainDescription(invoke(asset, "GetRankDescription", rank || 0)),
        icon: read(asset, "Icon")
    };
    entryCache.set(key, entry);
    return entry;
}
const nativeRawLog = new Map();
function nativePerks(state) {
    const saveComponent = read(state, "SaveGameStateComponent");
    const perks = read(saveComponent, "EquippedPerks") || [];
    const entries = [];
    const raw = [];
    for (const item of perks) {
        const asset = read(item, "Perk");
        const entry = makeEntry(asset, read(item, "Rank") || 0);
        const title = textOf(read(asset, "Title"), fullName(asset).split(".").pop());
        raw.push((entry ? "+" : "-") + title);
        if (entry) entries.push(entry);
    }
    // "-name" means the native entry existed but was filtered here (missing local
    // asset, non-equippable, or unknown usage type). Keep the raw evidence.
    const rawKey = raw.join("|");
    if (rawKey) {
        const owner = fullName(state);
        if (nativeRawLog.get(owner) !== rawKey) {
            nativeRawLog.set(owner, rawKey);
            log("Native raw " + owner + " => " + rawKey);
        }
    }
    return { source: "native", available: entries.length > 0, entries };
}
function collect() {
    const controller = localController();
    if (!valid(controller)) return [];
    const state = read(controller, "PlayerState");
    const isServer = read(state, "bIsServer") === true;
    const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
    const gameState = invoke(library, "GetFSDGameState", controller);
    const states = read(gameState, "PlayerArray") || (valid(state) ? [state] : []);
    const assets = getPerkAssets(controller);
    const players = [];
    const seen = new Set();
    for (const player of states) {
        if (!valid(player)) continue;
        const key = fullName(player);
        if (seen.has(key)) continue;
        seen.add(key);
        let result = nativePerks(player);
        const isLocal = fullName(player) === fullName(state);
        if (!result.available && isLocal) result = localPerks(controller, player, assets);
        if (!result.available && !isLocal && !isServer) {
            result = { source: "client", available: false, entries: [] };
        }
        let name = invoke(player, "GetPlayerName") || "Player";
        const character = characterID(player);
        const heroName = textOf(read(character, "HeroName"), "");
        const onSpaceRig = read(player, "IsOnSpaceRig") === true;
        let unavailableReason = "";
        if (!result.available && !isLocal) {
            if (!isServer) {
                unavailableReason = "原版游戏未向客机复制该玩家的特长列表；未知，不是空配置。";
            } else if (onSpaceRig) {
                unavailableReason = "大厅阶段未提供该玩家的特长数据；进入任务后重试。";
            } else {
                unavailableReason = "该玩家的原生特长数据当前不可用；可能尚未就绪。";
            }
        }
        players.push({ key, name, heroName, isLocal, isServer, onSpaceRig,
            unavailableReason, ...result });
    }
    return players;
}
function fingerprint(players) {
    return JSON.stringify(players.map(p => ({
        key: p.key, source: p.source, available: p.available,
        reason: p.unavailableReason || "",
        perks: p.entries.map(e => [e.name, e.rank, e.type])
    })));
}
function findFirstImage(widget, depth) {
    if (!valid(widget) || depth > 8) return null;
    try { if (widget.IsA("Image")) return widget; } catch (_) {}
    const slots = read(widget, "Slots") || [];
    for (const slot of slots) {
        const image = findFirstImage(read(slot, "Content"), depth + 1);
        if (image) return image;
    }
    try { if (widget.IsA("UserWidget")) return findFirstImage(rootOf(widget), depth + 1); } catch (_) {}
    return null;
}
function makePerkTooltip(owner) {
    const path = "/Game/_AssemblyStorm/BuildInspector/ItemTooltip.ItemTooltip_C";
    let type = StaticFindObject(path);
    if (!valid(type)) {
        try { type = LoadObject(path); } catch (_) {}
    }
    if (!valid(type)) throw new Error("Original ItemTooltip_C is unavailable");
    const library = StaticFindObject("/Script/UMG.Default__WidgetBlueprintLibrary");
    const template = invoke(library, "Create", owner, type, localController());
    if (!valid(template)) throw new Error("Could not create original ItemTooltip_C");
    const title = read(template, "TextBlockName");
    const description = read(template, "TextBlockDescription");
    const icon = findFirstImage(rootOf(template), 0);
    if (!valid(title) || !valid(description) || !valid(icon)) {
        throw new Error("Original tooltip controls are incomplete");
    }

    const widget = makeWidget(owner, "Border");
    const templateRoot = rootOf(template);
    if (valid(templateRoot) && templateRoot.IsA("Border")) {
        invoke(widget, "SetBrushColor", read(templateRoot, "BrushColor") || { R: 0.12, G: 0.12, B: 0.12, A: 0.92 });
    } else {
        invoke(widget, "SetBrushColor", { R: 0.12, G: 0.12, B: 0.12, A: 0.92 });
    }
    invoke(widget, "SetPadding", { Left: 8, Top: 8, Right: 8, Bottom: 8 });
    const content = makeWidget(widget, "HorizontalBox");
    const iconBox = makeWidget(content, "SizeBox");
    invoke(iconBox, "SetWidthOverride", 64);
    invoke(iconBox, "SetHeightOverride", 64);
    const iconScale = makeWidget(iconBox, "ScaleBox");
    invoke(iconScale, "SetStretch", 2);
    invoke(iconScale, "SetStretchDirection", 1);
    invoke(iconScale, "SetContent", icon);
    invoke(iconBox, "SetContent", iconScale);
    invoke(content, "AddChild", iconBox);
    const textBox = makeWidget(content, "SizeBox");
    invoke(textBox, "SetWidthOverride", 320);
    const textColumn = makeWidget(textBox, "VerticalBox");
    invoke(textColumn, "AddChild", title);
    invoke(textColumn, "AddChild", description);
    invoke(textBox, "SetContent", textColumn);
    invoke(content, "AddChild", textBox);
    invoke(widget, "SetContent", content);
    return { widget, title, description, icon };
}
function applyTooltip(tooltip, perk) {
    if (!tooltip || !perk) return;
    dispatch(tooltip.icon, "SetBrushFromTexture", perk.icon, false);
    dispatch(tooltip.title, "SetText", perk.name);
    const details = perk.type + " · Rank " + perk.rank
        + (perk.description ? "\n" + perk.description : "");
    dispatch(tooltip.description, "SetText", details);
    log("Tooltip " + perk.name + " titleText=" + invoke(tooltip.title, "GetText")
        + " descriptionLength=" + String(invoke(tooltip.description, "GetText") || "").length);
}
function ensureTooltip(panel) {
    if (panel.tooltip) return;
    panel.tooltip = makePerkTooltip(panel.owner);
    attachTooltipToRows(panel);
}
function attachTooltipToRows(panel) {
    if (!panel.tooltip) return;
    for (let ci = 0; ci < panel.cards.length; ci++) {
        const card = panel.cards[ci];
        if (!card) continue;
        for (let ri = 0; ri < card.rows.length; ri++) {
            const row = card.rows[ri];
            if (row) invoke(row.button, "SetToolTip", panel.tooltip.widget);
        }
    }
}
function showTooltip(panel, row) {
    if (!panel || panel.disposed || !row || !row.perk || !valid(panel.owner)) return;
    panel.activeRow = row;
    ensureTooltip(panel);
    applyTooltip(panel.tooltip, row.perk);
}
function hideTooltip(panel, row) {
    if (!panel || panel.disposed || (row && panel.activeRow !== row)) return;
    panel.activeRow = null;
}
function schedule(panel, callback, delay) {
    if (!panel || panel.disposed) return null;
    const id = setTimeout(function() {
        if (panel.disposed || panels.get(panel.key) !== panel) return;
        callback();
    }, delay);
    panel.timers.push(id);
    return id;
}
function disposePanel(key, panel) {
    if (!panel || panel.disposed) return;
    panel.disposed = true;
    panel.buildPending = false;
    panel.pendingPlayers = null;
    panel.activeRow = null;
    for (const id of panel.timers || []) clearTimeout(id);
    panel.timers = [];
    // Remove perk holders inserted into the original grid so reopening the page
    // never stacks duplicate strips.
    if (panel.grid && valid(panel.grid) && panel.cards) {
        for (const card of panel.cards) {
            if (card && valid(card.box)) {
                try { invoke(panel.grid, "RemoveChild", card.box); } catch (_) {}
            }
        }
    }
    panels.delete(key);
}
function disposeMatching(owner) {
    const full = fullName(owner);
    if (full === "<invalid>") return;
    const path = full.split(" ")[1] || full;
    for (const [key, panel] of panels) {
        if (key === full || key.includes(path)) disposePanel(key, panel);
    }
}
function findFont(widget, depth) {
    if (!valid(widget) || depth > 6) return null;
    try { if (widget.IsA("TextBlock")) return read(widget, "Font"); } catch (_) {}
    const slots = read(widget, "Slots") || [];
    for (const slot of slots) {
        const font = findFont(read(slot, "Content"), depth + 1);
        if (font) return font;
    }
    try {
        if (widget.IsA("UserWidget")) return findFont(rootOf(widget), depth + 1);
    } catch (_) {}
    return null;
}
function createText(owner, text, size) {
    const block = makeWidget(owner, "TextBlock");
    dispatch(block, "SetText", text);
    const font = baseFont ? Object.assign({}, baseFont, { Size: size }) : { Size: size };
    dispatch(block, "SetFont", font);
    dispatch(block, "SetColorAndOpacity", { SpecifiedColor: { R: 0.92, G: 0.95, B: 1.0, A: 1.0 } });
    return block;
}
function nextGridRow(grid) {
    let row = 0;
    try {
        const slots = read(grid, "Slots") || [];
        for (const slot of slots) {
            const value = read(slot, "Row");
            if (typeof value === "number" && value >= row) row = value + 1;
        }
    } catch (_) {}
    return row;
}
const pendingAttaches = new Set();
let latestAttachKey = "";
function attach(owner) {
    const key = fullName(owner);
    pendingAttaches.delete(key);
    if (key !== latestAttachKey || panels.has(key) || !valid(owner)) return;
    for (const [otherKey, otherPanel] of panels) {
        if (otherKey !== key) disposePanel(otherKey, otherPanel);
    }
    try {
        const border = rootOf(owner);
        if (!valid(border) || !border.IsA("Border")) {
            log("Unsupported root; original UI left unchanged");
            return;
        }
        const originalContent = invoke(border, "GetContent") || read(border, "Content");
        if (!valid(originalContent)) { log("Border content missing; original UI left unchanged"); return; }
        if (!baseFont) baseFont = findFont(originalContent, 0);

        const content = makeWidget(owner, "VerticalBox");
        const body = makeWidget(content, "HorizontalBox");
        invoke(content, "AddChild", body);
        invoke(body, "AddChild", originalContent);
        invoke(border, "SetContent", content);

        const players = collect();
        const plan = planColumnLayout(owner, originalContent, players);
        let cardParent = null;
        if (plan) {
            log("Column layout: " + plan.summary);
        } else {
            log("Column layout unavailable; using bottom strip fallback");
            cardParent = makeWidget(content, "HorizontalBox");
            invoke(content, "AddChild", cardParent);
            dispatch(cardParent, "SetVisibility", 1);
        }

        const panel = {
            owner, body, cardParent, cards: plan ? plan.cards : [],
            grid: plan ? plan.grid : null, columns: plan ? plan.columns : [],
            perkRow: plan ? plan.row : 0, mode: plan ? "grid" : "fallback",
            tooltipHost: null, tooltip: null, activeRow: null,
            disposed: false, lastSnapshot: "", key, timers: [],
            revealed: false, buildPending: true, building: false,
            pendingPlayers: players, failures: 0
        };
        panels.set(key, panel);
        panel.lastSnapshot = fingerprint(players);
        log("Data " + panel.lastSnapshot);
        buildStep(panel);
        log("Attached perk layout to " + key);
        for (const delay of [600, 1500, 3000, 6000]) {
            schedule(panel, function() { refreshPanel(panel); }, delay);
        }
    } catch (error) { log("Attach failed: " + error + "\n" + (error.stack || "")); }
}
const CARD_COUNT = 4;
const ROWS_PER_CARD = 12;
const ROWS_PER_LINE = 6;

function classToken(widget) {
    const full = fullName(widget);
    const space = full.indexOf(" ");
    return space > 0 ? full.substring(0, space) : full;
}
function findWidgetByClass(root, wanted, depth) {
    if (!valid(root) || depth > 9) return null;
    if (classToken(root) === wanted) return root;
    const slots = read(root, "Slots");
    if (Array.isArray(slots)) {
        for (const slot of slots) {
            const found = findWidgetByClass(read(slot, "Content"), wanted, depth + 1);
            if (found) return found;
        }
    }
    const content = read(root, "Content");
    if (valid(content)) {
        const found = findWidgetByClass(content, wanted, depth + 1);
        if (found) return found;
    }
    const inner = rootOf(root);
    if (valid(inner)) return findWidgetByClass(inner, wanted, depth + 1);
    return null;
}
function headerText(header) {
    try {
        const block = read(header, "TextBlockName");
        return textOf(invoke(block, "GetText"), "");
    } catch (_) { return ""; }
}
function gridSlotInfo(grid) {
    const out = [];
    let slots = [];
    try { slots = read(grid, "Slots") || []; } catch (_) {}
    for (const slot of slots) {
        const content = read(slot, "Content");
        const info = {
            slot, content,
            row: read(slot, "Row"),
            column: read(slot, "Column"),
            cls: valid(content) ? classToken(content) : "<none>",
            name: ""
        };
        if (info.cls.indexOf("LoadoutPlayerHeader") === 0) info.name = headerText(content);
        out.push(info);
    }
    return out;
}
function createCard(box) {
    dispatch(box, "SetVisibility", 1);
    const placeholder = makeWidget(box, "Border");
    invoke(placeholder, "SetBrushColor", { R: 0.16, G: 0.18, B: 0.22, A: 0.65 });
    invoke(placeholder, "SetPadding", { Left: 0, Top: 0, Right: 0, Bottom: 0 });
    const placeholderSize = makeWidget(placeholder, "SizeBox");
    invoke(placeholderSize, "SetWidthOverride", 32);
    invoke(placeholderSize, "SetHeightOverride", 32);
    const placeholderText = createText(placeholderSize, "?", 18);
    dispatch(placeholderText, "SetJustification", 1);
    dispatch(placeholderText, "SetColorAndOpacity", {
        SpecifiedColor: { R: 0.82, G: 0.86, B: 0.92, A: 1.0 }
    });
    invoke(placeholderSize, "SetContent", placeholderText);
    invoke(placeholder, "SetContent", placeholderSize);
    const placeholderSlot = invoke(box, "AddChild", placeholder);
    invoke(placeholderSlot, "SetHorizontalAlignment", 2);
    dispatch(placeholder, "SetVisibility", 1);
    const lines = [];
    for (let line = 0; line < ROWS_PER_CARD / ROWS_PER_LINE; line++) {
        const strip = makeWidget(box, "HorizontalBox");
        dispatch(strip, "SetVisibility", 1);
        invoke(box, "AddChild", strip);
        lines.push(strip);
    }
    return { box, placeholder, placeholderText, lines, rows: [], published: false };
}
// Finds the original per-player GridPanel and adds one hidden perk holder under
// each player's own column, so icons sit beneath that player's card instead of
// in one strip at the bottom of the page. Returns null when the grid cannot be
// located, in which case attach() keeps the bottom-strip fallback.
function planColumnLayout(owner, root, players) {
    let grid = null;
    try { grid = findWidgetByClass(root, "GridPanel", 0); } catch (_) {}
    if (!valid(grid)) { log("No GridPanel found in original content"); return null; }
    const infos = gridSlotInfo(grid);
    if (!infos.length) { log("GridPanel has no slots"); return null; }
    const headers = infos.filter(info => info.cls.indexOf("LoadoutPlayerHeader") === 0);
    if (headers.length) {
        const originalText = read(headers[0].content, "TextBlockName");
        const inheritedFont = read(originalText, "Font");
        if (inheritedFont) {
            baseFont = inheritedFont;
            log("Placeholder font inherited from original player header");
        }
    }
    log("Grid slots: " + infos.map(i => i.cls + "@r" + i.row + "c" + i.column).join(" | "));
    let maxRow = 0;
    for (const info of infos) {
        if (typeof info.row === "number" && info.row > maxRow) maxRow = info.row;
    }
    const columns = new Array(players.length).fill(null);
    const usedHeader = new Set();
    const usedColumn = new Set();
    for (let p = 0; p < players.length; p++) {
        const idx = headers.findIndex((h, i) => !usedHeader.has(i) && h.name && h.name === players[p].name);
        if (idx >= 0) {
            usedHeader.add(idx);
            usedColumn.add(headers[idx].column);
            columns[p] = headers[idx].column;
        }
    }
    for (let p = 0; p < players.length; p++) {
        if (columns[p] !== null) continue;
        for (let i = 0; i < headers.length; i++) {
            if (usedHeader.has(i) || usedColumn.has(headers[i].column)) continue;
            usedHeader.add(i);
            usedColumn.add(headers[i].column);
            columns[p] = headers[i].column;
            break;
        }
    }
    const row = maxRow + 1;
    const cards = [];
    let placed = 0;
    for (let p = 0; p < players.length; p++) {
        const column = columns[p];
        if (typeof column !== "number") continue;
        const box = makeWidget(owner, "VerticalBox");
        if (!valid(box)) continue;
        const card = createCard(box);
        invoke(grid, "AddChildToGrid", box, row, column);
        cards[p] = card;
        placed++;
    }
    if (!placed) { log("Could not place any perk holder in the grid"); return null; }
    return {
        grid, columns, row, cards,
        summary: "slots=" + infos.length + " headers=" + headers.length
            + " placed=" + placed + " row=" + row
            + " columns=" + JSON.stringify(columns)
    };
}
function ensureCard(panel, index) {
    if (panel.cards[index]) return panel.cards[index];
    const parent = panel.cardParent;
    if (!valid(parent)) return null;
    const box = makeWidget(parent, "VerticalBox");
    if (!valid(box)) return null;
    const card = createCard(box);
    invoke(parent, "AddChild", box);
    panel.cards[index] = card;
    log("Build card " + index);
    return card;
}
function ensureRow(panel, card, index) {
    if (card.rows[index]) return card.rows[index];
    const line = card.lines[Math.floor(index / ROWS_PER_LINE)];
    if (!line) return null;
    const button = makeWidget(line, "Border");
    SetProperty(button, "BrushColor", { R: 0, G: 0, B: 0, A: 0 });
    SetProperty(button, "Visibility", 1);
    invoke(button, "SetPadding", { Left: 0, Top: 0, Right: 0, Bottom: 0 });
    const sizeBox = makeWidget(button, "SizeBox");
    invoke(sizeBox, "SetWidthOverride", 32);
    invoke(sizeBox, "SetHeightOverride", 32);
    const icon = makeWidget(sizeBox, "Image");
    invoke(sizeBox, "SetContent", icon);
    invoke(button, "SetContent", sizeBox);
    invoke(line, "AddChild", button);
    const row = { row: button, icon, button, perk: null };
    card.rows[index] = row;
    if (panel.tooltip) invoke(button, "SetToolTip", panel.tooltip.widget);
    return row;
}
function wantedRows(panel, index) {
    const player = (panel.pendingPlayers || [])[index];
    if (!player || !player.entries) return 0;
    return Math.min(ROWS_PER_CARD, player.entries.length);
}
function nextBuildTask(panel) {
    const count = Math.max(CARD_COUNT, panel.cards.length);
    for (let index = 0; index < count; index++) {
        const wanted = wantedRows(panel, index);
        if (wanted === 0) {
            const empty = panel.cards[index];
            if (empty && !empty.published) return { index, action: "publish" };
            continue;
        }
        const card = panel.cards[index];
        if (!card) return { index, action: "card" };
        if (card.rows.length < wanted) return { index, action: "row" };
        if (!card.published) return { index, action: "publish" };
    }
    return null;
}
// Builds the strip incrementally while it stays collapsed, then reveals every
// icon in a single step. The next step is queued BEFORE creating widgets: even
// if the engine aborts this callback on a script budget interrupt, the chain
// keeps going instead of stalling with a half-built (invisible) strip.
function buildStep(panel, fromChain) {
    if (!panel || panel.disposed || !valid(panel.owner) || !panel.buildPending) return;
    // `building` only blocks a second chain started from updatePanel; the chain's
    // own continuation passes fromChain=true so it is never blocked by itself.
    if (!fromChain && panel.building) return;
    panel.building = true;
    let task = null;
    try { task = nextBuildTask(panel); }
    catch (error) {
        panel.building = false;
        log("Build plan failed: " + error);
        return;
    }
    if (!task) { finishBuild(panel); return; }
    panel.lastBuild = Date.now();
    schedule(panel, function() { buildStep(panel, true); }, 0);
    try {
        if (task.action === "card") {
            ensureCard(panel, task.index);
        } else if (task.action === "row") {
            const card = panel.cards[task.index];
            if (card) ensureRow(panel, card, card.rows.length);
        } else {
            publishCard(panel, task.index);
        }
    } catch (error) {
        panel.failures = (panel.failures || 0) + 1;
        log("Build task failed (" + task.action + " card " + task.index + "): " + error);
        if (panel.failures > 8) {
            log("Build abandoned after repeated failures");
            finishBuild(panel);
        }
    }
}
function publishCard(panel, index) {
    const card = panel.cards[index];
    if (!card) return;
    const players = panel.pendingPlayers || [];
    applyCardData(card, players[index]);
    card.published = true;
}
function syncCardLines(card, usedCount) {
    for (let line = 0; line < card.lines.length; line++) {
        const used = usedCount > line * ROWS_PER_LINE;
        dispatch(card.lines[line], "SetVisibility", used ? 0 : 1);
    }
}
function applyCardData(card, player) {
    if (!player || !player.entries) {
        for (const row of card.rows) if (row) row.perk = null;
        syncCardLines(card, 0);
        return;
    }
    const count = Math.min(card.rows.length, player.entries.length);
    for (let i = 0; i < card.rows.length; i++) {
        const row = card.rows[i];
        if (!row) continue;
        const perk = i < count ? player.entries[i] : null;
        if (!perk) {
            row.perk = null;
            dispatch(row.row, "SetVisibility", 1);
            continue;
        }
        dispatch(row.icon, "SetBrushFromTexture", perk.icon, true);
        row.perk = perk;
        dispatch(row.row, "SetVisibility", 0);
    }
    syncCardLines(card, count);
}
function syncCardVisibility(panel) {
    const players = panel.pendingPlayers || [];
    if (panel.mode === "fallback" && panel.cardParent) {
        dispatch(panel.cardParent, "SetVisibility", panel.revealed ? 0 : 1);
    }
    for (let index = 0; index < panel.cards.length; index++) {
        const card = panel.cards[index];
        if (!card) continue;
        const player = players[index];
        const usable = !!(player && player.entries && player.entries.length);
        const unknown = !!(player && !player.isLocal && !usable);
        const showCard = panel.revealed && card.published && (usable || unknown);
        if (card.placeholder) {
            dispatch(card.placeholder, "SetVisibility", showCard && unknown ? 0 : 1);
            if (unknown) {
                dispatch(card.placeholder, "SetToolTipText",
                    player.unavailableReason || "该玩家的特长数据不可用；未知，不是空配置。");
                if (!card.unknownLogged) {
                    card.unknownLogged = true;
                    log("Unknown placeholder " + player.name
                        + " text=" + (card.placeholderText
                            ? textOf(invoke(card.placeholderText, "GetText"), "") : "?")
                        + " visibility=" + JSON.stringify(invoke(card.placeholder, "GetVisibility"))
                        + " desiredSize=" + JSON.stringify(invoke(card.placeholder, "GetDesiredSize"))
                        + " font=" + (baseFont ? "inherited" : "default"));
                }
            } else {
                card.unknownLogged = false;
            }
        }
        dispatch(card.box, "SetVisibility", showCard ? 0 : 1);
    }
}
function finishBuild(panel) {
    if (!panel || panel.disposed) return;
    panel.building = false;
    panel.buildPending = false;
    try { applyPanelData(panel, panel.pendingPlayers || []); }
    catch (error) { log("Apply data failed: " + error); }
    if (!panel.revealed) panel.revealed = true;
    try { syncCardVisibility(panel); }
    catch (error) { log("Visibility sync failed: " + error); }
    log("Perk strip ready for " + panel.key + " mode=" + panel.mode);
}
function applyPanelData(panel, players) {
    for (let index = 0; index < panel.cards.length; index++) {
        const card = panel.cards[index];
        if (!card || !card.published) continue;
        applyCardData(card, players[index]);
    }
}
let currentPlayers = [];
function refreshPanel(panel) {
    if (!panel || panel.disposed || !valid(panel.owner)) return;
    currentPlayers = collect();
    updatePanel(panel, currentPlayers);
}
function updatePanel(panel, players) {
    if (!panel || panel.disposed || !valid(panel.owner)) return;
    const next = fingerprint(players);
    if (panel.lastSnapshot === next) return;
    panel.lastSnapshot = next;
    panel.pendingPlayers = players;
    log("Data " + next);
    try { applyPanelData(panel, players); }
    catch (error) { log("Update panel failed: " + error); }
    if (panel.revealed) {
        try { syncCardVisibility(panel); } catch (error) { log("Visibility sync failed: " + error); }
    }
    panel.buildPending = true;
    panel.failures = 0;
    buildStep(panel);
}
function update() {
    if (panels.size === 0) return;
    currentPlayers = collect();
    for (const [key, panel] of panels) {
        if (panel.disposed || !valid(panel.owner)) { disposePanel(key, panel); continue; }
        updatePanel(panel, currentPlayers);
        // Watchdog: a stalled build chain must never leave the strip invisible.
        if (!panel.disposed && panel.buildPending
            && Date.now() - (panel.lastBuild || 0) > 2500) {
            log("Build watchdog resume for " + key);
            panel.building = false;
            buildStep(panel, true);
        }
    }
}
function pollHover() {
    if (panels.size === 0) return;
    for (const [key, panel] of panels) {
        if (panel.disposed || !valid(panel.owner)) { disposePanel(key, panel); continue; }
        if (!panel.revealed) continue;
        let hovered = null;
        for (let ci = 0; ci < panel.cards.length && !hovered; ci++) {
            const card = panel.cards[ci];
            if (!card) continue;
            for (let ri = 0; ri < card.rows.length; ri++) {
                const row = card.rows[ri];
                if (!row || !row.perk || !valid(row.button)) continue;
                if (invoke(row.button, "IsHovered") === true) { hovered = row; break; }
            }
        }
        if (hovered) {
            if (panel.activeRow !== hovered) showTooltip(panel, hovered);
        } else if (panel.activeRow) {
            hideTooltip(panel);
        }
    }
}

try {
    const hook = RegisterBindHook(CLASS_PATH + ":Init", null, function(owner) {
        const key = fullName(owner);
        latestAttachKey = key;
        if (pendingAttaches.has(key) || panels.has(key)) return;
        pendingAttaches.add(key);
        setTimeout(function() { attach(owner); }, 0);
    });
    log("Hook registered: " + JSON.stringify(hook));
} catch (error) { log("Hook failed: " + error); }
setInterval(update, 2500);
setInterval(pollHover, 200);
try { RegisterBindHook("/Game/_AssemblyStorm/BuildInspector/LoadoutPage.LoadoutPage_C:HubPageClosed", function(page) {
    lastSnapshot = "";
    disposeMatching(page);
}, null); } catch (error) { log("Close hook unavailable: " + error); }
try { RegisterBindHook("/Game/_AssemblyStorm/BuildInspector/CharacterSelectWidget.CharacterSelectWidget_C:OnCharacterSelectionStop", function(widget) {
    lastSnapshot = "";
    disposeMatching(widget);
}, null); } catch (error) { log("Character select close hook unavailable: " + error); }
try { RegisterBindHook("/Script/UMG.UserWidget:Destruct", function(widget) {
    try { if (widget && widget.IsA && widget.IsA("LoadoutPlayers_C")) disposeMatching(widget); } catch (_) {}
}, null); } catch (error) { log("Destruct hook unavailable: " + error); }
try { RegisterLoadMapPreHook(function() {
    for (const [key, panel] of panels) disposePanel(key, panel);
    entryCache.clear();
    rankCache.clear();
    localCache = { time: 0, key: "", result: null };
    lastSnapshot = "";
}); }
catch (error) { log("Travel hook unavailable: " + error); }
RegisterKeyBind("F7", function() {
    const players = collect();
    log(JSON.stringify(players.map(p => ({ name: p.name, source: p.source, server: p.isServer,
        perks: p.entries.map(e => [e.name, e.type, e.rank]) }))));
});
log("Loaded; open H -> Build Inspector");
