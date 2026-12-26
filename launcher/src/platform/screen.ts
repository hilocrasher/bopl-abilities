/** Where Wine keeps its screens for as long as anything runs in it. */
export const SCREENS = "HKCC\\System\\CurrentControlSet\\Control\\Video";

export interface Size { width: number; height: number }

/**
 * Wine keeps running for days next to Steam. When the Mac gets another screen, Wine writes down the new one, but its
 * "first screen" can still point to the old one. Then every game thinks it's on the old screen, and can't fill the new one.
 * Takes `reg query SCREENS /s /v Current` and says which entry has to go over which, or nothing if all is well.
 */
export function staleScreen(registry: string, screen: Size[]): { from: string; to: string } | undefined {
  const entries: { gpu: string; source: boolean; number: string; fits: boolean }[] = [];
  let key: RegExpExecArray | null = null;
  for (const line of registry.split(/\r?\n/)) {
    if (/^HKEY_/.test(line)) { key = /^(HKEY_.*\\Video\\\{[^}]+\})\\(Sources\\)?([0-9a-f]{4})$/i.exec(line.trim()); continue; }
    const mode = /^\s+Current\s+REG_BINARY\s+([0-9a-f]+)\s*$/i.exec(line);
    if (!key || !mode) continue;
    const bytes = Buffer.from(mode[1]!, "hex");
    if (bytes.length < 108) continue;
    const width = bytes.readUInt32LE(100), height = bytes.readUInt32LE(104);
    entries.push({ gpu: key[1]!, source: !!key[2], number: key[3]!, fits: screen.some(s => s.width === width && s.height === height) });
  }
  const first = entries.find(e => !e.source && e.number === "0000");
  if (!first || first.fits) return undefined;
  const now = entries.filter(e => e.source && e.fits && e.gpu === first.gpu).at(-1); // the newest one
  return now && { from: `${now.gpu}\\Sources\\${now.number}`, to: `${first.gpu}\\0000` };
}
