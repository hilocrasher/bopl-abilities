import { existsSync } from "node:fs";
import { readFile, rename, mkdir } from "node:fs/promises";
import path from "node:path";
import { readJson, removeFile, sha256, writeSafely, type Backups } from "./files.ts";
import { Problem } from "./problem.ts";
import { unzip } from "./zip.ts";

/** The one BepInEx build this game needs, on Windows and in Wine alike. The checksum is GitHub's own. */
export const LOADER = {
  version: "5.4.23.6",
  url: "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip",
  sha256: "6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755",
} as const;

const NOTE = "BepInEx/launcher-loader.json";
const SWITCH = "doorstop_config.ini";
const needed = ["winhttp.dll", SWITCH, "BepInEx/core/BepInEx.dll", "BepInEx/core/BepInEx.Preloader.dll", "BepInEx/core/0Harmony.dll"];

interface Note { version: string; files: string[] }

export async function loaderState(game: string): Promise<{ installed: boolean; current: boolean }> {
  const installed = needed.every(f => existsSync(path.join(game, f)));
  const note = await readJson<Note>(path.join(game, NOTE));
  return { installed, current: installed && note?.version === LOADER.version };
}

export async function installLoader(game: string, bytes: Uint8Array, backups: Backups, checksum: string = LOADER.sha256): Promise<void> {
  if (sha256(bytes) !== checksum) throw new Problem("The mod loader download is damaged", "Try again. If it keeps happening, your network may be changing downloads.");
  const files = unzip(bytes);
  if (!needed.every(f => files.has(f))) throw new Problem("The mod loader download is incomplete", "Try again.");
  const old = await readJson<Note>(path.join(game, NOTE));
  for (const [name, content] of files) {
    const target = path.join(game, name);
    const now = await readFile(target).catch(() => undefined);
    if (now && sha256(now) === sha256(content)) continue;
    if (now && !old?.files.includes(name)) await backups.keep(game, target); // somebody else's file
    await writeSafely(target, content);
  }
  await writeSafely(path.join(game, NOTE), JSON.stringify({ version: LOADER.version, files: [...files.keys()] } satisfies Note));
}

/** Turns mods on or off for the next start, without touching anything else. */
export async function switchLoader(game: string, on: boolean): Promise<void> {
  const file = path.join(game, SWITCH);
  const text = await readFile(file, "utf8").catch(() => undefined);
  if (text === undefined) {
    if (on) throw new Problem("The mod loader is missing", "Press Play modded to install it.");
    return;
  }
  const line = /^(\s*enabled\s*=\s*)(true|false)\s*$/im;
  if (!line.test(text)) throw new Problem("The mod loader's settings are damaged", "In Settings, press Remove mods from the game, then Play modded.");
  const next = text.replace(line, `$1${on}`);
  if (next !== text) await writeSafely(file, next);
}

export async function isLoaderOn(game: string): Promise<boolean> {
  const text = await readFile(path.join(game, SWITCH), "utf8").catch(() => "");
  return /^\s*enabled\s*=\s*true\s*$/im.test(text) && existsSync(path.join(game, "winhttp.dll"));
}

/** Puts the game back to how Steam installed it. The whole BepInEx folder moves to the backups. */
export async function removeLoader(game: string, backups: Backups): Promise<void> {
  const note = await readJson<Note>(path.join(game, NOTE));
  for (const name of note?.files ?? [...needed, ".doorstop_version", "changelog.txt"]) {
    if (!name.startsWith("BepInEx/")) await removeFile(game, path.join(game, name));
  }
  const folder = path.join(game, "BepInEx");
  if (!existsSync(folder)) return;
  await mkdir(backups.dir, { recursive: true });
  let target = path.join(backups.dir, "BepInEx");
  for (let i = 2; existsSync(target); i++) target = path.join(backups.dir, `BepInEx.${i}`);
  await rename(folder, target).catch(async (error: { code?: string }) => {
    if (error.code !== "EXDEV") throw error; // the backups are on another drive, so copy instead
    const { cp, rm } = await import("node:fs/promises");
    await cp(folder, target, { recursive: true });
    await rm(folder, { recursive: true, force: true });
  });
}
