import { existsSync } from "node:fs";
import path from "node:path";
import { findInSteam, GAME_EXE, GAME_ID } from "../core/game.ts";
import { MODS_ON } from "../core/loader.ts";
import { Problem } from "../core/problem.ts";
import { type Place, type Platform, until } from "./platform.ts";
import { run, start } from "./run.ts";

/** Reads one value from the output of `reg query`. */
export const registryValue = (output: string, name: string) =>
  new RegExp(`^\\s*${name}\\s+REG_\\w+\\s+(.+?)\\s*$`, "im").exec(output)?.[1];

export class Windows implements Platform {
  readonly kind = "windows";

  private async steamFolders(): Promise<string[]> {
    const places: [string, string][] = [
      ["HKCU\\Software\\Valve\\Steam", "SteamPath"],
      ["HKLM\\SOFTWARE\\WOW6432Node\\Valve\\Steam", "InstallPath"],
      ["HKLM\\SOFTWARE\\Valve\\Steam", "InstallPath"],
    ];
    const found = await Promise.all(places.map(async ([key, name]) => registryValue((await run("reg", ["query", key, "/v", name])).out, name)));
    const usual = [process.env["ProgramFiles(x86)"], process.env.ProgramFiles].filter(p => p !== undefined).map(p => path.join(p, "Steam"));
    return [...new Set([...found.filter(p => p !== undefined), ...usual].map(p => path.normalize(p)))].filter(p => existsSync(p));
  }

  async find(): Promise<Place | undefined> {
    for (const steam of await this.steamFolders()) {
      const game = await findInSteam(steam);
      if (game) return { game };
    }
    return undefined;
  }

  async place(game: string): Promise<Place> {
    return { game };
  }

  /** Windows loads the mod loader by itself. */
  async prepare(): Promise<boolean> {
    return false;
  }

  async launch(_place: Place, modded: boolean, say: (step: string) => void): Promise<void> {
    const steam = (await this.steamFolders()).map(f => path.join(f, "steam.exe")).find(f => existsSync(f));
    if (!steam) throw new Problem("Steam isn't installed", "Install Steam, sign in, then press Play again.");
    say("Starting through Steam");
    await start(steam, ["-applaunch", GAME_ID, ...(modded ? MODS_ON : [])]);
    if (!(await until(() => this.isGameRunning(), 120_000))) throw new Problem("Bopl Battle didn't start", "Check the Steam window for a message, then press Play again.");
  }

  async isGameRunning(): Promise<boolean> {
    const { out } = await run("tasklist", ["/FI", `IMAGENAME eq ${GAME_EXE}`, "/NH", "/FO", "CSV"]);
    return out.toLowerCase().includes(GAME_EXE.toLowerCase());
  }

  updatesItself() { return true; }

  async installUpdate(file: string): Promise<void> {
    await start(file, ["/S", "--force-run"]);
  }
}
