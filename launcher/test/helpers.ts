import { mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { Launcher, type Options } from "../src/core/launcher.ts";
import { sha256 } from "../src/core/files.ts";
import { zip } from "../src/core/zip.ts";
import type { Place, Platform } from "../src/platform/platform.ts";

const bytes = (text: string) => new TextEncoder().encode(text);

export const makeZip = (files: Record<string, string>) => zip(new Map(Object.entries(files).map(([name, text]) => [name, bytes(text)])));

export const modZip = (name: string, version: string, files: Record<string, string> = {}, needs: string[] = []) =>
  makeZip({ "manifest.json": JSON.stringify({ name, version_number: version, description: `About ${name}`, dependencies: needs }), [`plugins/${name}.dll`]: `${name} ${version}`, ...files });

export const loaderZip = makeZip({
  "winhttp.dll": "loader", ".doorstop_version": "4.6.0", "changelog.txt": "log",
  "doorstop_config.ini": "[General]\n\n# Enable Doorstop?\nenabled = true\n\ntarget_assembly=BepInEx\\core\\BepInEx.Preloader.dll\n",
  "BepInEx/core/BepInEx.dll": "core", "BepInEx/core/BepInEx.Preloader.dll": "preloader", "BepInEx/core/0Harmony.dll": "harmony",
});

export const settingsFile = (cooldown = "3", standard = "3") => `## Settings file was created by plugin BoplAbilities

[Mac]

## Brings the game to the front.
# Setting type: Boolean
# Default value: true
Take the keyboard at start-up = true

[Repulsor]

## Seconds before it can be used again.
# Setting type: Single
# Default value: ${standard}
# Acceptable value range: From 0 to 60
Cooldown = ${cooldown}

## How far the blast reaches.
# Setting type: Single
# Default value: 22
# Acceptable value range: From 2 to 200
Range = 22

[Test arena]

## Testing tools.
# Setting type: Boolean
# Default value: false
Enabled = false
`;

export class FakePlatform implements Platform {
  readonly kind = "windows";
  game: string;
  running = false;
  launches: boolean[] = [];
  /** Stands in for the game: what happens while it runs. */
  whilePlaying: () => Promise<void> = async () => {};

  constructor(game: string) { this.game = game; }
  async find(): Promise<Place | undefined> { return this.game ? { game: this.game } : undefined; }
  async place(game: string): Promise<Place> { return { game }; }
  async prepare() { return false; }
  async launch(_place: Place, modded: boolean) { this.launches.push(modded); await this.whilePlaying(); }
  async isGameRunning() { return this.running; }
  installs: string[] = [];
  updatable = true;
  updatesItself() { return this.updatable; }
  async installUpdate(file: string) { this.installs.push(file); }
}

export interface World {
  dir: string;
  game: string;
  platform: FakePlatform;
  pages: Map<string, Uint8Array | string>;
  asked: string[];
  launcher: Launcher;
  read(file: string): Promise<string>;
  put(file: string, text: string): Promise<void>;
  another(options?: Partial<Options>): Promise<Launcher>;
}

/** A pretend game folder (with spaces in its path), a pretend internet, and a launcher. */
export async function world(t: { after(f: () => Promise<void>): void }, options: Partial<Options> = {}): Promise<World> {
  const dir = await mkdtemp(path.join(os.tmpdir(), "bopl launcher "));
  t.after(() => rm(dir, { recursive: true, force: true, maxRetries: 5 }));
  const game = path.join(dir, "Steam Library", "steamapps", "common", "Bopl Battle");
  await mkdir(path.join(game, "BoplBattle_Data"), { recursive: true });
  await writeFile(path.join(game, "BoplBattle.exe"), "game");
  const bundled = [path.join(dir, "BoplAbilities-0.3.0.zip")];
  await writeFile(bundled[0]!, modZip("BoplAbilities", "0.3.0", { "config/boplabilities.cfg": settingsFile() }));

  const platform = new FakePlatform(game), pages = new Map<string, Uint8Array | string>(), asked: string[] = [];
  const fetch = async (url: string) => {
    asked.push(url);
    const page = pages.get(url);
    if (page instanceof Error) throw page;
    return new Response(page === undefined ? null : (page as BodyInit), { status: page === undefined ? 404 : 200 });
  };
  pages.set("https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip", loaderZip);
  let count = 0;
  const another = async (more: Partial<Options> = {}) => {
    const made = new Launcher({ data: path.join(dir, `launcher data ${++count}`), version: "0.3.0", platform, fetch, bundled, repo: "", loaderChecksum: sha256(loaderZip), ...options, ...more });
    await made.open();
    return made;
  };
  return {
    dir, game, platform, pages, asked, launcher: await another(), another,
    read: file => readFile(path.join(game, file), "utf8"),
    put: async (file, text) => { await mkdir(path.dirname(path.join(game, file)), { recursive: true }); await writeFile(path.join(game, file), text); },
  };
}

export const storePage = (mods: { id: string; versions: { v: string; needs?: string[]; zip: Uint8Array }[]; tools?: boolean }[], pages: World["pages"]) => {
  const list = mods.map(({ id, versions, tools }) => {
    const [owner, name] = id.split("-") as [string, string];
    return {
      name, owner, full_name: id, package_url: `https://thunderstore.io/${id}`, is_deprecated: false, is_pinned: false, has_nsfw_content: false, categories: tools ? ["Tools"] : ["Mods"],
      versions: versions.map(({ v, needs = [], zip: content }) => {
        const url = `https://thunderstore.io/package/download/${owner}/${name}/${v}/`;
        pages.set(url, content);
        return { version_number: v, description: `${name} does things`, icon: "", dependencies: needs, download_url: url, downloads: 5 };
      }),
    };
  });
  pages.set("https://thunderstore.io/c/bopl-battle/api/v1/package/", JSON.stringify(list));
};
