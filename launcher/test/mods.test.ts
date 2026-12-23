import assert from "node:assert/strict";
import { test } from "node:test";
import { openPackage, placeFiles } from "../src/core/mods.ts";
import { Problem } from "../src/core/problem.ts";
import { isNewer } from "../src/core/web.ts";
import { safePath, unzip } from "../src/core/zip.ts";
import { zipSync } from "fflate";
import { loaderZip, makeZip, modZip } from "./helpers.ts";

const placed = (id: string, files: Record<string, string>) => [...placeFiles(id, openPackage(makeZip(files)).files).files.keys()].sort();

test("puts files where other mod managers put them", () => {
  assert.deepEqual(placed("Me-Mod", { "manifest.json": "{}", "icon.png": "", "README.md": "", "Mod.dll": "x", "art/pic.png": "y" }), ["BepInEx/plugins/Me-Mod/Mod.dll", "BepInEx/plugins/Me-Mod/art/pic.png"]);
  assert.deepEqual(placed("Me-Mod", { "plugins/Mod.dll": "x", "patchers/P.dll": "p" }), ["BepInEx/patchers/Me-Mod/P.dll", "BepInEx/plugins/Me-Mod/Mod.dll"]);
  assert.deepEqual(placed("Me-Mod", { "BepInEx/plugins/sub/Mod.dll": "x" }), ["BepInEx/plugins/Me-Mod/sub/Mod.dll"]);
  assert.deepEqual(placed("Me-Mod", { "My Mod/Mod.dll": "x", "My Mod/readme.md": "" }), ["BepInEx/plugins/Me-Mod/Mod.dll"]);
});

test("a mod can't replace the loader or its settings", () => {
  assert.deepEqual(placed("Me-Mod", { "Mod.dll": "x", "winhttp.dll": "bad", "doorstop_config.ini": "bad", "BepInEx/core/BepInEx.dll": "bad" }), ["BepInEx/plugins/Me-Mod/Mod.dll"]);
  const { configs } = placeFiles("Me-Mod", openPackage(makeZip({ "Mod.dll": "x", "config/BepInEx.cfg": "bad", "config/mod.cfg": "good" })).files);
  assert.deepEqual([...configs], [["mod.cfg", "good"]]);
});

test("reads a mod's name and version", () => {
  const { name, version, about } = openPackage(modZip("CoolMod", "2.0.1"));
  assert.deepEqual([name, version, about], ["CoolMod", "2.0.1", "About CoolMod"]);
  const bare = openPackage(makeZip({ "x.dll": "" }), "My cool mod-1.4.0.zip");
  assert.deepEqual([bare.name, bare.version], ["My_cool_mod", "1.4.0"]);
});

test("refuses zips that aren't mods", () => {
  assert.throws(() => openPackage(makeZip({ "photo.png": "" })), Problem);
  assert.throws(() => openPackage(makeZip({ "Assembly-CSharp.dll": "" })), Problem);
  assert.throws(() => openPackage(new TextEncoder().encode("not a zip")), Problem);
  assert.ok(unzip(loaderZip).has("winhttp.dll"));
});

test("refuses names that would write outside the mod's folder", () => {
  for (const name of ["../evil.dll", "a/../../evil.dll", "/etc/evil", "C:\\evil.dll", "a\\..\\..\\evil", "con.dll", "a/b:c", "x."]) assert.equal(safePath(name), undefined, name);
  assert.equal(safePath("plugins\\Sub Folder\\Mod.dll"), "plugins/Sub Folder/Mod.dll");
  assert.throws(() => unzip(zipSync({ "../../evil.dll": new Uint8Array(1) })), Problem);
});

test("compares versions as numbers", () => {
  assert.ok(isNewer("1.10.0", "1.9.9"));
  assert.ok(!isNewer("1.2.3", "1.2.3"));
  assert.ok(!isNewer("0.9.9", "1.0.0"));
});
