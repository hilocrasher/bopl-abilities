import { readFile } from "node:fs/promises";
import path from "node:path";
import { sha256, writeSafely } from "./files.ts";
import { type Mod, openPackage, OUR_MOD, type Package } from "./mods.ts";
import { Problem } from "./problem.ts";
import type { Releases } from "./releases.ts";
import type { Thunderstore } from "./thunderstore.ts";
import { download, type Fetch } from "./web.ts";

const MAX_MOD = 200 * 1024 * 1024;

/** Every mod zip the launcher has, by name and version. Switching profiles then works without internet. */
export class Library {
  private readonly dir: string;
  private readonly fetch: Fetch;
  private readonly store: Thunderstore;
  private readonly releases: Releases;
  private readonly opened = new Map<string, Package>();

  constructor(dir: string, fetch: Fetch, store: Thunderstore, releases: Releases) {
    this.dir = dir;
    this.fetch = fetch;
    this.store = store;
    this.releases = releases;
  }

  private file(id: string, version: string, checksum = ""): string {
    return path.join(this.dir, id, `${version}${checksum ? `-${checksum.slice(0, 12)}` : ""}.zip`);
  }

  private async stored(mod: Pick<Mod, "id" | "version" | "source" | "sha256">): Promise<Uint8Array | undefined> {
    const bytes = await readFile(this.file(mod.id, mod.version, mod.source === "file" ? mod.sha256 : "")).catch(() => undefined);
    return bytes && (!mod.sha256 || sha256(bytes) === mod.sha256) ? bytes : undefined;
  }

  async addBytes(mod: Omit<Mod, "sha256" | "on">, bytes: Uint8Array): Promise<Mod> {
    const checksum = sha256(bytes);
    await writeSafely(this.file(mod.id, mod.version, mod.source === "file" ? checksum : ""), bytes);
    return { ...mod, on: true, sha256: checksum };
  }

  /** Makes sure a mod is on this computer, downloading it if needed. Returns it with its checksum filled in. */
  async get(mod: Mod, progress: (share: number) => void = () => {}): Promise<Mod> {
    const have = await this.stored(mod);
    if (have) return { ...mod, sha256: sha256(have) };
    if (mod.source === "file") throw new Problem(`You don't have ${mod.id}`, "Ask your friend for the zip, then add it with Add a mod.");
    let url: string, checksum: string | undefined;
    if (mod.source === "ours") {
      const asset = (await this.releases.abilities()).get(mod.version);
      if (!asset) throw new Problem(`${OUR_MOD} ${mod.version} can't be downloaded`, "Update the launcher, or ask your friend to update theirs and send a new code.");
      ({ url, sha256: checksum } = asset);
    } else url = await this.store.address(mod.id, mod.version);
    const bytes = await download(this.fetch, url, MAX_MOD, progress);
    if (checksum && sha256(bytes) !== checksum) throw new Problem("The download is damaged", "Try again.");
    openPackage(bytes, `${mod.id}-${mod.version}.zip`);
    const added = await this.addBytes(mod, bytes);
    return { ...added, on: mod.on };
  }

  async open(mod: Mod): Promise<Package> {
    const key = `${mod.id} ${mod.version} ${mod.sha256}`;
    let found = this.opened.get(key);
    if (!found) {
      const bytes = await this.stored(await this.get(mod));
      if (!bytes) throw new Problem(`${mod.id} is damaged`, "Remove it and add it again.");
      this.opened.set(key, (found = openPackage(bytes, `${mod.id}-${mod.version}.zip`)));
    }
    return found;
  }

  /** Name, picture and description, without downloading anything. */
  async describe(mod: Mod): Promise<Package | undefined> {
    return (await this.stored(mod)) ? this.open(mod).catch(() => undefined) : undefined;
  }
}
