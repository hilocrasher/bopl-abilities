import { existsSync } from "node:fs";
import { open as openFile, readFile, readdir, rm, stat } from "node:fs/promises";
import path from "node:path";
import type { Place, Platform, SetupState } from "../platform/platform.ts";
import { sleep } from "../platform/platform.ts";
import { fromCode, toCode } from "./code.ts";
import { acceptable, type Changes, changesIn, isModConfig, isPersonal, parseConfig, type Setting, withChanges, withoutPersonal } from "./config.ts";
import { Backups, readJson, sha256, writeSafely } from "./files.ts";
import { gameFolderNear, isGameFolder } from "./game.ts";
import { Library } from "./library.ts";
import { installLoader, keepLoaderOff, LOADER, loaderState, removeLoader } from "./loader.ts";
import { applyMods, isLoaderPackage, type Mod, openPackage, OUR_MODS, placeFiles, removeStranger, strangers } from "./mods.ts";
import { gameIsOpen, Problem } from "./problem.ts";
import { installerName, Releases } from "./releases.ts";
import { type StoreMod, Thunderstore } from "./thunderstore.ts";
import { download, type Fetch, isNewer } from "./web.ts";

export interface Profile { id: string; name: string; mods: Mod[]; changes: Changes }
interface Saved {
  place?: Place; active: string; profiles: Profile[];
  /** The launcher version that was being installed when the app last quit. */
  installing?: string;
  /** Our own mods this launcher has already put into the profiles once. */
  offered?: string[];
}

export interface ModView extends Mod { name: string; about: string; icon?: string; missing: boolean; settings?: string }
export interface Updates {
  launcher?: string;
  /** How far the launcher is with updating itself. Without this it's up to the person. */
  state?: "getting" | "ready" | "installing";
  mods: { id: string; to: string }[];
}
export type Outcome = "" | "loaded" | "not loaded";

export interface View {
  platform: "windows" | "mac";
  version: string;
  game?: string;
  wine?: string;
  loaderInstalled: boolean;
  running: boolean;
  profile: string;
  profiles: { id: string; name: string }[];
  mods: ModView[];
  strangers: string[];
  configs: string[];
  updates: Updates;
  /** This is the first start after the launcher updated. */
  updated: boolean;
  outcome: Outcome;
}

export interface Options {
  data: string;
  version: string;
  platform: Platform;
  fetch: Fetch;
  /** The zips of our own mods that ship inside the app. */
  bundled?: string[];
  repo?: string;
  loaderChecksum?: string;
  say?: (step: string, share?: number) => void;
  changed?: () => void;
  /** How long Play waits for a running update check, in milliseconds. */
  patience?: number;
}

const PROFILE_NOTE = "BepInEx/launcher-profile.json";
const LOG = "BepInEx/LogOutput.log";
const MAX_LOG = 400_000;

/** Everything the launcher can do. The window only shows this and calls it. */
export class Launcher {
  readonly releases: Releases;
  readonly store: Thunderstore;
  readonly library: Library;
  private readonly o: Options;
  private readonly backups: Backups;
  private saved: Saved = { active: "main", profiles: [] };
  private updates: Updates = { mods: [] };
  private updated = false;
  /** Our own mods that came with this launcher. */
  private bundled: Mod[] = [];
  private checking: Promise<void> | undefined;
  private download: { version: string; file: string } | undefined;
  private outcome: Outcome = "";
  private running = false;
  private line: Promise<unknown> = Promise.resolve();

  constructor(options: Options) {
    this.o = options;
    this.releases = new Releases(options.fetch, options.repo);
    this.store = new Thunderstore(options.fetch);
    this.library = new Library(path.join(options.data, "mods"), options.fetch, this.store, this.releases);
    this.backups = new Backups(path.join(options.data, "backups"));
  }

  /** One change at a time, so two quick clicks can't trip over each other. */
  private queue<T>(work: () => Promise<T>): Promise<T> {
    const next = this.line.then(work, work);
    this.line = next.catch(() => {});
    return next;
  }

  private say(step: string, share?: number) { this.o.say?.(step, share); }

  private get profile(): Profile {
    return this.saved.profiles.find(p => p.id === this.saved.active) ?? this.saved.profiles[0]!;
  }

  private get game(): string {
    const game = this.saved.place?.game;
    if (!game || !isGameFolder(game)) throw new Problem("Bopl Battle isn't here", "Install it in Steam, or pick its folder in Settings.");
    return game;
  }

  private save = () => writeSafely(path.join(this.o.data, "launcher.json"), JSON.stringify(this.saved, null, 1));

  open(): Promise<void> {
    return this.queue(async () => {
      const saved = await readJson<Saved>(path.join(this.o.data, "launcher.json"));
      if (saved && Array.isArray(saved.profiles) && saved.profiles.length > 0) this.saved = saved;
      for (const profile of this.saved.profiles) profile.changes = withoutPersonal(profile.changes ?? {});
      await this.afterUpdate();
      const ours = (this.bundled = await this.addBundled());
      if (this.saved.profiles.length === 0) this.saved.profiles = [{ id: "main", name: "My mods", mods: ours, changes: {} }];
      else this.offerNew(ours);
      this.saved.offered = [...new Set([...(this.saved.offered ?? []), ...ours.map(m => m.id)])];
      if (!this.saved.place || !isGameFolder(this.saved.place.game)) await this.look();
      await this.readBack();
      this.running = await this.o.platform.isGameRunning();
      await this.save();
    });
  }

  private async addBundled(): Promise<Mod[]> {
    const added: Mod[] = [];
    for (const file of this.o.bundled ?? []) {
      const bytes = await readFile(file).catch(() => undefined);
      if (!bytes) continue;
      const { name, version } = openPackage(bytes, path.basename(file));
      if (OUR_MODS.includes(name)) added.push(await this.library.addBytes({ id: name, version, source: "ours" }, bytes));
    }
    return added;
  }

  /** A mod that's new in this launcher joins every profile that already has one of ours. Only once: who removes it keeps it removed. */
  private offerNew(ours: Mod[]): void {
    const before = this.saved.offered ?? ["BoplAbilities"];
    for (const mod of ours.filter(m => !before.includes(m.id))) {
      for (const profile of this.saved.profiles) {
        if (profile.mods.some(m => m.source === "ours") && !profile.mods.some(m => m.id === mod.id)) profile.mods.push({ ...mod });
      }
    }
  }

  private async look(): Promise<void> {
    const place = await this.o.platform.find();
    if (place) this.saved.place = place;
    else delete this.saved.place;
  }

  findGame = () => this.queue(async () => { await this.look(); await this.readBack(); await this.save(); return this.saved.place !== undefined; });

  /** How far a new Mac is with Windows Steam and the game. Nothing on Windows, where Steam is just Steam. */
  setup = async (): Promise<SetupState | undefined> => {
    const state = await this.o.platform.setup?.state();
    if (state?.step === "done" && !(await this.findGame())) return { ...state, step: "game" };
    return state;
  };

  setupNext = () => this.queue(async () => {
    await this.o.platform.setup?.next((step, share) => this.say(step, share), (url, maxBytes, progress) => download(this.o.fetch, url, maxBytes, progress));
  });

  pickGame = (folder: string) => this.queue(async () => {
    const game = gameFolderNear(folder);
    if (!game) throw new Problem("Bopl Battle isn't in that folder", "Pick the folder that has BoplBattle.exe in it.");
    const place = await this.o.platform.place(game);
    if (!place) throw new Problem("No Wine wrapper found", "The game needs Windows Steam in Sikarugir or CrossOver.");
    this.saved.place = place;
    await this.readBack();
    await this.save();
  });

  // ---- what the window shows

  async view(): Promise<View> {
    const { place, profiles } = this.saved, game = place && isGameFolder(place.game) ? place.game : undefined;
    const mods = await Promise.all(this.profile.mods.map(async (mod): Promise<ModView> => {
      const about = await this.library.describe(mod);
      const settings = about && [...placeFiles(mod.id, about.files).configs.keys()][0];
      return {
        ...mod, name: (about?.name ?? mod.id.replace(/^[^-]+-/, "")).replaceAll("_", " "), about: about?.about ?? "", missing: !about,
        ...(about?.icon ? { icon: `data:image/png;base64,${Buffer.from(about.icon).toString("base64")}` } : {}),
        ...(settings ? { settings } : {}),
      };
    }));
    return {
      platform: this.o.platform.kind, version: this.o.version, ...(game ? { game } : {}), ...(place?.wine ? { wine: place.wine.name } : {}),
      loaderInstalled: game ? (await loaderState(game)).installed : false,
      running: this.running, profile: this.profile.id, profiles: profiles.map(({ id, name }) => ({ id, name })),
      mods, strangers: game ? (await strangers(game)).filter(name => !this.willReplace(name)) : [], configs: game ? await this.configFiles(game) : [], updates: this.updates, updated: this.updated, outcome: this.outcome,
    };
  }

  /** A hand-made install of a mod that's in the list anyway gets replaced on the next Play, so it's nothing to worry about. */
  private willReplace = (name: string) => this.profile.mods.some(m => m.on && [m.id, `${m.id}.dll`].some(n => n.toLowerCase() === name.toLowerCase()));

  // ---- mods

  private setMods(change: (mods: Mod[]) => Mod[]): Promise<void> {
    this.profile.mods = change(this.profile.mods);
    this.updates = { ...this.updates, mods: this.updates.mods.filter(u => this.profile.mods.some(m => m.id === u.id && m.version !== u.to)) };
    return this.save();
  }

  private put = (added: Mod) => this.setMods(mods => (mods.some(m => m.id === added.id) ? mods.map(m => (m.id === added.id ? { ...added, on: m.on } : m)) : [...mods, added]));

  switchMod = (id: string, on: boolean) => this.queue(() => this.setMods(mods => mods.map(m => (m.id === id ? { ...m, on } : m))));
  removeMod = (id: string) => this.queue(() => this.setMods(mods => mods.filter(m => m.id !== id)));

  addZip = (file: string) => this.queue(async () => {
    const { size } = await stat(file);
    if (size > 200 * 1024 * 1024) throw new Problem("This zip is too big to be a mod");
    const bytes = await readFile(file), found = openPackage(bytes, path.basename(file));
    if (isLoaderPackage(found.name) || found.files.has("BepInEx/core/BepInEx.dll")) throw new Problem("That's the mod loader, not a mod", "The launcher already installs it for you.");
    // A zip we published is the same one friends can download, so it doesn't count as "from a file".
    const known = OUR_MODS.includes(found.name) && (await this.library.describe({ id: found.name, version: found.version, source: "ours", on: true, sha256: sha256(bytes) }));
    const mod = await this.library.addBytes({ id: found.name, version: found.version, source: known ? "ours" : "file" }, bytes);
    await this.put(mod);
    return found.name;
  });

  search = (words: string): Promise<StoreMod[]> => this.store.search(words);

  addFromStore = (id: string, version: string) => this.queue(async () => {
    const list = await this.store.withNeeds(id, version);
    const ready: Mod[] = [];
    for (const need of list) {
      const had = this.profile.mods.find(m => m.id === need.id);
      if (had && need.id !== id && !isNewer(need.version, had.version)) continue;
      this.say(`Getting ${need.id.replace(/^[^-]+-/, "").replaceAll("_", " ")}`, 0);
      ready.push(await this.library.get({ ...need, source: "thunderstore", on: true, sha256: "" }, share => this.say("Downloading", share)));
    }
    for (const mod of ready) await this.put(mod);
  });

  removeStranger = (name: string) => this.queue(async () => {
    if (await this.o.platform.isGameRunning()) throw gameIsOpen();
    await removeStranger(this.game, name, this.backups);
  });

  // ---- profiles and friend codes

  private freeName(name: string): string {
    const used = new Set(this.saved.profiles.map(p => p.name.toLowerCase()));
    const clean = name.trim().slice(0, 40) || "Mods";
    for (let i = 1; ; i++) {
      const next = i === 1 ? clean : `${clean} ${i}`;
      if (!used.has(next.toLowerCase())) return next;
    }
  }

  private add(name: string, mods: Mod[], changes: Changes): void {
    const id = `p${Date.now().toString(36)}${Math.random().toString(36).slice(2, 6)}`;
    this.saved.profiles.push({ id, name: this.freeName(name), mods, changes });
    this.saved.active = id;
    this.updates = { ...this.updates, mods: [] };
  }

  newProfile = (name: string) => this.queue(async () => {
    await this.readBack();
    this.add(name, structuredClone(this.profile.mods), structuredClone(this.profile.changes));
    await this.save();
  });

  selectProfile = (id: string) => this.queue(async () => {
    if (!this.saved.profiles.some(p => p.id === id)) return;
    await this.readBack();
    this.saved.active = id;
    this.updates = { ...this.updates, mods: [] };
    await this.save();
  });

  renameProfile = (name: string) => this.queue(async () => {
    const profile = this.profile;
    if (name.trim() === profile.name || !name.trim()) return;
    profile.name = "";
    profile.name = this.freeName(name);
    await this.save();
  });

  deleteProfile = () => this.queue(async () => {
    if (this.saved.profiles.length < 2) throw new Problem("This is your only profile", "Make another one first.");
    const gone = this.profile.id;
    this.saved.profiles = this.saved.profiles.filter(p => p.id !== gone);
    this.saved.active = this.saved.profiles[0]!.id;
    await this.save();
  });

  copyCode = () => this.queue(async () => {
    await this.readBack();
    const { name, mods, changes } = this.profile;
    const ready = await Promise.all(mods.filter(m => m.on).map(m => this.library.get(m)));
    return toCode({ name, mods: ready, changes });
  });

  /** What a code would do, before anything changes. */
  async previewCode(code: string) {
    const shared = fromCode(code);
    return {
      name: shared.name,
      mods: shared.mods.map(m => ({ name: m.id.replace(/^[^-]+-/, "").replaceAll("_", " "), version: m.version, source: m.source })),
      settings: Object.values(shared.changes).flatMap(f => Object.values(f)).reduce((sum, keys) => sum + Object.keys(keys).length, 0),
    };
  }

  useCode = (code: string) => this.queue(async () => {
    const shared = fromCode(code), ready: Mod[] = [];
    for (const mod of shared.mods) {
      this.say(`Getting ${mod.id.replace(/^[^-]+-/, "").replaceAll("_", " ")}`, 0);
      ready.push(await this.library.get(mod, share => this.say("Downloading", share)));
    }
    await this.readBack();
    this.add(shared.name, ready, shared.changes);
    await this.save();
  });

  // ---- mod settings

  private async configFiles(game: string): Promise<string[]> {
    return (await readdir(path.join(game, "BepInEx/config")).catch(() => [])).filter(isModConfig).sort();
  }

  /** The game folder's files are the truth for the profile that was played last, since people can edit them by hand. */
  private async readBack(): Promise<void> {
    const game = this.saved.place?.game;
    if (!game || !isGameFolder(game)) return;
    const files = await this.configFiles(game);
    if (files.length === 0) return;
    const note = await readJson<{ profile: string }>(path.join(game, PROFILE_NOTE));
    const owner = note ? this.saved.profiles.find(p => p.id === note.profile) : this.profile;
    if (!owner) return;
    for (const file of files) owner.changes[file] = changesIn(file, await readFile(path.join(game, "BepInEx/config", file), "utf8"));
    for (const [file, sections] of Object.entries(owner.changes)) if (Object.keys(sections).length === 0) delete owner.changes[file];
    if (!note) await writeSafely(path.join(game, PROFILE_NOTE), JSON.stringify({ profile: owner.id }));
  }

  /** The settings text for this profile: the game's file or the mod's template, with this profile's changes in it. */
  private async configText(file: string): Promise<string> {
    if (!isModConfig(file)) throw new Problem("That isn't a settings file");
    const game = this.saved.place?.game;
    let text = game ? await readFile(path.join(game, "BepInEx/config", file), "utf8").catch(() => undefined) : undefined;
    let fresh: string | undefined;
    for (const mod of this.profile.mods) {
      const about = await this.library.describe(mod);
      fresh ??= about && placeFiles(mod.id, about.files).configs.get(file);
    }
    return withChanges(file, text ?? fresh ?? "", this.profile.changes[file] ?? {}, fresh);
  }

  settings = (file: string): Promise<(Setting & { personal: boolean })[]> => this.queue(async () => {
    await this.readBack();
    return parseConfig(await this.configText(file)).map(s => ({ ...s, personal: isPersonal(file, s) }));
  });

  changeSetting = (file: string, section: string, key: string, value: string) => this.queue(async () => {
    if (await this.o.platform.isGameRunning()) throw gameIsOpen();
    await this.readBack();
    const setting = parseConfig(await this.configText(file)).find(s => s.section === section && s.key === key);
    const next = setting && acceptable(setting, value);
    if (next === undefined) throw new Problem("That value doesn't work here", setting?.about);
    const changes = structuredClone(this.profile.changes[file] ?? {});
    if (!isPersonal(file, setting!) && next === setting!.standard) delete changes[section]?.[key];
    else (changes[section] ??= {})[key] = next;
    const game = this.saved.place?.game;
    if (game && existsSync(path.join(game, "BepInEx"))) {
      // Personal settings live only in the game folder. Others go there too if this profile is the one in there.
      const mine = (await readJson<{ profile: string }>(path.join(game, PROFILE_NOTE)))?.profile === this.profile.id;
      const target = path.join(game, "BepInEx/config", file);
      const text = await readFile(target, "utf8").catch(() => this.configText(file));
      if (isPersonal(file, setting!)) await writeSafely(target, setPersonal(text, section, key, next));
      else if (mine) await writeSafely(target, withChanges(file, text, changes));
    }
    if (!isPersonal(file, setting!)) this.profile.changes[file] = changes;
    await this.save();
    return next;
  });

  resetSettings = (file: string) => this.queue(async () => {
    if (await this.o.platform.isGameRunning()) throw gameIsOpen();
    await this.readBack();
    delete this.profile.changes[file];
    const game = this.saved.place?.game, target = game && path.join(game, "BepInEx/config", file);
    const mine = game && (await readJson<{ profile: string }>(path.join(game, PROFILE_NOTE)))?.profile === this.profile.id;
    const text = target && (await readFile(target, "utf8").catch(() => undefined));
    // A mod with nothing but personal settings gets those reset, or the button would do nothing.
    const all = text ? parseConfig(text) : [];
    if (text && all.every(s => isPersonal(file, s))) await writeSafely(target!, all.reduce((t, s) => (s.standard === undefined ? t : setPersonal(t, s.section, s.key, s.standard)), text));
    else if (text && mine) await writeSafely(target!, withChanges(file, text, {}));
    await this.save();
  });

  // ---- playing

  play = async (modded: boolean): Promise<void> => {
    if (modded && this.checking) {
      // Friends need the same version, so a new one gets a moment to arrive. Slow internet doesn't stop anybody from playing.
      this.say("Checking for updates");
      await Promise.race([this.checking, sleep(this.o.patience ?? 8000)]);
    }
    await this.queue(() => this.start(modded));
  };

  private async start(modded: boolean): Promise<void> {
    const game = this.game, { platform } = this.o;
    if (await platform.isGameRunning()) throw gameIsOpen();
    this.outcome = "";
    if (modded) {
      this.say("Checking your mods");
      await this.readBack();
      await this.ensureLoader(game);
      const ready: Mod[] = [];
      for (const mod of this.profile.mods) ready.push(mod.on ? await this.library.get(mod, share => this.say("Downloading", share)) : mod);
      this.profile.mods = ready;
      await applyMods(game, ready, mod => this.library.open(mod), this.backups);
      await this.writeConfigs(game);
      await platform.prepare(this.saved.place!, this.backups.dir);
    }
    await keepLoaderOff(game);
    await this.save();
    const began = Date.now();
    await platform.launch(this.saved.place!, modded, step => this.say(step));
    this.running = true;
    if (modded) void this.watchLoading(game, began);
    void this.watchClosing();
  }

  private async ensureLoader(game: string): Promise<void> {
    const { installed, current } = await loaderState(game);
    if (current) return;
    this.say(installed ? "Checking the mod loader" : "Installing the mod loader");
    const cache = path.join(this.o.data, "cache", `loader-${LOADER.version}.zip`), checksum = this.o.loaderChecksum ?? LOADER.sha256;
    let bytes: Uint8Array | undefined = await readFile(cache).catch(() => undefined);
    if (!bytes || sha256(bytes) !== checksum) {
      try {
        bytes = await download(this.o.fetch, LOADER.url, 20 * 1024 * 1024);
      } catch (error) {
        if (installed) return; // what's there works, and there's no internet
        throw error;
      }
    }
    await installLoader(game, bytes, this.backups, checksum);
    await writeSafely(cache, bytes);
  }

  private async writeConfigs(game: string): Promise<void> {
    const { id, changes } = this.profile;
    for (const file of new Set([...(await this.configFiles(game)), ...Object.keys(changes)])) {
      const target = path.join(game, "BepInEx/config", file), old = await readFile(target, "utf8").catch(() => "");
      const next = withChanges(file, old, changes[file] ?? {});
      if (next !== old) await writeSafely(target, next);
    }
    await writeSafely(path.join(game, PROFILE_NOTE), JSON.stringify({ profile: id }));
  }

  /** The loader writes a new log on every start. No new log means the mods didn't load. */
  private async watchLoading(game: string, began: number): Promise<void> {
    for (let i = 0; i < 45 && this.running; i++) {
      await sleep(1000);
      const file = path.join(game, LOG), info = await stat(file).catch(() => undefined);
      if (!info || info.mtimeMs < began - 2000) continue;
      if (/Chainloader startup complete/i.test(await readFile(file, "utf8").catch(() => ""))) { this.outcome = "loaded"; this.o.changed?.(); return; }
    }
    if (this.running) { this.outcome = "not loaded"; this.o.changed?.(); }
  }

  private async watchClosing(): Promise<void> {
    do await sleep(2000); while (await this.o.platform.isGameRunning());
    this.running = false;
    await this.queue(() => this.readBack().then(this.save)).catch(() => {});
    this.o.changed?.();
  }

  /** Notices when the game was opened or closed without the launcher. */
  async refresh(): Promise<void> {
    const now = await this.o.platform.isGameRunning();
    if (now === this.running) return;
    this.running = now;
    if (now) void this.watchClosing();
    this.o.changed?.();
  }

  removeMods = () => this.queue(async () => {
    if (await this.o.platform.isGameRunning()) throw gameIsOpen();
    await this.readBack();
    await removeLoader(this.game, this.backups);
    this.outcome = "";
    await this.save();
    return this.backups.dir;
  });

  async log(): Promise<string> {
    const file = await openFile(path.join(this.game, LOG), "r").catch(() => undefined);
    if (!file) return "";
    try {
      const { size } = await file.stat(), start = Math.max(0, size - MAX_LOG), buffer = Buffer.alloc(size - start);
      await file.read(buffer, 0, buffer.length, start);
      const text = buffer.toString("utf8");
      return start > 0 ? text.slice(text.indexOf("\n") + 1) : text;
    } finally { await file.close(); }
  }

  // ---- updates

  /** Looks for a newer launcher and newer mods. Being offline is fine. */
  async checkUpdates(): Promise<void> {
    const launcher = await this.releases.newerLauncher(this.o.version, this.o.platform.kind).catch(() => undefined);
    const published = await this.releases.mods().catch(() => new Map<string, Map<string, unknown>>());
    const ours = (id: string) => [...(published.get(id)?.keys() ?? []), ...this.bundled.filter(m => m.id === id).map(m => m.version)].sort((a, b) => (isNewer(b, a) ? 1 : -1))[0];
    const { id: profile, mods } = this.profile, found: Updates["mods"] = [];
    for (const mod of mods) {
      const newest = mod.source === "ours" ? ours(mod.id) : mod.source === "thunderstore" ? await this.store.newest(mod.id).catch(() => undefined) : undefined;
      if (newest && isNewer(newest, mod.version)) found.push({ id: mod.id, to: newest });
    }
    if (this.profile.id !== profile) return;
    const { state } = this.updates;
    this.updates = { ...(launcher ? { launcher: launcher.version, ...(state && launcher.version === this.updates.launcher ? { state } : {}) } : {}), mods: found };
    this.o.changed?.();
  }

  /**
   * Checks for updates and gets them without anybody asking: our own mods right away, and the launcher as far as
   * a checked download. The window installs that once nobody is in the middle of something. Other mods only change
   * when somebody says so, because friends picked those versions. Whatever goes wrong here, playing still works.
   */
  autoUpdate(): Promise<void> {
    this.checking ??= this.updateOurs().catch(() => {}).finally(() => { this.checking = undefined; });
    return this.checking.then(() => this.fetchAhead());
  }

  private async updateOurs(): Promise<void> {
    await this.checkUpdates();
    for (const update of this.updates.mods.filter(u => OUR_MODS.includes(u.id))) {
      const old = this.profile.mods.find(m => m.id === update.id);
      const mod = old && (await this.library.get({ ...old, version: update.to, sha256: "" }).catch(() => undefined));
      if (!mod) continue;
      await this.queue(async () => {
        const now = this.profile.mods.find(m => m.id === mod.id);
        if (now?.source === "ours" && isNewer(mod.version, now.version)) await this.put(mod);
      });
      this.o.changed?.();
    }
  }

  private async fetchAhead(): Promise<void> {
    const { launcher, state } = this.updates;
    // One that didn't work last time isn't tried again by itself, or the launcher would never stay open.
    if (!launcher || state || launcher === this.saved.installing || !this.o.platform.updatesItself()) return;
    const mark = (next: Updates["state"]) => {
      const { state: _, ...rest } = this.updates;
      this.updates = next ? { ...rest, state: next } : rest;
      this.o.changed?.();
    };
    mark("getting");
    try {
      this.download = await this.fetchLauncher(() => {});
      mark("ready");
    } catch { mark(undefined); }
  }

  /** Runs when the app starts: did an update just finish? Old downloads are thrown away. */
  private async afterUpdate(): Promise<void> {
    if (this.saved.installing && !isNewer(this.saved.installing, this.o.version)) {
      this.updated = true;
      delete this.saved.installing;
    }
    const folder = path.join(this.o.data, "update");
    for (const name of await readdir(folder).catch(() => [])) {
      if (!/^\d+\.\d+\.\d+$/.test(name) || !isNewer(name, this.o.version)) await rm(path.join(folder, name), { recursive: true, force: true }).catch(() => {});
    }
  }

  updateMods = async () => {
    const wanted = this.updates.mods;
    for (const { id, to } of wanted) {
      const mod = this.profile.mods.find(m => m.id === id);
      if (mod?.source === "thunderstore") await this.addFromStore(id, to);
      else if (mod) await this.queue(async () => this.put(await this.library.get({ ...mod, version: to, sha256: "" }, share => this.say("Downloading", share))));
    }
  };

  /** Installs the new launcher, and downloads it first if that hasn't happened yet. The caller quits the app afterwards. */
  updateLauncher = () => this.queue(async () => {
    const { state: _, ...rest } = this.updates;
    this.updates = rest; // if this doesn't work, the button comes back
    const ready = this.download ?? (await this.fetchLauncher(share => this.say("Downloading the update", share)));
    this.download = undefined;
    this.saved.installing = ready.version;
    await this.save();
    await this.o.platform.installUpdate(ready.file);
    this.updates = { ...rest, state: "installing" };
  });

  private async fetchLauncher(progress: (share: number) => void): Promise<{ version: string; file: string }> {
    const asset = await this.releases.newerLauncher(this.o.version, this.o.platform.kind);
    if (!asset) throw new Problem("You already have the newest launcher");
    if (!asset.sha256) throw new Problem("This update can't be checked", "Download it from the website instead.");
    const { version } = asset, file = path.join(this.o.data, "update", version, installerName[this.o.platform.kind]);
    const have = await readFile(file).catch(() => undefined); // from last time, if the app was closed before it could install
    if (have && sha256(have) === asset.sha256) return { version, file };
    progress(0);
    const bytes = await download(this.o.fetch, asset.url, 600 * 1024 * 1024, progress, 60);
    if (sha256(bytes) !== asset.sha256) throw new Problem("The update is damaged", "Try again.");
    await writeSafely(file, bytes);
    return { version, file };
  }
}

/** Changes one line and leaves the rest of the file alone. */
function setPersonal(text: string, section: string, key: string, value: string): string {
  let now = "";
  const lines = text.split(/\r?\n/).map(raw => {
    now = /^\s*\[(.+)\]\s*$/.exec(raw)?.[1] ?? now;
    return now === section && !raw.trim().startsWith("#") && raw.split("=")[0]!.trim() === key && raw.includes("=") ? `${key} = ${value}` : raw;
  });
  return lines.join("\n");
}
