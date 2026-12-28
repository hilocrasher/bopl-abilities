import assert from "node:assert/strict";
import { test } from "node:test";
import type { View } from "../src/core/launcher.ts";
import { report, scrub, troubles } from "../src/core/report.ts";
import { NEWS } from "../src/ui/news.ts";

const view: View = {
  platform: "mac", version: "0.11.0", game: "/Applications/Steam.app/game", loaderInstalled: true, running: false, profile: "main", profiles: [], strangers: [], configs: [],
  mods: [{ id: "A", name: "BoplAbilities", version: "0.8.0", on: true }, { id: "B", name: "AbilityWorkshop", version: "0.4.0", on: false }] as unknown as View["mods"],
  updates: { mods: [] } as unknown as View["updates"], updated: false, outcome: "not loaded",
};

test("a report never says who somebody is", () => {
  assert.equal(scrub("/Users/sam/Library/x and /Users/sam/y", "/Users/sam"), "~/Library/x and ~/y");
  assert.equal(scrub("C:\\Users\\Sam Smith\\AppData\\x", "D:\\home"), "C:\\Users\\someone\\AppData\\x");
  assert.equal(scrub("Z:\\Users\\sam\\a", "/Users/other"), "Z:\\Users\\someone\\a", "the way Wine writes it");
  assert.equal(scrub("joined 76561198012345678", "/x"), "joined (steam id)");
});

test("the same error counts once", () => {
  const log = "[Info] hi\n[Error  : Unity Log] NullReferenceException: x\nSlime.Update ()\n[Error  : Unity Log] NullReferenceException: x\nSlime.Update ()\n[Fatal: B] boom\n";
  assert.deepEqual(troubles(log), ["[Error  : Unity Log] NullReferenceException: x Slime.Update () (2 times)", "[Fatal: B] boom"]);
});

test("a report fits into a chat, however much went wrong", () => {
  const log = ["[Info: BoplAbilities] BoplAbilities 0.8.0 loaded", ...Array.from({ length: 200 }, (_, i) => `[Error: Unity Log] problem ${i} in /Users/sam/game ${"x".repeat(80)}`)].join("\n");
  const text = report(view, log, "Darwin 27 arm64", "/Users/sam");
  assert.ok(text.length < 1950, `${text.length}`);
  assert.match(text, /BoplLauncher 0\.11\.0 on Mac/);
  assert.match(text, /AbilityWorkshop 0\.4\.0 \(off\)/);
  assert.match(text, /200 different errors/);
  assert.match(text, /last start: not loaded/);
  assert.doesNotMatch(text, /sam/);
  assert.match(report({ ...view, mods: [], outcome: "" }, "", "x", "/Users/sam"), /Mods: none/);
});

test("the news are about the version that's coming out", async () => {
  const { version } = (await import("../package.json", { with: { type: "json" } })).default;
  assert.equal(NEWS[0]!.version, version);
});
