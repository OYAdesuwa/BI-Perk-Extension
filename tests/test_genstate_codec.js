const assert = require("assert");
const codec = require("../experiments/genstate-probe/js/main.js");

let passed = 0;
function test(name, fn) {
    fn();
    passed++;
    console.log("PASS:", name);
}

test("encode empty list produces BIP1|NONE", () => {
    assert.strictEqual(codec.encodePerksPayload([]), "BIP1|NONE");
    assert.strictEqual(codec.encodePerksPayload(null), "BIP1|NONE");
});

test("encode and decode 5 standard perks round-trip", () => {
    const input = [
        { objectName: "PRK_Resupplier", rank: 4 },
        { objectName: "PRK_Vampire", rank: 4 },
        { objectName: "PRK_BornReady", rank: 3 },
        { objectName: "PRK_IronWill", rank: 4 },
        { objectName: "PRK_Dash", rank: 4 },
    ];
    const encoded = codec.encodePerksPayload(input);
    assert.strictEqual(
        encoded,
        "BIP1|PRK_Resupplier:4,PRK_Vampire:4,PRK_BornReady:3,PRK_IronWill:4,PRK_Dash:4"
    );
    const decoded = codec.decodePerksPayload(encoded);
    assert.strictEqual(decoded.matched, true);
    assert.strictEqual(decoded.kind, "perks");
    assert.deepStrictEqual(decoded.entries, input);
});

test("encode deduplicates and sanitizes unsafe delimiters", () => {
    const encoded = codec.encodePerksPayload([
        { objectName: "PRK_Thorns", rank: 4 },
        { objectName: "PRK_Thorns", rank: 2 },
        { objectName: "PRK_Bad|Name,Test", rank: 3.9 },
    ]);
    assert.strictEqual(encoded, "BIP1|PRK_Thorns:4,PRK_BadNameTest:3");
});

test("decode ignores vanilla loading strings and empty strings", () => {
    assert.deepStrictEqual(codec.decodePerksPayload(""), { matched: false, kind: "foreign", entries: [] });
    assert.deepStrictEqual(codec.decodePerksPayload("Generating Cave..."), { matched: false, kind: "foreign", entries: [] });
    assert.deepStrictEqual(codec.decodePerksPayload("BIP1|NONE"), { matched: true, kind: "empty", entries: [] });
});

test("decode handles TEST packet cleanly", () => {
    const dec = codec.decodePerksPayload("BIP1|TEST|223500");
    assert.strictEqual(dec.matched, true);
    assert.strictEqual(dec.kind, "test");
    assert.strictEqual(dec.token, "TEST|223500");
});

test("resolveDecodedPerks tolerates unknown modded perk names without dropping known perks", () => {
    const dec = codec.decodePerksPayload("BIP1|PRK_Resupplier:4,PRK_CustomModPerk:1,PRK_Dash:4");
    const catalog = new Map([
        ["PRK_Resupplier", { id: 1 }],
        ["PRK_Dash", { id: 2 }],
    ]);
    const res = codec.resolveDecodedPerks(dec, catalog);
    assert.strictEqual(res.resolved.length, 2);
    assert.deepStrictEqual(res.missing, ["PRK_CustomModPerk"]);
});

test("multi-perk mod payload (10 perks) stays compact (< 260 chars)", () => {
    const ten = Array.from({ length: 10 }, (_, i) => ({
        objectName: "PRK_ExamplePerk_" + (i + 1),
        rank: 4,
    }));
    const encoded = codec.encodePerksPayload(ten);
    assert.ok(encoded.length < 260, "expected compact payload, got " + encoded.length);
    const dec = codec.decodePerksPayload(encoded);
    assert.strictEqual(dec.entries.length, 10);
});

console.log("ALL " + passed + " CODEC TESTS PASSED.");
