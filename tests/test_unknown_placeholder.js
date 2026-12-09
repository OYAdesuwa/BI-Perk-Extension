const assert = require("assert");
const fs = require("fs");
const vm = require("vm");

const calls = [];
const context = {
    console,
    print() {},
    GetProperty(object, property) {
        return object && object[property] !== undefined ? object[property] : null;
    },
    CallFunction(object, name, ...args) {
        calls.push({ object, name, args });
        return null;
    },
    StaticFindObject() { return null; },
    FindAllOf() { return []; },
    RegisterBindHook() { return [1, 1]; },
    RegisterLoadMapPreHook() {},
    RegisterKeyBind() {},
    setInterval() { return 0; },
    setTimeout() { return 0; },
    clearTimeout() {},
    NewUObject() { throw new Error("widget creation is not used by this test"); },
    SetProperty() {},
    LoadObject() { return null; }
};
vm.createContext(context);
const source = fs.readFileSync("D:/demo/deep rock mod/perk-extension/js/main.js", "utf8");
vm.runInContext(source, context, { filename: "main.js" });

function widget(name) {
    return { name, IsValid() { return true; } };
}
function lastCall(object, name) {
    return calls.filter(call => call.object === object && call.name === name).at(-1);
}
function visibility(object) {
    const call = lastCall(object, "SetVisibility");
    return call && call.args[0];
}
function player(overrides) {
    return {
        key: "player", name: "Player", isLocal: false, isServer: false,
        available: false, entries: [], unavailableReason: "", ...overrides
    };
}
function check(label, { panel, expectedCard, expectedPlaceholder, reason }) {
    calls.length = 0;
    context.testPanel = panel;
    vm.runInContext("syncCardVisibility(testPanel)", context);
    const card = panel.cards[0];
    assert.strictEqual(visibility(card.box), expectedCard, `${label}: card visibility`);
    assert.strictEqual(visibility(card.placeholder), expectedPlaceholder, `${label}: placeholder visibility`);
    if (reason) {
        const tooltip = lastCall(card.placeholder, "SetToolTipText");
        assert(tooltip && tooltip.args[0].includes(reason), `${label}: explanation`);
    }
}
function panelFor(players, revealed = true) {
    const card = { box: widget("card"), placeholder: widget("placeholder"), published: true };
    return {
        mode: "grid", revealed, pendingPlayers: players, cards: [card],
        disposed: false, buildPending: false
    };
}

check("remote client data is unknown", {
    panel: panelFor([player({ unavailableReason: "原版游戏未向客机复制该玩家的特长列表；未知，不是空配置。" })]),
    expectedCard: 0,
    expectedPlaceholder: 0,
    reason: "未向客机复制"
});
check("remote native perks remain visible", {
    panel: panelFor([player({
        isServer: true, available: true,
        entries: [{ name: "冲刺", rank: 4, type: "Active" }]
    })]),
    expectedCard: 0,
    expectedPlaceholder: 1
});
check("local perks remain visible", {
    panel: panelFor([player({
        isLocal: true, available: true,
        entries: [{ name: "补给大师", rank: 4, type: "Passive" }]
    })]),
    expectedCard: 0,
    expectedPlaceholder: 1
});
check("local unavailable does not claim empty loadout", {
    panel: panelFor([player({ isLocal: true, available: false })]),
    expectedCard: 1,
    expectedPlaceholder: 1
});
check("unrevealed panel stays hidden", {
    panel: panelFor([player({ unavailableReason: "未知" })], false),
    expectedCard: 1,
    expectedPlaceholder: 1
});
check("host Space Rig explains mission-only data", {
    panel: panelFor([player({
        isServer: true, onSpaceRig: true,
        unavailableReason: "大厅阶段未提供该玩家的特长数据；进入任务后重试。"
    })]),
    expectedCard: 0,
    expectedPlaceholder: 0,
    reason: "进入任务后重试"
});

console.log("unknown-placeholder visibility tests: 6/6 passed");
