import { Problem } from "./problem.ts";

export type Fetch = (url: string, init?: { headers?: Record<string, string>; signal?: AbortSignal }) => Promise<Response>;

const offline = () => new Problem("Can't reach the internet", "Check your connection and try again.");

/** Downloads over https only, with a size limit. Never says anything about the person or the computer. */
export async function download(fetch: Fetch, url: string, maxBytes: number, progress: (share: number) => void = () => {}, minutes = 10): Promise<Uint8Array> {
  if (!url.startsWith("https://")) throw new Problem("Unsafe download address");
  let response: Response;
  try {
    response = await fetch(url, { headers: { "User-Agent": "BoplLauncher" }, signal: AbortSignal.timeout(minutes * 60_000) });
  } catch { throw offline(); }
  if (response.status === 404) throw new Problem("That download doesn't exist anymore", "The mod may have been taken down.");
  if (response.status === 403 || response.status === 429) throw new Problem("Too many downloads right now", "Wait a few minutes and try again.");
  if (!response.ok || !response.body) throw new Problem("The download failed", `The server answered ${response.status}. Try again later.`);
  const size = Number(response.headers.get("content-length") ?? 0);
  const parts: Uint8Array[] = [];
  let got = 0;
  try {
    for await (const part of response.body as unknown as AsyncIterable<Uint8Array>) {
      got += part.length;
      if (got > maxBytes) throw new Problem("The download is too big");
      parts.push(part);
      if (size) progress(Math.min(1, got / size));
    }
  } catch (error) { throw error instanceof Problem ? error : offline(); }
  return Buffer.concat(parts);
}

export const downloadJson = async <T>(fetch: Fetch, url: string): Promise<T> => {
  try {
    return JSON.parse(Buffer.from(await download(fetch, url, 60 * 1024 * 1024)).toString("utf8")) as T;
  } catch (error) {
    throw error instanceof Problem ? error : new Problem("The server sent something odd", "Try again later.");
  }
};

/** Compares versions like 1.10.0 and 1.9.3. */
export function isNewer(a: string, b: string): boolean {
  const [x, y] = [a, b].map(v => v.split(".").map(Number));
  for (let i = 0; i < 3; i++) if ((x![i] ?? 0) !== (y![i] ?? 0)) return (x![i] ?? 0) > (y![i] ?? 0);
  return false;
}
