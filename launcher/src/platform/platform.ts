/** Where the game is. `wine` is only there on a Mac. */
export interface Place {
  game: string;
  wine?: WineHome;
}

/** One Wine setup: a Sikarugir-style app, or a CrossOver bottle. */
export interface WineHome {
  kind: "app" | "crossover";
  /** The .app, or the bottle folder. */
  home: string;
  name: string;
}

/** Downloads something and says how far it is. */
export type Get = (url: string, maxBytes: number, progress: (share: number) => void) => Promise<Uint8Array>;

/** What a new Mac still needs, in this order. */
export type SetupStep = "rosetta" | "creator" | "wrapper" | "steam" | "signin" | "game" | "done";
export interface SetupState {
  step: SetupStep;
  wine?: string;
  /** There is an empty wrapper, but Steam doesn't work with its engine. */
  wrongEngine?: boolean;
  /** How much of the game Steam has downloaded, from 0 to 1. */
  share?: number;
}

/** Gets Windows Steam and the game onto a Mac that has neither. */
export interface Setup {
  state(): Promise<SetupState>;
  /** Does what it can for the step it's at. */
  next(say: (step: string, share?: number) => void, get: Get): Promise<void>;
}

/** Everything that differs between Windows and Mac. The rest of the launcher doesn't know which one it's on. */
export interface Platform {
  readonly kind: "windows" | "mac";
  readonly setup?: Setup;
  /** Finds the game by itself. */
  find(): Promise<Place | undefined>;
  /** Works out the rest from a game folder that somebody picked. */
  place(game: string): Promise<Place | undefined>;
  /** Makes sure the mod loader can load. Returns true if something had to change. */
  prepare(place: Place, backupDir: string): Promise<boolean>;
  /** Starts Steam if needed, then the game. Mods are only on for this one start. */
  launch(place: Place, modded: boolean, say: (step: string) => void): Promise<void>;
  isGameRunning(): Promise<boolean>;
  /** Can the launcher replace itself where it is now? */
  updatesItself(): boolean;
  /** Starts a downloaded launcher update. The launcher quits right after. */
  installUpdate(file: string): Promise<void>;
}

export const sleep = (ms: number) => new Promise<void>(done => setTimeout(done, ms));

/** Checks something every so often until it's true or the time is up. */
export async function until(check: () => Promise<boolean>, ms: number, every = 1000): Promise<boolean> {
  const end = Date.now() + ms;
  do {
    if (await check()) return true;
    await sleep(every);
  } while (Date.now() < end);
  return false;
}
