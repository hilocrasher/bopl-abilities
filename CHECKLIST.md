# Test checklist

One line per cell of the interaction table. **Auto** is my scripted test in the real game. **You** is yours: tell me what you see and I'll fill it in.

## How to test

1. Start the game with **Play modded** in the launcher, pick **Local**, choose your abilities, and start on your own. A dummy opponent joins you.
2. Press **T** for the test arena panel.
3. Click an object, then click in the level to place it. Right-click stops placing.

The arena only works in local matches. Replays and achievements are off while it's on.

## Repulsor

| Meets | What should happen | How to try it | Auto | You |
|---|---|---|---|---|
| Smoke | The blast lights smoke it passes through, and the explosion lights smoke near it | Place **Smoke** between you and the dummy, fire through it | Pass | |
| Blink Gun | Can't be hit, it's instant. If you're blinked while aiming, you come back still aiming, like with the game's guns | Dummy: **Blink gun**. Hold your button, click **Use it at me** | Pass | |
| Black hole | Gets pushed away by the blast. It doesn't grow from it | Place **Black hole**, shoot it | Pass | |
| White hole | Pushes the end of the blast away | Place **White hole** near where the blast ends, fire past it | Pass | |
| Gust | No effect on the blast | Dummy: **Gust**. Fire while it pushes you | Partly: I got pushed off and came back fine, but the test didn't fire during the push | |
| Rock | Shoves it, no kill | Dummy: **Rock**, click **Hold it**, shoot it | Pass | |
| Time Stop | The explosion hangs in the air until time resumes | Give yourself **Time stop** and **Repulsor**. Stop time, then fire at the dummy | Pass | |
| Growth / Shrink | Your size scales the range, explosion and shove | Dummy: **Growth ray** or **Shrink ray**, click **Use it at me**, then fire | Pass | |
| Magnet Gun | Nothing to grab. If you're grabbed while aiming, you're normal again after | Dummy: **Magnet gun**, click **Hold it** while you aim | Pass | |
| Duplicator | Nothing to copy | Nothing to test | - | |
| Grenade / Mine / Missile | Sets them off | Place each one, shoot it. Give the mine 3 seconds first | Pass | |
| Tesla coil | Shoves what the coil stands on | Place two **Tesla coil**s on a small platform, shoot the platform | Pass | |
| Water | Bounces off | Jump over open water, fire down at an angle | Pass | |

Also check:

| What | Auto | You |
|---|---|---|
| Hold to aim, let go to fire | Pass | |
| A quick tap still fires | Pass | |
| The explosion kills enemies | Pass | |
| Recoil pushes you back | Pass | |
| 3 second cooldown (turn off **No cooldowns** first) | Pass | |
| Teammates and you can die to it, like a grenade | Pass | |
| Dying while aiming | Pass | |
| Revival brings you back normally | Pass | |
| The platform vanishing while you aim | Pass | |
| The round ending while you aim | Pass | |
| Same inputs give exactly the same match (sync) | Pass on one Mac. Online not tested | |
| Looks right: glove, beam, explosion, icon | Checked in screenshots | |
| Sounds right | Not checked, tests are muted | |
| Feels fun: range, size, recoil | Only you can tell | |

## Shield

| Meets | What should happen | How to try it | Auto | You |
|---|---|---|---|---|
| Smoke | Pass through it. Burning smoke can't kill me | Dummy: **Smoke**. Launch through the cloud, or place a **Grenade** in it first | Pass | |
| Blink Gun | I get teleported and turn back | Dummy: **Blink gun**. Hold your button, click **Use it at me** | Pass | |
| Black hole | Bends my path, kills me on contact | Place **Black hole**, launch past it, then into it | Pass | |
| White hole | Deflects me | Place **White hole**, launch past it | Pass | |
| Gust | Deflects me, then I still return | Dummy: **Gust**, next to you. Launch as it goes off | Pass | |
| Rock | Both bounce, nobody dies | Dummy: **Rock**, click **Hold it**, launch into it | Pass | |
| Time Stop | Freezes me mid-flight, continues after | Give yourself **Time stop**. Stop time, then launch | Pass | |
| Growth / Shrink | Shield scales with me | Dummy: **Growth ray** or **Shrink ray**, click **Use it at me**, then launch | Pass | |
| Magnet Gun | Can grab and fire me. I stay deadly and don't return | Dummy: **Magnet gun**, click **Hold it** while you aim, then let go | Pass | |
| Duplicator | Nothing to copy | Nothing to test | - | |
| Grenade / Mine / Missile | I set them off and survive | Place each one, launch into it | Pass | |
| Tesla coil | I pass through the line safely | Place two **Tesla coil**s, launch between them | Pass | |
| Water | I skip off once, the second touch kills me | Jump over open water, launch down at an angle | Pass | |

Also check:

| What | Auto | You |
|---|---|---|
| Hold to aim, let go to launch. It launches by itself after 1.5 seconds | Pass | |
| Up to 2 bounces, then it flies back through terrain | Pass | |
| Touching an enemy kills them, and I fly on | Pass | |
| The platform moved: I return to its new place | Pass | |
| The platform is gone: I turn back where the flight ends | Pass | |
| Something is in the way when I land: I stand on it instead of being squished | Pass | |
| Two Shields bounce off each other | Pass | |
| Repulsor blasts reflect off the Shield | Pass | |
| Arrows can't kill me | Pass | |
| Same inputs give exactly the same match (sync) | Pass on one Mac. Online not tested | |
| Looks right: shield, trail, aim arrow, icon | Checked in screenshots | |
| Sounds right | Not checked, tests are muted | |
| Feels fun: speed, bounces, flight time | Only you can tell | |

## Batons

| Meets | What should happen | How to try it | Auto | You |
|---|---|---|---|---|
| Smoke | Swing lights it | Dummy: **Smoke**. Dash at the cloud | Pass | |
| Blink Gun | I get teleported, the dash and swing end | Dummy: **Blink gun**, click **Use it at me**, dash as it fires | Pass | |
| Black hole | Kills me on contact | Place **Black hole**, dash into it | Pass | |
| White hole | Pushes me | Place **White hole**, dash past it | Pass, a small push | |
| Gust | Knocks me off course | Dummy: **Gust**, next to you. Dash as it goes off | Pass | |
| Rock | Knocks it away, no kill | Dummy: **Rock**, click **Hold it**, dash at it | Pass | |
| Time Stop | I can dash if I'm the one moving | Give yourself **Time stop** and **Batons** | Pass | |
| Growth / Shrink | Scales with me | Dummy: **Growth ray** or **Shrink ray**, click **Use it at me**, then dash | Pass | |
| Magnet Gun | A grab ends the dash | Dummy: **Magnet gun**, click **Hold it**, dash | Pass | |
| Duplicator | Nothing to copy | Nothing to test | - | |
| Grenade / Mine / Missile | The swing sets them off. The explosion can kill me | Place each one, dash at it | Pass | |
| Tesla coil | The line kills me | Place two **Tesla coil**s, dash between them | Pass | |
| Water | Kills me | Dash into the water | Pass | |

Also check:

| What | Auto | You |
|---|---|---|
| Kills enemies in front, from right next to me to about 10 away | Pass | |
| Enemies behind me and past the dash are safe | Pass | |
| Hitting a Shield knocks it away, no kill | Pass | |
| Dash along the ground, up, down and into the floor | Pass | |
| 3 second cooldown | Pass | |
| Nothing deadly stays behind when the dash ends early | Pass | |
| Looks right: batons, swing, icon | Checked in screenshots | |
| Sounds right | Not checked, tests are muted | |
| Feels fun: speed, reach, timing | Only you can tell | |

## Hawkeye's Bow

| Meets | What should happen | How to try it | Auto | You |
|---|---|---|---|---|
| Smoke | Explosive and Fire light it. Gravity pulls it in | Dummy: **Smoke**. Shoot each arrow at the cloud | Pass | |
| Blink Gun | The arrow vanishes, then carries on. A stuck Gravity arrow comes back with its time left | Dummy: **Blink gun**, shoot past it as it fires | Pass | |
| Black hole | Bends arrows and eats them | Place **Black hole**, shoot past it | Pass | |
| White hole | Deflects arrows | Place **White hole**, shoot past it | Pass | |
| Gust | Deflects arrows | Dummy: **Gust**. Shoot at it as it goes off | Pass | |
| Rock | The arrow sticks, the tip still works, Rock lives | Dummy: **Rock**, click **Hold it**, shoot it | Pass | |
| Time Stop | The arrow freezes and launches after | Give yourself **Time stop** and the bow | Pass | |
| Growth / Shrink | Arrow, explosion and pull all scale | Dummy: **Growth ray** or **Shrink ray**, click **Use it at me**, then shoot | Pass | |
| Magnet Gun | Can grab an arrow | Dummy: **Magnet gun**, click **Hold it**, shoot past it | Pass | |
| Duplicator | Copies keep the same tip | Dummy: **Duplicator**. Shoot between you | Pass, 5 arrows from 1 | |
| Grenade / Mine / Missile | Any arrow sets them off | Place each one, shoot it | Pass, all 9 pairs | |
| Tesla coil | Arrows pass through | Place two **Tesla coil**s, shoot between them | Pass | |
| Water | The arrow is lost | Shoot the water | Pass | |

Also check:

| What | Auto | You |
|---|---|---|
| Order is Explosive, Fire, Gravity, and the icon and tip show the next one | Pass | |
| Fire doesn't light its own trail, the next Fire arrow does | Pass | |
| One explosion burns the whole trail | Pass | |
| Gravity pulls slimes, loose things, arrows and Shields for 2.5 seconds, never kills or eats | Pass | |
| A black hole eats a stuck Gravity arrow | Pass | |
| Its platform is blinked away: it waits and comes back with it | Pass | |
| 2.5 second cooldown | Pass | |
| Killed while drawing the bow: I come back as a normal slime | Pass | |
| Same match on every tick with the same inputs | Pass, 6,000 of 6,000, one Mac | |
| An Explosive arrow at your own feet kills you, like a grenade | Works that way on purpose | |
| Looks right: tips, trail, pull rings, icons | Checked in screenshots | |
| Sounds right | Not checked, tests are muted | |
| Feels fun | Only you can tell | |

## Mjolnir

| Meets | What should happen | How to try it | Auto | You |
|---|---|---|---|---|
| Smoke | The whole bolt lights it. Burning smoke kills me | Dummy: **Smoke**. Fire at the cloud, then stand in one | Pass | |
| Blink Gun | I get teleported, the charge is cancelled | Dummy: **Blink gun**, click **Use it at me** while you charge | Pass | |
| Black hole | Bends the bolt towards it. Kills me on contact | Place **Black hole**, fire past it | Pass | |
| White hole | Bends the bolt away | Place **White hole**, fire past it | Pass | |
| Gust | Pushes me, no effect on the bolt | Dummy: **Gust**, next to you | Pass | |
| Rock | The bolt pushes it, no kill | Dummy: **Rock**, click **Hold it**, fire at it | Pass | |
| Time Stop | Frozen: my hammer waits, the bolt is harmless. If I stopped time, it works | Dummy: **Time stop**, then give it to yourself | Pass | |
| Growth / Shrink | Hammer and bolt scale with me | Dummy: **Growth ray** or **Shrink ray**, click **Use it at me**, then fire | Pass, reach 14 to 40 | |
| Magnet Gun | A grab cancels the charge | Dummy: **Magnet gun**, click **Hold it**, charge | Pass | |
| Duplicator | Nothing to copy | Nothing to test | - | |
| Grenade / Mine / Missile | The bolt sets them off. Explosions kill me | Place each one, fire at it | Pass | |
| Tesla coil | The bolt links lone coils for a moment. A coil line kills me | Place one **Tesla coil** and have the dummy place another, fire past one | Pass | |
| Water | The bolt spreads along the water and kills for a moment. Water kills me | Fire at the water | Pass | |

Also check:

| What | Auto | You |
|---|---|---|
| Lightning strikes after 0.7 seconds, letting go earlier cancels | Pass | |
| It fires by itself after 3 seconds | Pass | |
| A platform overhead blocks the strike, it fizzles | Pass | |
| The sky strike kills enemies touching me, not ones further away | Pass | |
| The bolt ends within 25 degrees of my aim, different every time | Pass, 12 bolts from -18 to +20 degrees | |
| The bolt bounces off a Shield, and can then hit me | Pass | |
| A Shield hitting me while I charge kills me | Pass | |
| An arrow kills me while I'm the hammer, and I come back normal | Pass | |
| 6 second cooldown | Pass | |
| Same match on every tick with the same inputs | Pass, 7,500 of 7,500, one Mac | |
| Looks right: hammer, strike, bolt, water, coils | Checked in screenshots | |
| Sounds right | Not checked, tests are muted | |
| Feels fun | Only you can tell | |

## Hulk Smash

| Meets | What should happen | How to try it | Auto | You |
|---|---|---|---|---|
| Smoke | Burning smoke kills me | Place **Smoke**, light it with an explosion while you stand in it | Pass | |
| Blink Gun | Teleported, still the Hulk | Dummy: **Blink gun**, click **Use it at me** | Pass | |
| Black hole | Kills me | Place **Black hole** next to you | Pass | |
| White hole | Pushes me a little | Place **White hole** next to you | Pass | |
| Gust | Pushes me at about half strength | Dummy: **Gust**, not too close or you smash it | Pass, 4.2 against 8.2 for a slime | |
| Rock | Both bounce, nobody dies | Dummy: **Rock**, click **Hold it**, walk into it | Pass | |
| Time Stop | My timer pauses while I'm frozen | Dummy: **Time stop**, transform just before it goes off | Pass | |
| Growth / Shrink | Stacks up to 1.7 times. Shrinking cuts the time left | Dummy: **Growth ray** or **Shrink ray**, click **Use it at me** | Pass | |
| Magnet Gun | Can't be grabbed, just slowed | Dummy: **Magnet gun**, click **Hold it**, walk away and into it | Pass | |
| Duplicator | Nothing to copy | Nothing to test | - | |
| Grenade / Mine / Missile | Explosions kill me | Place each one, walk into it | Pass | |
| Tesla coil | The line kills me | Place two **Tesla coils**, walk through the line | Pass | |
| Water | Kills me | Walk off the platform | Pass | |

Also check:

| What | Auto | You |
|---|---|---|
| Touching an enemy smashes them: walking into them, them sliding into me, them landing on me | Pass | |
| Slow walk and a low jump | Pass, 7.7 against 12 for a slime, jump 3.9 high | |
| Lasts 5 seconds, then I'm a slime in the same spot | Pass | |
| Pounding pushes enemies away and the platform down, not me | Pass | |
| Pressing the button in the air dives and pounds on landing | Pass | |
| No other abilities while Hulk | Pass | |
| An arrow kills me, no extra life | Pass | |
| Repulsor, Batons, Bow and Mjolnir all kill the Hulk | Pass | |
| Shield and Hulk both bounce | Pass | |
| A giant slime gets smashed instead of eating me | Pass | |
| Two Hulks smash each other | Pass | |
| 10 second cooldown | Pass | |
| Same match on every tick with the same inputs, all abilities | Pass, 14,716 of 14,716, one Mac | |
| Looks right: walking, pounding, jumping, squash, turning back | Checked in screenshots | |
| Sounds right | Not checked, tests are muted | |
| Feels fun | Only you can tell | |

## Extras: Web Shot, Sling Ring and the Infinity Stones

Each of these is easy to drop: switch it off in the launcher under **Tune**, or set it to `false` in the settings file.

**Web Shot** (cooldown 3s)

| What should happen | Auto | You |
|---|---|---|
| A level shot reaches an enemy 12 away on the same platform. Aimed a bit up it reaches 20 | Pass | |
| An enemy it hits can't move, jump or use anything for 1.6 s. Nobody dies from the web itself | Pass | |
| Jumping again and again gets them out in half the time | Pass | |
| It works on enemies in the middle of an ability, and everybody is normal afterwards. It slides off Rock and Shield, the Hulk tears it, and moves that the Magnet Gun can't grab either (like Dash and Gust) aren't stopped | Pass, every ability in the game | |
| On a platform it leaves a sticky web for 6 s. Others run at a quarter of the speed and jump half as hard. I don't | Pass | |
| The web moves along with its platform and goes away with it. An explosion burns it | Pass | |
| It slows grenades, mines, boulders and coils. Black holes eat it, Gust and the Duplicator work on it | Pass | |
| Into the sky or the water it's lost | Pass | |

**Infinity Stones and the Snap** (hold E or Select for 0.8 s)

| What should happen | Auto | You |
|---|---|---|
| Stones appear near platforms, never inside one, at most three at once. All six kinds turn up | Pass, 14 stones | |
| Walking into one takes it, also as Rock, Shield, hammer or Hulk. Everybody has their own set | Pass | |
| Dying drops all of them nearby. Revival brings me back without them. A new round starts empty | Pass | |
| A stone moves along with its platform, and goes away after 12 s or under water | Pass | |
| Each stone does what it says | Pass | |
| Five stones aren't enough. With six, half of everything vanishes, a different half every time | Pass, 6 snaps | |
| I and the platform I stand on always stay. Everything comes back | Pass | |
| Letting go early, dying, being frozen or going into an ability cancels it | Pass | |
| No Snap after the round is won | Pass | |
| Looks right: gems, bar at the bottom, glove, dust | Checked in screenshots | |
| E on a real keyboard, Select on a real controller | E works with real key presses on the Mac. Select not tried | |

**Sling Ring** (cooldown 7s, open for 5s)

| What should happen | Auto | You |
|---|---|---|
| Walking or jumping into one portal brings me out of the other at the same speed, once | Pass | |
| Enemies, grenades, mines, missiles, arrows and boulders go through too. Black holes don't | Pass | |
| It works while I'm a Rock, Shield, hammer or Hulk | Pass | |
| Beams, blasts and bolts don't go through | From the code, not tried | |
| Opening a new pair closes the old one. No room for two: nothing opens | Pass | |
| They wait during Time Stop | Pass | |

## The twelve of our own

Switch any of them off under **Tune**, like the others.

| What should happen | Auto | You |
|---|---|---|
| **Swap Shot**: trades places and speed with an enemy, a boulder or a grenade. It bounces off a platform once, the second one makes it fizzle | Pass | |
| **Rewind**: puts me back where I was, also out of a fall, and shoves enemies away where I left. What I used in between is ready again. Held, a clock shows where I would go | Pass | |
| **Decoy**: a copy hops off while I'm invisible. Touching or shooting it sets it off, and so does pressing the button again | Pass | |
| **Sentry**: unfolds on a platform and shoots at enemies it sees. It aims ahead of someone running. A blast breaks it, a second one replaces the first | Pass | |
| **Ant Swarm**: finds an enemy, an arrow takes one ant, a blast all of them, and they leave me alone | Pass | |
| **Force Dome**: shots fly back, enemies are pushed out. Pressing again bursts it and throws enemies away | Pass | |
| **Payback**: something that would kill me sets off a blast instead. If nothing comes, the wait is longer. More hits make the blast bigger. Water still kills | Pass | |
| **Storm Cloud**: follows the nearest enemy slowly, four strikes straight down, then it's gone | Pass | |
| **Sky Beam**: sweeps slowly the way I aim, lifts everyone it touches, me too, and slams them down with a shock on the ground. Aimed straight up it stays. Rockets that fall into it turn around | Pass | |
| **Phase**: through platforms and blasts. Let go inside a platform, I come out at its edge. Coming out next to an enemy throws them up. Water still kills | Pass | |
| **Upside Down**: enemies and loose things fall up, then come down again, or hard and at once when I press again | Pass | |
| **Rocket Rain**: five rockets on the marked place, closer together when I hold longer. Into the water they only splash | Pass | |
| **Charged Card**: a short press barely pushes, a full charge (the card flashes) throws a player far and shoves a platform away, which floats back. Close by is enough when it is charged | | |
| **Suit Up**: armor flies in piece by piece. It takes one hit for you, and throws back whoever stands close when it breaks | | |
| **Rocket Boots**: fly wherever you hold for a moment and a half. The flame under you burns whoever is below | | |
| **Smart Missiles**: aim at someone to mark them, up to three times. Let go and the missiles find them | | |
| **Rocket Fist**: a big fist that grabs someone and carries them off | | |
| **Unibeam**: charge up, then a beam as thick as a slime burns everything in a line | | |
| **Wrist Laser**: one quick cut all the way around you | | |
| **Nano Blade**: press up to three times to slash. It knocks shots back | | |
| **Nano Wall**: stops shots and enemies. Press again and it flies off | | |
| **Arc Reactor**: your abilities are ready sooner close to it, and it zaps enemies nearby. Press again and it blows up | | |
| **EMP**: nobody around you can use abilities for a moment | | |
| **Tank**: drive over them, or press again to fire one big shell | | |
| **Sticky Charge**: sticks to anything, even to people. Press again to blow it up | | |
| **Sniper**: aim for a second, then one deadly shot right across the map | | |
| **Airstrike**: throw a flare, and a plane drops a line of bombs over it | | |
| **Shotgun**: deadly up close, a hard push further away | | |
| **Flamethrower**: hold to spray fire. The ground keeps burning for a moment | | |
| **Mortar**: hold to aim further away, then a big shell comes down on the mark | | |
| **Tripwire**: a wire between you and what you aim at. Whoever touches it blows up | | |
| **Supply Drop**: a crate on a parachute: armor, all abilities ready, or three missiles. First come, first served | | |
| **Flashbang**: blinds everyone who can see it. They drop what they are doing | | |
| Lightning through a **Force Dome** makes it yellow, and the next enemy who touches it gets zapped | Pass | |
| Rockets bounce off a **Force Dome** | Pass | |
| The ability screen plays a small film of the marked ability, and the workshop's preview shows the same one with my parts | Pass | |
| All of them at once with every other ability, four long messes | Pass | |
| The list to pick abilities from has sections, on the select screen and between rounds | Pass | |

## Between the new abilities

| What should happen | Auto | You |
|---|---|---|
| Repulsor and Mjolnir bolts reflect off the Shield | Pass | |
| Repulsor explosions kill Hulk | Pass | |
| Lethal arrows kill Hulk | Pass | |
| Mjolnir bolts kill Hulk | Pass | |
| A Baton swipe kills Hulk if it lands before touching him | Pass | |
| Shield against Hulk: both bounce, nobody dies | Pass | |
| Two Shields bounce off each other | Pass | |
| Shield kills a Mjolnir player mid-charge | Pass | |
| A Gravity arrow pulls Shields, arrows and smoke, but not bolts or blasts | Pass for the pull. Bolts and blasts: from the code, not tried | |
| Repulsor, Batons or Mjolnir light a Fire arrow's trail | Pass. Dashing into it with Batons burns you too | |
| Batons knock a Shield away, no kill | Pass | |

## Every ability

Tested with all eight.

| What should happen | Auto | You |
|---|---|---|
| Killed while using it, Revival brings me back normal | Pass | |
| Two clones both use it and both turn back | Pass | |
| It hits teammates, like the game's own abilities | Pass for the six. The extras don't kill | |
| It rides along on a moving platform (all but Batons, which dash off) | Pass | |
| The platform is destroyed while I use it | Pass | |
| It works in Sudden Death | Pass | |
| The round ends while I use it, and the next one starts normally | Pass | |
| All 38 other abilities used on me while I'm using it: I always end up normal | Pass, 342 pairs | |
| Same inputs give exactly the same match | Pass, 14,716 of 14,716 on one Mac | |

## Online

These need two computers. My tests only cover the parts one Mac can check.

| What should happen | Auto | You |
|---|---|---|
| Same mods in a friend lobby: a green **Everyone has the same mods** sign | Sign checked, not a real lobby | |
| A friend without the mod, with another version or other settings: a red sign says who and why | Sign checked, not a real lobby | |
| A match that comes apart shows **This match is out of sync** | Logic checked, not a real match | |
| Public matchmaking stays blocked | Not checked | |
| A full match stays the same on both sides in every tick, with lag and lost messages | Pass between two games on one Mac with a pretend connection | |
| Somebody leaves in the middle of a round and comes back | Pass, the same way | |
| Changing an ability at the very moment the next round starts | Came apart until now, also without mods. Fixed | |
| A full match, Mac against Windows, with every ability | Not possible here | |

## Ability Workshop

| What should happen | Auto | You |
|---|---|---|
| Winning a round pays 3 coins, anything else 2 | Pass | |
| **Tab**, Y on a controller or the button opens the workshop, for the winner too | Pass | |
| Buying a part puts it on, taking it off is free, at most two on one ability | Pass | |
| Typing a name works, and Escape only ends the typing | Pass | |
| Swapping an ability, saving and using a build | Pass | |
| A changed ability has a ring in its color in the round | Pass | |
| Every part works on every ability it fits, alone and in pairs | Pass: 653 single cases, 3,253 pairs | |
| Pointing at a part shows it on my ability before I buy it | Pass | |
| Bots wear parts and buy new ones | Pass | |
| Coins and parts are still there after a restart | Pass | |
| Online: both see what the other built, and the round starts when both are ready | Pass between two games on one Mac with a pretend connection. Not over Steam | |
| Online: one of you doesn't have the mod, so parts are off for both | Pretend lobbies only, not a real one | |
| A full online match with parts that stays in sync, with lag and lost messages | Pass between two games on one Mac. Not over Steam | |

## Launcher on the Mac

| What should happen | Auto | You |
|---|---|---|
| It finds the game inside the Wine wrapper by itself | Pass | |
| Pressing the slime opens the real game with the mods on | Pass | |
| **Play vanilla** opens the real game without them | Pass | |
| Starting the game without the launcher gives the normal game | Pass for starting the game file itself. From Steam's own Play button not tried, Steam was frozen | |
| The keyboard works right away in a game started by the launcher | Works with real key presses, also after Cmd+Tab away and back. After locking the Mac: not tried | |
| Switching an ability off under **Tune** takes it out of the picker | Pass in two halves: the launcher writes the setting, the game obeys it | |
| A copied friend code gives a friend the same mods and settings, from the main screen and from **Tune** | Pass on one computer | |
| Adding a mod from Thunderstore or a zip, and removing it again | Pass with test files | |
| The downloaded app opens after the Mac's warning | The app opens. The warning itself not tried | |
| The launcher and the mod update themselves | Pass in tests. Swapping the Mac app passed by hand with 0.4.0. Not tried yet with a real release | Checked by GitHub before every release |

## Launcher on Windows

The Windows code found the game, installed everything and cleaned up again inside a throwaway Wine folder. Nothing has run on a real Windows PC yet. A friend can follow [WINDOWS-TEST.md](WINDOWS-TEST.md).
