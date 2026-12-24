# Windows test, for a friend

Takes about 10 minutes. You need your own Steam copy of Bopl Battle, with Steam open and signed in.

## Install

1. Open **BoplLauncher-Setup.exe**. Windows warns you once: press **More info**, then **Run anyway**.
2. If you got a friend code, press **Paste friend code**.
3. Press the slime.

## Check the launcher

- [ ] It found the game by itself (the slime says "Play modded", not "Find game")
- [ ] Pressing the slime opens the game, and the launcher then says "Your mods are on"
- [ ] **Play vanilla** opens the game without the new abilities
- [ ] Starting the game from Steam itself also opens it without the new abilities
- [ ] Pressing the slime again brings them back
- [ ] The word Wine shows up nowhere
- [ ] **Copy friend code** gives a code that starts with `BOPL1-`, and it works on the Mac
- [ ] Pressing the slime while the game is open doesn't break anything

## Check the game

- [ ] Keyboard, mouse and controller all work
- [ ] The new icons are at the end of the ability picker
- [ ] In a local match, each of them works
- [ ] Infinity Stones appear during a round. With all six, holding **E** snaps (**Select** or **Back** on a controller)
- [ ] Escape still opens the pause menu
- [ ] Public matchmaking says modded games can't join, and inviting a friend still opens a lobby

Press **Log**, then **Copy**, and send it back with anything that looked wrong.

## Remove it

In the launcher, press **Settings**, then **Remove** next to **Remove mods from the game**. The game is back to how Steam installed it.

## Without the launcher

Unzip **BepInEx_win_x64_5.4.23.6.zip** from <https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6> into the game folder, so `winhttp.dll` sits next to `BoplBattle.exe`. Put `BoplAbilities.dll` in `BepInEx\plugins`. To undo it, delete `winhttp.dll`.
