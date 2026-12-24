import { deflateRawSync, inflateRawSync } from "node:zlib";
import { isModConfig, withoutPersonal, type Changes } from "./config.ts";
import { sha256 } from "./files.ts";
import { modId, modVersion, type Mod, type Source } from "./mods.ts";
import { Problem } from "./problem.ts";

/** What a friend code holds. No folders, no system settings, nothing about the person. */
export interface Shared {
  name: string;
  mods: Mod[];
  changes: Changes;
}

const PREFIX = "BOPL1-";
const MAX_CODE = 60_000, MAX_TEXT = 300_000;
const sources: Source[] = ["ours", "thunderstore", "file"];

const bad = (help = "Ask your friend to copy it again.") => new Problem("That friend code doesn't work", help);

export function toCode({ name, mods, changes }: Shared): string {
  const text = JSON.stringify([name, mods.filter(m => m.on).map(m => [m.id, m.version, sources.indexOf(m.source), m.source === "file" ? m.sha256 : ""]), changes]);
  const body = deflateRawSync(Buffer.from(text), { level: 9 });
  return PREFIX + Buffer.concat([Buffer.from(sha256(body).slice(0, 8), "hex"), body]).toString("base64url");
}

/** Finds and reads a friend code in whatever was pasted, also with line breaks or text around it. */
export function fromCode(pasted: string): Shared {
  const start = pasted.indexOf(PREFIX);
  if (start < 0) throw bad(`A friend code starts with ${PREFIX}`);
  if (/^BOPL[2-9]/.test(pasted.trim())) throw bad("It's from a newer launcher. Update yours first.");
  const rest = pasted.slice(start + PREFIX.length, start + PREFIX.length + MAX_CODE);
  const body = [rest, rest.replace(/\s+/g, "")].map(t => unpack(/^[\w-]*/.exec(t)![0])).find(b => b !== undefined);
  if (!body) throw bad("Part of it is missing. Ask your friend to copy it again.");
  try {
    return check(JSON.parse(inflateRawSync(body, { maxOutputLength: MAX_TEXT }).toString("utf8")));
  } catch (error) {
    throw error instanceof Problem ? error : bad();
  }
}

function unpack(code: string): Buffer | undefined {
  const bytes = Buffer.from(code, "base64url");
  const body = bytes.subarray(4);
  return body.length > 0 && sha256(body).startsWith(bytes.subarray(0, 4).toString("hex")) ? body : undefined;
}

/** A code can come from anyone, so every part is checked before it's used. */
function check(data: unknown): Shared {
  if (!Array.isArray(data)) throw bad();
  const [name, mods, changes] = data as [unknown, unknown, unknown];
  if (typeof name !== "string" || !Array.isArray(mods) || mods.length > 200 || typeof changes !== "object" || changes === null) throw bad();
  const list = mods.map((entry): Mod => {
    const [id, version, source, checksum] = entry as unknown[];
    const from = sources[source as number];
    if (typeof id !== "string" || !modId.test(id) || typeof version !== "string" || !modVersion.test(version) || !from) throw bad();
    if (from === "file" && !/^[0-9a-f]{64}$/.test(String(checksum))) throw bad();
    return { id, version, source: from, on: true, sha256: from === "file" ? String(checksum) : "" };
  });
  if (new Set(list.map(m => m.id.toLowerCase())).size !== list.length) throw bad();
  const clean: Changes = {};
  let count = 0;
  for (const [file, sections] of Object.entries(changes)) {
    if (!isModConfig(file) || typeof sections !== "object" || sections === null) throw bad();
    for (const [section, keys] of Object.entries(sections as object)) {
      if (!plain(section) || /[[\]]/.test(section) || typeof keys !== "object" || keys === null) throw bad();
      for (const [key, value] of Object.entries(keys as object)) {
        if (!plain(key) || /[=#[]/.test(key) || typeof value !== "string" || !(value === "" || plain(value)) || ++count > 3000) throw bad();
        ((clean[file] ??= {})[section] ??= {})[key] = value;
      }
    }
  }
  return { name: name.replace(/[\u0000-\u001f]/g, "").slice(0, 40) || "Friend", mods: list, changes: withoutPersonal(clean) };
}

const plain = (text: string) => text.length > 0 && text.length <= 500 && !/[\u0000-\u001f]/.test(text) && !["__proto__", "constructor", "prototype"].includes(text);
