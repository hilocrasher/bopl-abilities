import { isLoaderPackage, modId, modVersion } from "./mods.ts";
import { Problem } from "./problem.ts";
import { downloadJson, type Fetch, isNewer } from "./web.ts";

const LIST = "https://thunderstore.io/c/bopl-battle/api/v1/package/";

export interface StoreMod {
  id: string;
  name: string;
  owner: string;
  about: string;
  icon: string;
  version: string;
  downloads: number;
  page: string;
}

interface RawVersion { version_number: string; description: string; icon: string; dependencies: string[]; download_url: string; downloads: number }
interface RawPackage { name: string; full_name: string; owner: string; package_url: string; is_deprecated: boolean; is_pinned: boolean; has_nsfw_content: boolean; categories: string[]; versions: RawVersion[] }

const KEEP_FOR = 10 * 60_000;

/** The Bopl Battle part of Thunderstore. The list is loaded once and kept for ten minutes. */
export class Thunderstore {
  private readonly fetch: Fetch;
  private list: Promise<RawPackage[]> | undefined;
  private loaded = 0;

  constructor(fetch: Fetch) { this.fetch = fetch; }

  private packages(): Promise<RawPackage[]> {
    if (!this.list || Date.now() - this.loaded > KEEP_FOR) {
      this.loaded = Date.now();
      this.list = downloadJson<RawPackage[]>(this.fetch, LIST).then(all => all.filter(p => modId.test(p.full_name) && p.versions.length > 0));
      this.list.catch(() => { this.list = undefined; });
    }
    return this.list;
  }

  async search(words: string): Promise<StoreMod[]> {
    const wanted = words.toLowerCase().split(/\s+/).filter(Boolean);
    return (await this.packages())
      .filter(p => !p.is_deprecated && !p.has_nsfw_content && !p.categories.some(c => ["Modpacks", "Tools"].includes(c)) && !isLoaderPackage(p.full_name))
      // This one is on every game's page and isn't a mod.
      .filter(p => !/mod ?manager/i.test(p.name))
      .filter(p => wanted.every(w => `${p.full_name} ${p.versions[0]!.description}`.toLowerCase().includes(w)))
      .map(p => ({
        id: p.full_name, name: p.name.replaceAll("_", " "), owner: p.owner, about: p.versions[0]!.description, icon: p.versions[0]!.icon,
        version: p.versions[0]!.version_number, downloads: p.versions.reduce((sum, v) => sum + v.downloads, 0), page: p.package_url,
      }))
      .sort((a, b) => b.downloads - a.downloads);
  }

  /** The address of one exact version. Friends need the same one, not the newest. */
  async address(id: string, version: string): Promise<string> {
    const found = (await this.packages()).find(p => p.full_name === id)?.versions.find(v => v.version_number === version);
    if (!found) throw new Problem(`${id} ${version} isn't on Thunderstore`, "It may have been taken down.");
    return found.download_url;
  }

  async newest(id: string): Promise<string | undefined> {
    return (await this.packages()).find(p => p.full_name === id)?.versions[0]?.version_number;
  }

  /** A mod plus everything it needs, the needed ones first. Two mods that want the same one get the newer version. */
  async withNeeds(id: string, version: string): Promise<{ id: string; version: string }[]> {
    const all = await this.packages(), result = new Map<string, string>();
    const visit = (name: string, wanted: string, path: string[]) => {
      if (isLoaderPackage(name) || path.includes(name)) return;
      const found = all.find(p => p.full_name === name)?.versions.find(v => v.version_number === wanted);
      if (!found) throw new Problem(`${name} ${wanted} isn't on Thunderstore`, "It may have been taken down.");
      for (const need of found.dependencies) {
        const [, needName, needVersion] = /^(.+)-(\d+\.\d+\.\d+)$/.exec(need) ?? [];
        if (needName && modVersion.test(needVersion!)) visit(needName, needVersion!, [...path, name]);
      }
      const had = result.get(name);
      if (!had || isNewer(wanted, had)) result.set(name, wanted);
    };
    visit(id, version, []);
    return [...result].map(([name, v]) => ({ id: name, version: v }));
  }
}
