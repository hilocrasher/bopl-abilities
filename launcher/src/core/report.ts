import os from "node:os";
import type { View } from "./launcher.ts";

/** Chats like Discord cut a message at 2000 letters. */
const MOST = 1900;

/** Takes out what's nobody's business: the name of the user's folder and Steam numbers. */
export function scrub(text: string, home = os.homedir()): string {
  const folders = [home, home.replaceAll("\\", "/")].filter(f => f.length > 3);
  for (const folder of folders) text = text.replaceAll(folder, "~");
  return text
    .replace(/([\\/]users[\\/]+)[^\\/\r\n"']+/gi, "$1someone")
    .replace(/\b7656\d{13}\b/g, "(steam id)");
}

/** What went wrong, once each, with how often it happened. The first ones usually caused the rest. */
export function troubles(log: string): string[] {
  const seen = new Map<string, number>();
  const lines = log.split(/\r?\n/);
  for (let i = 0; i < lines.length; i++) {
    if (!/^\[(Fatal|Error)/.test(lines[i]!)) continue;
    // The line under an error says where it happened.
    const where = /^\s*(at |\S+\.\S+ ?\()/.test(lines[i + 1] ?? "") ? ` ${lines[i + 1]!.trim()}` : "";
    const text = (lines[i]! + where).slice(0, 260);
    seen.set(text, (seen.get(text) ?? 0) + 1);
  }
  return [...seen].map(([text, times]) => (times > 1 ? `${text} (${times} times)` : text));
}

/** A short text for a chat: versions, mods, and what went wrong. */
export function report(view: View, log: string, system = `${os.type()} ${os.release()} ${os.arch()}`, home?: string): string {
  const mods = view.mods.map(m => `${m.name} ${m.version}${m.on ? "" : " (off)"}`).join(", ") || "none";
  const head = [
    `BoplLauncher ${view.version} on ${view.platform === "mac" ? "Mac" : "Windows"} (${system})`,
    `Mods: ${mods}${view.strangers.length > 0 ? `. By hand: ${view.strangers.join(", ")}` : ""}`,
    `Game ${view.game ? "found" : "not found"}, mod loader ${view.loaderInstalled ? "installed" : "missing"}${view.outcome ? `, last start: ${view.outcome}` : ""}`,
  ];
  const loaded = log.split(/\r?\n/).filter(l => /(BoplAbilities|GameImprovements|AbilityWorkshop) .* loaded/.test(l)).length;
  const errors = troubles(log);
  if (log) head.push(`${loaded} of our mods said hello, ${errors.length === 0 ? "no errors" : `${errors.length} different error${errors.length === 1 ? "" : "s"}`}`);
  let text = scrub(head.join("\n"), home);
  for (const line of errors) {
    const next = `${text}\n${scrub(line, home)}`;
    if (next.length > MOST) break;
    text = next;
  }
  return text;
}
