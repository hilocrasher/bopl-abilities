"""The six ability icons, plus one bow icon per arrow. Flat shapes, no outlines, like Bopl's own icons."""
from ink import *

Y, YD, YL = "#F6F83E", "#CFD21C", "#FBFC96"
RED, REDD, GOLD, GOLDD = "#D8303F", "#A81D2F", "#F7B733", "#D98E1B"
def rr(x, y, w, h, r, fill, extra=""): return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" {extra}/>'
def icon(body): return svg(280, 280, body, wobble=False)

def repulsor():
    f = ""
    for x, y, h, a in ((66, 48, 104, -11), (117, 30, 112, 0), (168, 48, 104, 11)):
        f += group(rr(x, y, 46, h, 22, RED) + rr(x, y, 46, 44, 21, GOLD) + rr(x, y + 56, 46, 8, 0, REDD), f"rotate({a} {x+23} {y+h})")
    thumb = flat("M84 214C52 206 26 176 20 146C16 126 40 116 52 132C62 148 76 158 96 160Z", RED) + flat("M34 172C26 162 22 154 20 146C16 126 40 116 52 132C55 137 58 141 62 145Z", GOLD)
    palm = flat("M70 134Q140 118 210 134Q224 180 202 222Q186 240 140 240Q94 240 78 222Q56 180 70 134Z", RED) + flat("M210 134Q224 180 202 222Q186 240 140 240Q196 208 186 129Z", REDD)
    cuff = rr(84, 228, 112, 38, 14, GOLD) + rr(84, 248, 112, 18, 9, GOLDD)
    halo = '<radialGradient id="h"><stop offset=".6" stop-color="#FFB9A8" stop-opacity=".9"/><stop offset="1" stop-color="#FFB9A8" stop-opacity="0"/></radialGradient>'
    light = halo + ell(140, 180, 76, 76, "url(#h)", 0) + ell(140, 180, 50, 50, GOLD, 0) + ell(140, 180, 41, 41, CYAN, 0) + ell(140, 180, 26, 26, WHITE, 0)
    return icon(group(thumb + f + palm + cuff + light, "rotate(6 140 150) translate(6 -6)"))

def shield():
    S, SD = "#DCE4EA", "#8A97A3"
    b = ell(146, 147, 122, 122, "#A9AC12", 0) + ell(138, 138, 122, 122, Y, 0) + ell(138, 138, 98, 98, SD, 0) + ell(137, 137, 91, 91, S, 0) + ell(138, 138, 70, 70, "#A9AC12", 0) + ell(137, 137, 65, 65, Y, 0)
    clip = '<clipPath id="disc"><circle cx="138" cy="138" r="122"/></clipPath><mask id="ring"><rect width="280" height="280" fill="#fff"/><circle cx="137" cy="137" r="65" fill="#000"/></mask>'
    b += f'{clip}<g clip-path="url(#disc)" mask="url(#ring)">' + flat("M138 138L30 -10L104 -40Z", WHITE, 'opacity=".6"') + flat("M138 138L250 290L176 320Z", "#5E6A00", 'opacity=".28"') + "</g>"
    for k in range(4):
        a = math.radians(45 + 90 * k); b += ell(round(138 + 110 * math.cos(a), 1), round(138 + 110 * math.sin(a), 1), 7, 7, "#A9AC12", 0)
    O = "#8F9208"
    for x, s in ((112, 1), (162, -1)):
        b += ell(x, 134, 20, 23, WHITE, 0) + ell(x + 4, 140, 8, 9, O, 0) + flat(f"M{x-s*28} 100L{x+s*24} 128L{x+s*22} 104L{x-s*22} 94Z", Y) + flat(f"M{x-s*25} 106L{x+s*22} 131L{x+s*23} 121L{x-s*20} 98Z", O)
    return icon(b + flat("M112 176Q137 162 164 174Q138 182 112 176Z", O))

def batons():
    def one(a):
        s = rr(122, 66, 36, 190, 16, "#6F7983") + rr(122, 66, 13, 190, 7, "#A3ADB6") + rr(117, 170, 46, 88, 16, "#454C54")
        s += "".join(rr(117, y, 46, 9, 0, CYAN) for y in (184, 207, 230))
        s += ell(140, 50, 44, 44, CYAN, 0, extra='opacity=".5" filter="url(#glow)"') + rr(116, 24, 48, 56, 22, CYAN) + rr(128, 33, 24, 36, 12, WHITE)
        return group(s, f"rotate({a} 140 160)")
    pts = "M66 66L104 26L118 62L150 14L166 62L186 34L214 66"
    arc = line(pts, 17, CYAN) + line(pts, 7, WHITE)
    return icon(arc + one(-42) + one(42))

def tip(kind):
    """Arrow tip, pointing right, with its neck at 0,0."""
    if kind == "explosive":
        return flat(burst(36, 0, 47, 27, 9, 4, 0, .12), "#FFE08A") + ell(36, 0, 25, 25, "#E5383B", 0) + ell(29, -8, 8, 6, "#FF8E8E", 0) + flat("M58 -9L84 0L58 9Z", "#B3202C")
    if kind == "fire":
        return (flat("M86 0C86 24 64 36 42 32C26 30 8 38 -16 28C-4 20 -6 12 -28 4C-10 2 -10 -6 -22 -20C-2 -14 2 -22 0 -42C16 -28 30 -36 48 -31C70 -26 86 -18 86 0Z", "#FF6A13")
                + flat("M78 0C78 16 62 24 46 21C32 19 22 24 6 18C14 12 10 6 -4 2C10 0 10 -6 4 -16C16 -11 22 -14 24 -26C34 -18 40 -22 50 -20C66 -17 78 -12 78 0Z", "#FFC933") + ell(56, 0, 14, 11, WHITE, 0))
    swirl = "M36 0m-14 0a14 14 0 0 1 28 0a22 22 0 0 1 -44 0a30 30 0 0 1 48 -23"
    return ell(36, 0, 44, 44, "#8B3DFF", 0, extra='opacity=".45" filter="url(#glow)"') + ell(36, 0, 36, 36, "#6A25D9", 0) + line(swirl, 7, "#D9B8FF") + ell(36, 0, 6, 6, WHITE, 0)

def bow(kind="explosive"):
    limb = "M86 6C120 18 136 34 150 62C176 98 176 182 150 218C136 246 120 262 86 274C80 268 84 258 92 254C112 240 118 224 124 204C136 172 136 108 124 76C118 56 112 40 92 26C84 22 80 12 86 6Z"
    b = line("M92 18L34 140L92 262", 5, Y) + flat(limb, Y) + flat("M150 62C176 98 176 182 150 218C158 180 158 100 150 62Z", YD)
    b += rr(136, 112, 30, 56, 12, "#6B3FA0") + rr(22, 134, 178, 12, 6, Y) + flat("M42 134L14 112L2 112L18 140L2 168L14 168L42 146Z", Y) + flat("M42 146L14 168L2 168L18 140Z", YD)
    return icon(group(group(b, "translate(8 0)") + group(tip(kind), "translate(196 140) scale(1.02)"), "rotate(-38 140 140) translate(2 14) scale(.93) translate(6 0)"))

def mjolnir():
    b = rr(122, 128, 36, 126, 10, "#8A5733") + "".join(flat(f"M122 {y}L158 {y-13}V{y-1}L122 {y+12}Z", "#5E3820") for y in (182, 206, 230)) + rr(116, 244, 48, 20, 9, "#8D98A2")
    b += flat("M44 44H236L254 62V122L236 140H44L26 122V62Z", "#9DA9B3") + flat("M44 44H236L254 62H26Z", "#D3DBE1") + flat("M26 106H254V122L236 140H44L26 122Z", "#6C7883")
    b += rr(62, 44, 14, 96, 0, "#7C8893") + rr(204, 44, 14, 96, 0, "#7C8893")
    z = flat("M164 -2L92 104H134L98 196L206 78H158L200 -2Z", "#FFE53B") + flat("M164 -2L92 104H112L184 -2Z", "#FFF6A6")
    return icon(group(b, "rotate(-28 140 140) translate(0 6)") + group(z, "translate(12 24) scale(.94)"))

def hulk():
    G, GD, GL = "#44C233", "#2B9224", "#74E35C"
    ground = flat("M4 206L70 186L140 200L210 186L276 206L262 272H18Z", "#858B94") + flat("M10 240L140 250L270 240L262 272H18Z", "#5A6068")
    ground += "".join(flat(d, "#2B2F35") for d in ("M140 196L96 226L104 236L58 276H74L118 240L110 230L148 206Z", "M140 196L186 224L178 236L222 276H206L164 240L172 228L132 206Z", "M132 200L148 200L144 276H134Z"))
    chips = "".join(flat(d, "#A5ABB3") for d in ("M22 176L44 156L52 180Z", "M258 176L236 156L228 180Z", "M8 132L26 124L24 144Z", "M272 132L254 124L256 144Z"))
    fist = f'<rect x="46" y="36" width="188" height="176" rx="52" fill="{G}"/>' + flat("M182 36Q234 40 234 92V160Q234 212 182 212Q206 180 206 124Q206 70 182 36Z", GD)
    for k, x in enumerate((44, 92, 140, 188)):
        y = (30, 18, 18, 30)[k]; c, l = (GD, G) if k == 3 else (G, GL)
        fist += rr(x, y, 48, 106, 23, c) + rr(x + 9, y + 9, 28, 17, 9, l) + (rr(x - 3, y + 34, 6, 66, 3, "#1F6F1A") if k else "")
    fist += rr(50, 122, 180, 8, 4, "#1F6F1A") + group(rr(56, 126, 138, 52, 26, GL) + rr(160, 134, 28, 36, 13, "#C2F8B1"), "rotate(5 125 152)")
    return icon(ground + chips + fist)

ICONS = {"repulsor": repulsor, "shield": shield, "batons": batons, "bow_explosive": lambda: bow("explosive"), "bow_fire": lambda: bow("fire"), "bow_gravity": lambda: bow("gravity"), "mjolnir": mjolnir, "hulk_smash": hulk}
