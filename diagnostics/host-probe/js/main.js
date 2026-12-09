// Build Inspector perk extension - HOST-SIDE READ-ONLY PROBE.
// Purpose: decide whether the host can read a remote (unmodded) player's
// equipped perks natively. This module never writes game state, never equips
// perks, never sends gameplay RPCs and never touches save files.
//
// Press F8 in game to dump a snapshot into UE4SS.log with prefix [BI-HOST-PROBE].
// Install as: ue4ss/mods/BI-Host-Probe/js/main.js  (restart required to load)

const LOG = "[BI-HOST-PROBE] ";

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
    } catch (_) {}
    try { return CallFunction(object, name, ...args); } catch (_) { return null; }
}

function guidText(guid) {
    if (!guid) return "<none>";
    try { return [guid.A, guid.B, guid.C, guid.D].join(":"); } catch (_) {}
    return "<unreadable>";
}

function textOf(value) {
    if (typeof value === "string") return value;
    if (value && typeof value.text === "string") return value.text;
    if (value && typeof value.Text === "string") return value.Text;
    try {
        const result = String(value);
        if (result && result !== "[object Object]") return result;
    } catch (_) {}
    return "";
}

function localController() {
    try {
        const library = StaticFindObject("/Script/Engine.Default__GameplayStatics");
        const worlds = FindAllOf("World") || [];
        for (const world of worlds) {
            const controller = invoke(library, "GetPlayerController", world, 0);
            if (valid(controller)) return controller;
        }
    } catch (error) { log("controller discovery failed: " + error); }
    return null;
}

function mapName(controller) {
    try {
        const world = invoke(controller, "GetWorld") || read(controller, "World");
        if (valid(world)) {
            const name = textOf(invoke(world, "GetMapName"));
            if (name) return name;
            return fullName(world);
        }
    } catch (_) {}
    return "<unknown>";
}

function findControllerForState(state) {
    const wanted = fullName(state);
    const classes = ["BP_PlayerController_SpaceRig_C", "BP_NetworkPlayerController_C",
        "FSDPlayerController", "BP_PlayerController_C"];
    for (const name of classes) {
        let controllers = [];
        try { controllers = FindAllOf(name) || []; } catch (_) {}
        for (const controller of controllers) {
            if (!valid(controller)) continue;
            const owned = read(controller, "PlayerState");
            if (valid(owned) && fullName(owned) === wanted) return controller;
        }
    }
    return null;
}

function perkItemText(perkData, index) {
    const rank = read(perkData, "Rank");
    const asset = read(perkData, "Perk");
    if (!valid(asset)) {
        return "perk[" + index + "] rank=" + JSON.stringify(rank) + " asset=<invalid>";
    }
    const title = textOf(read(asset, "Title"));
    const equippable = read(asset, "bIsEquippable");
    let usage = "";
    try { usage = String(invoke(asset, "GetUsageType")); } catch (_) {}
    return "perk[" + index + "] rank=" + JSON.stringify(rank)
        + " title=" + JSON.stringify(title)
        + " equippable=" + JSON.stringify(equippable)
        + " usage=" + JSON.stringify(usage)
        + " guid=" + guidText(read(asset, "SavegameID"))
        + " asset=" + fullName(asset);
}

function describePerkArray(label, array) {
    if (array === null || array === undefined) {
        log("  " + label + "=<null>");
        return 0;
    }
    const isArray = Array.isArray(array);
    const length = typeof array.length === "number" ? array.length : -1;
    log("  " + label + " type=" + typeof array + " isArray=" + isArray + " length=" + length);
    if (!isArray) return 0;
    for (let i = 0; i < array.length; i++) log("    " + perkItemText(array[i], i));
    return length;
}

function describeUsageComponent(controller) {
    if (!valid(controller)) { log("  controller=<invalid>"); return; }
    const component = read(controller, "PerkUsageComponent");
    if (!valid(component)) {
        log("  PerkUsageComponent=<unavailable> controller=" + fullName(controller));
        return;
    }
    const usage = read(component, "PerkUsageReplicated");
    log("  PerkUsageComponent=" + fullName(component));
    if (!usage || typeof usage.length !== "number") {
        log("    PerkUsageReplicated=<unreadable> " + JSON.stringify(usage));
        return;
    }
    log("    PerkUsageReplicated length=" + usage.length);
    for (let i = 0; i < usage.length; i++) {
        const entry = usage[i];
        const asset = read(entry, "Perk");
        const title = textOf(read(asset, "Title"));
        log("    usage[" + i + "] count=" + JSON.stringify(read(entry, "UsedCount"))
            + " title=" + JSON.stringify(title)
            + " asset=" + fullName(asset));
    }
}

function inspectPlayer(state, index, localState) {
    if (!valid(state)) return null;
    const isLocal = fullName(state) === fullName(localState);
    const component = read(state, "SaveGameStateComponent");
    const character = read(state, "PlayerCharacter");
    const selected = read(state, "SelectedCharacter");
    const controller = findControllerForState(state);
    const name = textOf(invoke(state, "GetPlayerName")) || "<unnamed>";

    log("player[" + index + "] name=" + JSON.stringify(name)
        + " local=" + isLocal
        + " isServer=" + JSON.stringify(read(state, "bIsServer"))
        + " onSpaceRig=" + JSON.stringify(read(state, "IsOnSpaceRig"))
        + " state=" + fullName(state));
    log("  character=" + fullName(character) + " selected=" + fullName(selected));
    log("  controller=" + fullName(controller));

    if (!valid(component)) {
        log("  SaveGameStateComponent=<unavailable>");
        return { name, isLocal, component: false, perkCount: 0 };
    }

    const perkCount = describePerkArray("EquippedPerks", read(component, "EquippedPerks"));
    // Control: this array IS replicated, so it should be populated on the host
    // for remote players even when EquippedPerks is not.
    const upgrades = read(component, "ItemUpgradeSelections");
    log("  control.ItemUpgradeSelections length="
        + (upgrades && typeof upgrades.length === "number" ? upgrades.length : "<unreadable>"));
    log("  control.EquippedLoadout=" + JSON.stringify(read(component, "EquippedLoadout")));
    log("  control.Credits=" + JSON.stringify(read(component, "Credits"))
        + " PlayerProgress=" + JSON.stringify(read(component, "PlayerProgress")));
    const stats = read(component, "CharacterStats");
    log("  control.CharacterStats length="
        + (stats && typeof stats.length === "number" ? stats.length : "<unreadable>"));

    describeUsageComponent(controller);
    return { name, isLocal, component: true, perkCount, controller };
}

function inspectLocalSave(controller, localState) {
    try {
        const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
        const save = invoke(library, "GetFSDSaveGame", controller);
        if (!valid(save)) { log("localSave=<unavailable>"); return; }
        const selected = read(localState, "SelectedCharacter");
        const loadouts = read(save, "EquippedPerkLoadouts") || [];
        let selectedIndex = 0;
        try {
            const id = read(selected, "CharacterID");
            const value = invoke(save, "GetSelectedLoadoutIndex", id);
            if (typeof value === "number" && value >= 0) selectedIndex = value;
        } catch (_) {}
        log("localSave=" + fullName(save) + " loadoutCount=" + (loadouts.length || 0)
            + " selectedIndex=" + selectedIndex);
        if (loadouts[selectedIndex]) {
            log("  localLoadout=" + JSON.stringify(read(loadouts[selectedIndex], "CharacterPerks")));
        }
    } catch (error) { log("localSave inspection failed: " + error); }
}

function describeAssetArray(label, assets) {
    if (!assets || typeof assets.length !== "number") {
        log("  " + label + "=<unreadable> " + describeValue(assets));
        return;
    }
    log("  " + label + " length=" + assets.length);
    for (let i = 0; i < assets.length; i++) {
        const asset = assets[i];
        log("    asset[" + i + "] title=" + JSON.stringify(textOf(read(asset, "Title")))
            + " guid=" + guidText(read(asset, "SavegameID"))
            + " object=" + fullName(asset));
    }
}
function describeValue(value) {
    if (value === null || value === undefined) return String(value);
    if (valid(value)) return fullName(value);
    try { return JSON.stringify(value); } catch (_) {}
    try { return String(value); } catch (_) { return "<unreadable>"; }
}
function deepCharacterSources(controller, state, index, localState) {
    if (!valid(state)) return;
    const isLocal = fullName(state) === fullName(localState);
    const name = textOf(invoke(state, "GetPlayerName")) || "<unnamed>";
    const character = read(state, "PlayerCharacter");
    const selected = read(state, "SelectedCharacter");
    let characterId = invoke(state, "GetSelectedCharacterID");
    if (!valid(characterId)) characterId = read(selected, "CharacterID");
    log("DEEP player[" + index + "] name=" + JSON.stringify(name)
        + " local=" + isLocal + " character=" + fullName(character)
        + " characterId=" + fullName(characterId));

    try {
        const perks = StaticFindObject("/Script/FSD.Default__PerkFunctionLibrary");
        const equipped = invoke(perks, "GetCharacterEquippedPerks", controller, characterId);
        describeAssetArray("library.GetCharacterEquippedPerks", equipped);
    } catch (error) { log("  library query failed: " + error); }

    if (!valid(character)) {
        log("  character unavailable; component/HUD checks skipped");
        return;
    }
    log("  HasInitializedPerks=" + JSON.stringify(read(character, "HasInitializedPerks"))
        + " BoundPerkActivationW=" + fullName(read(character, "BoundPerkActivationW")));
    try {
        const componentClass = StaticFindObject("/Script/Engine.ActorComponent");
        const components = invoke(character, "GetComponentsByClass", componentClass) || [];
        const hits = [];
        for (const component of components) {
            if (!valid(component)) continue;
            const full = fullName(component);
            if (/perk/i.test(full)) hits.push(component);
        }
        log("  character components total=" + components.length + " perkNamed=" + hits.length);
        for (const component of hits) {
            log("    component=" + fullName(component)
                + " FloatValue=" + JSON.stringify(read(component, "FloatValue"))
                + " PlayerCharacter=" + fullName(read(component, "PlayerCharacter")));
        }
    } catch (error) { log("  component query failed: " + error); }

    try {
        const statsComponent = read(character, "PawnStatsComponent");
        const stats = read(read(statsComponent, "Stats"), "Items") || [];
        log("  pawn stats component=" + fullName(statsComponent) + " items=" + stats.length);
        for (let i = 0; i < stats.length; i++) {
            log("    stat[" + i + "] name=" + fullName(read(stats[i], "PawnStat"))
                + " value=" + JSON.stringify(read(stats[i], "Value")));
        }
    } catch (error) { log("  pawn stats query failed: " + error); }
    try {
        const afflictionComponent = read(character, "PawnAfflictionComponent");
        const networked = read(read(afflictionComponent, "NetworkedAfflictions"), "Items") || [];
        log("  afflictions component=" + fullName(afflictionComponent)
            + " networkedItems=" + networked.length);
        for (let i = 0; i < networked.length; i++) {
            log("    networkedAffliction[" + i + "]="
                + fullName(read(networked[i], "Affliction")));
        }
        const active = invoke(afflictionComponent, "GetActiveAfflictions") || [];
        log("  GetActiveAfflictions length=" + active.length);
        for (let i = 0; i < active.length; i++) {
            log("    activeAffliction[" + i + "]=" + fullName(active[i]));
        }
    } catch (error) { log("  affliction query failed: " + error); }

    try {
        const widgets = [];
        const seen = new Set();
        for (const className of ["PerkHUDWidget", "PerkHUDIconWidget", "PerkHUDActivationWidget"]) {
            for (const widget of FindAllOf(className) || []) {
                if (!valid(widget)) continue;
                const key = fullName(widget);
                if (seen.has(key)) continue;
                seen.add(key);
                widgets.push(widget);
            }
        }
        let matched = 0;
        for (const widget of widgets) {
            const ownerCharacter = invoke(widget, "GetCharacter");
            if (!valid(ownerCharacter) || fullName(ownerCharacter) !== fullName(character)) continue;
            matched++;
            const asset = read(widget, "PerkAsset");
            log("    HUD widget=" + fullName(widget)
                + " title=" + JSON.stringify(textOf(read(asset, "Title")))
                + " asset=" + fullName(asset));
        }
        log("  perk HUD widgets scanned=" + widgets.length + " matchedCharacter=" + matched);
    } catch (error) { log("  HUD query failed: " + error); }
}
let deepProbeActive = false;
function queueDeepCharacterSources(controller, states, localState) {
    if (deepProbeActive) { log("deep probe already active; skipped"); return; }
    deepProbeActive = true;
    let index = 0;
    function next() {
        if (index >= states.length) {
            deepProbeActive = false;
            log("===== deep source probe complete =====");
            return;
        }
        const current = index++;
        // Queue first so a script-budget interruption cannot stall later players.
        setTimeout(next, 0);
        try { deepCharacterSources(controller, states[current], current, localState); }
        catch (error) { log("deep player probe failed: " + error); }
    }
    next();
}

function snapshot(reason) {
    const stamp = new Date().toISOString();
    log("===== snapshot (" + (reason || "manual") + ") " + stamp + " =====");
    const controller = localController();
    if (!valid(controller)) { log("no local controller; abort"); return; }
    const localState = read(controller, "PlayerState");
    const isServer = read(localState, "bIsServer") === true;
    log("map=" + mapName(controller) + " controller=" + fullName(controller));
    log("mode=" + (isServer ? "HOST" : "CLIENT")
        + " localState=" + fullName(localState)
        + " bIsServer=" + JSON.stringify(read(localState, "bIsServer")));

    const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
    const gameState = invoke(library, "GetFSDGameState", controller);
    let states = read(gameState, "PlayerArray");
    if (!states || typeof states.length !== "number" || !states.length) {
        states = (FindAllOf("FSDPlayerState") || []).concat(FindAllOf("BP_PlayerState_SpaceRig_C") || []);
    }
    const unique = [];
    const seen = new Set();
    for (const state of states || []) {
        if (!valid(state)) continue;
        const key = fullName(state);
        if (seen.has(key)) continue;
        seen.add(key);
        unique.push(state);
    }
    log("playerCount=" + unique.length);

    const results = unique.map((state, index) => inspectPlayer(state, index, localState));
    inspectLocalSave(controller, localState);

    const localComponentPerks = results.reduce(function(total, item) {
        return total + (item && item.isLocal ? item.perkCount : 0);
    }, 0);
    log("control.localNativePerkCount=" + localComponentPerks
        + " (the same field on the local player)");

    for (const result of results) {
        if (!result || result.isLocal) continue;
        log("VERDICT remote=" + JSON.stringify(result.name)
            + " componentReplicated=" + result.component
            + " nativePerkCount=" + result.perkCount
            + (result.perkCount > 0
                ? " => NATIVE_REMOTE_PERKS_PRESENT"
                : " => NATIVE_REMOTE_PERKS_EMPTY"));
    }
    if (!isServer) {
        log("NOTE running as CLIENT: remote perk data is not expected here; "
            + "this snapshot only documents the client-side view.");
    }
    if (reason === "manual") {
        log("queueing deep native source probe for " + unique.length + " players");
        queueDeepCharacterSources(controller, unique, localState);
    }
    log("===== end snapshot =====");
}

// Auto-dump the Build Inspector widget hierarchy once per LoadoutPlayers page, so
// layout work can be based on the real UMG structure instead of guesses.
function className(object) {
    const full = fullName(object);
    const space = full.indexOf(" ");
    return space > 0 ? full.substring(0, space) : "?";
}
function shortName(object) {
    const full = fullName(object);
    const space = full.indexOf(" ");
    const tail = space >= 0 ? full.substring(space + 1) : full;
    const slash = tail.lastIndexOf(".");
    return slash >= 0 ? tail.substring(slash + 1) : tail;
}
const DUMP_MAX_DEPTH = 8;
const dumpedTrees = new Set();
function dumpWidget(widget, depth) {
    if (!valid(widget) || depth > DUMP_MAX_DEPTH) return;
    const pad = "  ".repeat(depth);
    try {
        const root = invoke(widget, "GetRootWidget");
        if (valid(root)) {
            log(pad + shortName(widget) + " [" + className(widget) + "] UserWidget");
            dumpWidget(root, depth + 1);
            return;
        }
        const slots = read(widget, "Slots");
        if (Array.isArray(slots) && slots.length) {
            log(pad + shortName(widget) + " [" + className(widget) + "] slots=" + slots.length);
            for (let i = 0; i < slots.length; i++) {
                const slot = slots[i];
                const row = read(slot, "Row");
                const column = read(slot, "Column");
                const content = read(slot, "Content");
                const pos = (typeof row === "number" || typeof column === "number")
                    ? " r" + row + "c" + column : "";
                log(pad + "  slot[" + i + "]" + pos + " -> "
                    + (valid(content) ? shortName(content) + " [" + className(content) + "]" : "<empty>"));
                dumpWidget(content, depth + 2);
            }
            return;
        }
        const content = read(widget, "Content");
        log(pad + shortName(widget) + " [" + className(widget) + "]" + (valid(content) ? "" : " (leaf)"));
        if (valid(content)) dumpWidget(content, depth + 1);
    } catch (error) { log(pad + "<dump error: " + error + ">"); }
}
function dumpLoadoutTrees() {
    let roots = [];
    try { roots = FindAllOf("LoadoutPlayers_C") || []; } catch (_) {}
    for (const root of roots) {
        if (!valid(root)) continue;
        const key = fullName(root);
        if (dumpedTrees.has(key)) continue;
        dumpedTrees.add(key);
        log("===== widget tree dump " + key + " =====");
        try { dumpWidget(root, 0); } catch (error) { log("tree dump failed: " + error); }
        try {
            const all = read(root, "AllWidgets") || [];
            for (const child of all) {
                if (!valid(child)) continue;
                if (!(child.IsA && child.IsA("UserWidget"))) continue;
                log("  childWidget " + shortName(child) + " [" + className(child) + "]");
            }
        } catch (_) {}
        log("===== end tree dump =====");
    }
}

const seenRemote = new Set();
let autoTimer = null;
function autoWatch() {
    try { dumpLoadoutTrees(); } catch (error) { log("tree dump watch failed: " + error); }
    try {
        const controller = localController();
        if (!valid(controller)) return;
        const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
        const gameState = invoke(library, "GetFSDGameState", controller);
        const states = read(gameState, "PlayerArray") || [];
        const localState = read(controller, "PlayerState");
        const locals = new Set([fullName(localState)]);
        for (const state of states) {
            if (!valid(state)) continue;
            const key = fullName(state);
            if (locals.has(key) || seenRemote.has(key)) continue;
            seenRemote.add(key);
            log("new remote player detected; auto snapshot");
            snapshot("auto:new-remote");
        }
    } catch (error) { log("auto watch failed: " + error); }
}

try {
    RegisterKeyBind("F8", function() {
        try { snapshot("manual"); }
        catch (error) { log("snapshot crashed: " + error + "\n" + (error.stack || "")); }
    });
    autoTimer = setInterval(autoWatch, 5000);
    log("loaded; press F8 in game to dump host-side perk snapshot");
    log("auto snapshot will also fire when a remote player first appears");
} catch (error) {
    log("F8 bind failed: " + error);
}
