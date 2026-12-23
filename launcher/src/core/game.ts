import { existsSync } from "node:fs";
import { readFile } from "node:fs/promises";
import path from "node:path";
import { child, parseVdf, text } from "./vdf.ts";

export const GAME_ID = "1686940";
export const GAME_EXE = "BoplBattle.exe";
export const GAME_NAME = "Bopl Battle";

export const isGameFolder = (dir: string) => existsSync(path.join(dir, GAME_EXE)) && existsSync(path.join(dir, "BoplBattle_Data"));

/** People pick folders near the right one, so look a little around it. */
export function gameFolderNear(picked: string): string | undefined {
  const dir = picked.toLowerCase().endsWith(".exe") ? path.dirname(picked) : picked;
  const places = [dir, path.dirname(dir), path.join(dir, GAME_NAME), path.join(dir, "common", GAME_NAME), path.join(dir, "steamapps", "common", GAME_NAME)];
  return places.find(isGameFolder);
}

/**
 * Looks through every library of one Steam install, also on other drives.
 * `toHost` turns a Windows path into one this computer can open.
 */
export async function findInSteam(steamDir: string, toHost: (windowsPath: string) => string | undefined = p => p): Promise<string | undefined> {
  const libraries = new Set([steamDir]);
  for (const file of ["steamapps/libraryfolders.vdf", "config/libraryfolders.vdf"]) {
    const content = await readFile(path.join(steamDir, file), "utf8").catch(() => "");
    for (const [key, value] of Object.entries(child(parseVdf(content), "libraryfolders") ?? {})) {
      if (!/^\d+$/.test(key)) continue;
      const windowsPath = typeof value === "string" ? value : text(value, "path"); // older Steam versions list plain paths
      const dir = windowsPath && toHost(windowsPath);
      if (dir) libraries.add(dir);
    }
  }
  for (const library of libraries) {
    const apps = path.join(library, "steamapps");
    const manifest = await readFile(path.join(apps, `appmanifest_${GAME_ID}.acf`), "utf8").catch(() => "");
    const folder = text(child(parseVdf(manifest), "AppState"), "installdir") ?? GAME_NAME;
    const dir = path.join(apps, "common", folder);
    if (path.dirname(dir) === path.join(apps, "common") && isGameFolder(dir)) return dir;
  }
  return undefined;
}
