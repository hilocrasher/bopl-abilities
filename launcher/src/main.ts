import { app, BrowserWindow, clipboard, dialog, ipcMain, Menu, net, screen, shell } from "electron";
import path from "node:path";
import { Launcher } from "./core/launcher.ts";
import { OUR_MODS } from "./core/mods.ts";
import { explain } from "./core/problem.ts";
import { report } from "./core/report.ts";
import { Mac } from "./platform/mac.ts";
import type { Platform } from "./platform/platform.ts";
import { Pretend } from "./platform/pretend.ts";
import { Windows } from "./platform/windows.ts";

const pretend = app.isPackaged ? undefined : process.env.BOPL_PRETEND_GAME;
if (pretend) app.setPath("userData", path.join(path.dirname(pretend), "launcher data"));

const thisComputer = (): Platform => {
  if (pretend) return new Pretend(pretend, process.env.BOPL_PRETEND_KIND);
  if (process.platform === "win32") return new Windows();
  if (process.platform === "darwin") return new Mac(undefined, undefined, mainScreen, path.join(app.isPackaged ? process.resourcesPath : path.join(app.getAppPath(), "out"), "pads"));
  throw new Error("BoplLauncher works on Windows and Mac.");
};

const mainScreen = () => {
  const { size, scaleFactor } = screen.getPrimaryDisplay();
  return [size, { width: Math.round(size.width * scaleFactor), height: Math.round(size.height * scaleFactor) }];
};

/** Tests get their own clipboard, so they never touch what somebody copied. */
let pretendText = "";
const copy = async (text: string) => { if (pretend) pretendText = text; else await clipboard.writeText(text); };
const pasted = async () => (pretend ? pretendText : await clipboard.readText());

let window: BrowserWindow | undefined;
const send = (channel: "changed" | "step", ...data: unknown[]) => { if (window && !window.isDestroyed()) window.webContents.send(channel, ...data); };

const start = async () => {
  const launcher = new Launcher({
    data: app.getPath("userData"),
    version: app.getVersion(),
    platform: thisComputer(),
    fetch: (url, init) => net.fetch(url, init as RequestInit),
    bundled: OUR_MODS.map(id => path.join(app.isPackaged ? process.resourcesPath : path.join(app.getAppPath(), "out"), `${id}.zip`)),
    say: (step, share) => send("step", step, share),
    changed: () => send("changed"),
  });

  const update = () => { if (!process.env.BOPL_OFFLINE) void launcher.autoUpdate(); };

  /** Everything the window may ask for. Nothing else gets through. */
  const calls = {
    view: () => launcher.view(),
    play: (modded: unknown) => launcher.play(modded === true),
    findGame: () => launcher.findGame(),
    setup: () => launcher.setup(),
    setupNext: () => launcher.setupNext(),
    pickGame: async () => {
      const { filePaths } = await dialog.showOpenDialog(window!, { title: "Pick the Bopl Battle folder", properties: ["openDirectory", "treatPackageAsDirectory"] });
      if (filePaths[0]) await launcher.pickGame(filePaths[0]);
    },
    addZip: async (dropped: unknown) => {
      if (typeof dropped === "string" && dropped) return launcher.addZip(dropped);
      const { filePaths } = await dialog.showOpenDialog(window!, { title: "Pick a mod zip", properties: ["openFile"], filters: [{ name: "Mod", extensions: ["zip"] }] });
      return filePaths[0] ? launcher.addZip(filePaths[0]) : undefined;
    },
    search: (words: unknown) => launcher.search(String(words)),
    addFromStore: (id: unknown, version: unknown) => launcher.addFromStore(String(id), String(version)),
    switchMod: (id: unknown, on: unknown) => launcher.switchMod(String(id), on === true),
    removeMod: (id: unknown) => launcher.removeMod(String(id)),
    removeStranger: (name: unknown) => launcher.removeStranger(String(name)),
    newProfile: (name: unknown) => launcher.newProfile(String(name)),
    selectProfile: async (id: unknown) => { await launcher.selectProfile(String(id)); update(); },
    renameProfile: (name: unknown) => launcher.renameProfile(String(name)),
    deleteProfile: () => launcher.deleteProfile(),
    copyCode: async () => copy(await launcher.copyCode()),
    pasted: async () => (await pasted()).slice(0, 100_000),
    previewCode: (code: unknown) => launcher.previewCode(String(code)),
    useCode: (code: unknown) => launcher.useCode(String(code)),
    settings: (file: unknown) => launcher.settings(String(file)),
    changeSetting: (file: unknown, section: unknown, key: unknown, value: unknown) => launcher.changeSetting(String(file), String(section), String(key), String(value)),
    resetSettings: (file: unknown) => launcher.resetSettings(String(file)),
    removeMods: () => launcher.removeMods(),
    log: () => launcher.log(),
    copyLog: async () => copy(await launcher.log()),
    copyReport: async () => copy(report(await launcher.view(), await launcher.log().catch(() => ""))),
    openGameFolder: async () => { const { game } = await launcher.view(); if (game) await shell.openPath(game); },
    openStorePage: async (page: unknown) => { if (/^https:\/\/thunderstore\.io\//.test(String(page))) await shell.openExternal(String(page)); },
    updateMods: () => launcher.updateMods(),
    updateLauncher: async () => { await launcher.updateLauncher(); setTimeout(() => app.quit(), 300); },
  };

  ipcMain.handle("call", async (event, name: unknown, ...args: unknown[]) => {
    if (event.senderFrame !== window?.webContents.mainFrame || typeof name !== "string" || !Object.hasOwn(calls, name)) return { ok: false, message: "Unknown request", help: "" };
    try {
      return { ok: true, value: await (calls[name as keyof typeof calls] as (...a: unknown[]) => unknown)(...args) };
    } catch (error) {
      const problem = explain(error);
      if (problem !== error) console.error(error);
      return { ok: false, message: problem.message, help: problem.help };
    }
  });

  await launcher.open().catch(error => console.error(error));
  open();
  update();
  setInterval(update, 30 * 60_000);
  setInterval(() => void launcher.refresh(), 5000);
};

const open = () => {
  window = new BrowserWindow({
    width: 1040, height: 680, minWidth: 900, minHeight: 600, show: false, title: "BoplLauncher", backgroundColor: "#5EC2FF",
    titleBarStyle: process.platform === "darwin" ? "hiddenInset" : "default",
    webPreferences: { preload: path.join(import.meta.dirname, "preload.cjs"), contextIsolation: true, sandbox: true, nodeIntegration: false },
  });
  window.webContents.setWindowOpenHandler(() => ({ action: "deny" }));
  window.webContents.on("will-navigate", event => event.preventDefault());
  window.webContents.session.setPermissionRequestHandler((_, __, allow) => allow(false));
  if (pretend) {
    // Test windows work normally but can't be seen or clicked, so they're never in anyone's way.
    window.setOpacity(0);
    window.setIgnoreMouseEvents(true);
    if (process.platform === "darwin") window.setHiddenInMissionControl(true);
  }
  window.once("ready-to-show", () => (pretend ? window!.showInactive() : window!.show()));
  void window.loadFile(path.join(import.meta.dirname, "ui/index.html"));
};

if (app.requestSingleInstanceLock() || pretend) {
  app.on("second-instance", () => { if (window) { if (window.isMinimized()) window.restore(); window.focus(); } });
  app.on("window-all-closed", () => app.quit());
  if (process.platform === "win32") Menu.setApplicationMenu(null);
  void app.whenReady().then(start);
} else app.quit();
