import { OUR_MODS } from "./mods.ts";
import { downloadJson, type Fetch, isNewer } from "./web.ts";

/** "owner/name" of the GitHub repo, filled in when the app is built. Empty until there is one. */
declare const __REPO__: string;
export const REPO: string = typeof __REPO__ === "undefined" ? "" : __REPO__;

export interface Asset { url: string; sha256?: string }
interface RawRelease { tag_name: string; draft: boolean; prerelease: boolean; assets: { name: string; browser_download_url: string; digest?: string | null }[] }

export const installerName = { windows: "BoplLauncher-Setup.exe", mac: "BoplLauncher.dmg" } as const;

/** Our own GitHub releases: the launcher, and every published version of our mods. */
export class Releases {
  private readonly fetch: Fetch;
  private readonly repo: string;

  constructor(fetch: Fetch, repo: string = REPO) {
    this.fetch = fetch;
    this.repo = /^[\w.-]+\/[\w.-]+$/.test(repo) ? repo : "";
  }

  get exists(): boolean { return this.repo !== ""; }

  private async list(): Promise<RawRelease[]> {
    if (!this.exists) return [];
    const all = await downloadJson<RawRelease[]>(this.fetch, `https://api.github.com/repos/${this.repo}/releases?per_page=100`);
    return Array.isArray(all) ? all.filter(r => !r.draft && !r.prerelease) : [];
  }

  private asset(release: RawRelease, name: string): Asset | undefined {
    const found = release.assets.find(a => a.name === name);
    // Only ever download from our own repo, whatever the answer says.
    if (!found?.browser_download_url.startsWith(`https://github.com/${this.repo}/releases/download/`)) return undefined;
    const sum = /^sha256:([0-9a-f]{64})$/.exec(found.digest ?? "")?.[1];
    return { url: found.browser_download_url, ...(sum ? { sha256: sum } : {}) };
  }

  async newerLauncher(now: string, kind: keyof typeof installerName): Promise<(Asset & { version: string }) | undefined> {
    for (const release of (await this.list()).sort((a, b) => (isNewer(b.tag_name.replace(/^v/, ""), a.tag_name.replace(/^v/, "")) ? 1 : -1))) {
      const version = release.tag_name.replace(/^v/, ""), asset = this.asset(release, installerName[kind]);
      if (/^\d+\.\d+\.\d+$/.test(version) && asset) return isNewer(version, now) ? { ...asset, version } : undefined;
    }
    return undefined;
  }

  /** Every published version of our mods: mod -> version -> download. */
  async mods(): Promise<Map<string, Map<string, Asset>>> {
    const found = new Map(OUR_MODS.map(id => [id, new Map<string, Asset>()]));
    for (const release of await this.list()) {
      for (const { name } of release.assets) {
        const [, id, version] = /^([A-Za-z]+)-(\d+\.\d+\.\d+)\.zip$/.exec(name) ?? [], versions = id && found.get(id);
        const asset = versions && !versions.has(version!) && this.asset(release, name);
        if (asset) versions.set(version!, asset);
      }
    }
    return found;
  }
}
