"""Shared drawing helpers. Everything here is original vector art; nothing is traced from the game."""
import math, random

INK = "#0B0B0B"
PLAYER = "#00FF00"      # pure green: the game swaps this for the player's colour
CYAN, WHITE = "#09EDFA", "#FFFFFF"

def svg(w, h, body, wobble=True, defs=""):
    f = ('<filter id="wob" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" '
         'baseFrequency="0.009" numOctaves="1" seed="7"/><feDisplacementMap in="SourceGraphic" scale="7" '
         'xChannelSelector="R" yChannelSelector="G"/></filter>'
         '<filter id="glow" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="9"/></filter>')
    g = f'<g filter="url(#wob)">{body}</g>' if wobble else body
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">'
            f'<defs>{f}{defs}</defs>{g}</svg>')

OUT, IN = 6, 4.5        # ink widths, matched to how thick Bopl draws its outlines

def shape(d, fill, sw=OUT, stroke=INK, extra=""):
    s = f'stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round"' if sw else ""
    return f'<path d="{d}" fill="{fill}" {s} {extra}/>'

def flat(d, fill, extra=""): return shape(d, fill, 0, extra=extra)
def line(d, sw=IN, stroke=INK, extra=""): return shape(d, "none", sw, stroke, extra)

def ell(cx, cy, rx, ry, fill, sw=IN, stroke=INK, extra=""):
    s = f'stroke="{stroke}" stroke-width="{sw}"' if sw else ""
    return f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" fill="{fill}" {s} {extra}/>'

def group(body, t): return f'<g transform="{t}">{body}</g>'

def eye(cx, cy, rx, ry, dx=0, dy=0, pr=7, brow=0, side=1, sw=IN):
    """Round Bopl-style eye. brow 0 = wide open; above 0 = angry, sloping down toward the nose.
    side is +1 when the nose is to the right of this eye, -1 when it is to the left."""
    white = ell(cx, cy, rx, ry, WHITE, sw) + ell(cx + dx, cy + dy, pr, pr * 1.15, INK, 0)
    if not brow: return white
    i = f"e{int(cx*10)}_{int(cy*10)}"
    far, near = cy - ry * (1.05 - brow * .25), cy - ry * (.55 - brow * .55)
    x0, x1 = cx - side * (rx + 8), cx + side * (rx + 8)
    out = f'<clipPath id="{i}"><path d="M{x0} {far}L{x1} {near}V{cy+ry*2}H{x0}Z"/></clipPath><g clip-path="url(#{i})">{white}</g>'
    out += flat(f"M{x0} {far-3}Q{cx} {(far+near)/2-9} {x1} {near-7}L{x1+side*2} {near+8}Q{cx} {(far+near)/2+3} {x0} {far+3}Z", INK)
    return out

def burst(cx, cy, ro, ri, n, seed=1, rot=0, jitter=.22):
    r = random.Random(seed); pts = []
    for k in range(n * 2):
        a = math.radians(rot) + math.pi * k / n
        q = (ro if k % 2 == 0 else ri) * (1 + r.uniform(-jitter, jitter) * (1 if k % 2 == 0 else .4))
        pts.append(f"{cx+q*math.cos(a):.1f} {cy+q*math.sin(a):.1f}")
    return "M" + "L".join(pts) + "Z"

def bolt(x0, y0, x1, y1, n=7, amp=26, w=18, seed=3, taper=.35):
    """A thick jagged bolt as one closed shape."""
    r = random.Random(seed); L = math.hypot(x1-x0, y1-y0); ux, uy = (x1-x0)/L, (y1-y0)/L; nx, ny = -uy, ux
    c = []
    for k in range(n + 1):
        t = k / n; o = 0 if k in (0, n) else (amp if k % 2 else -amp) * r.uniform(.6, 1.15)
        c.append((x0 + ux*L*t + nx*o, y0 + uy*L*t + ny*o, w * (1 - (1-taper)*t)))
    a = [f"{x+nx*q*.5+ux*q*.3:.1f} {y+ny*q*.5+uy*q*.3:.1f}" for x, y, q in c]
    b = [f"{x-nx*q*.5-ux*q*.3:.1f} {y-ny*q*.5-uy*q*.3:.1f}" for x, y, q in reversed(c)]
    return "M" + "L".join(a + b) + "Z"

def arc_smear(cx, cy, r0, r1, a0, a1):
    """Crescent that starts thin and ends thick, like a brush stroke."""
    p = lambda r, a: (cx + r*math.cos(math.radians(a)), cy + r*math.sin(math.radians(a)))
    x0, y0 = p(r1, a0); x1, y1 = p(r1, a1); x2, y2 = p(r0, a1); big = 1 if abs(a1-a0) > 180 else 0
    return f"M{x0:.1f} {y0:.1f}A{r1} {r1} 0 {big} 1 {x1:.1f} {y1:.1f}L{x2:.1f} {y2:.1f}A{(r0+r1)/2:.1f} {(r0+r1)/2:.1f} 0 {big} 0 {x0:.1f} {y0:.1f}Z"
