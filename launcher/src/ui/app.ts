import type { ModView, View } from "../core/launcher.ts";
import type { StoreMod } from "../core/thunderstore.ts";
import type { Setting } from "../core/config.ts";
import type { SetupState, SetupStep } from "../platform/platform.ts";
import { NEWS } from "./news.ts";

type Answer<T> = { ok: true; value: T } | { ok: false; message: string; help: string };
declare global {
  interface Window {
    launcher: { call(name: string, ...args: unknown[]): Promise<Answer<unknown>>; onChanged(then: () => void): void; onStep(then: (step: string, share?: number) => void): void; pathOf(file: File): string };
  }
}

const $ = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;
type Child = Node | string | undefined | false;

/** Makes an element. Text always goes in as text, never as HTML, because mod names come from strangers. */
function el<K extends keyof HTMLElementTagNameMap>(tag: K, props: Partial<Record<string, unknown>> = {}, ...children: Child[]): HTMLElementTagNameMap[K] {
  const made = document.createElement(tag);
  for (const [name, value] of Object.entries(props)) {
    if (name.startsWith("on")) made.addEventListener(name.slice(2), value as EventListener);
    else if (name in made) (made as unknown as Record<string, unknown>)[name] = value;
    else if (value !== undefined && value !== false) made.setAttribute(name, value === true ? "" : String(value));
  }
  made.append(...children.filter((c): c is Node | string => c !== undefined && c !== false));
  return made;
}
const button = (text: string, onclick: () => void, className = "") => el("button", { type: "button", className, onclick }, text);

let view: View | undefined;
let busy = "";

// ---- talking to the launcher

function toast(message: string, help = "", bad = false) {
  const box = $("toast");
  box.replaceChildren(message, ...(help ? [el("small", {}, help)] : []));
  box.classList.toggle("bad", bad);
  box.hidePopover();
  box.showPopover(); // a popover also shows on top of an open dialog
  clearTimeout(Number(box.dataset.timer));
  box.dataset.timer = String(setTimeout(() => box.hidePopover(), bad ? 9000 : 3000));
}

class Failed extends Error {}

/** Asks for something. Problems show up as a message and stop what was going on. */
async function ask<T = void>(name: string, ...args: unknown[]): Promise<T> {
  const answer = await window.launcher.call(name, ...args);
  if (answer.ok) return answer.value as T;
  toast(answer.message, answer.help, true);
  throw new Failed(answer.message);
}

/** Does something that takes a moment: the slime works, and the rest waits. */
async function work(step: string, job: () => Promise<unknown>): Promise<boolean> {
  if (busy) return false;
  busy = step;
  draw();
  try { await job(); return true; }
  catch (error) { if (!(error instanceof Failed)) throw error; return false; }
  finally { busy = ""; await load(); }
}

async function load() {
  view = await ask<View>("view");
  draw();
}

// ---- the main screen

function draw() {
  if (!view) return;
  const { game, running, mods, outcome } = view, ready = !!game && !running && !busy;
  const slime = $<HTMLButtonElement>("slime");
  slime.dataset.mood = busy ? "busy" : game ? "ready" : "lost";
  slime.disabled = !!busy || running;
  $("slimeLabel").textContent = running ? "Playing" : game ? "Play modded" : "Find game";
  $("status").textContent = busy || (!game ? "Bopl Battle wasn't found" : running && outcome === "loaded" ? "Your mods are on" : "");
  $<HTMLButtonElement>("vanilla").disabled = !ready;
  for (const id of ["profile", "profileMenu", "pasteCode", "copyCode", "add"]) $<HTMLButtonElement>(id).disabled = !!busy;

  $("profile").replaceChildren(...view.profiles.map(p => el("option", { value: p.id, selected: p.id === view!.profile }, p.name)));
  $("notices").replaceChildren(...notices(view));
  $("list").replaceChildren(...mods.map(card));
  // Nobody is in the middle of something, so this is a good moment to restart with the new version.
  if (view.updates.state === "ready" && !running && !busy && !$<HTMLDialogElement>("dialog").open) void work("Updating the launcher", () => ask("updateLauncher"));
}

function notices({ updates, strangers, outcome, running, mods, platform, game }: View): Node[] {
  const list: Node[] = [];
  const note = (words: string, help: string, bad: boolean, ...actions: Node[]) => list.push(el("div", { className: `card notice${bad ? " bad" : ""}` }, el("div", { className: "words" }, el("strong", {}, words), help ? el("p", {}, help) : ""), ...actions));
  if (platform === "mac" && !game) note("New to this Mac?", "The launcher can set up Windows Steam and Bopl Battle.", false, button("Set up", openSetup, "main"));
  if (running && outcome === "not loaded") note("Your mods didn't load", "Close the game and press Play modded again. If it stays like this, look at the log.", true, button("Log", openLog));
  if (updates.launcher && updates.state === "getting") note(`Getting launcher ${updates.launcher}`, "You can play in the meantime.", false);
  else if (updates.launcher && updates.state === "ready") note(`Launcher ${updates.launcher} is ready`, running ? "It updates after you close the game." : "", false);
  else if (updates.launcher && !updates.state) note(`Launcher ${updates.launcher} is out`, "", false, button("Update", () => void work("Getting the update", () => ask("updateLauncher")), "main"));
  if (updates.mods.length > 0) {
    const names = updates.mods.map(u => `${mods.find(m => m.id === u.id)?.name ?? u.id} ${u.to}`);
    note(names.length === 1 ? `${names[0]} is out` : `${names.length} mod updates`, "Friends need the same version.", false, button("Update", () => void work("Updating", () => ask("updateMods")), "main"));
  }
  if (strangers.length > 0) {
    note(strangers.length === 1 ? `${strangers[0]} was added by hand` : `${strangers.length} mods were added by hand`, "Friend codes can't include them.", false, button("Look", openStrangers));
  }
  return list;
}

const picture = (mod: ModView | StoreMod) => (mod.icon ? el("img", { className: "disc", src: mod.icon, alt: "" }) : el("span", { className: "disc", "aria-hidden": "true" }, mod.name[0]!.toUpperCase()));

function card(mod: ModView): HTMLElement {
  return el("li", { className: `card${mod.on ? "" : " off"}` },
    picture(mod),
    el("div", { className: "words" }, el("strong", {}, mod.name), el("span", { className: "version" }, mod.version), mod.about && el("p", { title: mod.about }, mod.about)),
    button(mod.settings ? "Tune" : "Remove", () => (mod.settings ? void openTuning(mod.settings, mod.name, mod) : void removeMod(mod)), mod.settings ? "" : "danger"),
    el("input", { type: "checkbox", role: "switch", className: "switch", checked: mod.on, disabled: !!busy, "aria-label": `${mod.name} on`, onchange: (e: Event) => void quick("switchMod", mod.id, (e.target as HTMLInputElement).checked) }));
}

async function quick(name: string, ...args: unknown[]) {
  try { await ask(name, ...args); } catch (error) { if (!(error instanceof Failed)) throw error; }
  await load();
}

async function removeMod(mod: ModView) {
  await quick("removeMod", mod.id);
  toast(`${mod.name} removed`);
}

// ---- dialogs

function show(title: string, ...body: Child[]) {
  $("dialogTitle").textContent = title;
  $("dialogBody").replaceChildren(...body.filter((c): c is Node | string => c !== undefined && c !== false));
  const dialog = $<HTMLDialogElement>("dialog");
  if (!dialog.open) dialog.showModal();
  $("dialogBody").scrollTop = 0;
}
const close = () => $<HTMLDialogElement>("dialog").close();

/** The newest engine that shows Steam's window. The first one in Sikarugir's list is newer, but Steam stays black in it. */
const ENGINE = "WS12WineSikarugir10.0_8";

/** Walks through what a new Mac needs. It looks at what's already there, so closing it halfway is fine. */
function openSetup() {
  const list = el("ol", { className: "steps" }), dialog = $<HTMLDialogElement>("dialog");
  let last = "", working = false, asked = false;
  const steps: { on: SetupStep[]; title: string; body: (state: SetupState) => Child[] }[] = [
    { on: ["rosetta"], title: "Rosetta", body: () => [el("p", {}, "Apple's helper for older programs. Installing it means you agree to Apple's license for it."), go("Install")] },
    { on: ["creator"], title: "Sikarugir", body: () => [el("p", {}, "A free app by the Sikarugir team. It lets Windows programs run on a Mac."), go("Get it")] },
    { on: ["wrapper"], title: "An empty wrapper", body: ({ wrongEngine }) => [
      wrongEngine && el("p", { className: "wrong" }, "Your wrapper has an engine that keeps Steam black. Make another one with the engine below."),
      el("p", {}, "This is what Windows Steam goes into. In Sikarugir:"),
      el("ol", {}, el("li", {}, "Press ", el("b", {}, "Download Template"), " and wait."), el("li", {}, "Press ", el("b", {}, "Change"), " and click ", el("b", {}, ENGINE), " to download it. Then click it again."), el("li", {}, "Press ", el("b", {}, "Create"), ", name it Steam and save it. Come back here when it says it was created.")),
      go("Open Sikarugir")] },
    { on: ["steam", "signin"], title: "Windows Steam", body: ({ step, wine }) => (step === "steam" ? [el("p", {}, `The launcher downloads it from Steam and puts it into ${wine}.`), go("Install")] : [el("p", {}, "Sign in to Steam in the window that opened. The first start takes a few minutes."), go("Open Steam", "")]) },
    { on: ["game"], title: "Bopl Battle", body: ({ share }) => [el("p", {}, share ? `Steam is downloading it, ${Math.round(share * 100)}%.` : "Press Install in the Steam window. You need to own the game."), !share && go("Show it in Steam", "")] },
  ];
  const go = (words: string, className = "main") => button(words, () => void next(), className);
  const next = async () => {
    working = true;
    draw(last ? JSON.parse(last) as SetupState : undefined);
    try { await ask("setupNext"); } catch (error) { if (!(error instanceof Failed)) throw error; }
    working = false;
    last = "";
    await look();
  };
  const draw = (state?: SetupState) => {
    if (!state) return;
    const at = steps.findIndex(s => s.on.includes(state.step));
    list.replaceChildren(...steps.filter((_, i) => i > 0 || at === 0).map(s => {
      const i = steps.indexOf(s), now = i === at;
      return el("li", { className: i < at ? "done" : now ? "now" : "" }, el("strong", {}, s.title), ...(now ? (working ? [el("p", { id: "setupStep" }, "One moment")] : s.body(state)) : []));
    }));
  };
  const look = async () => {
    const state = await ask<SetupState | undefined>("setup");
    if (!state || working || !list.isConnected) return;
    if (state.step === "done") { close(); await load(); toast("Bopl Battle is ready", "Press Play modded."); return; }
    if (JSON.stringify(state) !== last) { last = JSON.stringify(state); draw(state); }
    // Right after signing in, Steam can show the game by itself.
    if (state.step === "game" && !asked) { asked = true; if (!state.share) await next(); }
  };
  show("Set up this Mac", list, el("p", { className: "soft" }, "You can close this and go on later."));
  const watch = async () => {
    while (list.isConnected && dialog.open) {
      if (!working) await look().catch(() => {});
      await new Promise(done => setTimeout(done, 2000));
    }
  };
  void watch();
}

async function openPaste() {
  const box = el("textarea", { placeholder: "BOPL1-", spellcheck: false, "aria-label": "Friend code", oninput: () => void read() });
  const result = el("div", { className: "words" });
  const use = button("Use this code", () => { const code = box.value; close(); void work("Getting your friend's mods", () => ask("useCode", code)).then(ok => ok && toast("Ready. Press Play modded.")); }, "main");
  use.disabled = true;
  const read = async () => {
    use.disabled = true;
    result.replaceChildren();
    if (!box.value.trim()) return;
    const answer = await window.launcher.call("previewCode", box.value) as Answer<{ name: string; mods: { name: string; version: string; source: string }[]; settings: number }>;
    if (!answer.ok) { result.replaceChildren(el("strong", {}, answer.message), el("p", { className: "soft" }, answer.help)); return; }
    const { name, mods, settings } = answer.value;
    result.replaceChildren(el("strong", {}, name), el("p", {}, mods.map(m => `${m.name} ${m.version}`).join(", ") || "No mods"), el("p", { className: "soft" }, settings === 0 ? "Standard settings" : settings === 1 ? "1 changed setting" : `${settings} changed settings`));
    use.disabled = false;
  };
  show("Paste friend code", box, result, el("p", { className: "soft" }, "Mods can run anything on your computer. Only use codes from people you know."), el("div", { className: "actions" }, use));
  const pasted = await ask<string>("pasted");
  if (pasted.includes("BOPL")) { box.value = pasted; await read(); }
  (use.disabled ? box : use).focus();
}

function openAdd() {
  const results = el("ul", { className: "results" });
  const field = el("input", { type: "search", placeholder: "Search Thunderstore", "aria-label": "Search Thunderstore", oninput: () => { clearTimeout(timer); timer = window.setTimeout(() => void search(), 200); } });
  let timer = 0;
  const search = async () => {
    const words = field.value;
    const answer = await window.launcher.call("search", words) as Answer<StoreMod[]>;
    if (words !== field.value) return;
    if (!answer.ok) { results.replaceChildren(el("li", {}, el("strong", {}, answer.message), el("p", {}, answer.help))); return; }
    const found = answer.value.slice(0, 40);
    results.replaceChildren(...(found.length === 0 ? [el("li", { className: "soft" }, "No mods with that name")] : found.map(mod => {
      const have = view!.mods.some(m => m.id === mod.id);
      const add = button(have ? "Added" : "Add", () => { close(); void work(`Adding ${mod.name}`, () => ask("addFromStore", mod.id, mod.version)).then(ok => ok && toast(`${mod.name} added`)); });
      add.disabled = have;
      return el("li", { className: "row" }, picture(mod), el("div", { className: "words" }, el("strong", {}, mod.name), el("p", { title: mod.about }, mod.about)), button("Page", () => void quick("openStorePage", mod.page), "plain"), add);
    })));
  };
  results.replaceChildren(el("li", { className: "soft" }, "Loading"));
  show("Add a mod", el("div", { className: "row" }, field, button("From a zip", () => void addZip())), results);
  field.focus();
  void search();
}

async function addZip(file?: string) {
  let name: string | undefined;
  const ok = await work("Adding the mod", async () => { name = await ask<string | undefined>("addZip", file); });
  if (!ok || !name) return;
  close();
  toast(`${name.replaceAll("_", " ")} added`, "Friends need the same zip file to use your code.");
}

function openStrangers() {
  show("Added by hand", el("p", { className: "soft" }, "These are in the game folder, but the launcher didn't put them there. Removing one keeps a backup."),
    ...view!.strangers.map(name => el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, name)), button("Remove", () => void quick("removeStranger", name).then(() => (view!.strangers.length > 0 ? openStrangers() : close())), "danger"))));
}

const readable = (key: string) => { const words = key.replace(/([a-z])([A-Z])/g, "$1 $2").replaceAll("_", " ").toLowerCase(); return words[0]!.toUpperCase() + words.slice(1); };

/** Settings files can't have an apostrophe in a name. */
const titled = (name: string) => name.replace("Hawkeyes", "Hawkeye's");

/** The code carries the mods, their versions and every changed setting. */
const copyCode = () => void ask("copyCode").then(() => toast("Friend code copied", "It has your mods and settings. Paste it in a chat.")).catch(() => {});

async function openTuning(file: string, title: string, mod?: ModView) {
  const settings = await ask<(Setting & { personal: boolean })[]>("settings", file);
  const change = async (s: Setting, value: string) => {
    try { s.value = await ask<string>("changeSetting", file, s.section, s.key, value); } catch (error) { if (!(error instanceof Failed)) throw error; }
    return s.value;
  };
  const toggle = (s: Setting) => el("input", { type: "checkbox", role: "switch", className: "switch", checked: s.value === "true", "aria-label": s.key, onchange: async (e: Event) => { const box = e.target as HTMLInputElement; box.checked = (await change(s, String(box.checked))) === "true"; mark(box, s); } });
  const mark = (inner: HTMLElement, s: Setting) => inner.closest(".setting")?.classList.toggle("changed", s.standard !== undefined && s.value !== s.standard);
  const field = (s: Setting): HTMLElement => {
    if (s.type === "Boolean") return toggle(s);
    if (s.choices) return el("select", { "aria-label": s.key, onchange: async (e: Event) => { const box = e.target as HTMLSelectElement; box.value = await change(s, box.value); mark(box, s); } }, ...s.choices.map(c => el("option", { value: c, selected: c === s.value }, c)));
    const number = s.min !== undefined || /Single|Double|Int/.test(s.type ?? "");
    return el("input", { type: number ? "number" : "text", step: "any", min: s.min, max: s.max, value: s.value, "aria-label": s.key, onchange: async (e: Event) => { const box = e.target as HTMLInputElement; box.value = await change(s, box.value); mark(box, s); } });
  };
  const line = (s: Setting) => el("div", { className: `setting${s.standard !== undefined && s.value !== s.standard ? " changed" : ""}` }, el("b", {}, /\s/.test(s.key) ? s.key : readable(s.key)), field(s), s.about && el("p", {}, s.about));
  const sections = [...new Set(settings.map(s => s.section))], abilities = settings.filter(s => s.section === "Abilities");
  const iconOf = (name: string) => `icons/${({ "Hawkeyes Bow": "bow_explosive" } as Record<string, string>)[name] ?? name.toLowerCase().replaceAll(" ", "_")}.svg`;
  show(title,
    settings.length === 0 && el("p", { className: "soft" }, "Nothing to tune yet. Some mods only show their settings after you've played once."),
    abilities.length > 0 && el("div", { className: "abilities" }, ...abilities.map(s => el("label", { className: "row" }, el("img", { src: iconOf(s.key), alt: "", onerror: (e: Event) => (e.target as HTMLElement).remove() }), el("span", { className: "words" }, el("strong", {}, titled(s.key))), toggle(s)))),
    ...sections.filter(name => name !== "Abilities" && !(name === "Mac" && view!.platform === "windows")).map(name => el("details", {}, el("summary", {}, titled(name)), ...settings.filter(s => s.section === name).map(line))),
    settings.length > 0 && el("p", { className: "soft" }, "Friends need the same settings. A friend code has all of them, so send a new one after changing something."),
    el("div", { className: "actions" },
      settings.length > 0 && button("Copy friend code", copyCode, "main"),
      settings.length > 0 && button("Use standard settings", () => void ask("resetSettings", file).then(() => { toast("Standard settings are back"); return openTuning(file, title, mod); }).catch(() => {})),
      mod && button("Remove mod", () => { close(); void removeMod(mod); }, "danger")));
}

function openProfile() {
  const { profiles, profile } = view!, name = el("input", { type: "text", maxLength: 40, value: profiles.find(p => p.id === profile)!.name, "aria-label": "Profile name" });
  const done = (call: string, ...args: unknown[]) => () => { close(); void quick(call, ...args); };
  show("Profile",
    el("form", { className: "row", onsubmit: (e: Event) => { e.preventDefault(); done("renameProfile", name.value)(); } }, name, el("button", { type: "submit" }, "Rename")),
    el("p", { className: "soft" }, "A profile is a set of mods with their settings."),
    el("div", { className: "actions" }, button("Make a copy", done("newProfile", name.value)), profiles.length > 1 && button("Delete", done("deleteProfile"), "danger")));
}

async function openLog() {
  const box = el("div", { className: "log", tabIndex: 0, role: "log" });
  const fill = async () => {
    const text = await ask<string>("log"), atEnd = box.scrollTop + box.clientHeight > box.scrollHeight - 40;
    box.replaceChildren(...(text.trim() ? text.trimEnd().split(/\r?\n/).map(line => {
      const kind = /^\[(Fatal|Error)/.test(line) ? "error" : /^\[Warning/.test(line) ? "warn" : /(BoplAbilities|GameImprovements|AbilityWorkshop) .* loaded|startup complete/.test(line) ? "good" : "";
      return el("div", { className: kind }, line || " ");
    }) : ["Nothing here yet. The log appears after you press Play modded."]));
    if (atEnd) box.scrollTop = box.scrollHeight;
  };
  show("Log", box, el("div", { className: "actions" },
    button("Copy report", () => void ask("copyReport").then(() => toast("Report copied", "Short enough for a chat: versions, mods and errors, without your name.")).catch(() => {}), "main"),
    button("Copy the whole log", () => void ask("copyLog").then(() => toast("Log copied")).catch(() => {}))));
  try {
    await fill();
    box.scrollTop = box.scrollHeight;
    const timer = setInterval(() => (box.isConnected && $<HTMLDialogElement>("dialog").open ? void fill().catch(() => clearInterval(timer)) : clearInterval(timer)), 1500);
  } catch { close(); }
}

function openNews(version = NEWS[0]!.version) {
  const news = NEWS.find(n => n.version === version);
  if (!news) return false;
  show(`New in ${news.version}`, el("ul", { className: "news" }, ...news.items.map(([title, more]) => el("li", {}, el("strong", {}, title), el("p", {}, more)))),
    el("div", { className: "actions" }, button("Got it", close, "main")));
  return true;
}

// ---- controllers

/** "DualSense Wireless Controller (STANDARD GAMEPAD Vendor: 054c Product: 0ce6)" is a DualSense. */
function padName(id: string): string {
  if (/dualsense|0ce6|0df2/i.test(id)) return "DualSense";
  if (/dualshock|054c|^wireless controller/i.test(id)) return "DualShock";
  if (/xbox|xinput|045e/i.test(id)) return "Xbox";
  if (/pro controller|057e/i.test(id)) return "Switch Pro";
  return id.replace(/\s*\(.*$/, "").slice(0, 22) || "Controller";
}

let padsShown = "";
/** Browsers only tell about a controller after a button was pressed on it, so that's also how you find out which is which. */
function lookAtPads() {
  if (document.hidden || view?.running) return;
  const pads = navigator.getGamepads().filter((p): p is Gamepad => !!p?.connected);
  const now = pads.map(p => padName(p.id)).join("|");
  if (now !== padsShown) {
    padsShown = now;
    $("pads").replaceChildren(...pads.map((p, i) => el("li", { title: `Controller ${i + 1}: ${padName(p.id)}` }, $<HTMLTemplateElement>("padIcon").content.cloneNode(true), pads.length > 2 ? String(i + 1) : padName(p.id))));
  }
  pads.forEach((p, i) => $("pads").children[i]?.classList.toggle("pressed", p.buttons.some(b => b.pressed) || p.axes.slice(0, 4).some(a => Math.abs(a) > 0.6)));
}

function openSettings() {
  const { game, wine, platform, version, configs, mods, loaderInstalled } = view!;
  const others = configs.filter(c => !mods.some(m => m.settings === c));
  const change = (call: string) => void work("Looking for the game", () => ask(call)).then(() => openSettings());
  show("Settings",
    el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, "Game folder"), el("p", {}, game ?? "Not found")), game && button("Open", () => void quick("openGameFolder")), button("Change", () => change("pickGame"))),
    platform === "mac" && el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, "Wine wrapper"), el("p", {}, wine ?? "Not found"))),
    ...others.map(file => el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, file.replace(/\.cfg$/, "")), el("p", {}, "Mod settings")), button("Tune", () => void openTuning(file, file.replace(/\.cfg$/, ""))))),
    loaderInstalled && el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, "Remove mods from the game"), el("p", {}, "Puts the game back to how Steam installed it. Your mods stay in the launcher.")), button("Remove", () => void work("Removing", () => ask("removeMods")).then(ok => { if (ok) { close(); toast("Mods removed from the game"); } }), "danger")),
    el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, "Controllers"), el("p", {}, "Press a button on one, and it shows up at the bottom of the window."))),
    el("div", { className: "row" }, el("div", { className: "words" }, el("strong", {}, "What's new"), el("p", {}, `The last update was ${NEWS[0]!.version}`)), button("Look", () => openNews())),
    el("p", { className: "soft" }, `BoplLauncher ${version}. A fan project, not made by the makers of Bopl Battle or by Marvel.`));
}

// ---- wiring

$("slime").onclick = () => void (view?.game ? work("Getting ready", () => ask("play", true)) : work("Looking for the game", async () => { if (!(await ask<boolean>("findGame"))) await ask("pickGame"); }));
$("vanilla").onclick = () => void work("Getting ready", () => ask("play", false));
$("copyCode").onclick = copyCode;
$("pasteCode").onclick = () => void openPaste().catch(() => {});
$("add").onclick = openAdd;
$("openLog").onclick = () => void openLog();
$("openSettings").onclick = openSettings;
$("profileMenu").onclick = openProfile;
$("closeDialog").onclick = close;
$("profile").onchange = e => void quick("selectProfile", (e.target as HTMLSelectElement).value);
$("dialog").addEventListener("close", draw);
$("dialog").addEventListener("click", e => { if (e.target === e.currentTarget) close(); });
window.launcher.onChanged(() => { if (!busy) void load(); });
window.launcher.onStep((step, share) => {
  const line = document.getElementById("setupStep");
  if (line) line.textContent = share ? `${step} ${Math.round(share * 100)}%` : step;
});
window.launcher.onStep((step, share) => { if (busy) { busy = share ? `${step} ${Math.round(share * 100)}%` : step; $("status").textContent = busy; } });

document.addEventListener("dragover", e => e.preventDefault());
document.addEventListener("drop", e => {
  e.preventDefault();
  const file = e.dataTransfer?.files[0];
  if (file) void addZip(window.launcher.pathOf(file));
});

// The slime watches the pointer.
document.addEventListener("pointermove", ({ clientX, clientY }) => {
  const box = $("slime").getBoundingClientRect(), x = clientX - (box.left + box.width / 2), y = clientY - (box.top + box.height * 0.35), far = Math.hypot(x, y) || 1, reach = Math.min(1, far / 140) * 17;
  $("slime").style.setProperty("--look-x", `${(x / far) * reach}px`);
  $("slime").style.setProperty("--look-y", `${(y / far) * reach}px`);
});

setInterval(lookAtPads, 60);
void load().then(() => { if (view?.updated && (view.running || !openNews(view.version))) toast(`Updated to ${view.version}`); });
