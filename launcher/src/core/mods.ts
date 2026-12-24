import { existsSync } from "node:fs";
import { readFile } from "node:fs/promises";
import path from "node:path";
import { isModConfig, withChanges, changesIn } from "./config.ts";
import { listFiles, readJson, removeFile, sha256, writeSafely, type Backups } from "./files.ts";
import { Problem } from "./problem.ts";
import { unzip, type Files } from "./zip.ts";

/** Where a mod came from decides whether a friend's launcher can fetch it. */
export type Source = "ours" | "thunderstore" | "file";

export interface Mod {
  id: string;
  version: string;
  source: Source;
  on: boolean;
  /** Checksum of the zip. Friends with a mod from a file need the very same file. */
  sha256: string;
}

/** The mods we publish ourselves, next to the launcher. */
export const OUR_MODS = ["BoplAbilities", "GameImprovements", "AbilityWorkshop"];
export const modId = /^[A-Za-z0-9_]{1,80}(-[A-Za-z0-9_]{1,80})?$/;
export const modVersion = /^\d{1,6}\.\d{1,6}\.\d{1,6}$/;
export const isLoaderPackage = (id: string) => /^(BepInEx-BepInExPack|bbepis-BepInExPack)/i.test(id);

export interface Package {
  name: string;
  version: string;
  about: string;
  needs: string[];
  icon?: Uint8Array;
  files: Files;
}

/** Reads a mod zip: the Thunderstore layout, a BepInEx folder, or just some DLLs. */
export function openPackage(bytes: Uint8Array, fileName = "mod.zip"): Package {
  let files = unzip(bytes);
  // Some people zip the folder instead of what's in it.
  const tops = new Set([...files.keys()].map(f => f.split("/")[0]!));
  if (tops.size === 1 && !/^(plugins|patchers|config|bepinex)$/i.test([...tops][0]!) && [...files.keys()].every(f => f.includes("/"))) {
    files = new Map([...files].map(([name, content]) => [name.slice(name.indexOf("/") + 1), content]));
  }
  if (![...files.keys()].some(f => /\.dll$/i.test(f))) throw new Problem("There's no mod in this zip", "Pick a zip that has a .dll file in it.");
  if (files.has("BoplBattle.exe") || [...files.keys()].some(f => /(^|\/)Assembly-CSharp\.dll$/i.test(f))) throw new Problem("This zip has game files in it", "Only use mods that work with BepInEx.");

  let manifest: { name?: unknown; version_number?: unknown; description?: unknown; dependencies?: unknown } = {};
  try {
    const text = files.get("manifest.json");
    if (text) manifest = JSON.parse(new TextDecoder().decode(text).replace(/^\uFEFF/, ""));
  } catch { /* a broken manifest just means we use the file name */ }
  const name = String(manifest.name ?? fileName.replace(/\.zip$/i, "").replace(/[-_ ]?v?\d+\.\d+(\.\d+)*$/i, "")).replace(/[^A-Za-z0-9_]+/g, "_").replace(/^_+|_+$/g, "").slice(0, 80);
  const version = [manifest.version_number, /(\d+\.\d+\.\d+)/.exec(fileName)?.[1]].map(String).find(v => modVersion.test(v)) ?? "1.0.0";
  return {
    name: name || "Mod",
    version,
    about: typeof manifest.description === "string" ? manifest.description.slice(0, 300) : "",
    needs: Array.isArray(manifest.dependencies) ? manifest.dependencies.filter((d): d is string => typeof d === "string") : [],
    ...(files.has("icon.png") ? { icon: files.get("icon.png")! } : {}),
    files,
  };
}

/** Where each file of a mod goes inside BepInEx, the same way other mod managers do it. */
export function placeFiles(id: string, files: Files): { files: Files; configs: Map<string, string> } {
  const placed: Files = new Map(), configs = new Map<string, string>();
  for (const [full, content] of files) {
    const name = full.replace(/^bepinex\//i, "");
    const [, folder, rest] = /^(plugins|patchers|monomod|core|config)\/(.+)$/i.exec(name) ?? [];
    const kind = folder?.toLowerCase();
    if (kind === "config") {
      if (isModConfig(rest!)) configs.set(rest!, new TextDecoder().decode(content));
    } else if (kind === "core") {
      continue; // mods don't get to replace the loader
    } else if (kind) {
      placed.set(`BepInEx/${kind}/${id}/${rest}`, content);
    } else if (!/^(manifest\.json|icon\.png|readme(\.md)?|changelog(\.md)?|license(\.\w+)?)$/i.test(name) && !/^(winhttp\.dll|doorstop_config\.ini|\.doorstop_version)$/i.test(name)) {
      placed.set(`BepInEx/plugins/${id}/${name}`, content);
    }
  }
  return { files: placed, configs };
}

const NOTE = "BepInEx/launcher-mods.json";
type Note = Record<string, { version: string; sha256: string; files: string[] }>;

const readNote = async (game: string): Promise<Note> => (await readJson<Note>(path.join(game, NOTE))) ?? {};

/**
 * Makes the game folder hold exactly these mods. It only ever removes files it put there itself.
 * `open` hands over a mod's zip from the launcher's own library.
 */
export async function applyMods(game: string, mods: Mod[], open: (mod: Mod) => Promise<Package>, backups: Backups): Promise<void> {
  const note = await readNote(game);
  const wanted = new Map(mods.filter(m => m.on).map(m => [m.id, m]));
  const save = () => writeSafely(path.join(game, NOTE), JSON.stringify(note, null, 1));

  for (const [id, had] of Object.entries(note)) {
    const want = wanted.get(id);
    if (want && want.sha256 === had.sha256 && had.files.every(f => existsSync(path.join(game, f)))) { wanted.delete(id); continue; }
    if (want) continue; // replaced below, so its settings are carried over
    for (const file of had.files) await removeFile(path.join(game, "BepInEx"), path.join(game, file));
    delete note[id];
    await save();
  }

  for (const mod of wanted.values()) {
    const { files, configs } = placeFiles(mod.id, (await open(mod)).files);
    const had = note[mod.id];
    for (const [name, fresh] of configs) {
      const file = path.join(game, "BepInEx/config", name);
      const old = await readFile(file, "utf8").catch(() => undefined);
      await writeSafely(file, old === undefined ? fresh : withChanges(name, old, changesIn(name, old), fresh));
    }
    await moveStrays(game, files, note, backups);
    for (const [name, content] of files) {
      const target = path.join(game, name);
      if (!had?.files.includes(name)) await backups.keep(game, target);
      await writeSafely(target, content);
    }
    for (const file of had?.files ?? []) if (!files.has(file)) await removeFile(path.join(game, "BepInEx"), path.join(game, file));
    note[mod.id] = { version: mod.version, sha256: mod.sha256, files: [...files.keys()] };
    await save();
  }
}

/** The same DLL lying around twice (say, from a hand install) would make the game load the wrong one. */
async function moveStrays(game: string, files: Files, note: Note, backups: Backups): Promise<void> {
  const names = new Set([...files.keys()].filter(f => /\.dll$/i.test(f)).map(f => path.posix.basename(f).toLowerCase()));
  const known = new Set([...files.keys(), ...Object.values(note).flatMap(n => n.files)].map(f => path.join(game, f)));
  for (const file of await listFiles(path.join(game, "BepInEx/plugins"))) {
    if (known.has(file) || !names.has(path.basename(file).toLowerCase())) continue;
    await backups.keep(game, file);
    await removeFile(path.join(game, "BepInEx"), file);
  }
}

/** Plugins somebody put in by hand. Friend codes can't include them, so the launcher points them out. */
export async function strangers(game: string): Promise<string[]> {
  const plugins = path.join(game, "BepInEx/plugins");
  const known = new Set(Object.values(await readNote(game)).flatMap(n => n.files).map(f => path.join(game, f)));
  const found = (await listFiles(plugins)).filter(f => /\.dll$/i.test(f) && !known.has(f));
  return [...new Set(found.map(f => path.relative(plugins, f).split(path.sep)[0]!))].sort();
}

export async function removeStranger(game: string, name: string, backups: Backups): Promise<void> {
  if (!(await strangers(game)).includes(name)) return;
  const known = new Set(Object.values(await readNote(game)).flatMap(n => n.files).map(f => path.join(game, f)));
  const target = path.join(game, "BepInEx/plugins", name);
  for (const file of /\.dll$/i.test(name) ? [target] : await listFiles(target)) {
    if (known.has(file)) continue;
    await backups.keep(game, file);
    await removeFile(path.join(game, "BepInEx"), file);
  }
}

export const packageChecksum = (bytes: Uint8Array) => sha256(bytes);
