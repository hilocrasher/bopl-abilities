/** Steam's text format: "key" "value" pairs and "key" { ... } groups. */
export interface VdfGroup { [key: string]: string | VdfGroup }

export function parseVdf(text: string): VdfGroup {
  const tokens = [...text.matchAll(/"((?:[^"\\]|\\.)*)"|([{}])|\/\/[^\n]*/g)].filter(t => t[1] !== undefined || t[2]);
  let at = 0;
  const group = (): VdfGroup => {
    const result: VdfGroup = {};
    while (at < tokens.length) {
      const token = tokens[at++]!;
      if (token[2] === "}") break;
      if (token[1] === undefined) continue;
      const key = unescape(token[1]);
      const next = tokens[at++];
      if (!next) break;
      result[key] = next[2] === "{" ? group() : unescape(next[1] ?? "");
    }
    return result;
  };
  return group();
}

const unescape = (text: string) => text.replace(/\\(.)/g, (_, c: string) => (c === "n" ? "\n" : c === "t" ? "\t" : c));

/** Steam isn't consistent about capitals in its key names. */
export function child(group: VdfGroup | undefined, name: string): VdfGroup | undefined {
  const key = Object.keys(group ?? {}).find(k => k.toLowerCase() === name.toLowerCase());
  const value = key === undefined ? undefined : group![key];
  return typeof value === "object" ? value : undefined;
}

export function text(group: VdfGroup | undefined, name: string): string | undefined {
  const key = Object.keys(group ?? {}).find(k => k.toLowerCase() === name.toLowerCase());
  const value = key === undefined ? undefined : group![key];
  return typeof value === "string" ? value : undefined;
}
