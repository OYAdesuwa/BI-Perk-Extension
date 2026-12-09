// Read-only DRG Build Inspector diagnostics. No game state is mutated.
// Logs to UE4SS.log; does not write saves or invoke equipment/network functions.

function log(message) {
    print("[BI-PERK-PROBE] " + message);
}

function nameOf(object) {
    if (object === null || object === undefined) return "<null>";
    try { return object.GetFullName(); } catch (_) {}
    try { return object.GetName(); } catch (_) {}
    return String(object);
}

function read(object, property) {
    if (object === null || object === undefined) return null;
    try { return GetProperty(object, property); } catch (_) {}
    try { return object[property]; } catch (_) { return null; }
}

function valid(object) {
    if (object === null || object === undefined) return false;
    try { return object.IsValid(); } catch (_) { return false; }
}

function shortName(object) {
    const full = nameOf(object);
    const dot = full.lastIndexOf(".");
    return dot >= 0 ? full.substring(dot + 1) : full;
}

function findAll(className) {
    try {
        const result = FindAllOf(className);
        return result || [];
    } catch (error) {
        log("FindAllOf(" + className + ") failed: " + error);
        return [];
    }
}

function getController() {
    try {
        const library = StaticFindObject("/Script/Engine.Default__GameplayStatics");
        const worldContexts = findAll("World");
        for (const world of worldContexts) {
            try {
                const controller = CallFunction(library, "GetPlayerController", world, 0);
                if (valid(controller)) return controller;
            } catch (_) {}
        }
    } catch (error) { log("Controller discovery: " + error); }
    const controllers = findAll("BP_PlayerController_SpaceRig_C")
        .concat(findAll("BP_NetworkPlayerController_C"));
    for (const controller of controllers) {
        try { if (CallFunction(controller, "IsLocalController")) return controller; } catch (_) {}
    }
    return controllers[0] || null;
}

function describePerk(item, index) {
    try {
        const rank = read(item, "Rank");
        const perk = read(item, "Perk");
        const title = read(perk, "Title");
        const savegameId = read(perk, "SavegameID");
        log("  perk[" + index + "] rank=" + JSON.stringify(rank)
            + " asset=" + nameOf(perk)
            + " title=" + JSON.stringify(title)
            + " id=" + JSON.stringify(savegameId));
    } catch (error) { log("  perk[" + index + "] error=" + error); }
}

function inspectPlayer(state, index, localState) {
    if (!valid(state)) return;
    const character = read(state, "PlayerCharacter");
    const component = read(state, "SaveGameStateComponent");
    const selected = read(state, "SelectedCharacter");
    const controller = read(state, "PlayerController");
    let playerName = "";
    try { playerName = CallFunction(state, "GetPlayerName"); } catch (_) {}
    log("player[" + index + "] local=" + (nameOf(state) === nameOf(localState))
        + " state=" + nameOf(state)
        + " name=" + JSON.stringify(playerName)
        + " character=" + nameOf(character)
        + " selected=" + nameOf(selected)
        + " controller=" + nameOf(controller));
    if (!valid(component)) {
        log("  no SaveGameStateComponent");
        return;
    }
    const perks = read(component, "EquippedPerks");
    const loadout = read(component, "EquippedLoadout");
    log("  perksType=" + typeof perks + " isArray=" + Array.isArray(perks)
        + " length=" + (perks && perks.length !== undefined ? perks.length : "?")
        + " loadout=" + JSON.stringify(loadout));
    if (perks && perks.length !== undefined) {
        for (let i = 0; i < perks.length; i++) describePerk(perks[i], i);
    }
}

function getLocalState() {
    const controller = getController();
    const direct = valid(controller) ? read(controller, "PlayerState") : null;
    if (valid(direct)) return direct;
    for (const name of ["BP_PlayerState_SpaceRig_C", "FSDPlayerState", "PlayerState"]) {
        const states = findAll(name);
        if (states.length) return states[0];
    }
    return null;
}

function inspectLocalSave(controller) {
    try {
        const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
        const save = CallFunction(library, "GetFSDSaveGame", controller);
        if (!valid(save)) { log("local save unavailable"); return; }
        const perks = read(save, "EquippedPerks");
        const loadouts = read(save, "EquippedPerkLoadouts");
        const random = read(save, "RandomEquippedPerkLoadout");
        log("localSave=" + nameOf(save)
            + " perks=" + JSON.stringify(perks)
            + " loadouts=" + JSON.stringify(loadouts)
            + " random=" + JSON.stringify(random));
        const states = read(save, "CharacterSaves");
        log("characterSaves=" + JSON.stringify(states));
    } catch (error) { log("local save inspection: " + error); }
}

function inspectPerkLibrary() {
    try {
        const data = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
        const controller = getController();
        const gameData = CallFunction(data, "GetFSDGameData", controller);
        const gdPerks = read(gameData, "GDPerks");
        const assets = read(gdPerks, "PerkAssets");
        log("perkLibrary gameData=" + nameOf(gameData) + " GDPerks=" + nameOf(gdPerks)
            + " assets=" + JSON.stringify(assets));
    } catch (error) { log("perkLibrary: " + error); }
}

function snapshot() {
    try {
        log("--- snapshot " + new Date().toISOString() + " ---");
        const controller = getController();
        if (!valid(controller)) { log("no local controller"); return; }
        const localState = getLocalState();
        let states = findAll("FSDPlayerState").concat(findAll("BP_PlayerState_SpaceRig_C"));
        if (!states.length && valid(localState)) states = [localState];
        const server = read(localState, "bIsServer");
        log("bIsServer=" + JSON.stringify(server) + " controller=" + nameOf(controller) + " players=" + states.length);
        states.forEach((state, index) => inspectPlayer(state, index, localState));
        inspectLocalSave(controller);
        inspectPerkLibrary();
    } catch (error) { log("snapshot failed: " + error + "\n" + (error.stack || "")); }
}

try {
    log("loaded; API globals=" + Object.getOwnPropertyNames(globalThis).filter(key =>
        /Find|Property|Function|Key|Hook|Console|File|Write|Load|Spawn/i.test(key)).join(","));
} catch (_) {}

let remaining = 720;
const timer = setInterval(function() {
    snapshot();
    remaining--;
    if (remaining <= 0) {
        clearInterval(timer);
        log("probe finished; restart or reload the script to repeat");
    }
}, 5000);

try { RegisterKeyBind("F7", function() { snapshot(); }); }
catch (error) { log("F7 bind unavailable: " + error); }
