// BI-Perk-Extension Route-1 Verification Probe (LevelGenerationState channel).
// Default silent: NEVER sends any RPC on startup. Only acts on manual hotkeys.
// Never modifies save files, equipped perks, loadouts, or gameplay state.
//
// Hotkeys:
//   F8  - Read-only snapshot of all players' LevelGenerationState + codec self-test
//   F9  - Send short controlled test string via Server_SetGenerationStatus + 1s verify
//   F10 - Send real local equipped perks encoded as BIP1|<ObjName>:<Rank>,... + 1s verify
//   F11 - Clear LevelGenerationState back to "" (fraction 1.0) + 1s verify
//
// Install as: ue4ss/mods/BI-GenState-Probe/js/main.js (restart game to load)

const LOG = "[BI-GEN-PROBE] ";
const PREFIX = "BIP1|";
const MAX_SAFE_ITEMS = 24;

function sanitizeToken(raw) {
    if (raw === null || raw === undefined) return "";
    return String(raw).replace(/[|,:;\r\n\t ]+/g, "").trim();
}

function encodePerksPayload(entries) {
    if (!Array.isArray(entries) || entries.length === 0) {
        return PREFIX + "NONE";
    }
    const parts = [];
    const seen = new Set();
    for (let i = 0; i < entries.length && parts.length < MAX_SAFE_ITEMS; i++) {
        const item = entries[i];
        if (!item) continue;
        const name = sanitizeToken(item.objectName || item.name);
        if (!name || seen.has(name)) continue;
        seen.add(name);
        const rankNum = Number.isFinite(Number(item.rank)) ? Math.max(0, Math.floor(Number(item.rank))) : 0;
        parts.push(name + ":" + rankNum);
    }
    if (parts.length === 0) return PREFIX + "NONE";
    return PREFIX + parts.join(",");
}

function decodePerksPayload(raw) {
    if (typeof raw !== "string" || !raw.startsWith(PREFIX)) {
        return { matched: false, kind: "foreign", entries: [] };
    }
    const body = raw.slice(PREFIX.length).trim();
    if (!body || body === "NONE") {
        return { matched: true, kind: "empty", entries: [] };
    }
    if (body.startsWith("TEST|")) {
        return { matched: true, kind: "test", token: body, entries: [] };
    }
    const tokens = body.split(",");
    const entries = [];
    for (let i = 0; i < tokens.length && entries.length < MAX_SAFE_ITEMS; i++) {
        const tok = tokens[i].trim();
        if (!tok) continue;
        const sep = tok.lastIndexOf(":");
        if (sep <= 0) continue;
        const objectName = sanitizeToken(tok.slice(0, sep));
        const rankStr = tok.slice(sep + 1).trim();
        const rank = /^\d+$/.test(rankStr) ? parseInt(rankStr, 10) : 0;
        if (!objectName) continue;
        entries.push({ objectName, rank });
    }
    return { matched: true, kind: "perks", entries };
}

function resolveDecodedPerks(decoded, perkMap) {
    const resolved = [];
    const missing = [];
    if (!decoded || !Array.isArray(decoded.entries)) {
        return { resolved, missing };
    }
    for (const entry of decoded.entries) {
        const asset = perkMap && typeof perkMap.get === "function" ? perkMap.get(entry.objectName) : null;
        if (asset) {
            resolved.push({ objectName: entry.objectName, rank: entry.rank, asset });
        } else {
            missing.push(entry.objectName);
        }
    }
    return { resolved, missing };
}

// Export pure functions for offline Node.js unit tests without touching UE4SSL runtime globals.
if (typeof module !== "undefined" && module.exports) {
    module.exports = {
        PREFIX,
        encodePerksPayload,
        decodePerksPayload,
        resolveDecodedPerks,
    };
} else {
    // =========================================================================
    // UE4SSL Runtime Probe
    // =========================================================================
    function log(message) { print(LOG + message); }

    function valid(object) {
        if (!object) return false;
        try { return object.IsValid(); } catch (_) { return false; }
    }

    function read(object, property) {
        if (!object) return null;
        try { return GetProperty(object, property); } catch (_) {}
        try { return object[property]; } catch (_) { return null; }
    }

    function invoke(object, name, ...args) {
        if (!valid(object)) return null;
        try {
            if (typeof __umgDispatchSync === "function") {
                return __umgDispatchSync(object, name, ...args);
            }
            return CallFunction(object, name, ...args);
        } catch (error) {
            log("invoke " + name + " failed: " + error);
            return null;
        }
    }

    function shortName(object) {
        if (!valid(object)) return "";
        try {
            const sysLib = StaticFindObject("/Script/Engine.Default__KismetSystemLibrary");
            const n = invoke(sysLib, "GetObjectName", object);
            if (n) return String(n);
        } catch (_) {}
        try {
            const n = object.GetName();
            if (n) return String(n);
        } catch (_) {}
        try {
            const full = String(object.GetFullName() || "");
            const dot = full.lastIndexOf(".");
            return dot >= 0 ? full.slice(dot + 1) : full;
        } catch (_) {}
        return "";
    }

    function textOf(value) {
        if (typeof value === "string") return value;
        if (value && typeof value.text === "string") return value.text;
        if (value && typeof value.Text === "string") return value.Text;
        if (value === null || value === undefined) return "";
        try {
            const s = String(value);
            return s === "[object Object]" ? "" : s;
        } catch (_) {
            return "";
        }
    }

    function localController() {
        try {
            const gsLib = StaticFindObject("/Script/Engine.Default__GameplayStatics");
            const worlds = FindAllOf("World") || [];
            for (const world of worlds) {
                const pc = invoke(gsLib, "GetPlayerController", world, 0);
                if (valid(pc)) return pc;
            }
        } catch (error) {
            log("localController failed: " + error);
        }
        return null;
    }

    function getMapName(pc) {
        try {
            const world = invoke(pc, "GetWorld") || read(pc, "World");
            if (valid(world)) {
                const name = textOf(invoke(world, "GetMapName"));
                if (name) return name;
            }
        } catch (_) {}
        return "<unknown>";
    }

    function getAvailablePerkCatalog() {
        const perkLib = StaticFindObject("/Script/FSD.Default__PerkFunctionLibrary");
        const map = new Map();
        const list = [];
        if (!valid(perkLib)) {
            log("WARNING: Default__PerkFunctionLibrary not found");
            return { list, map };
        }
        const available = invoke(perkLib, "GetAvailablePerks") || [];
        for (let i = 0; i < available.length; i++) {
            const asset = available[i];
            if (!valid(asset)) continue;
            const objName = shortName(asset);
            if (!objName) continue;
            map.set(objName, asset);
            list.push({
                objectName: objName,
                title: textOf(read(asset, "Title")),
                equippable: read(asset, "bIsEquippable"),
                asset,
            });
        }
        return { list, map };
    }

    function readLocalEquippedPerks(pc, localPS) {
        const perkLib = StaticFindObject("/Script/FSD.Default__PerkFunctionLibrary");
        if (!valid(perkLib) || !valid(localPS)) return [];
        const charId = invoke(localPS, "GetSelectedCharacterID");
        if (!valid(charId)) return [];
        const rawPerks = invoke(perkLib, "GetCharacterEquippedPerks", pc, charId) || [];
        const entries = [];
        for (let i = 0; i < rawPerks.length; i++) {
            const asset = rawPerks[i];
            if (!valid(asset)) continue;
            if (read(asset, "bIsEquippable") === false) continue;
            const objName = shortName(asset);
            const rank = invoke(asset, "GetCurrentRank", pc);
            const title = textOf(read(asset, "Title"));
            const usage = invoke(asset, "GetUsageType");
            entries.push({
                objectName: objName,
                rank: typeof rank === "number" ? rank : 0,
                title,
                usage,
            });
        }
        return entries;
    }

    function hhmmss() {
        const d = new Date();
        const pad = n => String(n).padStart(2, "0");
        return pad(d.getHours()) + pad(d.getMinutes()) + pad(d.getSeconds());
    }

    function snapshot(reason) {
        log("===== SNAPSHOT [" + reason + "] " + new Date().toISOString() + " =====");
        const pc = localController();
        if (!valid(pc)) {
            log("no valid local PlayerController");
            return;
        }
        const localPS = read(pc, "PlayerState");
        const gameFuncLib = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
        const gs = invoke(gameFuncLib, "GetFSDGameState", pc);
        const onSpaceRig = valid(localPS) ? read(localPS, "IsOnSpaceRig") : null;
        const isServer = valid(localPS) ? read(localPS, "bIsServer") : null;
        log("context map=" + JSON.stringify(getMapName(pc))
            + " isServer=" + JSON.stringify(isServer)
            + " isOnSpaceRig=" + JSON.stringify(onSpaceRig));

        const catalog = getAvailablePerkCatalog();
        log("GetAvailablePerks count=" + catalog.list.length
            + " sample=" + JSON.stringify(catalog.list.slice(0, 5).map(x => x.objectName)));

        const localEntries = readLocalEquippedPerks(pc, localPS);
        const encodedLocal = encodePerksPayload(localEntries);
        const rtDecoded = decodePerksPayload(encodedLocal);
        const rtResolved = resolveDecodedPerks(rtDecoded, catalog.map);
        log("localEquipped count=" + localEntries.length
            + " encodedLen=" + encodedLocal.length
            + " payload=" + JSON.stringify(encodedLocal)
            + " roundTripResolved=" + rtResolved.resolved.length
            + " missing=" + JSON.stringify(rtResolved.missing));

        const players = valid(gs) ? (read(gs, "PlayerArray") || []) : [];
        log("PlayerArray count=" + players.length);
        for (let i = 0; i < players.length; i++) {
            const ps = players[i];
            if (!valid(ps)) continue;
            const isSelf = valid(localPS) && shortName(ps) === shortName(localPS);
            const pName = textOf(invoke(ps, "GetPlayerName")) || textOf(read(ps, "PlayerNamePrivate"));
            const pServer = read(ps, "bIsServer");
            const pSpaceRig = read(ps, "IsOnSpaceRig");
            const pInMission = read(ps, "IsInMission");
            const hasGen = read(ps, "HasGeneratedLevel");
            const frac = read(ps, "FractionLevelGenerated");
            const genState = read(ps, "LevelGenerationState");
            const genStr = genState === null || genState === undefined ? "" : String(genState);
            const sgsc = read(ps, "SaveGameStateComponent");
            const nativePerks = valid(sgsc) ? (read(sgsc, "EquippedPerks") || []) : [];

            log("  [" + i + "]" + (isSelf ? " (LOCAL)" : " (REMOTE)")
                + " name=" + JSON.stringify(pName)
                + " isServer=" + JSON.stringify(pServer)
                + " spaceRig=" + JSON.stringify(pSpaceRig)
                + " inMission=" + JSON.stringify(pInMission)
                + " hasGen=" + JSON.stringify(hasGen)
                + " frac=" + JSON.stringify(frac)
                + " nativePerks=" + nativePerks.length
                + " genStateLen=" + genStr.length
                + " genState=" + JSON.stringify(genStr));

            if (genStr.startsWith(PREFIX)) {
                const dec = decodePerksPayload(genStr);
                if (dec.kind === "perks") {
                    const res = resolveDecodedPerks(dec, catalog.map);
                    const summary = res.resolved.map(r => {
                        const title = textOf(read(r.asset, "Title")) || r.objectName;
                        return title + "(R" + r.rank + ")";
                    });
                    log("    decoded kind=perks resolved=" + res.resolved.length
                        + " missing=" + JSON.stringify(res.missing)
                        + " perks=" + JSON.stringify(summary));
                } else {
                    log("    decoded kind=" + dec.kind + " raw=" + JSON.stringify(genStr));
                }
            }
        }
        log("===== END SNAPSHOT [" + reason + "] =====");
    }

    function sendGenState(tag, payload) {
        const pc = localController();
        if (!valid(pc)) {
            log("send[" + tag + "] aborted: no local PlayerController");
            return;
        }
        const localPS = read(pc, "PlayerState");
        const beforeState = valid(localPS) ? read(localPS, "LevelGenerationState") : null;
        const beforeFrac = valid(localPS) ? read(localPS, "FractionLevelGenerated") : null;
        log("send[" + tag + "] calling Server_SetGenerationStatus len=" + payload.length
            + " payload=" + JSON.stringify(payload)
            + " (before genState=" + JSON.stringify(beforeState)
            + " frac=" + JSON.stringify(beforeFrac) + ")");
        invoke(pc, "Server_SetGenerationStatus", payload, 1.0);
        log("send[" + tag + "] RPC returned; scheduling +1000ms verification snapshot");
        setTimeout(function() {
            try { snapshot("after-" + tag); }
            catch (err) { log("after-" + tag + " snapshot error: " + err); }
        }, 1000);
    }

    try {
        RegisterKeyBind("F8", function() {
            try { snapshot("manual-F8"); }
            catch (err) { log("F8 failed: " + err + "\n" + (err.stack || "")); }
        });
        RegisterKeyBind("F9", function() {
            try { sendGenState("F9-short", PREFIX + "TEST|" + hhmmss()); }
            catch (err) { log("F9 failed: " + err + "\n" + (err.stack || "")); }
        });
        RegisterKeyBind("F10", function() {
            try {
                const pc = localController();
                const localPS = valid(pc) ? read(pc, "PlayerState") : null;
                const entries = readLocalEquippedPerks(pc, localPS);
                const payload = encodePerksPayload(entries);
                sendGenState("F10-perks", payload);
            } catch (err) {
                log("F10 failed: " + err + "\n" + (err.stack || ""));
            }
        });
        RegisterKeyBind("F11", function() {
            try { sendGenState("F11-clear", ""); }
            catch (err) { log("F11 failed: " + err + "\n" + (err.stack || "")); }
        });
        log("loaded (silent). Hotkeys: F8=snapshot, F9=write test, F10=write local perks, F11=clear");
    } catch (error) {
        log("hotkey registration failed: " + error);
    }
}
