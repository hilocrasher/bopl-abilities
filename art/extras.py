"""Drawings for the extra abilities and the six stones."""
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
def halo(): return svg(200, 200, ell(100, 100, 84, 84, "none", 14, WHITE), wobble=False)

# ---- web: a wound-up ball, the sticky splat it leaves on a platform, and the wrapping around a slime
THREAD = "#A9B8C9"
def web_ball(r=40, ink=IN):
    b = ell(0, 0, r, r, WHITE, 0) + flat(f"M{-r*.98:.0f} {r*.2:.0f}Q0 {r*1.0:.0f} {r*.98:.0f} {r*.2:.0f}A{r} {r} 0 0 1 {-r*.98:.0f} {r*.2:.0f}Z", "#DCE5EE")
    k = r / 40
    b += line("M-36 -14Q-4 -32 30 -26M-39 6Q-6 -16 38 -10M-34 20Q2 4 39 8M-20 34Q8 20 33 22M-22 -33Q-2 2 -12 38M4 -39Q24 -4 14 37", 4.2 / k, THREAD).replace("<path", f'<path transform="scale({k})"', 1)
    return b + (ell(0, 0, r, r, "none", ink) if ink else "")

def patch():
    """Threads that fan out from the point where it hit. The part below the ground line sits on the platform's face."""
    cx, cy, R = 230, 200, 180
    rnd = random.Random(11); spokes = [-8, 14, 36, 58, 80, 101, 123, 145, 167, 188]; tips = []
    for a in spokes: q = R * rnd.uniform(.86, 1.02) * (.62 if a in (-8, 188) else 1); tips.append((math.radians(a), q))
    at = lambda t, q: (cx + q * math.cos(t), cy - q * math.sin(t))
    # Soft fill between the threads, so it reads as one thing against any background.
    d = f"M{cx} {cy}" + "".join(f"L{at(t, q*.9)[0]:.1f} {at(t, q*.9)[1]:.1f}" if k == 0 else f"Q{at((tips[k-1][0]+t)/2, (tips[k-1][1]+q)*.34)[0]:.1f} {at((tips[k-1][0]+t)/2, (tips[k-1][1]+q)*.34)[1]:.1f} {at(t, q*.9)[0]:.1f} {at(t, q*.9)[1]:.1f}" for k, (t, q) in enumerate(tips)) + "Z"
    b = flat(d, WHITE, 'opacity=".34"')
    threads = "".join(f"M{cx} {cy}L{at(t, q)[0]:.1f} {at(t, q)[1]:.1f}" for t, q in tips)
    for s in (.34, .6, .86):
        threads += f"M{at(tips[0][0], tips[0][1]*s)[0]:.1f} {at(tips[0][0], tips[0][1]*s)[1]:.1f}" + "".join(
            f"Q{at((t0+t1)/2, (q0+q1)/2*s*.84)[0]:.1f} {at((t0+t1)/2, (q0+q1)/2*s*.84)[1]:.1f} {at(t1, q1*s)[0]:.1f} {at(t1, q1*s)[1]:.1f}" for (t0, q0), (t1, q1) in zip(tips, tips[1:]))
    b += line(threads, 9, WHITE)
    # A lumpy blob where it hit, with short drips over the edge.
    b += flat("M120 196C132 168 176 160 196 150C214 138 250 138 268 152C292 162 330 170 342 196C346 214 326 214 318 226C312 240 298 238 294 222C284 214 270 222 264 240C258 254 240 252 238 234C232 220 214 220 206 230C198 242 184 238 182 224C172 212 156 224 146 220C130 220 116 212 120 196Z", WHITE)
    b += line("M150 200Q196 176 230 180Q276 176 312 200M200 206Q232 192 262 206", 5, THREAD)
    return svg(460, 260, b, wobble=False)

def cocoon():
    """A slime wound up to the chin, with two strands over its head. The eyes peek out."""
    clip = '<clipPath id="slime"><path d="M4 96C6 44 60 6 125 6C190 6 244 44 246 96C250 132 226 176 196 188Q125 200 54 188C24 176 0 132 4 96Z"/></clipPath>'
    over = "M-8 66Q92 44 176 -10M258 74Q170 46 84 -10"
    b = line(over, 24, INK) + line(over, 15, WHITE) + line(over, 3, THREAD, 'transform="translate(0 3)"')
    b += shape("M-12 106Q14 122 40 114Q72 134 108 124Q144 138 176 122Q214 130 262 100V220H-12Z", WHITE, OUT)
    b += flat("M-12 172Q120 206 262 168V220H-12Z", "#DCE5EE")
    b += line("M-6 126Q90 170 256 118M-6 150Q120 158 256 142M0 176Q130 142 252 170M20 192Q120 168 236 190M30 116Q44 160 70 196M92 126Q100 164 122 200M160 130Q158 166 176 198M216 118Q212 158 222 186", 4, THREAD)
    outline = line("M4 96C6 44 60 6 125 6C190 6 244 44 246 96C250 132 226 176 196 188Q125 200 54 188C24 176 0 132 4 96Z", OUT * 2)
    return svg(250, 200, clip + f'<clipPath id="low"><rect x="0" y="108" width="250" height="92"/></clipPath><g clip-path="url(#slime)">{b}<g clip-path="url(#low)">{outline}</g></g>', wobble=False)

# ---- the six stones: every one has its own cut as well as its own colour, so they're easy to tell apart
def poly(pts): return "M" + "L".join(f"{x} {y}" for x, y in pts) + "Z"
def gem(outer, table, tone, light, dark, ink=OUT):
    """A flat cut stone: the face, a lighter top left, a darker bottom right, and edges between them."""
    n = len(outer); lo, hi = [], []
    for k in range(n):
        p, q, u, v = outer[k], outer[(k + 1) % n], table[(k + 1) % n], table[k]
        mx, my = (p[0] + q[0]) / 2, (p[1] + q[1]) / 2
        (hi if my + mx * .35 < -4 else lo if my + mx * .35 > 4 else []).append(poly([p, q, u, v]))
    b = shape(poly(outer), tone, ink * 2 if ink else 0) + flat(poly(outer), tone) + "".join(shape(d, light, 1, light) for d in hi) + "".join(shape(d, dark, 1, dark) for d in lo) + shape(poly(table), tone, 1, tone)
    x, y = table[0]; m = [( .72 * px, .72 * py) for px, py in table]
    return b + flat(poly([m[0], m[1], (m[1][0] * .55, m[1][1] * .55 + 1), (m[0][0] * .55, m[0][1] * .55 + 1)]), WHITE, 'opacity=".85"')
def ring_of(n, r, rot=0, sx=1, sy=1): return [(round(r * sx * math.cos(math.radians(rot + 360 * k / n)), 1), round(r * sy * math.sin(math.radians(rot + 360 * k / n)), 1)) for k in range(n)]
def scaled(pts, k): return [(round(x * k, 1), round(y * k, 1)) for x, y in pts]
CUTS = {
    "space": ([(-24, -44), (24, -44), (44, -20), (44, 20), (24, 44), (-24, 44), (-44, 20), (-44, -20)], "#3D8BFF", "#9CC8FF", "#1F5FCC"),        # square with cut corners
    "mind": (ring_of(6, 50, -150), "#FFD23F", "#FFF0A6", "#DDA016"),                                                                             # hexagon
    "reality": ([(0, -54), (30, -14), (42, 16), (26, 42), (0, 50), (-26, 42), (-42, 16), (-30, -14)], "#F0404A", "#FF9A97", "#B71F33"),           # drop
    "power": ([(-30, -40), (30, -40), (54, -10), (0, 52), (-54, -10)], "#A45BF0", "#D9B3FF", "#7430BD"),                                          # brilliant
    "time": (ring_of(8, 50, -112.5, .78, 1.08), "#3FC86B", "#A5F0B4", "#208E49"),                                                                # tall oval
    "soul": ([(0, -56), (40, 0), (0, 56), (-40, 0)], "#FF8F2E", "#FFCB8A", "#D26411"),                                                            # diamond
}
def cut(name, ink=OUT): outer, tone, light, dark = CUTS[name]; return gem(outer, scaled(outer, .56), tone, light, dark, ink)
def gem_part(name): return lambda: svg(140, 140, group(cut(name), "translate(70 70) scale(1.02)"), wobble=False)

# ---- icons: no ink, like the game's own. A darker tone keeps the fingers apart.
def inkless(drawing, tone): return drawing.replace(f'stroke="{INK}"', f'stroke="{tone}"')
def icon_web():
    drops = ell(150, 148, 13, 13, WHITE, 0) + ell(124, 178, 9, 9, WHITE, 0) + ell(170, 172, 7, 7, WHITE, 0)
    return icon(group(web_ball(64, 0), "translate(198 86) rotate(-24)") + drops + group(inkless(web_glove(), "#8E1526"), "translate(70 214) rotate(-42) scale(1.08)"))
def icon_stones():
    order = ("space", "mind", "reality", "power", "time", "soul")
    b = ell(140, 140, 34, 34, "#FFF6C9", 0) + flat(burst(140, 140, 62, 26, 8, 3, 0, .1), "#FFE58A") + ell(140, 140, 22, 22, WHITE, 0)
    return icon(b + "".join(group(cut(n, 0), f"translate({140 + 92 * math.cos(math.radians(-90 + 60 * k)):.1f} {140 + 92 * math.sin(math.radians(-90 + 60 * k)):.1f}) scale(.82)") for k, n in enumerate(order)))
def icon_snap():
    return icon(flat(burst(164, 90, 92, 54, 10, 3, 6, .14), "#FFF6C9") + flat(burst(164, 90, 66, 38, 10, 5, 20, .14), "#C9A2FF") + group(inkless(snap_glove(), "#A8690F"), "translate(104 194) rotate(-62) scale(1.16)"))
def icon_ring():
    ring = lambda x, y, k: group(donut(200, 200, 172, 112, 26, 4, FLAME, .05) + ell(200, 200, 118, 118, "#7A1F6B", 0) + ell(200, 200, 118, 118, "#FFB03A", 0, extra='opacity=".35"') + donut(200, 200, 156, 126, 22, 9, AMBER, .03), f"translate({x} {y}) scale({k})")
    arrow = flat("M84 176L150 116L126 92L206 74L188 154L166 132L100 192Z", WHITE)
    return icon(ring(-6, 78, .5) + ring(122, 4, .38) + sparks(98, 176, 88, 90, 8, 3, (AMBER, "#FFF3C4"), 8) + sparks(196, 84, 66, 68, 6, 8, (AMBER, "#FFF3C4"), 7) + group(arrow, "translate(12 8) scale(.94)"))

ICONS = {"web_shot": icon_web, "snap": icon_snap, "sling_ring": icon_ring, "infinity_stones": icon_stones}
hand = lambda draw: lambda: svg(240, 240, group(draw(), "translate(80 160)"))
FORMS = {"part_web_glove": hand(web_glove), "part_snap_glove": hand(snap_glove), "part_ring_hand": hand(ring_hand), "part_web_ball": lambda: svg(110, 110, group(web_ball(46), "translate(55 55)"), wobble=False), "part_web_patch": patch, "part_cocoon": cocoon, "part_portal": portal, "part_portal_sparks": portal_sparks, "part_dot": dot, "part_halo": halo, **{f"part_gem_{n}": gem_part(n) for n in CUTS}}
MOD_ICONS = {n: .86 for n in ICONS if n != "infinity_stones"}  # that one is only for the launcher
MOD_PARTS = {"web_glove": (240, 240), "snap_glove": (240, 240), "ring_hand": (240, 240), "web_ball": (110, 110), "web_patch": (460, 260), "cocoon": (250, 200), "portal": (400, 400), "portal_sparks": (400, 400), "dot": (64, 64), "halo": (200, 200), **{f"gem_{n}": (140, 140) for n in CUTS}}
