import { unzipSync, zipSync, type Zippable } from "fflate";
import { Problem } from "./problem.ts";

export type Files = Map<string, Uint8Array>;

const MAX_FILES = 4000;
const MAX_BYTES = 400 * 1024 * 1024;
const reservedNames = /^(con|prn|aux|nul|com\d|lpt\d)(\.|$)/i;

/** Names come from strangers. Only plain relative paths that are fine on Windows and Mac get through. */
export function safePath(name: string): string | undefined {
  const parts = name.replaceAll("\\", "/").split("/").filter(p => p !== "" && p !== ".");
  if (/^[/\\]/.test(name) || parts.length === 0) return undefined;
  if (parts.some(p => p === ".." || /[<>:"|?*\u0000-\u001f]/.test(p) || /[. ]$/.test(p) || reservedNames.test(p))) return undefined;
  return parts.join("/");
}

export function unzip(bytes: Uint8Array): Files {
  let count = 0, total = 0;
  const files: Files = new Map();
  let entries: Record<string, Uint8Array>;
  try {
    entries = unzipSync(bytes, {
      filter: file => {
        if (/[/\\]$/.test(file.name)) return false;
        count++;
        total += file.originalSize;
        if (count > MAX_FILES || total > MAX_BYTES) throw new Problem("This zip is too big to be a mod");
        return true;
      },
    });
  } catch (error) {
    if (error instanceof Problem) throw error;
    throw new Problem("This zip can't be opened", "Download it again and retry.");
  }
  for (const [name, content] of Object.entries(entries)) {
    const safe = safePath(name);
    if (!safe) throw new Problem("This zip has unsafe file names", "Don't use it.");
    files.set(safe, content);
  }
  return files;
}

export const zip = (files: Files): Uint8Array =>
  zipSync(Object.fromEntries([...files].map(([name, content]) => [name, [content, { level: 9, mtime: new Date("2026-01-01T12:00:00") }]])) as Zippable);
