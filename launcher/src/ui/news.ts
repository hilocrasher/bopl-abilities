/** What an update brings, in the words of somebody who plays. Newest first. */
export const NEWS: { version: string; items: [title: string, more: string][] }[] = [
  { version: "0.11.2", items: [
    ["Keyboard on a Mac", "It works with any of the mods on. Before, it needed BoplAbilities."],
  ] },
  { version: "0.11.1", items: [
    ["Friends page fixed", "It connects again while BoplAbilities is on."],
    ["Switch sets between rounds", "When you're out or lost, press 1 to 4, or L1 and R1 on a controller."],
  ] },
  { version: "0.11.0", items: [
    ["Settings in the game", "Press the gear in the menus. In a match, open the exit menu first."],
    ["Better aiming on or off", "Everyone picks for themselves, even in the same match."],
    ["Controllers you can feel", "Vibration, stiffer triggers and a light in your color. Best on a DualSense."],
    ["Saved ability sets", "Four of them, next to your abilities. Hold one to save, press it to use it."],
    ["Two on one computer, online", "A friend next to you can join your online match."],
    ["Stats, cooldowns and maps", "See who leads, count the seconds, and skip maps you don't like."],
    ["A faster workshop", "Sort and compare parts, and do all of it with a controller."],
  ] },
];
