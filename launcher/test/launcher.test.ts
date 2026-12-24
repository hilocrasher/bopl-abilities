import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import { readdir, readFile, rm, writeFile } from "node:fs/promises";
import path from "node:path";
import { test } from "node:test";
import { sha256 } from "../src/core/files.ts";
import type { Launcher } from "../src/core/launcher.ts";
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
  const launcher = await w.another({ data, bundled: [newer] });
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

/** A release page with a new launcher and a new BoplAbilities on it. */
function publish(w: Awaited<ReturnType<typeof world>>, version: string) {
  const at = `https://github.com/someone/bopl/releases/download/v${version}/`, app = makeZip({ launcher: version }), zip = modZip("BoplAbilities", version);
  w.pages.set("https://api.github.com/repos/someone/bopl/releases?per_page=100", JSON.stringify([{ tag_name: `v${version}`, draft: false, prerelease: false, assets: [
    { name: "BoplLauncher-Setup.exe", browser_download_url: `${at}BoplLauncher-Setup.exe`, digest: `sha256:${sha256(app)}` },
    { name: `BoplAbilities-${version}.zip`, browser_download_url: `${at}BoplAbilities-${version}.zip`, digest: `sha256:${sha256(zip)}` }] }]));
  w.pages.set(`${at}BoplLauncher-Setup.exe`, app);
  w.pages.set(`${at}BoplAbilities-${version}.zip`, zip);
  return { installer: `${at}BoplLauncher-Setup.exe`, mod: `${at}BoplAbilities-${version}.zip`, app };
}
const updates = async (l: Launcher) => (await l.view()).updates;

test("updates arrive without a click", async t => {
  const w = await world(t, { repo: "someone/bopl" }), data = path.join(w.dir, "one place");
  const old = await w.another({ data });
  publish(w, "0.5.0");
  await old.autoUpdate();
  assert.equal((await old.view()).mods[0]!.version, "0.5.0", "the mod is new right away");
  assert.deepEqual(await updates(old), { launcher: "0.5.0", state: "ready", mods: [] });
  assert.deepEqual(w.platform.installs, [], "the window decides when to install the launcher");
  await old.updateLauncher();
  assert.match(w.platform.installs[0]!, /0\.5\.0.BoplLauncher-Setup\.exe$/);
  assert.equal((await updates(old)).state, "installing");

  const fresh = await w.another({ data, version: "0.5.0" });
  assert.equal((await fresh.view()).updated, true);
  assert.equal(existsSync(path.join(data, "update/0.5.0")), false, "the download is thrown away");
  await fresh.autoUpdate();
  assert.deepEqual(await updates(fresh), { mods: [] });
  assert.equal((await (await w.another({ data, version: "0.5.0" })).view()).updated, false, "says so only once");
});

test("an update that doesn't take is not tried over and over", async t => {
  const w = await world(t, { repo: "someone/bopl" }), data = path.join(w.dir, "one place");
  const first = await w.another({ data });
  publish(w, "0.5.0");
  await first.autoUpdate();
  await first.updateLauncher();
  const again = await w.another({ data }); // still the old version
  await again.autoUpdate();
  assert.deepEqual(await updates(again), { launcher: "0.5.0", mods: [] }, "now it's a button");
  assert.equal((await again.view()).updated, false);
  await again.updateLauncher();
  assert.equal(w.platform.installs.length, 2, "which still works");
  publish(w, "0.6.0");
  const later = await w.another({ data });
  await later.autoUpdate();
  assert.equal((await updates(later)).state, "ready", "the next version gets its own chance");
});

test("a download from last time is used again, a bad one never", async t => {
  const w = await world(t, { repo: "someone/bopl" }), data = path.join(w.dir, "one place"), { installer } = publish(w, "0.5.0");
  await (await w.another({ data })).autoUpdate();
  const next = await w.another({ data }), times = () => w.asked.filter(u => u === installer).length;
  await next.autoUpdate();
  assert.equal((await updates(next)).state, "ready");
  assert.equal(times(), 1);
  await writeFile(path.join(data, "update/0.5.0/BoplLauncher-Setup.exe"), "half a file");
  await (await w.another({ data })).autoUpdate();
  assert.equal(times(), 2);
  w.pages.set(installer, "something else");
  await rm(path.join(data, "update"), { recursive: true });
  const bad = await w.another({ data });
  await bad.autoUpdate();
  assert.deepEqual(await updates(bad), { launcher: "0.5.0", mods: [] });
  await assert.rejects(bad.updateLauncher(), /damaged/);
  assert.deepEqual(w.platform.installs, []);
});

test("a launcher that can't replace itself leaves it to the person", async t => {
  const w = await world(t, { repo: "someone/bopl" }), { installer } = publish(w, "0.5.0");
  w.platform.updatable = false;
  await w.launcher.autoUpdate();
  assert.deepEqual(await updates(w.launcher), { launcher: "0.5.0", mods: [] });
  assert.ok(!w.asked.includes(installer));
});

test("Play waits a moment for a new mod, but not for slow internet, and other mods stay put", async t => {
  const w = await world(t, { repo: "someone/bopl", patience: 300 }), { mod } = publish(w, "0.5.0");
  const v1 = modZip("Extra", "1.0.0"), v2 = modZip("Extra", "2.0.0");
  storePage([{ id: "Someone-Extra", versions: [{ v: "1.0.0", zip: v1 }] }], w.pages);
  await w.launcher.addFromStore("Someone-Extra", "1.0.0");
  storePage([{ id: "Someone-Extra", versions: [{ v: "2.0.0", zip: v2 }, { v: "1.0.0", zip: v1 }] }], w.pages);
  const checking = w.launcher.autoUpdate();
  await w.launcher.play(true);
  assert.equal(await w.read(DLL), "BoplAbilities 0.5.0");
  await checking;
  const { mods } = await w.launcher.view();
  assert.equal(mods.find(m => m.id === "Someone-Extra")!.version, "1.0.0", "friends picked this version");

  const slow = await world(t, { repo: "someone/bopl", patience: 100, fetch: async url => { if (url === mod) await new Promise(done => setTimeout(done, 1500)); const page = w.pages.get(url); return new Response(page as BodyInit, { status: page === undefined ? 404 : 200 }); } });
  const late = slow.launcher.autoUpdate(), began = Date.now();
  await slow.launcher.play(true);
  assert.ok(Date.now() - began < 1200, "didn't wait for all of it");
  assert.equal(await slow.read(DLL), "BoplAbilities 0.3.0");
  await late;
  assert.equal((await slow.launcher.view()).mods[0]!.version, "0.5.0", "ready for the next time");
});

const extra = async (w: { dir: string }, version = "0.1.0") => {
  const file = path.join(w.dir, `GameImprovements-${version}.zip`);
  await writeFile(file, modZip("GameImprovements", version, { "config/gameimprovements.cfg": "[Mouse]\n\n# Setting type: Boolean\n# Default value: true\nGuide = true\n" }));
  return file;
};

test("a launcher with a second mod gives it to everyone who has ours, exactly once", async t => {
  const w = await world(t), data = path.join(w.dir, "launcher data 1"), first = path.join(w.dir, "BoplAbilities-0.3.0.zip");
  await w.launcher.newProfile("Without ours");
  await w.launcher.removeMod("BoplAbilities");
  const bundled = [first, await extra(w)];
  const updated = await w.another({ data, bundled });
  assert.deepEqual((await updated.view()).mods.map(m => m.id), [], "a profile without our mods stays as it is");
  await updated.selectProfile("main");
  assert.deepEqual((await updated.view()).mods.map(m => `${m.name} ${m.version} ${m.on} ${m.settings}`), ["BoplAbilities 0.3.0 true boplabilities.cfg", "GameImprovements 0.1.0 true gameimprovements.cfg"]);
  await updated.play(true);
  assert.equal(await w.read("BepInEx/plugins/GameImprovements/GameImprovements.dll"), "GameImprovements 0.1.0");
  assert.equal(await w.read(DLL), "BoplAbilities 0.3.0");
  await updated.removeMod("GameImprovements");
  const again = await w.another({ data, bundled });
  assert.deepEqual((await again.view()).mods.map(m => m.id), ["BoplAbilities"], "who removes it keeps it removed");
});

test("a new launcher starts with both mods, and both update by themselves", async t => {
  const w = await world(t, { repo: "someone/bopl" });
  const fresh = await w.another({ bundled: [path.join(w.dir, "BoplAbilities-0.3.0.zip"), await extra(w)] });
  const at = "https://github.com/someone/bopl/releases/download/v0.7.0/", zips = { BoplAbilities: modZip("BoplAbilities", "0.7.0"), GameImprovements: modZip("GameImprovements", "0.2.0") };
  const assets = [["BoplAbilities-0.7.0.zip", zips.BoplAbilities], ["GameImprovements-0.2.0.zip", zips.GameImprovements]] as const;
  w.pages.set("https://api.github.com/repos/someone/bopl/releases?per_page=100", JSON.stringify([{ tag_name: "v0.7.0", draft: false, prerelease: false, assets: assets.map(([name, zip]) => ({ name, browser_download_url: at + name, digest: `sha256:${sha256(zip)}` })) }]));
  for (const [name, zip] of assets) w.pages.set(at + name, zip);
  await fresh.autoUpdate();
  assert.deepEqual((await fresh.view()).mods.map(m => `${m.id} ${m.version}`), ["BoplAbilities 0.7.0", "GameImprovements 0.2.0"]);
});

test("whoever has two of our mods gets the third one, and what's personal in it stays personal", async t => {
  const w = await world(t), data = path.join(w.dir, "launcher data 1"), first = path.join(w.dir, "BoplAbilities-0.3.0.zip"), second = await extra(w), third = path.join(w.dir, "AbilityWorkshop-0.1.0.zip");
  await writeFile(third, modZip("AbilityWorkshop", "0.1.0", { "config/abilityworkshop.cfg": "[Workshop]\n\n# Setting type: Boolean\n# Default value: true\nKeepCoins = true\n" }));
  const before = await w.another({ data, bundled: [first, second] });
  await before.play(true);
  w.platform.running = false;
  const updated = await w.another({ data, bundled: [first, second, third] });
  assert.deepEqual((await updated.view()).mods.map(m => `${m.name} ${m.on} ${m.settings}`), ["BoplAbilities true boplabilities.cfg", "GameImprovements true gameimprovements.cfg", "AbilityWorkshop true abilityworkshop.cfg"]);
  await updated.play(true);
  w.platform.running = false;
  assert.equal(await w.read("BepInEx/plugins/AbilityWorkshop/AbilityWorkshop.dll"), "AbilityWorkshop 0.1.0");
  await updated.changeSetting("abilityworkshop.cfg", "Workshop", "KeepCoins", "false");
  assert.equal((await updated.previewCode(await updated.copyCode())).settings, 0);
  await w.put("BepInEx/config/abilityworkshop-coins.txt", "player = 0\ncoins = 7\n");
  await updated.switchMod("AbilityWorkshop", false);
  await updated.play(true);
  assert.ok(!existsSync(path.join(w.game, "BepInEx/plugins/AbilityWorkshop/AbilityWorkshop.dll")), "its switch takes it out of the game");
  assert.match(await w.read("BepInEx/config/abilityworkshop-coins.txt"), /coins = 7/, "nobody loses their coins over that");
});

test("an older launcher's notes about somebody's aim don't reach their game or their friends", async t => {
  const w = await world(t), data = path.join(w.dir, "launcher data 1"), file = path.join(data, "launcher.json");
  const saved = JSON.parse(await readFile(file, "utf8"));
  saved.profiles[0].changes = { "gameimprovements.cfg": { Mouse: { Guide: "false" } }, "boplabilities.cfg": { Repulsor: { Range: "30" }, Mac: { Keyboard: "false" } } };
  await writeFile(file, JSON.stringify(saved));
  const updated = await w.another({ data, bundled: [path.join(w.dir, "BoplAbilities-0.3.0.zip"), await extra(w)] });
  await updated.play(true);
  assert.match(await w.read("BepInEx/config/gameimprovements.cfg"), /Guide = true/);
  assert.match(await w.read(CFG), /Range = 30/);
  assert.doesNotMatch(await w.read(CFG), /Keyboard/);
});

test("how somebody aims and what their graphics look like stays with them", async t => {
  const w = await world(t), bundled = [path.join(w.dir, "BoplAbilities-0.3.0.zip"), await extra(w)];
  const mine = await w.another({ bundled }), theirs = await w.another({ bundled });
  await mine.play(true);
  w.platform.running = false;
  await mine.changeSetting("gameimprovements.cfg", "Mouse", "Guide", "false");
  assert.match(await w.read("BepInEx/config/gameimprovements.cfg"), /Guide = false/);
  const shared = await theirs.previewCode(await mine.copyCode());
  assert.deepEqual([shared.mods.map(m => m.name), shared.settings], [["BoplAbilities", "GameImprovements"], 0]);
  await mine.resetSettings("gameimprovements.cfg");
  assert.match(await w.read("BepInEx/config/gameimprovements.cfg"), /Guide = true/, "there's nothing but personal settings, so the button resets those");
});
