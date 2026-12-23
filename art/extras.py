"""Drawings for the extra abilities. Delete this file and its three abilities, and nothing else notices."""
from ink import *
from icons import icon, rr, RED, REDD, GOLD, GOLDD

BLUE, BLUED, PURPLE, PURPLED, AMBER, FLAME, LEATHER, TEAL = "#2F5BD3", "#1F3F9C", "#7B3FC4", "#59299A", "#FFC23A", "#FF7A1A", "#7A4A2C", "#2FA79B"

def donut(cx, cy, ro, ri, n, seed, fill, jitter=.1, extra=""):
    """A ring with a rough, flickering edge."""
    r = random.Random(seed); d = ""
    for radius, amount in ((ro, jitter), (ri, jitter * .5)):
        p = [(cx + radius * (1 + r.uniform(-amount, amount)) * math.cos(2 * math.pi * k / n), cy + radius * (1 + r.uniform(-amount, amount)) * math.sin(2 * math.pi * k / n)) for k in range(n)]
        mid = lambda a, b: ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        s = mid(p[-1], p[0]); d += f"M{s[0]:.1f} {s[1]:.1f}" + "".join(f"Q{p[k][0]:.1f} {p[k][1]:.1f} {mid(p[k], p[(k+1) % n])[0]:.1f} {mid(p[k], p[(k+1) % n])[1]:.1f}" for k in range(n)) + "Z"
    return f'<path d="{d}" fill="{fill}" fill-rule="evenodd" {extra}/>'

def sparks(cx, cy, r0, r1, n, seed, colors, w=7):
    """Short strokes thrown off the edge, all leaning the same way."""
    r = random.Random(seed); out = ""
    for k in range(n):
        a = 2 * math.pi * (k + r.uniform(-.3, .3)) / n; q = r.uniform(r0, r1); long = r.uniform(.1, .22)
        x0, y0 = cx + q * math.cos(a), cy + q * math.sin(a); x1, y1 = cx + (q + 16) * math.cos(a + long), cy + (q + 16) * math.sin(a + long)
        out += line(f"M{x0:.1f} {y0:.1f}L{x1:.1f} {y1:.1f}", w * r.uniform(.6, 1.1), colors[k % len(colors)])
    return out

def web(cx, cy, r, w, color=WHITE, spokes=8, seed=2, rings=(.42, .78)):
    rnd = random.Random(seed); a = [2 * math.pi * k / spokes + rnd.uniform(-.14, .14) for k in range(spokes)]; l = [r * rnd.uniform(.86, 1.08) for _ in a]
    d = "".join(f"M{cx} {cy}L{cx + q * math.cos(t):.1f} {cy + q * math.sin(t):.1f}" for t, q in zip(a, l))
    for s in rings:
        p = [(cx + q * s * math.cos(t), cy + q * s * math.sin(t)) for t, q in zip(a, l)]
        d += f"M{p[0][0]:.1f} {p[0][1]:.1f}" + "".join(f"Q{cx + ((p[k-1][0] + p[k][0]) / 2 - cx) * .8:.1f} {cy + ((p[k-1][1] + p[k][1]) / 2 - cy) * .8:.1f} {p[k][0]:.1f} {p[k][1]:.1f}" for k in list(range(1, spokes)) + [0])
    return line(d, w, color)

# ---- hands: they point right, with the wrist at 0,0
def web_glove():
    g = shape("M-52 -32Q-24 -40 4 -34L6 36Q-24 44 -50 34Z", BLUE) + flat("M-48 12L4 12L4 33Q-24 40 -46 31Z", BLUED) + shape("M-52 -32Q-24 -40 4 -34L6 36Q-24 44 -50 34Z", "none")
    g += shape("M52 -44C84 -52 116 -48 122 -37C126 -25 112 -20 60 -18Z", RED) + shape("M50 20C82 16 106 20 110 30C112 42 94 46 52 44Z", RED)
    g += shape("M0 -38C18 -52 52 -52 68 -40C82 -26 82 24 66 40C46 50 18 46 2 38Z", RED) + flat("M4 20C24 30 50 28 73 12C72 26 70 34 64 38C46 47 20 43 5 36Z", REDD)
    g += shape("M56 -20C74 -24 90 -18 90 -8C90 2 74 4 58 2Z", RED) + shape("M56 2C74 -2 88 4 88 12C88 22 72 24 56 22Z", RED)
    return g + line("M4 -10C24 -4 38 -4 54 -10M4 14C22 10 36 12 50 16M26 -46C20 -20 20 16 26 44", 3)

def snap_glove():
    g = shape("M-54 -36Q-24 -46 6 -38L8 40Q-24 48 -52 38Z", PURPLE) + flat("M-50 14L6 14L6 37Q-24 44 -48 35Z", PURPLED) + shape("M-54 -36Q-24 -46 6 -38L8 40Q-24 48 -52 38Z", "none") + rr(-22, -42, 14, 86, 6, GOLD)
    g += shape("M44 20C66 16 92 22 98 36C100 48 84 54 48 48Z", GOLD) + shape("M52 -2C80 -8 108 0 112 14C112 26 94 30 54 26Z", GOLD)
    g += shape("M2 -40C20 -54 54 -52 68 -38C80 -22 80 26 66 44C46 54 18 50 4 40Z", GOLD) + flat("M6 24C26 34 50 32 71 16C70 30 68 38 63 42C46 51 20 47 7 38Z", GOLDD)
    g += shape("M46 -40C70 -58 104 -60 118 -48C126 -36 112 -26 100 -28C84 -30 72 -22 56 -12Z", GOLD) + shape("M22 -40C24 -66 52 -84 82 -78C104 -74 112 -62 108 -52C98 -46 84 -56 70 -54C56 -52 50 -38 48 -26Z", GOLD)
    return g + line("M18 6Q34 -2 46 8", 3)

def ring_hand():
    g = shape("M-54 -34Q-24 -44 6 -36L8 38Q-24 46 -52 36Z", LEATHER) + line("M-50 -14Q-24 -22 6 -16M-50 16Q-24 22 6 18", 7, "#C98A4B") + shape("M-54 -34Q-24 -44 6 -36L8 38Q-24 46 -52 36Z", "none")
    for y, l in ((-34, 104), (-13, 116), (8, 112), (28, 94)): g += shape(f"M44 {y-11}H{l-10}A11 11 0 0 1 {l-10} {y+11}H44Z", TEAL)
    g += shape("M2 -40C20 -52 48 -52 58 -44C64 -20 64 22 56 42C40 50 16 48 4 38Z", TEAL) + shape("M14 -38C16 -62 40 -76 54 -68C64 -58 48 -48 42 -36Z", TEAL)
    return g + shape("M66 -26H82V20H66Z", GOLD, IN) + line("M66 -3H82", IN)

def portal():
    """A burning ring with a see-through middle, so it reads as a hole. Turns slowly."""
    inside = '<radialGradient id="in"><stop offset="0" stop-color="#5B1A63" stop-opacity=".30"/><stop offset=".7" stop-color="#7A1F6B" stop-opacity=".48"/><stop offset="1" stop-color="#C2410C" stop-opacity=".85"/></radialGradient>'
    halo = '<radialGradient id="ha"><stop offset=".72" stop-color="#FF8A1F" stop-opacity=".6"/><stop offset="1" stop-color="#FF8A1F" stop-opacity="0"/></radialGradient>'
    hole = '<mask id="mid"><rect width="400" height="400" fill="#fff"/><circle cx="200" cy="200" r="140" fill="#000"/></mask>'
    b = inside + halo + hole + ell(200, 200, 186, 186, "url(#ha)", 0, extra='mask="url(#mid)"') + ell(200, 200, 142, 142, "url(#in)", 0)
    b += "".join(line(f"M{200 + r * math.cos(a):.0f} {200 + r * math.sin(a):.0f}A{r} {r} 0 0 1 {200 + r * math.cos(a + l):.0f} {200 + r * math.sin(a + l):.0f}", 8, "#FFD98A", 'opacity=".75"') for r, a, l in ((62, .2, 1.5), (62, 3.3, 1.5), (98, 1.7, 1.2), (98, 4.8, 1.2)))
    return svg(400, 400, b + donut(200, 200, 160, 128, 26, 4, FLAME, .05) + donut(200, 200, 151, 135, 22, 9, AMBER, .03), wobble=False)
def portal_sparks(): return svg(400, 400, sparks(200, 200, 158, 172, 9, 5, (AMBER, "#FFF3C4", FLAME), 11), wobble=False)
def dot(): return svg(64, 64, ell(32, 32, 28, 28, WHITE, 0), wobble=False)

# ---- icons: no ink, like the game's own. A darker tone keeps the fingers apart.
def inkless(drawing, tone): return drawing.replace(f'stroke="{INK}"', f'stroke="{tone}"')
def icon_web():
    return icon(web(190, 92, 78, 9, WHITE, 8, 6, (.44, .8)) + group(inkless(web_glove(), "#8E1526"), "translate(84 196) rotate(-42) scale(1.12)"))
def icon_snap():
    return icon(flat(burst(164, 90, 92, 54, 10, 3, 6, .14), "#FFF6C9") + flat(burst(164, 90, 66, 38, 10, 5, 20, .14), "#C9A2FF") + group(inkless(snap_glove(), "#A8690F"), "translate(104 194) rotate(-62) scale(1.16)"))
def icon_ring():
    ring = lambda x, y, k: group(donut(200, 200, 172, 112, 26, 4, FLAME, .05) + ell(200, 200, 118, 118, "#7A1F6B", 0) + ell(200, 200, 118, 118, "#FFB03A", 0, extra='opacity=".35"') + donut(200, 200, 156, 126, 22, 9, AMBER, .03), f"translate({x} {y}) scale({k})")
    arrow = flat("M84 176L150 116L126 92L206 74L188 154L166 132L100 192Z", WHITE)
    return icon(ring(-6, 78, .5) + ring(122, 4, .38) + sparks(98, 176, 88, 90, 8, 3, (AMBER, "#FFF3C4"), 8) + sparks(196, 84, 66, 68, 6, 8, (AMBER, "#FFF3C4"), 7) + group(arrow, "translate(12 8) scale(.94)"))

ICONS = {"web_shot": icon_web, "snap": icon_snap, "sling_ring": icon_ring}
hand = lambda draw: lambda: svg(240, 240, group(draw(), "translate(80 160)"))
FORMS = {"part_web_glove": hand(web_glove), "part_snap_glove": hand(snap_glove), "part_ring_hand": hand(ring_hand), "part_web": lambda: svg(240, 240, web(120, 120, 104, 9), wobble=False), "part_portal": portal, "part_portal_sparks": portal_sparks, "part_dot": dot}
MOD_ICONS = {n: .86 for n in ICONS}
MOD_PARTS = {"web_glove": (240, 240), "snap_glove": (240, 240), "ring_hand": (240, 240), "web": (240, 240), "portal": (400, 400), "portal_sparks": (400, 400), "dot": (64, 64)}
