import assert from "node:assert/strict";
import { mkdir, mkdtemp, realpath, rm, symlink, writeFile } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { test, type TestContext } from "node:test";
import { findInSteam, gameFolderNear } from "../src/core/game.ts";
import { child, parseVdf, text } from "../src/core/vdf.ts";
import { hasOverride, Mac, windowsToMac, wrapperEnv } from "../src/platform/mac.ts";
import { staleScreen } from "../src/platform/screen.ts";
import { registryValue } from "../src/platform/windows.ts";

const onMac = { skip: process.platform === "win32" && "Wine folders only exist on a Mac" };

async function folder(t: TestContext) {
  const dir = await realpath(await mkdtemp(path.join(os.tmpdir(), "bopl find ")));
  t.after(() => rm(dir, { recursive: true, force: true }));
  return dir;
}

async function putGame(library: string, name = "Bopl Battle") {
  const game = path.join(library, "steamapps/common", name);
  await mkdir(path.join(game, "BoplBattle_Data"), { recursive: true });
  await writeFile(path.join(game, "BoplBattle.exe"), "");
  await writeFile(path.join(library, "steamapps/appmanifest_1686940.acf"), `"AppState"\n{\n\t"appid"\t\t"1686940"\n\t"installdir"\t\t"${name}"\n}\n`);
  return game;
}

const libraries = (...paths: string[]) => `"libraryfolders"\n{\n${paths.map((p, i) => `\t"${i}"\n\t{\n\t\t"path"\t\t"${p.replaceAll("\\", "\\\\")}"\n\t\t"apps"\n\t\t{\n\t\t\t"1686940"\t\t"5"\n\t\t}\n\t}`).join("\n")}\n}\n`;

test("reads Steam's files", () => {
  const data = parseVdf(libraries("C:\\Program Files (x86)\\Steam", "D:\\Games"));
  assert.equal(text(child(child(data, "LibraryFolders"), "1"), "path"), "D:\\Games");
  assert.deepEqual(parseVdf('"a" { "b" "say \\"hi\\"" // note\n "c" { } }'), { a: { b: 'say "hi"', c: {} } });
  assert.doesNotThrow(() => parseVdf('"broken" { "x"'));
});

test("finds the game in the main library, another drive, and old Steam versions", async t => {
  const dir = await folder(t), steam = path.join(dir, "Steam"), other = path.join(dir, "Other Drive", "Steam Library");
  await mkdir(path.join(steam, "steamapps"), { recursive: true });
  await writeFile(path.join(steam, "steamapps/libraryfolders.vdf"), libraries(steam, other));
  assert.equal(await findInSteam(steam), undefined);
  const game = await putGame(other);
  assert.equal(await findInSteam(steam), game);
  await writeFile(path.join(steam, "steamapps/libraryfolders.vdf"), `"LibraryFolders"\n{\n\t"1"\t\t"${other.replaceAll("\\", "\\\\")}"\n}\n`);
  assert.equal(await findInSteam(steam), game);
  assert.equal(await findInSteam(steam), game);
});

test("a picked folder may be a bit off", async t => {
  const dir = await folder(t), game = await putGame(dir);
  for (const picked of [game, path.join(game, "BoplBattle.exe"), path.join(game, "BoplBattle_Data"), path.dirname(game), dir]) assert.equal(gameFolderNear(picked), game, picked);
  assert.equal(gameFolderNear(path.join(dir, "steamapps")), game);
  assert.equal(gameFolderNear(os.tmpdir()), undefined);
});

test("reads the Windows registry tool's output", () => {
  const output = "\r\nHKEY_CURRENT_USER\\Software\\Valve\\Steam\r\n    SteamPath    REG_SZ    c:/program files (x86)/steam\r\n\r\n";
  assert.equal(registryValue(output, "SteamPath"), "c:/program files (x86)/steam");
  assert.equal(registryValue("ERROR: The system was unable to find the specified registry key", "SteamPath"), undefined);
});

test("follows Wine's drive letters", onMac, async t => {
  const prefix = await folder(t), games = path.join(prefix, "Volumes/Big Drive");
  await mkdir(path.join(prefix, "drive_c"), { recursive: true });
  await mkdir(path.join(prefix, "dosdevices"));
  await mkdir(games, { recursive: true });
  await symlink(games, path.join(prefix, "dosdevices/x:"));
  await symlink("/Volumes/not plugged in", path.join(prefix, "dosdevices/y:"));
  assert.equal(windowsToMac(prefix, "C:\\Program Files (x86)\\Steam"), path.join(prefix, "drive_c/Program Files (x86)/Steam"));
  assert.equal(windowsToMac(prefix, "X:\\SteamLibrary"), path.join(games, "SteamLibrary"));
  assert.equal(windowsToMac(prefix, "Y:\\SteamLibrary"), undefined);
  assert.equal(windowsToMac(prefix, "nonsense"), undefined);
});

test("finds the game in a Wine wrapper app and in a CrossOver bottle", onMac, async t => {
  const home = await folder(t), applications = path.join(home, "Apps");
  await mkdir(path.join(applications, "Notes.app/Contents"), { recursive: true });
  const mac = new Mac(home, applications);
  assert.equal(await mac.find(), undefined);
  const bottle = path.join(home, "Library/Application Support/CrossOver/Bottles/Steam"), inBottle = await putGame(path.join(bottle, "drive_c/Program Files (x86)/Steam"));
  assert.deepEqual(await mac.find(), { game: inBottle, wine: { kind: "crossover", home: bottle, name: "Steam" } });
  const app = path.join(applications, "Steam Windows.app"), inApp = await putGame(path.join(app, "Contents/SharedSupport/prefix/drive_c/Program Files (x86)/Steam"));
  const place = { game: inApp, wine: { kind: "app" as const, home: app, name: "Steam Windows" } };
  assert.deepEqual(await mac.find(), place);
  assert.deepEqual(await mac.place(inApp), place);
  assert.equal((await mac.place(inBottle))!.wine!.kind, "crossover");
});

test("knows whether Wine already lets the mod loader in", () => {
  const with_ = '[Software\\\\Wine\\\\AppDefaults\\\\BoplBattle.exe\\\\DllOverrides] 1798002336\n#time=1dd\n"winhttp"="native,builtin"\n\n[Other] 1\n';
  assert.ok(hasOverride(with_));
  assert.ok(!hasOverride(with_.replace("native,builtin", "builtin")));
  assert.ok(!hasOverride('[Software\\\\Wine\\\\AppDefaults\\\\BoplBattle.exe\\\\DllOverrides] 1\n\n[Other] 1\n"winhttp"="native,builtin"\n'));
  assert.ok(!hasOverride(""));
});

test("notices when Wine still believes in an old screen", () => {
  const gpu = "HKEY_CURRENT_CONFIG\\System\\CurrentControlSet\\Control\\Video\\{8c7f1acd-0b0d-4c95-a3af-45dd69a5850c}";
  const entry = (key: string, width: number, height: number) => {
    const mode = Buffer.alloc(148);
    mode.writeUInt32LE(width, 100);
    mode.writeUInt32LE(height, 104);
    return `\r\n${gpu}\\${key}\r\n    Current    REG_BINARY    ${mode.toString("hex").toUpperCase()}\r\n`;
  };
  const laptop = [{ width: 1512, height: 982 }, { width: 3024, height: 1964 }], monitor = [{ width: 1920, height: 1080 }, { width: 1920, height: 1080 }];
  const moved = entry("0000", 1512, 982) + entry("Sources\\0001", 1512, 982) + entry("Sources\\0003", 1920, 1080);
  assert.deepEqual(staleScreen(moved, monitor), { from: `${gpu}\\Sources\\0003`, to: `${gpu}\\0000` });
  assert.equal(staleScreen(moved, laptop), undefined, "back on the laptop it's right again");
  assert.equal(staleScreen(moved, [{ width: 2560, height: 1440 }]), undefined, "a screen Wine never saw");
  const back = entry("0000", 1920, 1080) + entry("Sources\\0001", 1920, 1080) + entry("Sources\\0003", 1920, 1080) + entry("Sources\\0004", 1512, 982);
  assert.deepEqual(staleScreen(back, laptop), { from: `${gpu}\\Sources\\0004`, to: `${gpu}\\0000` });
  assert.equal(staleScreen("reg: Unable to find the specified registry key\r\n", monitor), undefined);
  assert.equal(staleScreen(moved, []), undefined);
});

test("copies the wrapper's own Wine settings", onMac, async t => {
  const app = path.join(await folder(t), "My Wrapper.app"), renderer = path.join(app, "Contents/Frameworks/renderer");
  await mkdir(path.join(renderer, "d3dmetal/wine"), { recursive: true });
  await mkdir(path.join(renderer, "dxmt/wine"), { recursive: true });
  const metal = wrapperEnv(app, { D3DMETAL: 1, WINEMSYNC: 1, WINEESYNC: 0 });
  assert.equal(metal.WINEDLLPATH_PREPEND, path.join(renderer, "d3dmetal/wine"));
  assert.equal(metal.WINEMSYNC, "1");
  assert.equal(metal.WINEESYNC, undefined);
  assert.ok(metal.DYLD_FALLBACK_LIBRARY_PATH!.startsWith(path.join(renderer, "d3dmetal/external")));
  const newer = path.join(await folder(t), "Newer.app"), moved = path.join(newer, "Contents/SharedSupport/renderer/d3dmetal/wine");
  await mkdir(moved, { recursive: true });
  assert.equal(wrapperEnv(newer, { D3DMETAL: 1 }).WINEDLLPATH_PREPEND, moved);
  const other = wrapperEnv(app, { D3DMETAL: 0, DXMT: true });
  assert.equal(other.WINEDLLPATH_PREPEND, path.join(renderer, "dxmt/wine"));
  assert.equal(other.CX_D3DMETALPATH, undefined);
  assert.equal(wrapperEnv(app, {}).WINEDLLPATH_PREPEND, undefined);
});
