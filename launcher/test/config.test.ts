import assert from "node:assert/strict";
import { test } from "node:test";
import { acceptable, changesIn, isPersonal, parseConfig, withChanges } from "../src/core/config.ts";
import { settingsFile } from "./helpers.ts";

const file = "boplabilities.cfg";

test("reads values, defaults, ranges and descriptions", () => {
  const cooldown = parseConfig(settingsFile("4.5")).find(s => s.key === "Cooldown")!;
  assert.deepEqual(cooldown, { section: "Repulsor", key: "Cooldown", value: "4.5", standard: "3", about: "Seconds before it can be used again.", type: "Single", min: 0, max: 60 });
});

test("finds only what was changed, and never personal settings", () => {
  const text = settingsFile("5").replace("Enabled = false", "Enabled = true").replace("start-up = true", "start-up = false");
  assert.deepEqual(changesIn(file, text), { Repulsor: { Cooldown: "5" } });
});

test("folders and hotkeys count as personal in any mod", () => {
  const s = { section: "A", key: "K", about: "", value: "" };
  for (const value of ["C:\\Users\\sam\\x", "/Users/sam/x", "~/x", "\\\\server\\x"]) assert.ok(isPersonal("other.cfg", { ...s, value }), value);
  assert.ok(isPersonal("other.cfg", { ...s, value: "F5", type: "KeyboardShortcut" }));
  assert.ok(!isPersonal("other.cfg", { ...s, value: "3 / 4" }));
});

test("my Snap key stays mine: it's not in a code, and a friend's code doesn't change it", () => {
  const mine = `${settingsFile("5")}\n[Controls]\n\n# Setting type: Key\n# Default value: E\nSnapKey = Q\n`;
  assert.deepEqual(changesIn(file, mine), { Repulsor: { Cooldown: "5" } });
  assert.match(withChanges(file, mine, { Repulsor: { Cooldown: "7" } }), /SnapKey = Q/);
});

test("applying changes sets them, puts the rest back to default, and keeps personal settings", () => {
  const before = settingsFile("9").replace("Range = 22", "Range = 40").replace("Enabled = false", "Enabled = true");
  const after = withChanges(file, before, { Repulsor: { Range: "30" } });
  assert.deepEqual(changesIn(file, after), { Repulsor: { Range: "30" } });
  assert.match(after, /Enabled = true/);
  assert.match(after, /Cooldown = 3\n/);
  assert.match(after, /## How far the blast reaches\./);
});

test("a new mod version brings its new defaults without losing changes", () => {
  const old = settingsFile("3").replace("Range = 22", "Range = 30"), fresh = settingsFile("4", "4");
  const after = withChanges(file, old, changesIn(file, old), fresh);
  assert.match(after, /Cooldown = 4\n/);
  assert.match(after, /Range = 30\n/);
});

test("works on an empty or missing file, and on settings the file doesn't have yet", () => {
  assert.deepEqual(parseConfig(withChanges(file, "", { A: { x: "1", y: "2" }, B: { z: "3" } })).map(s => `${s.section}.${s.key}=${s.value}`), ["A.x=1", "A.y=2", "B.z=3"]);
  const after = withChanges(file, settingsFile(), { Repulsor: { New: "7" }, Shield: { Speed: "60" } });
  const all = parseConfig(after);
  assert.equal(all.find(s => s.key === "New")!.section, "Repulsor");
  assert.equal(all.find(s => s.key === "Speed")!.section, "Shield");
});

test("doing it twice changes nothing more, also with Windows line ends", () => {
  const changes = { Repulsor: { Cooldown: "8" }, Shield: { Speed: "60" } };
  const once = withChanges(file, settingsFile().replaceAll("\n", "\r\n"), changes);
  assert.equal(withChanges(file, once, changes), once);
});

test("only accepts values the mod can use", () => {
  const [, cooldown] = parseConfig(settingsFile());
  assert.equal(acceptable(cooldown!, "2.50"), "2.5");
  assert.equal(acceptable(cooldown!, "999"), "60");
  assert.equal(acceptable(cooldown!, "fast"), undefined);
  assert.equal(acceptable({ ...cooldown!, type: "Int32" }, "2.5"), undefined);
  assert.equal(acceptable({ ...cooldown!, type: "Boolean" }, "TRUE"), "true");
  assert.equal(acceptable({ section: "", key: "", value: "", about: "", type: "String" }, "a\nb"), undefined);
});
