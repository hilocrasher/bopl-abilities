/** Something the player can understand and act on. Anything else that is thrown is a bug. */
export class Problem extends Error {
  readonly help: string;
  constructor(message: string, help = "") {
    super(message);
    this.name = "Problem";
    this.help = help;
  }
}

export const gameIsOpen = () => new Problem("Bopl Battle is open", "Close the game, then try again.");

const locked = new Set(["EBUSY", "EPERM", "EACCES", "ETXTBSY"]);

/** Turns the system's "file is locked" errors into something readable. */
export function explain(error: unknown): Problem {
  if (error instanceof Problem) return error;
  const { code, message } = (error ?? {}) as { code?: string; message?: string };
  if (code && locked.has(code)) return new Problem("A game file is locked", "Close Bopl Battle and try again. If it stays locked, restart your computer.");
  if (code === "ENOSPC") return new Problem("Your disk is full", "Free up some space and try again.");
  if (code === "ENOENT") return new Problem("A file went missing", "Check the game folder in Settings, then try again.");
  return new Problem("Something went wrong", message ?? String(error));
}
