// Experimental host-to-client transport probe for Build Inspector perks.
// No automatic broadcast. The host must press F9 to send ONE test packet.
// Never reads or writes saves, equipped perks, loadouts, or gameplay state.
// Install on BOTH host and client as ue4ss/mods/BI-Net-Experiment/js/main.js.

const LOG = "[BI-NET-TEST] ";
const CHAT_PATH = "/Script/FSD.FSDGameState:ClientNewMessage";
const MAGIC = "BIP1|TEST";

function log(message) { print(LOG + message); }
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
        log(name + " failed: " + error);
        return null;
    }
}
function textOf(value) {
    if (typeof value === "string") return value;
    if (value && typeof value.text === "string") return value.text;
    if (value && typeof value.Text === "string") return value.Text;
    if (value === null || value === undefined) return "";
    try { return String(value); } catch (_) { return ""; }
}
function describe(value) {
    if (value === null || value === undefined) return String(value);
    if (valid(value)) return "UObject(" + fullName(value) + ")";
    if (typeof value === "string") return JSON.stringify(value.length > 240 ? value.slice(0, 240) + "…" : value);
    if (typeof value === "number" || typeof value === "boolean") return String(value);
    try {
        const seen = new Set();
        return JSON.stringify(value, function(key, item) {
            if (item && typeof item === "object") {
                if (seen.has(item)) return "<cycle>";
                seen.add(item);
            }
            return item;
        });
    } catch (_) {
        try { return String(value); } catch (_) { return "<unreadable>"; }
    }
}
function localController() {
    const library = StaticFindObject("/Script/Engine.Default__GameplayStatics");
    for (const world of FindAllOf("World") || []) {
        const controller = invoke(library, "GetPlayerController", world, 0);
        if (valid(controller)) return controller;
    }
    return null;
}
function context() {
    const controller = localController();
    if (!valid(controller)) return null;
    const state = read(controller, "PlayerState");
    const library = StaticFindObject("/Script/FSD.Default__GameFunctionLibrary");
    const gameState = invoke(library, "GetFSDGameState", controller);
    return { controller, state, gameState, isServer: read(state, "bIsServer") === true };
}
function inspectMessage(label, owner, args) {
    log(label + " owner=" + fullName(owner) + " argc=" + args.length);
    for (let i = 0; i < args.length; i++) log("  arg[" + i + "]=" + describe(args[i]));
    for (const arg of args) {
        if (!arg || typeof arg !== "object") continue;
        const message = textOf(read(arg, "Msg"));
        if (message.indexOf(MAGIC) === 0) {
            log("TEST PACKET RECEIVED msg=" + JSON.stringify(message)
                + " msgType=" + describe(read(arg, "MsgType"))
                + " sender=" + describe(read(arg, "Sender")));
        }
    }
}
function registerReceiver() {
    const pre = function(owner, ...args) { inspectMessage("ClientNewMessage pre", owner, args); };
    const post = function(owner, ...args) { inspectMessage("ClientNewMessage post", owner, args); };
    try {
        const ids = RegisterBindHook(CHAT_PATH, pre, post);
        log("receiver hook registered: " + JSON.stringify(ids));
    } catch (error) {
        log("bind receiver failed: " + error);
        try {
            const ids = RegisterHook(CHAT_PATH, pre, post);
            log("legacy receiver hook registered: " + JSON.stringify(ids));
        } catch (legacyError) {
            log("legacy receiver failed: " + legacyError);
        }
    }
}
function sendTestPacket() {
    const ctx = context();
    if (!ctx || !valid(ctx.gameState)) { log("no GameState; packet not sent"); return; }
    if (!ctx.isServer) { log("CLIENT mode: F9 never broadcasts; host must press F9"); return; }
    const message = {
        // ES_MAX / outside the two public display types. This experiment checks
        // whether the stock UI ignores it. Do not use for production traffic yet.
        MsgType: 2,
        Sender: "",
        SenderType: 4,
        Msg: MAGIC + "|" + new Date().toISOString()
    };
    log("sending one test packet " + JSON.stringify(message));
    invoke(ctx.gameState, "ClientNewMessage", message);
    log("send call returned");
}

registerReceiver();
try {
    RegisterKeyBind("F9", function() {
        try { sendTestPacket(); }
        catch (error) { log("F9 failed: " + error + "\n" + (error.stack || "")); }
    });
    log("loaded; HOST presses F9 once to send one test packet; clients only listen");
} catch (error) {
    log("F9 registration failed: " + error);
}
