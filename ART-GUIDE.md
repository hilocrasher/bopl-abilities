# Art guide

Goal: each ability looks like it shipped with Bopl Battle, and you can tell which hero it nods to at a glance.

## Bopl's two styles

**Icons**
- Flat, chunky shapes with **no outline**. One to three flat tones per colour.
- Readable when tiny. About 280 pixels wide, on a transparent background.
- The game draws the team-coloured circle behind them.
- Slime-made things are yellow `#F6F83E`. Others: grenade green `#39FF12`, cyan `#09EDFA`, orange `#F29125`, dark grey `#363636`.

**In the match**
- Slightly wobbly **black ink outlines** with flat colour inside.
- Player parts are drawn in pure green, which the game swaps for the player's colour.
- The same colour swap also changes pure red and pure blue. Our glove, metal and arrow tips must go on a separate layer that skips it.
- Outlines are thin and clean, about 0.09 game units on a Rock-sized form.
- Characters are flat colour with **no shine**.
- Effects (explosions, lightning, swipes) have **no outline**.
- Where the slime stays a slime (Repulsor, Batons), we use the game's own animated slime and draw only the glove or baton on top. Explosions and smoke are the game's own too.
- A transformed slime **always keeps its face**. The gun, the bow and the rock all have eyes. That's the joke, so ours do too.

## How each ability gets the Avengers feel

The nod comes from the silhouette, the colours and the motion. Never a real logo, costume, emblem or sound.

| Ability | Icon | In the match |
|---|---|---|
| **Repulsor** | Round glowing palm light in cyan and white, with a red and gold ring | Slime holding up a chunky red and gold glove. Thin white-cyan beam, ring-shaped flash, small round blast. |
| **Shield** | Round shield with thick rings and a yellow slime face in the middle. No star. | Player-coloured rings with a determined face. Spins in flight, with curved speed lines and a "clang" flash on each bounce. |
| **Batons** | Two crossed dark batons with cyan sparks at the tips | Fast lean-forward slime, then a cyan arc that fades like a brush stroke |
| **Bow** | Yellow bow. The arrow tip shows the next shot: red burst, orange flame or purple swirl | The game's bow pose with a new tip shape and colour for each arrow |
| **Mjolnir** | Blocky grey hammer, short brown handle, one yellow lightning zigzag | Floating hammer with a grumpy face. Sky darkens a little, then a thick jagged white-blue bolt. |
| **Hulk Smash** | Big green fist hitting a cracked slab | Huge angry green slime with a heavy brow. Squash and stretch on every step, flat splat on a smash, dust and cracks on the ground hit. |

Hulk is always green, so he also gets an outline in the player's colour. Otherwise nobody can tell whose he is.

## Rules

- Everything is drawn from scratch as vector shapes, then saved as PNGs. No pixel art, no image generators, nothing traced from the game or from Marvel.
- Danger must be readable: anything that kills is bright, anything harmless is grey or faded.
- Effects are visuals only. They never touch the match logic, so they can't cause a desync.
- Effects match the real hit area. No blast that looks bigger than it kills.

## How we agree on it

Before the first ability goes in the game, you get one picture with all six icons and forms beside a plain Bopl-style slime. Nothing goes in until you like it.

## Files

The drawings live in `art/`. `python3 art/render.py` rebuilds every SVG and `art/preview.png`. It needs Google Chrome.

## Icons above the slime

The game tints a disc behind each icon and sweeps it during the cooldown. It reads that disc from the top left cell of the icon sheet, so `Artwork.cs` draws one there. Icons are 340 x 292 with the drawing at 88%, so the disc's rim stays visible.
