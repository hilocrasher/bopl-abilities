import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import { readdir, writeFile } from "node:fs/promises";
import path from "node:path";
import { test } from "node:test";
import { sha256 } from "../src/core/files.ts";
import { Problem } from "../src/core/problem.ts";
import { loaderZip, makeZip, modZip, settingsFile, storePage, world } from "./helpers.ts";

const DLL = "BepInEx/plugins/BoplAbilities/BoplAbilities.dll", CFG = "BepInEx/config/boplabilities.cfg";

test("first start finds the game and has BoplAbilities ready", async t => {
  const w = await world(t), v = await w.launcher.view();
  assert.equal(v.game, w.game);
  assert.deepEqual(v.mods.map(m => [m.name, m.version, m.on, m.missing, m.settings]), [["BoplAbilities", "0.3.0", true, false, "boplabilities.cfg"]]);
  assert.equal(v.loaderInstalled, false);
  assert.deepEqual(await readdir(w.game), ["BoplBattle.exe", "BoplBattle_Data"], "nothing in the game folder changes before Play");
});

test("Play modded installs the loader and mods, but a start from Steam stays the normal game", async t => {
  const w = await world(t);
  await w.launcher.play(true);
  assert.deepEqual(w.platform.launches, [true]);
  assert.equal(await w.read(DLL), "BoplAbilities 0.3.0");
  assert.match(await w.read("doorstop_config.ini"), /^enabled = false$/m);
  assert.match(await w.read("doorstop_config.ini"), /target_assembly/);
  assert.match(await w.read(CFG), /Cooldown = 3/);
  assert.equal(await w.read("BoplBattle.exe"), "game");
  await w.launcher.play(false);
  assert.deepEqual(w.platform.launches, [true, false]);
  assert.equal(await w.read(DLL), "BoplAbilities 0.3.0", "vanilla doesn't uninstall anything");
  assert.equal(w.asked.length, 1, "the loader is downloaded once");
  await w.launcher.play(true);
  assert.deepEqual(w.platform.launches, [true, false, true]);
  assert.match(await w.read("doorstop_config.ini"), /^enabled = false$/m);
});

test("vanilla also works before any mods were installed", async t => {
  const w = await world(t);
  await w.launcher.play(false);
  assert.deepEqual(w.platform.launches, [false]);
  assert.ok(!existsSync(path.join(w.game, "winhttp.dll")));
});

test("a damaged loader download is never installed", async t => {
  const w = await world(t, { loaderChecksum: "0".repeat(64) });
  await assert.rejects(w.launcher.play(true), Problem);
  assert.ok(!existsSync(path.join(w.game, "winhttp.dll")));
  assert.deepEqual(w.platform.launches, []);
});

test("nothing is touched while the game is open", async t => {
  const w = await world(t);
  w.platform.running = true;
  await assert.rejects(w.launcher.play(true), /Bopl Battle is open/);
  await assert.rejects(w.launcher.removeMods(), /Bopl Battle is open/);
  assert.ok(!existsSync(path.join(w.game, "BepInEx")));
});

test("a hand-made install is taken over, with a backup and its settings kept", async t => {
  const w = await world(t);
  await w.put(DLL, "old build");
  await w.put("BepInEx/plugins/BoplAbilities.dll", "another copy");
  await w.put(CFG, settingsFile("7").replace("Enabled = false", "Enabled = true"));
  const launcher = await w.another();
  assert.deepEqual((await launcher.view()).strangers, [], "it's about to be replaced, so no warning");
  await launcher.play(true);
  assert.equal(await w.read(DLL), "BoplAbilities 0.3.0");
  assert.ok(!existsSync(path.join(w.game, "BepInEx/plugins/BoplAbilities.dll")), "the second copy is gone, or the game could load the wrong one");
  assert.match(await w.read(CFG), /Cooldown = 7/);
  assert.match(await w.read(CFG), /Enabled = true/);
  const backups = (await readdir(w.dir, { recursive: true })).filter(f => f.includes("backups") && f.endsWith(".dll"));
  assert.equal(backups.length, 2);
});

test("switching a mod off takes its files out, and only its files", async t => {
  const w = await world(t);
  await w.launcher.play(true);
  await w.put("BepInEx/plugins/ByHand/ByHand.dll", "mine");
  await w.launcher.switchMod("BoplAbilities", false);
  await w.launcher.play(true);
  assert.ok(!existsSync(path.join(w.game, DLL)));
  assert.equal(await w.read("BepInEx/plugins/ByHand/ByHand.dll"), "mine");
  assert.deepEqual((await w.launcher.view()).strangers, ["ByHand"]);
  await w.launcher.removeStranger("ByHand");
  assert.deepEqual((await w.launcher.view()).strangers, []);
  await w.launcher.switchMod("BoplAbilities", true);
  await w.launcher.play(true);
  assert.equal(await w.read(DLL), "BoplAbilities 0.3.0");
});

test("Thunderstore mods come with what they need, but never with another loader", async t => {
  const w = await world(t);
  storePage([
    { id: "Sam-Guns", versions: [{ v: "1.1.0", needs: ["BepInEx-BepInExPack-5.4.2100", "Api-Lib-2.0.0"], zip: modZip("Guns", "1.1.0") }] },
    { id: "Api-Lib", versions: [{ v: "2.1.0", zip: modZip("Lib", "2.1.0") }, { v: "2.0.0", zip: modZip("Lib", "2.0.0") }] },
    { id: "BepInEx-BepInExPack", versions: [{ v: "5.4.2100", zip: loaderZip }] },
    { id: "x-Tool", versions: [{ v: "1.0.0", zip: loaderZip }], tools: true },
  ], w.pages);
  assert.deepEqual((await w.launcher.search("")).map(m => m.id).sort(), ["Api-Lib", "Sam-Guns"]);
  assert.deepEqual((await w.launcher.search("gun")).map(m => m.id), ["Sam-Guns"]);
  await w.launcher.addFromStore("Sam-Guns", "1.1.0");
  assert.deepEqual((await w.launcher.view()).mods.map(m => `${m.id} ${m.version}`), ["BoplAbilities 0.3.0", "Api-Lib 2.0.0", "Sam-Guns 1.1.0"]);
  await w.launcher.checkUpdates();
  assert.deepEqual((await w.launcher.view()).updates.mods, [{ id: "Api-Lib", to: "2.1.0" }]);
  await w.launcher.updateMods();
  await w.launcher.play(true);
  assert.equal(await w.read("BepInEx/plugins/Api-Lib/Lib.dll"), "Lib 2.1.0");
  assert.equal(await w.read("BepInEx/core/BepInEx.dll"), "core");
});

test("a friend code gives another computer the same mods and settings", async t => {
  const mine = await world(t), theirs = await world(t);
  for (const w of [mine, theirs]) storePage([{ id: "Sam-Guns", versions: [{ v: "1.2.0", zip: modZip("Guns", "1.2.0") }, { v: "1.1.0", zip: modZip("Guns", "1.1.0") }] }], w.pages);
  await mine.launcher.addFromStore("Sam-Guns", "1.1.0");
  await mine.launcher.changeSetting("boplabilities.cfg", "Repulsor", "Cooldown", "5");
  await mine.launcher.play(true);
  await mine.launcher.changeSetting("boplabilities.cfg", "Test arena", "Enabled", "true");
  const code = await mine.launcher.copyCode();
  assert.ok(!/Users|Steam|C:/i.test(Buffer.from(code.slice(6), "base64url").toString("latin1")));

  await theirs.put(CFG, settingsFile("9"));
  assert.deepEqual(await theirs.launcher.previewCode(code), { name: "My mods", settings: 1, mods: [{ name: "BoplAbilities", version: "0.3.0", source: "ours" }, { name: "Guns", version: "1.1.0", source: "thunderstore" }] });
  await theirs.launcher.useCode(`try this: ${code}`);
  await theirs.launcher.play(true);
  assert.equal(await theirs.read("BepInEx/plugins/Sam-Guns/Guns.dll"), "Guns 1.1.0", "the friend's version, not the newest");
  assert.match(await theirs.read(CFG), /Cooldown = 5/);
  assert.match(await theirs.read(CFG), /Enabled = false/, "the test arena is personal");
  assert.equal(await theirs.launcher.copyCode().then(c => theirs.launcher.previewCode(c)).then(p => p.settings), 1);
});

test("a mod from a zip needs the very same file at a friend's", async t => {
  const mine = await world(t), theirs = await world(t), zip = path.join(mine.dir, "Secret mod.zip");
  await writeFile(zip, modZip("Secret", "1.0.0"));
  await mine.launcher.addZip(zip);
  const code = await mine.launcher.copyCode();
  await assert.rejects(theirs.launcher.useCode(code), /You don't have Secret/);
  assert.equal((await theirs.launcher.view()).profiles.length, 1, "nothing half-done stays behind");
  const other = path.join(theirs.dir, "Secret.zip");
  await writeFile(other, modZip("Secret", "1.0.0", { "extra.txt": "different" }));
  await theirs.launcher.addZip(other);
  await assert.rejects(theirs.launcher.useCode(code), /You don't have Secret/);
  await theirs.launcher.addZip(zip);
  await theirs.launcher.useCode(code);
  assert.deepEqual((await theirs.launcher.view()).mods.map(m => m.id), ["BoplAbilities", "Secret"]);
});

test("each profile keeps its own mods and settings", async t => {
  const w = await world(t);
  await w.launcher.changeSetting("boplabilities.cfg", "Repulsor", "Cooldown", "5");
  await w.launcher.play(true);
  await w.launcher.newProfile("Chaos");
  await w.launcher.changeSetting("boplabilities.cfg", "Repulsor", "Range", "90");
  assert.match(await w.read(CFG), /Range = 22/, "the played profile's files stay until Play");
  await w.launcher.play(true);
  assert.match(await w.read(CFG), /Range = 90/);
  await w.put(CFG, (await w.read(CFG)).replace("Range = 90", "Range = 80")); // edited by hand
  await w.launcher.selectProfile("main");
  await w.launcher.play(true);
  assert.match(await w.read(CFG), /Cooldown = 5[\s\S]*Range = 22/);
  await w.launcher.selectProfile((await w.launcher.view()).profiles[1]!.id);
  assert.equal((await w.launcher.settings("boplabilities.cfg")).find(s => s.key === "Range")!.value, "80");
  await w.launcher.newProfile("Chaos");
  assert.deepEqual((await w.launcher.view()).profiles.map(p => p.name), ["My mods", "Chaos", "Chaos 2"]);
  await w.launcher.deleteProfile();
  assert.equal((await w.launcher.view()).profiles.length, 2);
});

test("settings: checked, resettable, and personal ones stay on this computer", async t => {
  const w = await world(t), file = "boplabilities.cfg";
  assert.equal((await w.launcher.settings(file)).find(s => s.key === "Cooldown")!.value, "3", "there before the first start");
  await assert.rejects(w.launcher.changeSetting(file, "Repulsor", "Cooldown", "soon"), Problem);
  await assert.rejects(w.launcher.changeSetting(file, "Nope", "Nope", "1"), Problem);
  await assert.rejects(w.launcher.settings("../../secret.cfg"), Problem);
  assert.equal(await w.launcher.changeSetting(file, "Repulsor", "Cooldown", "500"), "60");
  await w.launcher.play(true);
  await w.launcher.changeSetting(file, "Test arena", "Enabled", "true");
  assert.match(await w.read(CFG), /Enabled = true/);
  await w.launcher.resetSettings(file);
  assert.match(await w.read(CFG), /Cooldown = 3/);
  assert.match(await w.read(CFG), /Enabled = true/);
});

test("Remove mods puts the game back and keeps a backup", async t => {
  const w = await world(t);
  await w.launcher.play(true);
  const backup = await w.launcher.removeMods();
  assert.deepEqual((await readdir(w.game)).sort(), ["BoplBattle.exe", "BoplBattle_Data"]);
  assert.ok(existsSync(path.join(backup, "BepInEx/plugins/BoplAbilities/BoplAbilities.dll")));
  await w.launcher.play(true);
  assert.equal(await w.read(DLL), "BoplAbilities 0.3.0");
});

test("notices whether the mods really loaded", async t => {
  const w = await world(t);
  w.platform.whilePlaying = async () => { w.platform.running = true; await w.put("BepInEx/LogOutput.log", "[Info] Chainloader startup complete\nhello"); };
  await w.launcher.play(true);
  await new Promise(done => setTimeout(done, 1500));
  const v = await w.launcher.view();
  assert.deepEqual([v.outcome, v.running], ["loaded", true]);
  assert.match(await w.launcher.log(), /hello/);
  w.platform.running = false;
  await new Promise(done => setTimeout(done, 2500));
  assert.equal((await w.launcher.view()).running, false);
});

test("a new launcher brings a new BoplAbilities, and its new defaults", async t => {
  const w = await world(t);
  await w.launcher.changeSetting("boplabilities.cfg", "Repulsor", "Range", "30");
  await w.launcher.play(true);
  const newer = path.join(w.dir, "BoplAbilities-0.4.0.zip"), data = path.join(w.dir, "launcher data 1");
  await writeFile(newer, modZip("BoplAbilities", "0.4.0", { "config/boplabilities.cfg": settingsFile("4", "4") }));
  const launcher = await w.another({ data, bundled: newer });
  await launcher.checkUpdates();
  assert.deepEqual((await launcher.view()).updates.mods, [{ id: "BoplAbilities", to: "0.4.0" }]);
  await launcher.updateMods();
  await launcher.play(true);
  assert.equal(await w.read(DLL), "BoplAbilities 0.4.0");
  assert.match(await w.read(CFG), /Cooldown = 4\n[\s\S]*Range = 30/);
  assert.deepEqual((await launcher.view()).updates.mods, []);
});

test("updates come from our own releases and are checked", async t => {
  const w = await world(t, { repo: "someone/bopl" }), zip = modZip("BoplAbilities", "0.5.0"), app = makeZip({ a: "b" });
  const at = "https://github.com/someone/bopl/releases/download/v0.5.0/";
  const releases = (digest: string, url = at) => JSON.stringify([
    { tag_name: "v0.5.0", draft: false, prerelease: false, assets: [
      { name: "BoplLauncher-Setup.exe", browser_download_url: `${url}BoplLauncher-Setup.exe`, digest },
      { name: "BoplAbilities-0.5.0.zip", browser_download_url: `${url}BoplAbilities-0.5.0.zip`, digest: `sha256:${sha256(zip)}` }] },
    { tag_name: "v9.0.0", draft: true, prerelease: false, assets: [] },
  ]);
  const list = "https://api.github.com/repos/someone/bopl/releases?per_page=100";
  w.pages.set(list, releases(`sha256:${sha256(app)}`));
  w.pages.set(`${at}BoplAbilities-0.5.0.zip`, zip);
  w.pages.set(`${at}BoplLauncher-Setup.exe`, app);
  await w.launcher.checkUpdates();
  assert.deepEqual((await w.launcher.view()).updates, { launcher: "0.5.0", mods: [{ id: "BoplAbilities", to: "0.5.0" }] });
  await w.launcher.updateMods();
  assert.equal((await w.launcher.view()).mods[0]!.version, "0.5.0");
  let installed = "";
  w.platform.installUpdate = async file => { installed = file; };
  await w.launcher.updateLauncher();
  assert.match(installed, /BoplLauncher-Setup\.exe$/);
  w.pages.set(list, releases(`sha256:${"0".repeat(64)}`));
  await assert.rejects(w.launcher.updateLauncher(), /damaged/);
  w.pages.set(list, releases(`sha256:${sha256(app)}`, "https://evil.example/"));
  await assert.rejects(w.launcher.updateLauncher(), Problem);
});

test("offline with everything already installed still plays", async t => {
  const w = await world(t);
  await w.launcher.play(true);
  w.pages.clear();
  const launcher = await w.another();
  await launcher.checkUpdates();
  await launcher.play(true);
  assert.deepEqual(w.platform.launches, [true, true]);
});

test("two quick clicks run one after the other", async t => {
  const w = await world(t);
  await Promise.all([w.launcher.switchMod("BoplAbilities", false), w.launcher.newProfile("Two"), w.launcher.switchMod("BoplAbilities", true), w.launcher.renameProfile("Three")]);
  const v = await w.launcher.view();
  assert.deepEqual(v.profiles.map(p => p.name), ["My mods", "Three"]);
  assert.equal(v.mods[0]!.on, true);
  await w.launcher.selectProfile("main");
  assert.equal((await w.launcher.view()).mods[0]!.on, false);
});
