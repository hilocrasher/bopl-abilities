"""The background of the preview in the Ability Workshop: sky, sea and a grassy platform, drawn for this mod."""
import math, random
from ink import *

GRASS, GRASSD, EARTH, STONE, STONED = "#8FE611", "#5CB80C", "#6E5442", "#B98565", "#96694E"

def puff(x, y, r, tone): return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{tone}"/>'
def cloud(x, y, s):
    parts = [(-70, 8, 44), (-26, -18, 58), (34, -10, 52), (80, 12, 38), (0, 18, 50)]
    return "".join(puff(x + a * s, y + (b + 9) * s, r * s, "#CFE6FB") for a, b, r in parts) + "".join(puff(x + a * s, y + b * s, r * s, "#FFFFFF") for a, b, r in parts)

def fringe(x0, x1, top, drop, step, seed):
    """Grass that hangs over the edge in pointed leaves."""
    rnd = random.Random(seed); d = f"M{x0} {top}H{x1}V{top+drop*.6:.0f}"; x = x1
    while x > x0:
        w = min(step * rnd.uniform(.75, 1.25), x - x0); low = top + drop * rnd.uniform(.85, 1.35)
        d += f"Q{x-w*.15:.0f} {low:.0f} {x-w*.55:.0f} {low+8:.0f}Q{x-w*.6:.0f} {top+drop*.75:.0f} {x-w:.0f} {top+drop*.62:.0f}"; x -= w
    return d + "Z"

def stones(x0, x1, y0, y1, seed):
    rnd = random.Random(seed); out = ""; y = y0
    while y < y1:
        x = x0 + rnd.uniform(-60, 0)
        while x < x1:
            w, h = rnd.uniform(70, 130), 50; tone = rnd.choice([STONE, STONED, "#A97A5C", "#C99A7B"])
            pts = [(x + 8, y + rnd.uniform(4, 14)), (x + w * .5, y + rnd.uniform(-2, 6)), (x + w - 8, y + rnd.uniform(4, 14)), (x + w - rnd.uniform(4, 16), y + h - 6), (x + w * .45, y + h - rnd.uniform(0, 8)), (x + rnd.uniform(4, 14), y + h - 8)]
            out += f'<path d="M{"L".join(f"{a:.0f} {b:.0f}" for a, b in pts)}Z" fill="{tone}" stroke="#4A372B" stroke-width="5" stroke-linejoin="round"/>'
            x += w + 5
        y += 52
    return out

def stage():
    W, H, top = 1544, 712, 596
    s = '<linearGradient id="sky" x2="0" y2="1"><stop offset="0" stop-color="#2A9BF6"/><stop offset="1" stop-color="#9BDBFF"/></linearGradient><linearGradient id="sea" x2="0" y2="1"><stop offset="0" stop-color="#2F9CF0"/><stop offset="1" stop-color="#1F7FDB"/></linearGradient>'
    s += f'<rect width="{W}" height="{H}" fill="url(#sky)"/>' + cloud(250, 150, 1.0) + cloud(1290, 120, 1.25) + cloud(800, 240, .6) + cloud(60, 380, 1.3) + cloud(1480, 400, 1.2)
    s += f'<rect y="470" width="{W}" height="260" fill="url(#sea)"/>' + "".join(f'<rect x="{x}" y="{y}" width="{w}" height="5" rx="2.5" fill="#8CD0FF" opacity=".6"/>' for x, y, w in [(90, 500, 150), (420, 520, 90), (700, 496, 190), (1010, 526, 120), (1270, 502, 160)])
    s += f'<rect y="{top}" width="{W}" height="140" fill="{EARTH}"/>' + stones(0, W, top + 34, H, 4)
    s += f'<path d="{fringe(-10, W + 10, top, 40, 44, 7)}" fill="{GRASSD}"/>' + f'<path d="{fringe(-10, W + 10, top, 28, 40, 9)}" fill="{GRASS}" stroke="{INK}" stroke-width="0"/>'
    s += f'<path d="M0 {top}H{W}" stroke="{INK}" stroke-width="7"/>'
    return svg(W, H, s, wobble=False)

def ledge():
    W, H = 440, 176; box = f'<rect x="8" y="16" width="{W-16}" height="{H-26}" rx="70" '
    s = f'<clipPath id="c">{box}/></clipPath>{box}fill="{EARTH}"/><g clip-path="url(#c)">{stones(0, W, 46, H, 2)}<path d="{fringe(0, W, 14, 58, 42, 3)}" fill="{GRASSD}"/><path d="{fringe(0, W, 14, 44, 40, 5)}" fill="{GRASS}"/></g>{box}fill="none" stroke="{INK}" stroke-width="7"/>'
    return svg(W, H, s, wobble=False)

if __name__ == "__main__":
    import os, sys
    import render
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "mod", "AbilityWorkshop", "Art"); os.makedirs(out, exist_ok=True)
    for name, f, w, h in (("stage", stage, 1544, 712), ("ledge", ledge, 440, 176)):
        render.shoot(f'<body style="margin:0;background:transparent">{f()}', os.path.join(out, name + ".png"), w, h)
