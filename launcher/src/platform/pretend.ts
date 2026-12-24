import { mkdir, writeFile } from "node:fs/promises";
import path from "node:path";
import { isGameFolder } from "../core/game.ts";
import { type Place, type Platform, sleep } from "./platform.ts";

/** Stands in for a real computer in the window tests, so they never touch Steam or a real game. Not used in the packaged app. */
export class Pretend implements Platform {
  readonly kind: "windows" | "mac";
  private readonly game: string;
  private until = 0;

  constructor(game: string, kind: string | undefined) {
    this.game = game;
    this.kind = kind === "mac" ? "mac" : "windows";
  }

  async find(): Promise<Place | undefined> { return isGameFolder(this.game) ? this.place(this.game) : undefined; }
  async place(game: string): Promise<Place> {
    return { game, ...(this.kind === "mac" ? { wine: { kind: "app" as const, home: "/Applications/Steam.app", name: "Steam" } } : {}) };
  }
  async prepare() { return false; }
  async isGameRunning() { return Date.now() < this.until; }
  updatesItself() { return true; }
  async installUpdate(_file: string) {}
  async launch({ game }: Place, modded: boolean, say: (step: string) => void) {
    say("Opening Bopl Battle");
    await sleep(1200);
    this.until = Date.now() + 6000;
    if (!modded) return;
    await mkdir(path.join(game, "BepInEx"), { recursive: true });
    await writeFile(path.join(game, "BepInEx/LogOutput.log"), "[Message:   BepInEx] BepInEx 5.4.23.6 - BoplBattle\n[Info   :   BepInEx] Loading [BoplAbilities 0.3.0]\n[Warning:  Example] A warning\n[Error  :  Example] An error\n[Message:   BepInEx] Chainloader startup complete\n");
  }
}
