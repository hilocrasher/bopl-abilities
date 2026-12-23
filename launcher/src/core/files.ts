import { createHash } from "node:crypto";
import { existsSync } from "node:fs";
import { copyFile, mkdir, readFile, readdir, rename, rm, rmdir, writeFile } from "node:fs/promises";
import path from "node:path";

export const sha256 = (bytes: Uint8Array | string) => createHash("sha256").update(bytes).digest("hex");

/** Writes next to the target first, so a crash never leaves half a file behind. */
export async function writeSafely(file: string, content: Uint8Array | string): Promise<void> {
  await mkdir(path.dirname(file), { recursive: true });
  const temporary = `${file}.new`;
  await writeFile(temporary, content);
  try {
    await rename(temporary, file);
  } catch (error) {
    await rm(temporary, { force: true });
    throw error;
  }
}

export async function readJson<T>(file: string): Promise<T | undefined> {
  try {
    return JSON.parse(await readFile(file, "utf8")) as T;
  } catch {
    return undefined;
  }
}

export const inside = (parent: string, file: string) => {
  const relative = path.relative(parent, file);
  return relative !== "" && !relative.startsWith("..") && !path.isAbsolute(relative);
};

/** Keeps a copy of a file before it gets replaced. Each launcher session has its own backup folder. */
export class Backups {
  readonly dir: string;
  constructor(root: string) {
    this.dir = path.join(root, new Date().toISOString().slice(0, 19).replaceAll(":", "-"));
  }

  async keep(root: string, file: string): Promise<void> {
    if (!existsSync(file)) return;
    let target = path.join(this.dir, path.relative(root, file));
    for (let i = 2; existsSync(target); i++) target = path.join(this.dir, `${path.relative(root, file)}.${i}`);
    await mkdir(path.dirname(target), { recursive: true });
    await copyFile(file, target);
  }
}

/** Removes a file and any folders that are empty without it. */
export async function removeFile(root: string, file: string): Promise<void> {
  if (!inside(root, file)) return;
  await rm(file, { force: true });
  for (let dir = path.dirname(file); inside(root, dir); dir = path.dirname(dir)) {
    const left = await readdir(dir).catch(() => ["?"]);
    if (left.length > 0) return;
    await rmdir(dir);
  }
}

export async function listFiles(dir: string): Promise<string[]> {
  const entries = await readdir(dir, { withFileTypes: true, recursive: true }).catch(() => []);
  return entries.filter(e => e.isFile()).map(e => path.join(e.parentPath, e.name));
}
