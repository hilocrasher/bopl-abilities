import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { existsSync } from "node:fs";
import { mkdir, mkdtemp, readFile, realpath, rm, writeFile } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { test, type TestContext } from "node:test";
import { sha256 } from "../src/core/files.ts";
import { Mac, prefixOf } from "../src/platform/mac.ts";
import type { WineHome } from "../src/platform/platform.ts";
import { engineWorks, installState, MacSetup, type Tools } from "../src/platform/setup.ts";

const onMac = { skip: process.platform !== "darwin" && "Only a Mac needs this" };
const manifest = (flags: number, got: number, all: number) => `"AppState"\n{\n\t"appid"\t\t"1686940"\n\t"StateFlags"\t\t"${flags}"\n\t"installdir"\t\t"Bopl Battle"\n\t"BytesToDownload"\t\t"${all}"\n\t"BytesDownloaded"\t\t"${got}"\n}\n`;

async function mac(t: TestContext) {
  const home = await realpath(await mkdtemp(path.join(os.tmpdir(), "bopl setup ")));
  t.after(() => rm(home, { recursive: true, force: true }));
  const folder = path.join(home, "Applications/Sikarugir"), ran: string[][] = [], opened: string[] = [];
  await mkdir(folder, { recursive: true });
  const steamIn = (w: WineHome) => { const p = path.join(prefixOf(w), "drive_c/Program Files (x86)/Steam"); return existsSync(p) ? p : undefined; };
  const finder = new Mac(home, path.join(home, "Apps"));
  const tools: Tools = {
    folders: [path.join(home, "Apps"), path.join(home, "Applications"), folder], prefixOf, steamIn, wineHomes: () => finder.wineHomes(),
    // Stands in for Wine: the installer leaves Steam behind.
    wine: async (w, args) => { ran.push(args); assert.ok(existsSync(path.join(prefixOf(w), "drive_c/SteamSetup.exe"))); const s = path.join(prefixOf(w), "drive_c/Program Files (x86)/Steam"); await mkdir(s, { recursive: true }); await writeFile(path.join(s, "steam.exe"), "MZ"); return { ok: true, out: "" }; },
    startWine: async (_, args) => { ran.push(args); },
    open: async app => { opened.push(path.basename(app)); },
  };
  const wrapper = async (name: string, engine: string, program = "/nothing.exe") => {
    const contents = path.join(folder, `${name}.app/Contents`);
    await mkdir(path.join(contents, "SharedSupport/wine/bin"), { recursive: true });
    await mkdir(path.join(contents, "SharedSupport/prefix/drive_c/windows"), { recursive: true });
    await writeFile(path.join(contents, "SharedSupport/wine/bin/wine"), "");
    await writeFile(path.join(contents, "SharedSupport/wine/version"), engine);
    await writeFile(path.join(contents, "Info.plist"), `<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict><key>D3DMETAL</key><integer>0</integer><key>Program Name and Path</key><string>${program}</string></dict></plist>`);
    return path.join(folder, `${name}.app`);
  };
  return { home, folder, tools, ran, opened, wrapper };
}

test("knows which engines show Steam", () => {
  for (const good of ["wine sikarugir 10.0 (revision 4)", "WS12WineCX24.0.7_7", "wine 9.21"]) assert.ok(engineWorks(good), good);
  for (const bad of ["wine sikarugir 11.0 (revision 2)", "wine-11.23"]) assert.ok(!engineWorks(bad), bad);
});

test("reads how far Steam is with the game", () => {
  assert.deepEqual(installState(""), { done: false });
  assert.deepEqual(installState(manifest(1026, 50, 200)), { done: false, share: 0.25 });
  assert.deepEqual(installState(manifest(4, 200, 200)), { done: true, share: 1 });
});

test("goes from an empty Mac to an installed game", onMac, async t => {
  const { home, folder, tools, ran, opened, wrapper } = await mac(t);
  const packed = path.join(home, "creator.tar.xz"), source = path.join(home, "source/Sikarugir Creator.app/Contents");
  await mkdir(source, { recursive: true });
  execFileSync("/usr/bin/tar", ["-cJf", packed, "-C", path.join(home, "source"), "Sikarugir Creator.app"]);
  const bytes = await readFile(packed), get = async (url: string) => (url.endsWith(".exe") ? Buffer.from("MZ steam") : bytes);
  const damaged = new MacSetup(tools, { app: "Sikarugir Creator.app", url: "https://example.com/a.tar.xz", sha256: "0" });
  assert.deepEqual(await damaged.state(), { step: "creator" });
  await assert.rejects(damaged.next(() => {}, get), /damaged/);
  const setup = new MacSetup(tools, { app: "Sikarugir Creator.app", url: "https://example.com/a.tar.xz", sha256: sha256(bytes) });
  await setup.next(() => {}, get);
  assert.deepEqual(await setup.state(), { step: "wrapper" });

  const other = await wrapper("Another Game", "wine sikarugir 10.0 (revision 8)", "/Games/other.exe");
  assert.deepEqual(await setup.state(), { step: "wrapper" }); // somebody's own wrapper is left alone
  await wrapper("New", "wine sikarugir 11.0 (revision 2)");
  assert.deepEqual(await setup.state(), { step: "wrapper", wrongEngine: true });
  const app = await wrapper("Steam", "wine sikarugir 10.0 (revision 8)");
  assert.deepEqual(await setup.state(), { step: "steam", wine: "Steam" });

  const said: string[] = [];
  await setup.next(step => said.push(step), get);
  assert.deepEqual(ran, [["C:\\SteamSetup.exe", "/S"]]);
  assert.ok(said.includes("Installing Steam"));
  assert.deepEqual(opened, ["Sikarugir Creator.app", "Steam.app"]);
  const plist = await readFile(path.join(app, "Contents/Info.plist"), "utf8");
  assert.match(plist, /<key>D3DMETAL<\/key>\s*<integer>1<\/integer>/);
  assert.match(plist, /Steam\/steam\.exe/);
  assert.match(await readFile(path.join(other, "Contents/Info.plist"), "utf8"), /other\.exe/);
  assert.ok(!existsSync(path.join(folder, "Steam.app/Contents/SharedSupport/prefix/drive_c/SteamSetup.exe")));

  const steam = path.join(app, "Contents/SharedSupport/prefix/drive_c/Program Files (x86)/Steam");
  assert.deepEqual(await setup.state(), { step: "signin", wine: "Steam" });
  await mkdir(path.join(steam, "config"));
  await writeFile(path.join(steam, "config/loginusers.vdf"), '"users"\n{\n\t"76561190000000000"\n\t{\n\t\t"MostRecent"\t\t"1"\n\t}\n}\n');
  assert.deepEqual(await setup.state(), { step: "game", wine: "Steam" });
  await setup.next(() => {}, get);
  assert.equal(ran.at(-1)!.at(-1), "steam://install/1686940");
  const game = path.join(steam, "steamapps/common/Bopl Battle");
  await mkdir(path.join(game, "BoplBattle_Data"), { recursive: true });
  await writeFile(path.join(game, "BoplBattle.exe"), "");
  await writeFile(path.join(steam, "steamapps/appmanifest_1686940.acf"), manifest(1026, 100, 200));
  assert.deepEqual(await setup.state(), { step: "game", wine: "Steam", share: 0.5 });
  await writeFile(path.join(steam, "steamapps/appmanifest_1686940.acf"), manifest(4, 200, 200));
  assert.deepEqual(await setup.state(), { step: "done", wine: "Steam" });
});
