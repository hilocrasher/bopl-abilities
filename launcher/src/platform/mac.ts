import { accessSync, constants, existsSync, realpathSync } from "node:fs";
import { copyFile, mkdir, readFile, readdir, writeFile } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { findInSteam, GAME_EXE, GAME_ID } from "../core/game.ts";
import { MODS_ON } from "../core/loader.ts";
import { Problem } from "../core/problem.ts";
import { type Place, type Platform, until, type WineHome } from "./platform.ts";
import { type Env, run, start } from "./run.ts";
import { SCREENS, type Size, staleScreen } from "./screen.ts";
import { MacSetup } from "./setup.ts";

const CROSSOVER = "/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine";
const STEAM_EXE = "C:\\Program Files (x86)\\Steam\\steam.exe";
const OVERRIDES = `HKCU\\Software\\Wine\\AppDefaults\\${GAME_EXE}\\DllOverrides`;

/** Where the mod listens for controllers, the same number as in MacPads.cs. */
export const PADS_PORT = "47810";

/** The folder that holds drive_c. */
export const prefixOf = (wine: WineHome) => (wine.kind === "app" ? path.join(wine.home, "Contents/SharedSupport/prefix") : wine.home);

/** Turns C:\Games into the real folder, following Wine's own drive letters. */
export function windowsToMac(prefix: string, windowsPath: string): string | undefined {
  const [, letter, rest] = /^([a-z]):[\\/]*(.*)$/i.exec(windowsPath) ?? [];
  if (!letter) return undefined;
  const drive = letter.toLowerCase() === "c" ? path.join(prefix, "drive_c") : path.join(prefix, "dosdevices", `${letter.toLowerCase()}:`);
  try {
    return path.join(realpathSync(drive), rest!.replaceAll("\\", "/"));
  } catch {
    return undefined; // that drive isn't plugged in
  }
}

/** Whether Wine is told to let the mod loader's winhttp.dll in, for this game. */
export function hasOverride(registry: string): boolean {
  const start = registry.toLowerCase().indexOf(`[software\\\\wine\\\\appdefaults\\\\${GAME_EXE.toLowerCase()}\\\\dlloverrides]`);
  if (start < 0) return false;
  const section = registry.slice(start).split(/\n\s*\n/)[0]!;
  return /^"\*?winhttp"="(native,\s*builtin|n,b)"/im.test(section);
}

export class Mac implements Platform {
  readonly kind = "mac";
  readonly setup: MacSetup;
  private readonly appFolders: string[];
  private readonly bottles: string;
  private readonly screen: () => Size[];
  private readonly pads: string | undefined;

  /** `screen` tells the size of the main screen, in points and in pixels. `pads` is the little program that reads controllers. */
  constructor(home = os.homedir(), applications = "/Applications", screen: () => Size[] = () => [], pads?: string) {
    this.screen = screen;
    this.pads = pads;
    this.appFolders = [applications, path.join(home, "Applications"), path.join(home, "Applications/Sikarugir"), path.join(applications, "Sikarugir")];
    this.bottles = path.join(home, "Library/Application Support/CrossOver/Bottles");
    this.setup = new MacSetup({
      folders: this.appFolders, prefixOf, wineHomes: () => this.wineHomes(), steamIn: wine => this.steamIn(wine),
      wine: (wine, args, timeout) => this.wine(wine, args, timeout), startWine: (wine, args, cwd, more) => this.startWine(wine, args, cwd, more),
      open: app => start("/usr/bin/open", [app]),
    });
  }

  /** Every Wine setup on this Mac that has Steam in it. */
  async wineHomes(): Promise<WineHome[]> {
    const homes: WineHome[] = [];
    for (const folder of this.appFolders) {
      for (const name of await readdir(folder).catch(() => [])) {
        if (name.endsWith(".app")) homes.push({ kind: "app", home: path.join(folder, name), name: name.slice(0, -4) });
      }
    }
    for (const name of await readdir(this.bottles).catch(() => [])) homes.push({ kind: "crossover", home: path.join(this.bottles, name), name });
    return homes.filter(w => existsSync(path.join(prefixOf(w), "drive_c")) && this.steamIn(w));
  }

  private steamIn(wine: WineHome): string | undefined {
    const c = path.join(prefixOf(wine), "drive_c");
    return ["Program Files (x86)/Steam", "Program Files/Steam"].map(p => path.join(c, p)).find(p => existsSync(p));
  }

  async find(): Promise<Place | undefined> {
    for (const wine of await this.wineHomes()) {
      const game = await findInSteam(this.steamIn(wine)!, p => windowsToMac(prefixOf(wine), p));
      if (game) return { game, wine };
    }
    return undefined;
  }

  async place(game: string): Promise<Place | undefined> {
    const homes = await this.wineHomes();
    const holds = homes.find(w => game.startsWith(prefixOf(w) + path.sep));
    if (holds) return { game, wine: holds };
    // The game can sit on another drive that one of the Wine setups uses.
    for (const wine of homes) if ((await findInSteam(this.steamIn(wine)!, p => windowsToMac(prefixOf(wine), p))) === game) return { game, wine };
    return homes[0] && { game, wine: homes[0] };
  }

  async prepare({ wine }: Place, backupDir: string): Promise<boolean> {
    if (!wine) throw noWine();
    const file = path.join(prefixOf(wine), "user.reg");
    const registry = await readFile(file, "latin1").catch(() => "");
    if (hasOverride(registry)) return false;
    await mkdir(backupDir, { recursive: true });
    if (registry) await copyFile(file, path.join(backupDir, "user.reg"));
    await this.wine(wine, ["reg", "add", OVERRIDES, "/v", "winhttp", "/d", "native,builtin", "/f"]);
    const { out } = await this.wine(wine, ["reg", "query", OVERRIDES, "/v", "winhttp"]);
    if (/native,\s*builtin/i.test(out)) return true;
    throw new Problem("Wine didn't accept the mod setting", `Open ${wine.name}'s Wine settings (winecfg). Under Applications add ${GAME_EXE}. Under Libraries add winhttp and set it to "native, builtin".`);
  }

  async launch({ game, wine }: Place, modded: boolean, say: (step: string) => void): Promise<void> {
    if (!wine) throw noWine();
    if (!(await this.isSteamRunning())) {
      say("Opening Steam");
      if (wine.kind === "app") await start("/usr/bin/open", ["-g", wine.home]);
      else await this.startWine(wine, [STEAM_EXE], prefixOf(wine));
      say("Waiting for Steam");
      if (!(await until(async () => (await this.isSteamRunning()) && (await this.isSignedIn(wine)), 150_000, 3000))) {
        throw new Problem("Steam isn't ready", "Sign in to Steam in the window that opened, then press Play again.");
      }
    }
    say("Opening Bopl Battle");
    await this.fitScreen(wine).catch(() => undefined); // the game starts without it too
    const options = modded ? MODS_ON : [];
    // Wine loses controllers now and then. The mod takes over from here what the game misses, and this ends with the game.
    if (modded && this.pads && existsSync(this.pads)) await start(this.pads, [PADS_PORT]).catch(() => undefined);
    // Starting the game directly, instead of through Steam, also gives it the keyboard right away.
    await this.startWine(wine, [GAME_EXE, ...options], game, { SteamAppId: GAME_ID, SteamGameId: GAME_ID, ...(modded ? { WINEDLLOVERRIDES: "winhttp=n,b" } : {}) });
    if (await this.staysOpen(40_000)) return;
    say("Trying through Steam");
    await this.startWine(wine, [STEAM_EXE, "-applaunch", GAME_ID, ...options], prefixOf(wine));
    if (!(await this.staysOpen(90_000))) throw new Problem("Bopl Battle didn't start", "Quit and reopen Steam, then press Play again.");
  }

  /** Tells Wine about the screen the Mac has now, if it still believes in an old one. Steam can stay open. */
  private async fitScreen(wine: WineHome): Promise<void> {
    const { out } = await this.wine(wine, ["reg", "query", SCREENS, "/s", "/v", "Current"], 10_000);
    const stale = staleScreen(out, this.screen());
    if (stale) await this.wine(wine, ["reg", "copy", stale.from, stale.to, "/f"], 10_000);
  }

  private async staysOpen(ms: number): Promise<boolean> {
    if (!(await until(() => this.isGameRunning(), ms))) return false;
    await new Promise(done => setTimeout(done, 4000));
    return this.isGameRunning();
  }

  async isGameRunning(): Promise<boolean> {
    return (await run("/usr/bin/pgrep", ["-f", GAME_EXE.replace(".", "\\.")])).ok;
  }

  private async isSteamRunning(): Promise<boolean> {
    return (await run("/usr/bin/pgrep", ["-f", "[Ss]team\\\\steam\\.exe"])).ok;
  }

  private async isSignedIn(wine: WineHome): Promise<boolean> {
    const { out } = await this.wine(wine, ["reg", "query", "HKCU\\Software\\Valve\\Steam\\ActiveProcess", "/v", "ActiveUser"]);
    return /ActiveUser\s+REG_DWORD\s+0x(?!0+\s*$)[0-9a-f]+/im.test(out);
  }

  private async wine(wine: WineHome, args: string[], timeout = 60_000) {
    const { file, before, env } = await this.command(wine);
    return run(file, [...before, ...args], env, timeout);
  }

  private async startWine(wine: WineHome, args: string[], cwd: string, more: Env = {}): Promise<void> {
    const { file, before, env } = await this.command(wine);
    await start(file, [...before, ...args], cwd, { ...env, ...more });
  }

  private async command(wine: WineHome): Promise<{ file: string; before: string[]; env: Env }> {
    if (wine.kind === "crossover") {
      if (!existsSync(CROSSOVER)) throw new Problem("CrossOver isn't installed", "Put CrossOver in your Applications folder.");
      return { file: CROSSOVER, before: ["--bottle", wine.name], env: {} };
    }
    const contents = path.join(wine.home, "Contents"), bin = path.join(contents, "SharedSupport/wine/bin");
    const file = ["wine", "wine64"].map(f => path.join(bin, f)).find(f => existsSync(f));
    if (!file) throw new Problem(`Wine is missing in ${wine.name}`, "Open the wrapper's Configure app and install an engine.");
    const { out } = await run("/usr/bin/plutil", ["-convert", "json", "-o", "-", path.join(contents, "Info.plist")]);
    let options: Record<string, unknown> = {};
    try { options = JSON.parse(out); } catch { /* use Wine's own defaults */ }
    return { file, before: [], env: wrapperEnv(wine.home, options) };
  }

  private readonly app = path.resolve(process.execPath, "../../..");

  /** Not when it runs straight from the download, or from a folder this person can't change. */
  updatesItself(): boolean {
    if (!this.app.endsWith(".app") || this.app.startsWith("/Volumes/") || this.app.includes("/AppTranslocation/")) return false;
    try { accessSync(path.dirname(this.app), constants.W_OK); return true; } catch { return false; }
  }

  /** Swaps the app for the new one once this launcher has quit, then opens it again. */
  async installUpdate(file: string): Promise<void> {
    if (!this.updatesItself()) { await start("/usr/bin/open", [file]); return; }
    const script = path.join(path.dirname(file), "update.sh");
    await writeFile(script, updateScript, { mode: 0o700 });
    await start("/bin/bash", [script, String(process.pid), file, this.app]);
  }
}

const noWine = () => new Problem("No Wine wrapper found", "Install Windows Steam with Sikarugir or CrossOver, then open the launcher again.");

/** The same settings the wrapper app itself gives Wine, so the game looks and runs the same. */
export function wrapperEnv(app: string, options: Record<string, unknown>): Env {
  const on = (name: string) => [1, "1", true].includes(options[name] as never);
  const contents = path.join(app, "Contents"), wine = path.join(contents, "SharedSupport/wine");
  // Newer wrappers keep the graphics parts next to Wine.
  const renderers = ["SharedSupport/renderer", "Frameworks/renderer"].map(f => path.join(contents, f)).find(f => existsSync(f)) ?? "";
  const libraries = [path.join(wine, "lib"), path.join(wine, "lib64"), path.join(contents, "Frameworks"), path.join(contents, "Frameworks/GStreamer.framework/Libraries"), "/opt/wine/lib", "/usr/lib", "/usr/libexec", "/usr/lib/system"];
  const env: Env = { WINEPREFIX: path.join(contents, "SharedSupport/prefix"), WINEDEBUG: "-all", ...(on("WINEMSYNC") ? { WINEMSYNC: "1" } : {}), ...(on("WINEESYNC") ? { WINEESYNC: "1" } : {}) };
  const renderer = on("D3DMETAL") ? "d3dmetal" : on("DXMT") ? "dxmt" : on("DXVK") ? "dxvk" : undefined;
  const dlls = renderer && path.join(renderers, renderer, "wine");
  if (dlls && existsSync(dlls)) {
    env.WINEDLLPATH_PREPEND = dlls;
    env[`WINEDLLPATH_${renderer.toUpperCase()}`] = dlls;
    if (renderer === "d3dmetal") {
      const external = path.join(renderers, renderer, "external"), shared = path.join(external, "libd3dshared.dylib");
      env.CX_D3DMETALPATH = path.join(external, "D3DMetal.framework/D3DMetal");
      env.CX_APPLEGPT_LIBD3DSHARED_PATH = env.CX_APPLEGPTK_LIBD3DSHARED_PATH = shared;
      libraries.unshift(external);
    }
  }
  env.DYLD_FALLBACK_LIBRARY_PATH = libraries.join(":");
  return env;
}

const updateScript = `#!/bin/bash
# Waits for the launcher to quit, puts the new app in its place, and opens it. The old app comes back if anything fails.
pid="$1"; dmg="$2"; app="$3"
for _ in $(seq 60); do kill -0 "$pid" 2>/dev/null || break; sleep 0.5; done
mount="$(mktemp -d)"
if hdiutil attach "$dmg" -nobrowse -readonly -mountpoint "$mount" >/dev/null && new="$(ls -d "$mount"/*.app | head -1)" && ditto "$new" "$app.new" && mv "$app" "$app.old"; then
  if mv "$app.new" "$app"; then rm -rf "$app.old"; else mv "$app.old" "$app"; fi
fi
rm -rf "$app.new"
hdiutil detach "$mount" >/dev/null 2>&1
open "$app"
`;
