# Windows test, for a friend

Takes about 10 minutes. You need your own Steam copy of Bopl Battle.

## Install

1. Close the game.
2. In Steam, right-click **Bopl Battle** > **Manage** > **Browse local files**. A folder opens. Keep it open.
3. Download **BepInEx_win_x64_5.4.23.6.zip** from <https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6>.
4. Unzip it **into that folder**, so `winhttp.dll` sits next to `BoplBattle.exe`.
5. Start the game once from Steam, then close it.
6. Put `BoplAbilities.dll` in `BepInEx\plugins`.
7. To get the test arena, start and close the game once more. Open `BepInEx\config\boplabilities.cfg` in Notepad, change `Enabled = false` to `Enabled = true`, and save.

## Check

- [ ] The game opens from Steam like normal
- [ ] `BepInEx\LogOutput.log` has a line that says `BoplAbilities 0.3.0 loaded`
- [ ] Keyboard, mouse and controller all work
- [ ] Six new icons are at the end of the ability picker: Repulsor, Shield, Batons, Hawkeye's Bow, Mjolnir, Hulk Smash
- [ ] In a local match, each of them works
- [ ] Public matchmaking says modded games can't join, and inviting a friend still opens a lobby

Send back `BepInEx\LogOutput.log` and anything that looked wrong.

## Remove it

Delete `winhttp.dll` from the game folder. The game is back to normal.
