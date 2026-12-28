/**
 * BepInEx settings files. Lines look like:
 *   [Repulsor]
 *   ## How far the blast reaches.
 *   # Setting type: Single
 *   # Default value: 22
 *   # Acceptable value range: From 2 to 200
 *   Range = 22
 */
export interface Setting {
  section: string;
  key: string;
  value: string;
  standard?: string;
  about: string;
  type?: string;
  min?: number;
  max?: number;
  choices?: string[];
}

/** file name -> "Section" -> "Key" -> value. Only values that differ from the mod's own defaults. */
export type Changes = Record<string, Record<string, Record<string, string>>>;

/** Sections that belong to one computer or person. They never go into a friend code. */
const personalSections: Record<string, string[]> = {
  "boplabilities.cfg": ["Mac", "Controls", "Test arena"],
  "gameimprovements.cfg": ["Bots", "Mouse", "Extras", "Graphics", "Controller"],
  "abilityworkshop.cfg": ["Workshop"],
};
const personalTypes = /KeyCode|KeyboardShortcut|(^|\.)Key$/;
const looksLikePath = /^(["']?)([a-z]:[\\/]|\\\\|\/|~\/|file:)/i;

export const isPersonal = (file: string, s: Setting) =>
  (personalSections[file.toLowerCase()] ?? []).includes(s.section) || personalTypes.test(s.type ?? "") || looksLikePath.test(s.value);

/** Older launchers didn't know every personal section, so their profiles and codes can have some of it in them. */
export const withoutPersonal = (changes: Changes): Changes =>
  Object.fromEntries(Object.entries(changes).map(([file, sections]) => [file, Object.fromEntries(Object.entries(sections).filter(([section]) => !personalSections[file.toLowerCase()]?.includes(section)))] as const).filter(([, sections]) => Object.keys(sections).length > 0));

/** Files that hold the loader's own settings instead of a mod's. */
export const isModConfig = (file: string) => /^[\w .-]+\.cfg$/.test(file) && !file.startsWith(".") && file.toLowerCase() !== "bepinex.cfg";

export function parseConfig(text: string): Setting[] {
  const settings: Setting[] = [];
  let section = "", about: string[] = [], facts: Partial<Setting> = {};
  for (const raw of text.split(/\r?\n/)) {
    const line = raw.trim();
    const header = /^\[(.+)\]$/.exec(line);
    if (header) { section = header[1]!; about = []; facts = {}; continue; }
    if (line.startsWith("##")) { about.push(line.slice(2).trim()); continue; }
    if (line.startsWith("#")) {
      const [, name, value] = /^#\s*([^:]+):\s*(.*)$/.exec(line) ?? [];
      if (name === "Setting type") facts.type = value!;
      else if (name === "Default value") facts.standard = value!;
      else if (name === "Acceptable values") facts.choices = value!.split(",").map(v => v.trim());
      else if (name === "Acceptable value range") {
        const [, min, max] = /From (\S+) to (\S+)/.exec(value!) ?? [];
        if (min !== undefined) Object.assign(facts, { min: Number(min), max: Number(max) });
      }
      continue;
    }
    const at = raw.indexOf("=");
    if (at < 0) continue;
    settings.push({ section, key: raw.slice(0, at).trim(), value: raw.slice(at + 1).trim(), about: about.join(" "), ...facts });
    about = []; facts = {};
  }
  return settings;
}

/** What somebody changed compared to the mod's defaults, without personal things. */
export function changesIn(file: string, text: string): Record<string, Record<string, string>> {
  const result: Record<string, Record<string, string>> = {};
  for (const s of parseConfig(text)) {
    if (isPersonal(file, s) || s.value === s.standard) continue;
    (result[s.section] ??= {})[s.key] = s.value;
  }
  return result;
}

/**
 * Makes a file say exactly: these changes, and defaults for everything else. Personal settings stay.
 * With `fresh` (the settings file of a new mod version) its lines and defaults replace the old ones.
 */
export function withChanges(file: string, text: string, changes: Record<string, Record<string, string>>, fresh?: string): string {
  const mine = parseConfig(text).filter(s => isPersonal(file, s) && s.value !== s.standard);
  const wanted = new Map<string, string>();
  for (const [section, keys] of Object.entries(changes)) for (const [key, value] of Object.entries(keys)) wanted.set(`${section}\n${key}`, value);
  for (const s of mine) wanted.set(`${s.section}\n${s.key}`, s.value);

  const lines = (fresh ?? text).split(/\r?\n/), result: string[] = [];
  let section = "", standard: string | undefined;
  const addMissing = () => {
    const missing = [...wanted].filter(([id]) => id.startsWith(`${section}\n`));
    if (section === "" || missing.length === 0) return;
    while (result.at(-1) === "") result.pop();
    for (const [id, value] of missing) { result.push("", `${id.slice(section.length + 1)} = ${value}`); wanted.delete(id); }
    result.push("");
  };
  for (const raw of lines) {
    const line = raw.trim(), header = /^\[(.+)\]$/.exec(line);
    if (header) { addMissing(); section = header[1]!; }
    const preset = /^#\s*Default value:\s*(.*)$/.exec(line);
    if (preset) standard = preset[1];
    const at = line.startsWith("#") || header ? -1 : raw.indexOf("=");
    if (at < 0) { result.push(raw); continue; }
    const id = `${section}\n${raw.slice(0, at).trim()}`;
    const value = wanted.get(id) ?? standard;
    if (value !== undefined) result.push(`${raw.slice(0, at).trim()} = ${value}`);
    // Without a known default, dropping the line lets the mod write its own default back.
    wanted.delete(id);
    standard = undefined;
  }
  addMissing();
  for (const id of [...wanted.keys()]) {
    const [next] = id.split("\n") as [string, string];
    if (!wanted.has(id)) continue;
    section = next;
    result.push(`[${section}]`, "");
    addMissing();
  }
  return result.join("\n").replace(/\n{3,}/g, "\n\n").trimEnd() + "\n";
}

/** Checks a new value against what the mod says it accepts. Returns what to store, or undefined if it's not allowed. */
export function acceptable(s: Setting, value: string): string | undefined {
  const text = value.trim();
  if (/[\r\n]/.test(text) || text.length > 500) return undefined;
  if (s.type === "Boolean") return /^(true|false)$/i.test(text) ? text.toLowerCase() : undefined;
  if (s.choices && !s.choices.includes(text)) return undefined;
  if (/^(Single|Double|Decimal|U?Int(16|32|64)|S?Byte)$/.test(s.type ?? "")) {
    const number = Number(text);
    if (text === "" || !Number.isFinite(number) || (/Int|Byte/.test(s.type!) && !Number.isInteger(number))) return undefined;
    return String(Math.min(s.max ?? number, Math.max(s.min ?? number, number)));
  }
  return text;
}
