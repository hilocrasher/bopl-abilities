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

/** Everything that differs between Windows and Mac. The rest of the launcher doesn't know which one it's on. */
export interface Platform {
  readonly kind: "windows" | "mac";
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
