import { execFile, spawn } from "node:child_process";

export interface Result { ok: boolean; out: string }
export type Env = Record<string, string | undefined>;

/** Runs a program without a shell, so spaces and quotes in paths are never a problem. */
export function run(file: string, args: string[], env?: Env, timeout = 20_000): Promise<Result> {
  return new Promise(done => {
    execFile(file, args, { env: { ...process.env, ...env }, timeout, windowsHide: true, maxBuffer: 8 * 1024 * 1024 }, (error, stdout) => done({ ok: !error, out: String(stdout) }));
  });
}

/** Starts a program that keeps running after the launcher closes. */
export function start(file: string, args: string[], cwd?: string, env?: Env): Promise<void> {
  return new Promise((done, fail) => {
    const child = spawn(file, args, { cwd, env: { ...process.env, ...env }, detached: true, stdio: "ignore", windowsHide: false });
    child.once("error", fail);
    child.once("spawn", () => { child.unref(); done(); });
  });
}
