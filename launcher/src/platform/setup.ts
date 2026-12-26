import { accessSync, constants, existsSync } from "node:fs";
import { mkdir, readFile, readdir, rm, stat, writeFile } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { GAME_ID, isGameFolder } from "../core/game.ts";
import { sha256 } from "../core/files.ts";
import { Problem } from "../core/problem.ts";
import { child, parseVdf, text } from "../core/vdf.ts";
import type { Get, Setup, SetupState, WineHome } from "./platform.ts";
import { type Env, type Result, run } from "./run.ts";

/** Sikarugir's own app from its own release page, the same file Homebrew installs. It fetches everything else itself. */
export const CREATOR = {
  app: "Sikarugir Creator.app",
  url: "https://github.com/Sikarugir-App/Creator/releases/download/v1.0.2/Creator-v1.0.2.tar.xz",
  sha256: "e7852e78a02b6958708563e87aedf55986cbf6a7e6d6bcb3d661d8fccb15b7bd",
};
const STEAM_SETUP = "https://cdn.akamai.steamstatic.com/client/installer/SteamSetup.exe";
const STEAM_IN_WRAPPER = "/Program Files (x86)/Steam/steam.exe";
/** What a wrapper starts when nobody has put a program in it yet. */
const NOTHING = "/nothing.exe";

/** What the setup needs from the rest of the Mac code. */
export interface Tools {
  folders: string[];
  prefixOf(wine: WineHome): string;
  wineHomes(): Promise<WineHome[]>;
  steamIn(wine: WineHome): string | undefined;
  wine(wine: WineHome, args: string[], timeout?: number): Promise<Result>;
  startWine(wine: WineHome, args: string[], cwd: string, more?: Env): Promise<void>;
  open(app: string): Promise<void>;
}

/** Steam's own note about the game: not there yet, on its way, or complete. */
export function installState(manifest: string): { done: boolean; share?: number } {
  const app = child(parseVdf(manifest), "AppState");
  if (!app) return { done: false };
  const [all, got] = ["BytesToDownload", "BytesDownloaded"].map(key => Number(text(app, key) ?? 0));
  return { done: text(app, "StateFlags") === "4", ...(all ? { share: Math.min(1, got! / all) } : {}) };
}

/** Steam's window stays black in Wine 11, so only older engines will do. */
export const engineWorks = (version: string) => !/\b1[1-9]\.\d/.test(version);

/** Takes a new Mac from nothing to an installed game, one step at a time. It looks at what's there, so it can always go on later. */
export class MacSetup implements Setup {
  private readonly tools: Tools;
  private readonly creator: typeof CREATOR;

  constructor(tools: Tools, creator = CREATOR) {
    this.tools = tools;
    this.creator = creator;
  }

  async state(): Promise<SetupState> {
    if (!(await this.hasRosetta())) return { step: "rosetta" };
    const wine = await this.withSteam();
    if (!wine) {
      const empty = await this.emptyWrappers(), good = empty.find(w => w.works);
      if (good) return { step: "steam", wine: good.wine.name };
      if (empty.length > 0) return { step: "wrapper", wrongEngine: true };
      return { step: this.creatorApp() ? "wrapper" : "creator" };
    }
    const steam = this.tools.steamIn(wine)!;
    const users = child(parseVdf(await readFile(path.join(steam, "config/loginusers.vdf"), "utf8").catch(() => "")), "users");
    if (!users || Object.keys(users).length === 0) return { step: "signin", wine: wine.name };
    const { done, share } = installState(await readFile(path.join(steam, `steamapps/appmanifest_${GAME_ID}.acf`), "utf8").catch(() => ""));
    if (done && isGameFolder(path.join(steam, "steamapps/common/Bopl Battle"))) return { step: "done", wine: wine.name };
    return { step: "game", wine: wine.name, ...(share === undefined ? {} : { share }) };
  }

  async next(say: (step: string, share?: number) => void, get: Get): Promise<void> {
    const { step } = await this.state();
    if (step === "rosetta") {
      say("Installing Rosetta");
      // The window says that this means agreeing to Apple's license.
      await run("/usr/sbin/softwareupdate", ["--install-rosetta", "--agree-to-license"], undefined, 15 * 60_000);
      if (!(await this.hasRosetta())) throw new Problem("Rosetta didn't install", "Check your internet connection and try again.");
    } else if (step === "creator") await this.getCreator(say, get);
    else if (step === "wrapper") await this.tools.open(this.creatorApp()!);
    else if (step === "steam") await this.installSteam((await this.emptyWrappers()).find(w => w.works)!.wine, say, get);
    else if (step === "signin") await this.tools.open((await this.withSteam())!.home);
    else if (step === "game") {
      const wine = (await this.withSteam())!;
      await this.tools.startWine(wine, ["C:\\Program Files (x86)\\Steam\\steam.exe", `steam://install/${GAME_ID}`], this.tools.prefixOf(wine));
    }
  }

  private async hasRosetta(): Promise<boolean> {
    return process.arch !== "arm64" || (await run("/usr/bin/arch", ["-x86_64", "/usr/bin/true"])).ok;
  }

  private creatorApp = () => this.tools.folders.map(f => path.join(f, this.creator.app)).find(f => existsSync(f));

  private async withSteam(): Promise<WineHome | undefined> {
    return (await this.tools.wineHomes()).find(w => w.kind === "app" && existsSync(path.join(this.tools.steamIn(w)!, "steam.exe")));
  }

  /** Wrappers without a program in them, newest first. Somebody's wrapper for another game is never touched. */
  private async emptyWrappers(): Promise<{ wine: WineHome; works: boolean }[]> {
    const found: { wine: WineHome; works: boolean; made: number }[] = [];
    for (const folder of this.tools.folders) {
      for (const name of await readdir(folder).catch(() => [])) {
        const home = path.join(folder, name), contents = path.join(home, "Contents"), engine = path.join(contents, "SharedSupport/wine");
        if (!name.endsWith(".app") || !existsSync(path.join(engine, "bin/wine"))) continue;
        const program = await run("/usr/bin/plutil", ["-extract", "Program Name and Path", "raw", "-o", "-", path.join(contents, "Info.plist")]);
        if (!program.ok || ![NOTHING, STEAM_IN_WRAPPER].includes(program.out.trim())) continue;
        const version = await readFile(path.join(engine, "version"), "utf8").catch(() => "");
        found.push({ wine: { kind: "app", home, name: name.slice(0, -4) }, works: engineWorks(version), made: (await stat(engine)).ctimeMs });
      }
    }
    return found.sort((a, b) => b.made - a.made);
  }

  private async getCreator(say: (step: string, share?: number) => void, get: Get): Promise<void> {
    say("Getting Sikarugir");
    const bytes = await get(this.creator.url, 50 * 1024 * 1024, share => say("Getting Sikarugir", share));
    if (sha256(bytes) !== this.creator.sha256) throw new Problem("The Sikarugir download is damaged", "Try again.");
    const folder = this.tools.folders.find(f => { try { accessSync(f, constants.W_OK); return true; } catch { return false; } }) ?? this.tools.folders[1]!;
    await mkdir(folder, { recursive: true });
    await mkdir(this.tools.folders[2]!, { recursive: true }); // where it saves new wrappers
    const file = path.join(os.tmpdir(), `sikarugir-${process.pid}.tar.xz`);
    try {
      await writeFile(file, bytes);
      await run("/usr/bin/tar", ["-xJf", file, "-C", folder], undefined, 60_000);
    } finally { await rm(file, { force: true }); }
    const app = this.creatorApp();
    if (!app) throw new Problem("Sikarugir couldn't be unpacked", "Try again.");
    await this.tools.open(app);
  }

  private async installSteam(wine: WineHome, say: (step: string, share?: number) => void, get: Get): Promise<void> {
    const contents = path.join(wine.home, "Contents"), plist = path.join(contents, "Info.plist"), prefix = this.tools.prefixOf(wine);
    say("Preparing the wrapper");
    for (const [key, type, value] of [["D3DMETAL", "-integer", "1"], ["Program Name and Path", "-string", STEAM_IN_WRAPPER], ["Symlinks In User Folder", "-bool", "false"]] as const) {
      if (!(await run("/usr/bin/plutil", ["-replace", key, type, value, plist])).ok) throw new Problem(`${wine.name} can't be changed`, "Make a new wrapper in Sikarugir and try again.");
    }
    if (!existsSync(path.join(prefix, "drive_c/windows"))) await run(path.join(contents, "MacOS/launcher"), ["WSS-wineprefixcreate"], undefined, 5 * 60_000);
    say("Getting Steam");
    const setup = await get(STEAM_SETUP, 50 * 1024 * 1024, share => say("Getting Steam", share));
    if (Buffer.from(setup.subarray(0, 2)).toString("latin1") !== "MZ") throw new Problem("The Steam download is damaged", "Try again.");
    const file = path.join(prefix, "drive_c/SteamSetup.exe");
    try {
      await writeFile(file, setup);
      say("Installing Steam");
      await this.tools.wine(wine, ["C:\\SteamSetup.exe", "/S"], 5 * 60_000);
    } finally { await rm(file, { force: true }); }
    if (!(await this.withSteam())) throw new Problem("Steam didn't install", "Try again. If it keeps failing, make a new wrapper in Sikarugir.");
    say("Opening Steam");
    await this.tools.open(wine.home);
  }
}
