import { mkdir, writeFile } from "node:fs/promises";
import path from "node:path";
import { isGameFolder } from "../core/game.ts";
import { type Place, type Platform, type Setup, type SetupState, sleep } from "./platform.ts";

/** Stands in for a real computer in the window tests, so they never touch Steam or a real game. Not used in the packaged app. */
export class Pretend implements Platform {
  readonly kind: "windows" | "mac";
  private readonly game: string;
  private until = 0;

  constructor(game: string, kind: string | undefined) {
    this.game = game;
    this.kind = kind === "mac" ? "mac" : "windows";
  }

  /** A new Mac, where every step works the first time. */
  private readonly steps: SetupState[] = [{ step: "creator" }, { step: "wrapper" }, { step: "wrapper", wrongEngine: true }, { step: "steam", wine: "Steam" }, { step: "signin", wine: "Steam" }, { step: "game", wine: "Steam" }, { step: "game", wine: "Steam", share: 0.43 }, { step: "done", wine: "Steam" }];
  readonly setup: Setup = {
    state: async () => this.steps[0]!,
    next: async say => {
      if (this.steps[0]!.step === "steam") { say("Getting Steam", 0.62); await sleep(1500); }
      this.steps.shift();
      if (this.steps[0]!.step === "done") { await mkdir(path.join(this.game, "BoplBattle_Data"), { recursive: true }); await writeFile(path.join(this.game, "BoplBattle.exe"), ""); }
    },
  };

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
