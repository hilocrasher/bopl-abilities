// Bundles the app into out/. Set REPO to "owner/name" so the finished app knows where to look for updates.
import { build } from "esbuild";
import { copyFile, cp, mkdir, readdir, readFile, rm } from "node:fs/promises";
import { execFileSync } from "node:child_process";
import path from "node:path";

const root = path.resolve(import.meta.dirname, ".."), out = path.join(root, "out");
const repo = process.env.REPO ?? "";
if (repo && !/^[\w.-]+\/[\w.-]+$/.test(repo)) throw new Error(`REPO must look like owner/name, not ${repo}`);

await rm(out, { recursive: true, force: true });
await mkdir(path.join(out, "ui"), { recursive: true });
const shared = { absWorkingDir: root, bundle: true, minify: false, logLevel: "warning", legalComments: "none" };
await Promise.all([
  build({ ...shared, entryPoints: { main: "src/main.ts" }, outdir: "out", outExtension: { ".js": ".cjs" }, platform: "node", format: "cjs", target: "node24", external: ["electron"], define: { __REPO__: JSON.stringify(repo), "import.meta.dirname": "__dirname" } }),
  build({ ...shared, entryPoints: { preload: "src/preload.ts" }, outdir: "out", outExtension: { ".js": ".cjs" }, platform: "node", format: "cjs", external: ["electron"] }),
  build({ ...shared, entryPoints: { app: "src/ui/app.ts", style: "src/ui/style.css" }, outdir: "out/ui", platform: "browser", format: "iife", target: "chrome140", loader: { ".woff2": "file" }, assetNames: "[name]" }),
]);
await copyFile(path.join(root, "src/ui/index.html"), path.join(out, "ui/index.html"));
await cp(path.join(root, "../art/icons"), path.join(out, "ui/icons"), { recursive: true });

// The little program that reads controllers on a Mac.
if (process.platform === "darwin") execFileSync("xcrun", ["swiftc", "-O", "-target", "arm64-apple-macos12", path.join(root, "native/pads.swift"), "-o", path.join(out, "pads")], { stdio: "inherit" });

const zips = [];
for (const id of ["BoplAbilities", "GameImprovements", "AbilityWorkshop"]) {
  const release = path.join(root, "../mod/release", id);
  const zip = (await readdir(release)).find(f => f.startsWith(`${id}-`) && /-\d+\.\d+\.\d+\.zip$/.test(f));
  if (!zip) throw new Error(`mod/release has no ${id} zip. Run npm run pack:mod after building the mods.`);
  await copyFile(path.join(release, zip), path.join(out, `${id}.zip`));
  zips.push(zip);
}
const { version } = JSON.parse(await readFile(path.join(root, "package.json"), "utf8"));
console.log(`Built BoplLauncher ${version} with ${zips.join(", ")}${repo ? ` for ${repo}` : ", without an update address"}`);
