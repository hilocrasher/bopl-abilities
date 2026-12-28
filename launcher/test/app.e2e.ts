import assert from "node:assert/strict";
import { mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { createRequire } from "node:module";
import os from "node:os";
import path from "node:path";
import { test, type TestContext } from "node:test";
import { _electron, type ElectronApplication, type Page } from "playwright-core";
import { loaderZip } from "./helpers.ts";
import { LOADER } from "../src/core/loader.ts";

const root = path.resolve(import.meta.dirname, ".."), shots = process.env.SHOTS;

/** Opens the real window on a pretend game folder. Nothing here touches Steam, Wine or a real game. */
async function open(t: TestContext, { game = true, kind = "windows", offline = true } = {}): Promise<{ app: ElectronApplication; page: Page; dir: string; game: string }> {
  const dir = await mkdtemp(path.join(os.tmpdir(), "bopl window ")), folder = path.join(dir, "Bopl Battle");
  await mkdir(game ? path.join(folder, "BoplBattle_Data") : dir, { recursive: true });
  if (game) await writeFile(path.join(folder, "BoplBattle.exe"), "");
  // The real loader is downloaded in use. Here an already installed one stands in for it.
  if (game) {
    const { unzip } = await import("../src/core/zip.ts");
    for (const [name, content] of unzip(loaderZip)) { await mkdir(path.dirname(path.join(folder, name)), { recursive: true }); await writeFile(path.join(folder, name), content); }
    await writeFile(path.join(folder, "BepInEx/launcher-loader.json"), JSON.stringify({ version: LOADER.version, files: [] }));
  }
  const app = await _electron.launch({ executablePath: createRequire(import.meta.url)("electron") as unknown as string, args: [root, ...(process.platform === "linux" ? ["--no-sandbox"] : [])], env: { ...process.env, BOPL_PRETEND_GAME: folder, BOPL_PRETEND_KIND: kind, ...(offline ? { BOPL_OFFLINE: "1" } : {}) } as Record<string, string> });
  t.after(async () => { await app.close(); await rm(dir, { recursive: true, force: true, maxRetries: 10, retryDelay: 300 }); });
  const page = await app.firstWindow();
  page.on("pageerror", error => { throw error; });
  await page.waitForFunction(() => document.getElementById("slime")?.dataset.mood !== undefined);
  return { app, page, dir, game: folder };
}

const shot = async (page: Page, name: string) => { if (shots) await page.screenshot({ path: path.join(shots, `${name}.png`) }); };

test("play, tune, share a code and use it", async t => {
  const { page, game } = await open(t);
  await shot(page, "1-home");
  assert.deepEqual(await page.locator("#list strong").allTextContents(), ["BoplAbilities", "GameImprovements", "AbilityWorkshop"]);
  await page.click("#slime");
  await page.waitForFunction(() => document.getElementById("slimeLabel")!.textContent === "Playing", undefined, { timeout: 15_000 });
  await page.waitForFunction(() => document.getElementById("status")!.textContent === "Your mods are on", undefined, { timeout: 15_000 });
  await shot(page, "2-playing");
  for (const mod of ["BoplAbilities", "GameImprovements", "AbilityWorkshop"]) assert.match(await readFile(path.join(game, `BepInEx/plugins/${mod}/${mod}.dll`), "latin1"), /^MZ/);
  await page.waitForFunction(() => document.getElementById("slimeLabel")!.textContent === "Play modded", undefined, { timeout: 20_000 });

  await page.click("#list button");
  await page.getByRole("switch", { name: "Shield" }).click();
  await shot(page, "3-tune");
  await page.click("summary >> text=Repulsor");
  const cooldown = page.locator("details[open] input").first();
  await cooldown.fill("999");
  await cooldown.press("Tab");
  await page.waitForFunction(() => document.querySelector<HTMLInputElement>("details[open] input")!.value === "60");
  await shot(page, "4-tune-numbers");
  const settings = await readFile(path.join(game, "BepInEx/config/boplabilities.cfg"), "utf8");
  assert.match(settings, /^Shield = false$/m);
  assert.match(settings, /\[Repulsor\][\s\S]*?^Cooldown = 60$/m);
  await page.click("#dialogBody >> text=Copy friend code");
  await page.waitForSelector("#toast:popover-open");
  assert.match((await page.textContent("#toast"))!, /mods and settings/);
  await page.locator("#dialogBody .actions").last().scrollIntoViewIfNeeded();
  await shot(page, "4b-tune-share");
  await page.click("#closeDialog");

  await page.click("#list > :nth-child(2) button");
  await page.click("summary >> text=Mouse");
  await page.getByRole("switch", { name: "Guide" }).click();
  await shot(page, "4c-improvements");
  const aim = () => readFile(path.join(game, "BepInEx/config/gameimprovements.cfg"), "utf8");
  for (let i = 0; i < 50 && !/^Guide = false$/m.test(await aim()); i++) await page.waitForTimeout(100); // saving takes a moment
  assert.match(await aim(), /^Guide = false$/m);
  await page.click("#closeDialog");

  await page.click("#copyCode");
  await page.click("#pasteCode");
  await page.waitForFunction(() => /2 changed settings/.test(document.getElementById("dialogBody")!.textContent!));
  assert.match(await page.inputValue("textarea"), /^BOPL1-/);
  await shot(page, "5-paste");
  await page.click("text=Use this code");
  await page.waitForFunction(() => document.querySelectorAll("#profile option").length === 2);
  assert.equal(await page.locator("#profile option:checked").textContent(), "My mods 2");

  await page.click("#openLog");
  await page.waitForSelector(".log .error");
  await shot(page, "6-log");
  await page.click("text=Copy report");
  await page.waitForFunction(() => /Report copied/.test(document.getElementById("toast")!.textContent!));
  await page.click("#closeDialog");
  await page.click("#openSettings");
  await shot(page, "7-settings");
  assert.doesNotMatch((await page.textContent("#dialogBody"))!, /wine/i, "Windows players never see Wine");
});

test("shows what to do when the game isn't there, and Wine only on a Mac", async t => {
  const { page } = await open(t, { game: false, kind: "mac" });
  assert.equal(await page.textContent("#slimeLabel"), "Find game");
  assert.ok(await page.isDisabled("#vanilla"));
  await shot(page, "8-not-found");
  await page.click("#openSettings");
  assert.match((await page.textContent("#dialogBody"))!, /Wine wrapper/);
});

test("walks a new Mac through the setup", async t => {
  const { page } = await open(t, { game: false, kind: "mac" });
  const press = (name: string) => page.getByRole("button", { name, exact: true }).click();
  const now = () => page.waitForSelector(".steps .now"), title = (text: string) => page.waitForFunction(want => document.querySelector(".steps .now strong")?.textContent === want, text);
  await press("Set up");
  await now();
  await shot(page, "11-setup-start");
  await press("Get it");
  await title("An empty wrapper");
  assert.match((await page.textContent(".steps .now"))!, /WS12WineSikarugir10\.0_8/);
  await shot(page, "12-setup-wrapper");
  await press("Open Sikarugir");
  await page.waitForSelector(".steps .wrong");
  await shot(page, "13-setup-wrong-engine");
  await press("Open Sikarugir");
  await title("Windows Steam");
  await press("Install");
  await page.waitForFunction(() => document.getElementById("setupStep")?.textContent === "Getting Steam 62%");
  await shot(page, "14-setup-steam");
  await page.waitForFunction(() => /Sign in to Steam/.test(document.querySelector(".steps .now")!.textContent!));
  await shot(page, "15-setup-signin");
  await press("Open Steam");
  // Steam shows the game by itself, so nobody has to press anything here.
  await page.waitForFunction(() => /43%/.test(document.querySelector(".steps .now")?.textContent ?? ""));
  await shot(page, "16-setup-game");
});

test("the window can't be tricked into doing anything else", async t => {
  const { page } = await open(t);
  type Bridge = { launcher: { call(name: string, ...args: unknown[]): Promise<{ ok: boolean; message?: string }> } };
  for (const name of ["constructor", "toString", "readFile", "__proto__"]) {
    assert.equal((await page.evaluate(n => (window as unknown as Bridge).launcher.call(n), name)).ok, false, name);
  }
  assert.equal((await page.evaluate(() => (window as unknown as Bridge).launcher.call("settings", "../../../secret.cfg"))).ok, false);
  assert.equal(await page.evaluate(() => typeof (window as unknown as { require?: unknown }).require), "undefined");
});

test("a finished update waits until nobody is busy, then installs once", async t => {
  const { app, page } = await open(t);
  // Answers like the real launcher, except that a new version is ready.
  await app.evaluate(({ ipcMain, BrowserWindow }) => {
    const box = globalThis as unknown as { asked: string[]; running: boolean; state: string | undefined };
    Object.assign(box, { asked: [], running: true, state: "ready" });
    ipcMain.removeHandler("call");
    ipcMain.handle("call", (_, name: string) => {
      box.asked.push(name);
      if (name === "updateLauncher") box.state = "installing";
      const updates = { launcher: "9.0.0", mods: [], ...(box.state ? { state: box.state } : {}) };
      return { ok: true, value: name === "view" ? { platform: "windows", version: "0.4.0", game: "C:\\Bopl Battle", loaderInstalled: true, running: box.running, profile: "main", profiles: [{ id: "main", name: "My mods" }], mods: [], strangers: [], configs: [], updates, updated: false, outcome: "" } : undefined };
    });
    BrowserWindow.getAllWindows()[0]!.webContents.send("changed");
  });
  const installs = () => app.evaluate(() => (globalThis as unknown as { asked: string[] }).asked.filter(a => a === "updateLauncher").length);
  const change = (now: object) => app.evaluate(({ BrowserWindow }, next) => { Object.assign(globalThis, next); BrowserWindow.getAllWindows()[0]!.webContents.send("changed"); }, now);
  await page.waitForFunction(() => /after you close the game/.test(document.getElementById("notices")!.textContent!));
  await shot(page, "9-update-waits");
  assert.equal(await installs(), 0, "not while playing");
  await page.click("#openSettings");
  await change({ running: false });
  await page.waitForFunction(() => document.getElementById("slimeLabel")!.textContent === "Play modded");
  assert.equal(await installs(), 0, "not while a dialog is open");
  await page.click("#closeDialog");
  await page.waitForFunction(() => document.getElementById("notices")!.textContent === "");
  await change({});
  await page.waitForTimeout(300);
  assert.equal(await installs(), 1, "exactly once");
  await change({ state: "getting" });
  await page.waitForFunction(() => /Getting launcher 9\.0\.0/.test(document.getElementById("notices")!.textContent!));
  await shot(page, "10-update-getting");
});

test("controllers show up, and an update says what's new", async t => {
  const { page } = await open(t);
  await page.evaluate(() => {
    const button = { pressed: false, touched: false, value: 0 };
    const pads = [["DualSense Wireless Controller (STANDARD GAMEPAD Vendor: 054c Product: 0ce6)", { ...button }], ["Xbox 360 Controller (XInput STANDARD GAMEPAD)", { ...button }]] as const;
    Object.assign(window, { pads });
    navigator.getGamepads = () => pads.map(([id, b]) => ({ id, connected: true, buttons: [b], axes: [0, 0, 0, 0] })) as unknown as Gamepad[];
  });
  await page.waitForSelector("#pads li:nth-child(2)");
  assert.deepEqual(await page.locator("#pads li").allTextContents().then(all => all.map(x => x.trim())), ["DualSense", "Xbox"]);
  await page.evaluate(() => { (window as unknown as { pads: [string, { pressed: boolean }][] }).pads[1]![1].pressed = true; });
  await page.waitForSelector("#pads li:nth-child(2).pressed");
  assert.equal(await page.locator("#pads li.pressed").count(), 1, "only the one that was pressed");
  await page.waitForTimeout(200);
  await shot(page, "11-controllers");
  for (const [a, b] of [["#pads", "#vanilla"], ["#pads", "footer"], ["#pads", ".mods"]]) {
    const [x, y] = await Promise.all([page.locator(a!).boundingBox(), page.locator(b!).boundingBox()]);
    assert.ok(x!.x + x!.width <= y!.x || y!.x + y!.width <= x!.x || x!.y + x!.height <= y!.y || y!.y + y!.height <= x!.y, `${a} doesn't lie on ${b}`);
  }
  await page.evaluate(() => { const { pads } = window as unknown as { pads: unknown[] }; pads.push(pads[0], pads[1]); });
  await page.waitForSelector("#pads li:nth-child(4)");
  assert.deepEqual(await page.locator("#pads li").allTextContents().then(all => all.map(x => x.trim())), ["1", "2", "3", "4"], "four of them still fit");
  await page.click("#openSettings");
  await page.click("text=Look");
  await page.waitForSelector(".news li:nth-child(5)");
  await page.waitForTimeout(200);
  await shot(page, "12-news");
  await page.click("text=Got it");
  assert.equal(await page.locator("#dialog[open]").count(), 0);
});
