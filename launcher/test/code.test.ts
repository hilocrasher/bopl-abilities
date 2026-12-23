import assert from "node:assert/strict";
import { deflateRawSync } from "node:zlib";
import { test } from "node:test";
import { fromCode, toCode } from "../src/core/code.ts";
import { sha256 } from "../src/core/files.ts";
import type { Mod } from "../src/core/mods.ts";
import { Problem } from "../src/core/problem.ts";

const mod = (id: string, more: Partial<Mod> = {}): Mod => ({ id, version: "1.2.3", source: "thunderstore", on: true, sha256: "", ...more });
const shared = {
  name: "Friday night",
  mods: [mod("BoplAbilities", { source: "ours" }), mod("Someone-Mod"), mod("Local", { source: "file", sha256: "a".repeat(64) })],
  changes: { "boplabilities.cfg": { Repulsor: { Cooldown: "5" }, "Hawkeyes Bow": { PullTime: "3" } } },
};
const raw = (data: unknown) => {
  const body = deflateRawSync(Buffer.from(JSON.stringify(data)));
  return "BOPL1-" + Buffer.concat([Buffer.from(sha256(body).slice(0, 8), "hex"), body]).toString("base64url");
};

test("a code brings back the exact mods, versions and settings", () => assert.deepEqual(fromCode(toCode(shared)), shared));

test("mods that are off aren't shared", () => assert.equal(fromCode(toCode({ ...shared, mods: [mod("A-B", { on: false }), mod("C-D")] })).mods.length, 1));

test("a normal code is short", () => {
  const code = toCode({ name: "My mods", mods: [mod("BoplAbilities", { source: "ours" })], changes: {} });
  assert.ok(code.length < 100, `${code.length} characters`);
});

test("survives chat apps: text around it and line breaks inside", () => {
  const code = toCode(shared);
  assert.deepEqual(fromCode(`here you go: ${code} have fun!`), shared);
  assert.deepEqual(fromCode(`  ${code.slice(0, 40)}\n${code.slice(40, 70)}\r\n ${code.slice(70)}\n`), shared);
});

test("a cut-off or changed code is refused", () => {
  const code = toCode(shared);
  for (const broken of ["", "hello", "BOPL1-", code.slice(0, -3), code.slice(0, 20) + (code[20] === "A" ? "B" : "A") + code.slice(21)]) assert.throws(() => fromCode(broken), Problem, broken);
});

test("codes that try something nasty are refused", () => {
  const good = [["A-B", "1.0.0", 1, ""]];
  for (const data of [
    ["x", [["../../evil", "1.0.0", 1, ""]], {}], ["x", [["A-B", "../1", 1, ""]], {}], ["x", [["A-B", "1.0.0", 9, ""]], {}],
    ["x", good, { "../evil.cfg": { A: { b: "1" } } }], ["x", good, { "BepInEx.cfg": { A: { b: "1" } } }], ["x", good, { "a.dll": { A: { b: "1" } } }],
    ["x", good, { "a.cfg": { A: { "b": "1\n[Other]\nc = 2" } } }], ["x", good, { "a.cfg": { "A]\n[B": { b: "1" } } }], ["x", good, { "a.cfg": { A: { b: { c: 1 } } } }],
    [1, good, {}], ["x", "mods", {}], {}, null, ["x", [good[0], ["a-b", "2.0.0", 1, ""]], {}],
  ]) assert.throws(() => fromCode(raw(data)), Problem, JSON.stringify(data));
  assert.throws(() => fromCode(raw(["x", good, { "a.cfg": { A: { b: "z".repeat(400_000) } } }])), Problem);
});

test("says what it is when the code is from a newer launcher", () => assert.throws(() => fromCode("BOPL2-abc"), Problem));
