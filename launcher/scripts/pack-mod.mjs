// Packs the built mod into the zip that ships with the launcher and goes on the release page.
// The mod itself can only be built on a computer that has the game, so the finished zip is kept in the repo.
import { readFile, readdir, rm, writeFile } from "node:fs/promises";
import path from "node:path";
import { zipSync } from "fflate";

const mod = path.resolve(import.meta.dirname, "../../mod"), release = path.join(mod, "release");
const version = /<Version>(.+?)<\/Version>/.exec(await readFile(path.join(mod, "BoplAbilities/BoplAbilities.csproj"), "utf8"))[1];
const dll = await readFile(path.join(mod, "BoplAbilities/bin/Release/netstandard2.1/BoplAbilities.dll"));
if (!dll.includes(Buffer.from(version, "utf16le"))) throw new Error(`The built DLL isn't version ${version}. Build the mod first.`);
if (/\/Users\/|C:\\Users/i.test(dll.toString("latin1")) || /\/Users\/|C:\\Users/i.test(dll.toString("utf16le"))) throw new Error("The DLL has a home folder in it.");

const manifest = {
  name: "BoplAbilities",
  version_number: version,
  website_url: "",
  description: "Eight Avengers-inspired abilities, and six Infinity Stones to collect.",
  dependencies: ["BepInEx-BepInExPack-5.4.2100"],
};
const settings = await readFile(path.join(release, "boplabilities.cfg"), "utf8");
const files = {
  "manifest.json": Buffer.from(JSON.stringify(manifest, null, 2)),
  "README.md": await readFile(path.join(release, "README.md")),
  "icon.png": await readFile(path.join(release, "icon.png")),
  "plugins/BoplAbilities.dll": dll,
  "config/boplabilities.cfg": Buffer.from(settings),
};
for (const old of await readdir(release)) if (/^BoplAbilities-.*\.zip$/.test(old)) await rm(path.join(release, old));
const mtime = new Date("2026-01-01T12:00:00");
const target = path.join(release, `BoplAbilities-${version}.zip`);
await writeFile(target, zipSync(Object.fromEntries(Object.entries(files).map(([name, content]) => [name, [new Uint8Array(content), { level: 9, mtime }]]))));
console.log(`Packed ${path.relative(process.cwd(), target)}`);
