# How Bopl Battle really works

Every rule here was read from the game's own code and prefab numbers on 2026-12-22. Nothing here has been watched in a running match yet, so the test arena should confirm the ones we depend on.

- Game: Steam app 1686940, build 19133296, Unity 2022.3.60f1, Mono, 64-bit
- `Assembly-CSharp.dll` sha256: `06a154af64ad962e534587058219fb94216c5ce53605bb9af5f77cb433a4ae07`
- Loader: BepInEx 5.4.23.6, `win_x64` build, on both Windows and Mac

If a game update changes that sha256, re-check this file.

Distances are in game units (a normal slime is about 2.7 wide). A tick is 1/60 of a second.

## 1. What changes an ability's design

| # | Ability | What the code does | What we do |
|---|---|---|---|
| 1 | Repulsor | Explosions never feed black holes. Grenade-type explosions push them. Mine and missile explosions ignore them. | The blast pushes black holes, it doesn't grow them |
| 2 | Batons | The built-in Dash covers 13 units in 3 or 4 ticks, about 0.06 s. Nobody can realistically blink, grab or gust you in that time. | A slower dash, about 0.2 s, so your table's interactions can happen |
| 3 | Shield | Rock already does most of what you want: bounces, kills on touch, immune to all but water, edges and black holes | Build Shield on the game's Rock class |
| 4 | Shield | Time Stop freezes all physics bodies, including the caster's own Rock | Your Shield hangs in the air during your own Time Stop too, and its timer pauses |
| 5 | Shield, Batons, Mjolnir | Blink doesn't end an ability. The player comes back still transformed. | We add the "turn back" step. Hulk needs nothing. |
| 6 | Bow | Normal arrows stick into Rock. They don't bounce. | Our arrows stick too, and the tip still triggers |
| 7 | Bow | Normal arrows don't set off grenades (they do set off mines) | Ours set off both, as in your table. This is a deliberate difference from the normal Bow. |
| 8 | Bow | A stuck arrow becomes a picture with no body, so nothing can interact with it | The stuck Gravity arrow is its own object, so blink and black holes still affect it |
| 9 | Mjolnir | "Beams stop killing in Time Stop" is half right. Frozen players' beams switch off. The caster's team's beams still kill. | Recommended: the bolt follows the same rule. Grey and harmless if you're frozen, deadly if your team stopped time. |
| 10 | Hulk | Rock and Roll kill teammates and your own clones on touch | Following the game's friendly-fire rule means Hulk does too |
| 11 | Hulk | A slime 0.68 bigger than an enemy already eats them on touch, and player size is limited to 0.3 to 3 | Hulk's size comes from his own body shape, so Growth still stacks. Hulk's smash beats being eaten. |
| 12 | Hulk, Shield, Rock | Two "kills on touch" forms kill each other unless one is Rock-like | Special rule: Hulk against Rock or Shield bounces |
| 13 | Repulsor | Tesla coils are always fixed to a platform or boulder. There are no loose coils. | The blast pushes whatever the coil stands on |
| 14 | All | Aim is sent online as one byte, so there are 256 directions | Fine for play. Aim logic must use the same rounded value everywhere. |

## 2. Your notes, checked

| System | Class and method | What it really does | Your note |
|---|---|---|---|
| **Smoke** | `FlammableSmoke.OnCollide`, `.Ignite`, `.UpdateSim`; `RocketEngine.BlowUpSmokeTouchingTheFire` | Lit by any `Explosion` object with `igniteFlammables` on: beams, grenade, mine, missile and smoke explosions, tesla lines. Engines light it with their own check, 1.83 around the flame. Fuse is a random 0.1 to 0.25 s, then a real explosion the size of the cloud. Cloud radius 1.72, mass 10. Smoke doesn't touch players. **Meteor, Spike and Drill don't light it.** | Right |
| **Blink, objects** | `ShootQuantum.BlinkObject`, `QuantumTunnel` | Gone 4.0 s, back in the same place. Platforms shake for 1.0 s first. | Right, plus the delay |
| **Blink, players** | `QuantumTunnel.determinePlayerReleasePosition` | Always 1.2 s. Hits are counted but the count is never used. On the ground you land on a random platform. In the air you get a random free spot near the platforms. Uses synced random. Drops your rope and held magnet item. Gun cooldown is 5.0 s after hitting a player, otherwise 2.5. | **Wrong:** 1.2 s, and repeat hits don't shorten it |
| **Black hole** | `BlackHole.UpdateSim`, `.OnCollide`, `.Grow` | Starts at mass 15. Reaches 5 times its own radius. Loose objects accelerate at 100 × mass / distance². Players get about a fifth of that. Eats objects and players in any form, including Rock. Eats platforms only near its centre. Circle-shaped forms without a physics body (Roll, Gust, Platform, Revival, Time stop) are **not pulled**, only eaten on contact. | Right |
| **White hole** | same, when mass is below 0 | Pushes, never eats. A shrink ray takes off about 50 mass, so one hit flips a small hole only. A big one needs several. Beams push black holes and pull white ones. | Right, except big holes |
| **Rock** | `BounceBall`, `Ability.KillPlayersOnContact` | Fixed 2.5 s, can't be cancelled. Mass 8, radius 2.1, bounciness 0.9. Bounces off players. Has no `PlayerCollision`, which is why only water, edges and black holes kill it. Two Rocks bounce. | Right. It isn't really light, but Gust hits it extra hard. |
| **Time Stop** | `TimeStop`, `GameTime`, `DetPhysics.Simulate` | 9.0 s to cast, lasts 10.0 s. The caster's team keeps moving. All physics bodies stop. Pushes made while stopped are released when time resumes. A frozen arrow still kills anyone who touches it. | Mostly right. Beams: see row 9 above |
| **Gust** | `Shockwave` (`AirWave_Shockwave`) | Radius 25, weaker with distance. Half strength on players standing on ground. Moves projectiles, items, smoke, platforms, holes and Rock. Ignores Dash, Gust, Meteor, Platform, Push and Revival. | Right |
| **Growth / Shrink** | `ShootScaleChange`, `ScaleChanger` | Players and heavy objects change by 0.8, light objects by 1.4. Players stay between 0.3 and 3. Explosions copy the size of what exploded. | Right |
| **Magnet Gun** | `MagnetGun` | Pickup radius 1.7, pulls up to 10 s. Grabs any black hole, not only small ones, but no white holes. A transformed player is forced out of the ability first. Rock is the exception: it stays Rock and gets fired. | Mostly right |
| **Duplicator** | `ShootDuplicator.ApplyDuplicationEffect` | Arrows +4. Grenades, missiles, mines and smoke +3. One extra from players (without abilities), Rock, holes, platforms and boulders. Copies last 30 s, holes 8 s. | **Missiles are +3, not +2** |
| **Grenade** | `Grenade`, `GrenadeExplode.OnCollide` | 3.0 s fuse. Set off by explosions, beams and players. The thrower is safe for about 1 s. | Right |
| **Mine** | `Mine.LateUpdateSim`, `.OnCollide` | Arms after 2.0 s. Then it looks for enemies within 6 units, **chases** them for 0.75 s and explodes. Players, projectiles and explosions set it off. Ignores teammates. | **Wrong:** 2 s, and it chases |
| **Tesla coil** | `SimpleSparkNode`, `StretchableLightning` | Two linked coils make a line that kills everyone, owner included. Breaks if either coil goes. | Right |
| **Water and edges** | `DestroyIfOutsideSceneBounds`, `SceneBounds` | Death at height -11.3, sides at 105 either way. Space levels have no water. Growth, Shrink and Duplicator rays reflect too, not only beam and blink. | Right, plus those rays |
| **Revive** | `PlayerCollision.killPlayer`, `.SpawnClone` | One body returns at **each** revive point, up to 16 clones. Cooldown 10 s. | Right |

## 3. The abilities your notes skip

| Ability | Class | What it does | Cooldown |
|---|---|---|---|
| **Drill** | `Drill`, `HitboxCombo` | Burrows through platforms and steers with aim. Three hitboxes in front kill, and set off grenades and mines, but don't light smoke. The body can still be killed. | 4.0 |
| **Throw** | `MachoThrow2`, `Boulder` | Rips a boulder (mass 12) from the platform, which shrinks and finally breaks. Picks up a coil, spike, engine or rope within 5 units. Up to 10 boulders each. Boulders kill by **squishing** a grounded slime, not by touch. Ground only. | 1.0 |
| **Push** | `ControlPlatform` | Hold to steer the platform you stand on. Its home position moves too, so it stays there. Half strength on boulders. Ground only. Immune to Gust. | 1.0 |
| **Roll** | `Roll` | Hold at least 1.0 s, then roll for up to 2.0 s along the surface. Kills on touch only while rolling. Can still be killed. | 3.5 |
| **Spike** | `Spike`, `SpikeAttack` | Comes out of the **far side** of your platform. One per player, stays until the next. Kills everyone, owner included. Shoves things for the first 0.4 s. Ground only. | 3.0 |
| **Engine** | `PlaceRocketEngine`, `RocketEngine` | Pushes the platform for 5.5 s, strongest at 1.4 s. Four per player. The flame lights smoke but doesn't hurt players. Kills by squishing. Ground only. | 3.5 |
| **Platform** | `PlatformTransform` | You become a platform, with up to 4.0 s to size it. One per player. You're safe inside, but die if it's destroyed. | 6.0 |
| **Teleport** | `Teleport`, `TeleportIndicator` | First press drops a portal, no cooldown. Second press swaps everything within 2.0 of you with everything within 5.2 of the portal. Platforms stay, boulders move. | 3.0 |
| **Grappling Hook** | `HookshotInstant`, `RopeHook` | Flies at 100 for up to 0.8 s. Sticks to platforms, players, objects and black holes. Press again to reel in. Cooldown starts when the rope is gone. | 3.0 |
| **Meteor** | `MeteorSmash` | Hover up to 2.0 s, then strike straight down, killing everything in the column. Held past 0.6 s, it throws everyone off the platform. No platform below means you die. Doesn't light smoke. Immune to Gust. | 4.0 |
| **Missile** | `SparkShot`, `Missile` | You stand still and steer it. Let go and it speeds off straight. Explodes on anything except black holes and ropes. | 4.0 |

## 4. What each new ability gets for free

"Free" means the game's own system already does it once we use the right object. "Special" is code we write.

| Ability | Built from | Free | Special |
|---|---|---|---|
| **Repulsor** | Ray gun (`GunTransform`) and a real explosion | Kills, grenades, mines, missiles, smoke near the blast, pushing Rock and holes, size scaling | The ray lighting smoke, bending near white holes, waiting out Time Stop, reflecting off Shield |
| **Shield** | Rock (`BounceBall`) | Bounces, kills, all immunities, Rock and Shield bouncing, black and white holes, Gust, freezing, mines, coils, size | Bounce count, return flight, one water skip, blink and round-end turn back, magnet launch without a return, Hulk bounce, being knocked by Batons |
| **Batons** | `Dash` movement and Drill-style hitboxes with a real `Explosion` part | Swipe kills, lights smoke, sets off explosives. Body stays killable. | Slower dash, swipe arc, ending on blink or grab |
| **Bow** | `BowTransform`, `Arrow` | Aim, charge, holes, Gust, Time Stop, magnet, blink in flight, copies, passing coils | Arrow cycle, tips, fire trail, the Gravity arrow object |
| **Mjolnir** | `CastSpell` hover and tesla-style lightning | Bolt kills, lights smoke, sets off explosives. Hammer can be killed, pushed and grabbed. | Sky strike, roof check, random arc, bending near holes, water spread, powering a coil, ending on blink |
| **Hulk** | Player body with a bigger shape and `KillPlayersOnContact` | All deaths, blink, growth limits, holes, kills from any side | Rock and Shield bounce, half Gust, can't be grabbed, shrink cutting time, ground smash |

Details to remember:

- The next-arrow icon must use the game's icon **override**. Replacing the main icon breaks Revive and dropped abilities, which look the ability up by that picture.
- Mjolnir and Hulk need box-shaped bodies. Circle-shaped forms aren't pulled by black holes.
- The fire trail needs its own limit on clouds. The game's limit of 40 belongs to the smoke grenade.
- Sudden Death starts at 120 s on all 124 levels. Platforms sink faster and faster, so Shield's return point must follow the platform.
- Some things lose their collider while they're still on the map. `DetPhysics.IsActive` breaks on those, so use `Colliders.Active`.
- Black holes break the picture of what they eat into bits. Anything they can eat needs a picture, even a hidden one, or the tick stops halfway.
- An explosion's shape can be a box or a circle. The grenade's is a box.
- A level load wipes every object and resets Time Stop. Anything we store between ticks must be cleared at the same moment (`Updater.PreLevelLoad`).

### The extras

| Ability | The game's own system it uses |
|---|---|
| Web Shot | The body of the grenade without its bomb, so everything that moves grenades moves the ball. Wrapping up uses the switch for slimes that aren't on the map yet (`SlimeController.suppressInput`) |
| Infinity Stones | Synced dice for the kind, the place and the moment. What you hold is part of the position the game compares online |
| Snap | The Blink Gun's own code (`ShootQuantum.BlinkObject`) on each thing it picks, so all of its timing and safe landing spots apply. Its button is Select, which the game sends to everybody but never uses during a round |
| Sling Ring | The same list of movable things as the game's Teleport, minus holes, smoke and orbs. It only changes a position, so speed is kept |
| Ant Swarm | Six ants. A projectile takes two of them, so the third one ends it. Its bite is a small, real `Explosion`, so it kills, sets off mines and lights smoke like one. Any other explosion ends it |
| Rocket Rain | Five of the game's grenade explosions, straight down from the top. The first platform or slime on the way takes the hit. They push platforms only a fifth as hard, so all five together move a roof about as far as one grenade |
| Sentry | Aims at where the enemy will be when the bolt arrives. Holds on to platforms like a mine does and moves with them. Its bolt is a small `Explosion`, any other one breaks the turret |
| Force Dome | Turns the speed of every loose body around and switches on the game's own `Projectile.canHurtOwner`, so a shot can come back to whoever fired it |
| Storm Cloud | Drifts towards the nearest enemy, only sideways. The bolt is a real `Explosion` with a box shape, like the Tesla coil's line, down to the first platform or the water |
| Rewind | Remembers the last 2.5 seconds of positions, and how long the other abilities had been waiting. Afterwards they are at least as ready as back then. A second Rewind right after the first finds nothing to go back to. The landing is checked like after the Blink Gun, so nobody ends up inside a platform |
| Decoy | The game's own invisibility for its owner. The copy hops by itself and blows up with the grenade's explosion |
| Payback | Stops `PlayerCollision.killPlayer` while it's up. Water and holes ask it to ignore protection, so they still count |
| Phase | The same stop in `killPlayer` as Payback, and it's moved without asking the platforms |
| Swap Shot | Mirrors its speed at the first platform. Two positions and two speeds change places in the same tick |
| Charged Card | Kills nobody by itself. It brings what it hits up to a speed that grows with the charge, so two at once do not add up. Platforms get it as momentum at the place it hit, so big ones move less and small ones turn. The burst lights smoke. Its owner is never knocked away |
| Suit Up | Takes one deadly hit, not the water. The slime underneath can use its other abilities as usual |
| Rocket Boots | Touching ground or pressing again ends it. The flame is deadly like fire from the game and lights smoke |
| Smart Missiles | A mark is lost if they turn invisible. Roofs, walls and other shots set the missiles off early. A dome or gust turns them around |
| Rocket Fist | It lets go at the first platform in the way. The Hulk is too heavy. It punches platforms and loose things instead |
| Unibeam | Platforms stop it and get pushed. A Nano Wall stops it. The kick can throw you off a small platform |
| Wrist Laser | Platforms are cover. It hits everyone in reach, also behind you |
| Nano Blade | Arrows, grenades, missiles and shells fly back and belong to you then |
| Nano Wall | Your own things pass through. Explosions break it |
| Arc Reactor | A zap leaves them helpless for a moment but does not kill. Any blast sets it off |
| EMP | Throws people out of forms that can be pushed. Reactors, charges, wires and sentries nearby die |
| Tank | Its armor takes one hit, then it falls apart. It falls into water like any slime |
| Sticky Charge | It moves along with what it sticks to and goes off by itself after a while |
| Sniper | Everybody sees the laser. Platforms and a Nano Wall stop the shot |
| Airstrike | The bombs fall in the direction of the throw. Roofs are cover |
| Shotgun | It kicks you back, which can save you above the water |
| Flamethrower | Fire on the ground burns everybody, you too. It lights smoke |
| Mortar | The mark shows the first thing it would hit, so roofs help |
| Tripwire | Only one at a time. It goes when its platforms drift too far apart. Friends can walk through |
| Supply Drop | Enemies can take it. What's inside comes from the game's own synced random |
| Flashbang | Platforms and a Nano Wall are cover. The thrower is never blinded |
| Sky Beam, Upside Down | Only speeds: they change what gravity does to players and loose things, platforms stay where they are. The beam sweeps the way it was aimed, carries the others along and grabs whoever walks into it |
| Second press | Decoy, Force Dome and Upside Down read the same synced button as the ability itself. It counts while the ability isn't ready yet and only after the button was let go once |
| Lightning and Force Dome | A bolt of a Storm Cloud or Mjolnir that crosses the bubble charges it, whoever sent it. The next enemy at the rim gets a real `Explosion` in the shape of a line, then the charge is gone |
| Rocket Rain and Force Dome or Sky Beam | The rockets turn around and leave at the top |

## 5. How abilities work inside the game

- **List:** all menus and prefabs share one ability list with 31 entries. Adding ours once, at the end, when `SteamManager` starts reaches all of them, including Random.
- **Online choice:** abilities are sent as a position in that list. Everyone needs the same mods in the same order.
- **Using one:** the slime is switched off and the ability's object is switched on (`SlimeController.EnterAbility`). Ending it goes through `Ability.ExitAbility`, for deaths too. One shared "transformed player" system can hook that single path.
- **Cooldown:** only counts while you're a slime, so "starts when I turn back" is already how the game works.
- **Picker:** 3 columns, sized to fit. Going from 30 to 36 icons makes each about 9% smaller. We check the fit in game.

## 6. How online works

You were right: only inputs are sent, and each computer runs the match itself.

- `Host.BroadcastInputPacket` sends aim, buttons and a tick number. Every computer then runs the same 60 ticks per second.
- The random seed is shared at match start, so `Updater.RandomFix` and the other `Updater.Random...` calls match everywhere.
- The game has a desync detector (`Client.CheckForDesyncs`) but ships with it **off**. We should turn it on for modded matches, so a desync ends the round visibly instead of quietly giving two different matches.
- The lobby already refuses players on another game version. We can do the same for the mod version and gameplay settings.
- The game blocks public matchmaking when mods are loaded (`CharacterSelectHandler_online.CheckForMods`). It decides by looking for the `BepInEx_Manager` object, which is already destroyed by the main menu on our setup (seen in game on 2026-12-22), so on its own the block fails. Our plugin always reports itself as a mod to keep the block on.
- The same thing destroys our plugin's own object, so mod code must run from Harmony patches or objects it creates later.

## 7. What can hit what

Our objects must sit on the right collision layer to get interactions for free.

| Layer | Touches |
|---|---|
| Player | Water, players, projectiles, items, platforms, lethal terrain, explosions, black holes, ropes, orbs |
| Projectile (arrows) | Water, players, items, platforms, all terrain, explosions, black holes, ropes, orbs. **Not** other projectiles or smoke |
| Item (grenades, mines, missiles) | Water, players, projectiles, items, platforms, all terrain, explosions, black holes, ropes, orbs |
| Explosion (blasts, beams, lightning) | Players, projectiles, items, smoke, orbs. **Not** platforms or black holes |
| Smoke | Explosions and black holes only |
| Lethal terrain (spikes) | Players, projectiles, items, platforms, black holes, ropes, orbs. **Not** smoke |

## 8. Other mods

| Mod | Licence | Use |
|---|---|---|
| [AbilityApi](https://github.com/mathlover3/AbilityApi) | MIT | Shows every place that reads the ability list. May reuse with credit. |
| [Boomerang](https://github.com/Amir-Nilf/boomerang-bopl-mod) | MIT | Good fixed-point and Time Stop handling. May reuse with credit. |
| [BoplExtraAbilities](https://github.com/DaBoss404/BoplExtraAbilities) | None | Studied only. No code copied. |
| [All-Bopl-Mods](https://github.com/Pizzaman730/All-Bopl-Mods) | None | Not opened beyond its file list. Has a shield ability. |

No other mod is needed to run ours.

## 9. Playing on a Mac

- The keyboard could go dead in three ways, all repaired by whichever of the three mods is on (`mod/Shared/MacFocus.cs`): macOS leaves the keys with another app, Wine has no front window although macOS has the game in front, or Unity ignores that its window is active again after you come back from another app.
