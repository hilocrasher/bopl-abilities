// Packs the built mods into the zips that ship with the launcher and go on the release page.
// The mods can only be built on a computer that has the game, so the finished zips are kept in the repo.
import { execFileSync } from "node:child_process";
import { readFile, readdir, rm, writeFile } from "node:fs/promises";
import path from "node:path";
import { zipSync } from "fflate";

const mods = {
  BoplAbilities: { settings: "boplabilities.cfg", about: "Eight Avengers-inspired abilities, and six Infinity Stones to collect." },
  GameImprovements: { settings: "gameimprovements.cfg", about: "Bots that play like people, easier mouse aiming, a final kill replay, and nicer graphics." },
  AbilityWorkshop: { settings: "abilityworkshop.cfg", about: "Win coins, buy parts, and build your own abilities." },
};
const mod = path.resolve(import.meta.dirname, "../../mod"), mtime = new Date("2026-01-01T12:00:00");

const git = (...args) => { try { return execFileSync("git", ["-C", mod, ...args], { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] }).trim(); } catch { return null; } };
const releases = (git("tag", "--list", "v*") ?? "").split("\n").filter(Boolean);

for (const [id, { settings, about }] of Object.entries(mods)) {
  const release = path.join(mod, "release", id);
  const version = /<Version>(.+?)<\/Version>/.exec(await readFile(path.join(mod, id, `${id}.csproj`), "utf8"))[1];
  // Everybody online needs the very same file, so a version that is out never changes again.
  const out = releases.find((tag) => git("cat-file", "-e", `${tag}:mod/release/${id}/${id}-${version}.zip`) !== null);
  if (out) { console.log(`${id} ${version} is out since ${out}, left as it is`); continue; }
  const dll = await readFile(path.join(mod, id, `bin/Release/netstandard2.1/${id}.dll`));
  if (!dll.includes(Buffer.from(version, "utf16le"))) throw new Error(`The built ${id}.dll isn't version ${version}. Build the mod first.`);
  if (/\/Users\/|C:\\Users/i.test(dll.toString("latin1")) || /\/Users\/|C:\\Users/i.test(dll.toString("utf16le"))) throw new Error(`${id}.dll has a home folder in it.`);

  const manifest = { name: id, version_number: version, website_url: "", description: about, dependencies: ["BepInEx-BepInExPack-5.4.2100"] };
  const files = {
    "manifest.json": Buffer.from(JSON.stringify(manifest, null, 2)),
    "README.md": await readFile(path.join(release, "README.md")),
    "icon.png": await readFile(path.join(release, "icon.png")),
    [`plugins/${id}.dll`]: dll,
    [`config/${settings}`]: await readFile(path.join(release, settings)),
  };
  for (const old of await readdir(release)) if (old.startsWith(`${id}-`) && old.endsWith(".zip")) await rm(path.join(release, old));
  const target = path.join(release, `${id}-${version}.zip`);
  await writeFile(target, zipSync(Object.fromEntries(Object.entries(files).map(([name, content]) => [name, [new Uint8Array(content), { level: 9, mtime }]]))));
  console.log(`Packed ${path.relative(process.cwd(), target)}`);
}
