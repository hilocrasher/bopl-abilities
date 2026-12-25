"""Drawings for the abilities and menus of version 0.6."""
from ink import *
from icons import icon, rr, RED, REDD, GOLD, GOLDD
from extras import BLUE, BLUED, PURPLE, PURPLED, AMBER, FLAME, TEAL, donut, sparks

# ---- the five signs of the ability picker, white on a coloured disc
def sign(body): return svg(100, 100, body, wobble=False)
W = WHITE
def sign_shoot(): return sign(ell(50, 50, 26, 26, "none", 9, W) + line("M50 10V30M50 70V90M10 50H30M70 50H90", 9, W) + ell(50, 50, 6, 6, W, 0))
def sign_smash(): return sign(flat(burst(50, 50, 46, 24, 9, 4, 8, .14), W))
def sign_place(): return sign(flat("M50 66L28 38H42V8H58V38H72Z", W) + line("M14 84H86", 13, W))
def sign_escape(): return sign(line("M40 26H84M26 50H76M40 74H62", 12, W) + line("M12 26H20M10 74H20", 12, W) + flat("M66 28L94 50L66 72Z", W))
def sign_tricks(): return sign(flat("M42 10Q46 40 76 44Q46 48 42 78Q38 48 8 44Q38 40 42 10Z", W) + flat("M76 58Q78 72 92 75Q78 78 76 92Q74 78 60 75Q74 72 76 58Z", W))
SIGNS = {"sign_" + n: f for n, f in (("shoot", sign_shoot), ("smash", sign_smash), ("place", sign_place), ("escape", sign_escape), ("tricks", sign_tricks))}

ICONS = {}
MOD_ICONS = {}
FORMS = {"part_" + n: f for n, f in SIGNS.items()}
MOD_PARTS = {n: (100, 100) for n in SIGNS}

# ---- hands: they point right, with the wrist at 0,0, like the others
def hand_of(main, dark, cuff, cuffd, extra=""):
    g = shape("M-54 -34Q-24 -44 6 -36L8 38Q-24 46 -52 36Z", cuff) + flat("M-50 14L6 14L6 35Q-24 42 -48 33Z", cuffd) + shape("M-54 -34Q-24 -44 6 -36L8 38Q-24 46 -52 36Z", "none")
    for y, l in ((-34, 100), (-13, 112), (8, 110), (28, 94)): g += shape(f"M44 {y-11}H{l-10}A11 11 0 0 1 {l-10} {y+11}H44Z", main)
    g += shape("M2 -40C20 -52 48 -52 58 -44C64 -20 64 22 56 42C40 50 16 48 4 38Z", main) + flat("M6 20C24 30 46 28 60 14C60 28 58 36 54 40C40 46 18 45 7 36Z", dark)
    g += shape("M14 -38C16 -62 40 -76 54 -68C64 -58 48 -48 42 -36Z", main)
    return g + extra
SLATE, SLATED, STEEL, STEELD = "#4A5568", "#343C4B", "#A9B4C4", "#7D899C"
VIOLET, VIOLETD, MINT, SKY, SKYD, GREEN, GREEND, ORANGE, ORANGED, SAND = "#8E5BE0", "#6638B0", "#4FE0C2", "#4FB9F2", "#2583C2", "#3DBE62", "#23863F", "#FF9B3D", "#D86F16", "#F2D9A2"
def small_clock(x, y, r, tone=WHITE): return ell(x, y, r, r, tone, IN) + line(f"M{x} {y-r*.55}V{y}H{x+r*.45}", 5)
def bolt_mark(x, y, k, fill): return group(flat("M4 -26L-14 4H-1L-6 26L16 -7H2L8 -26Z", fill), f"translate({x} {y}) scale({k})")
HANDS = {
    "swap": lambda: hand_of(VIOLET, VIOLETD, MINT, "#2FB59A", ell(30, 0, 15, 15, MINT, IN)),
    "rewind": lambda: hand_of(LEATHERY, "#5E3820", GREEN, GREEND, small_clock(30, -2, 18)),
    "decoy": lambda: hand_of("#2E8B57", "#1E6540", GOLD, GOLDD, line("M20 -12Q30 -22 42 -12M20 10Q31 20 42 10", 5, GOLD)),
    "sentry": lambda: hand_of(STEEL, STEELD, SLATE, SLATED, rr(16, -14, 28, 26, 6, "#E0483E", f'stroke="{INK}" stroke-width="{IN}"')),
    "ants": lambda: hand_of("#C23B3B", "#8E2430", STEEL, STEELD, ell(30, 0, 13, 13, "#FFB03A", IN)),
    "dome": lambda: hand_of("#3B3F63", "#282B47", SAND, "#CDAF70", "".join(ell(x, 0, 8, 8, "#B58CFF", IN) for x in (-40, -22, -4))),
    "storm": lambda: hand_of(WHITE, "#D5DFEA", SKY, SKYD, bolt_mark(30, 0, .85, GOLD)),
    "sky": lambda: hand_of(GOLD, GOLDD, "#F05A5A", "#C23B3B", "".join(line(f"M12 {y}H46", 7, c) for y, c in ((-14, "#4FB9F2"), (-2, "#3DBE62"), (10, "#F05A5A")))),
    "flip": lambda: hand_of(ORANGE, ORANGED, "#5B4B8A", "#40346A", line("M18 8L30 -8L42 8M18 -10L30 -26L42 -10", 6, WHITE)),
    "rain": lambda: hand_of(SLATE, SLATED, "#E0483E", "#A8302A", "".join(shape(f"M-46 {y-9}H4L18 {y}L4 {y+9}H-46Z", STEEL, IN) for y in (-52,)) + ell(30, 0, 12, 12, "#E0483E", IN)),
}
LEATHERY = "#8A5A34"

# ---- things
def swap_ball(k=1, ink=IN):
    yin = flat("M0 -46A46 46 0 0 1 0 46A23 23 0 0 1 0 0A23 23 0 0 0 0 -46Z", MINT)
    b = ell(0, 0, 46, 46, VIOLET, 0) + yin + ell(0, -23, 8, 8, MINT, 0) + ell(0, 23, 8, 8, VIOLET, 0)
    return group(b + (ell(0, 0, 46, 46, "none", ink) if ink else ""), f"scale({k})")
def swirl():
    return svg(200, 200, "".join(group(flat("M100 14C150 14 186 54 186 100C172 62 138 44 100 46C84 46 80 14 100 14Z", W), f"rotate({a} 100 100)") for a in (0, 120, 240)), wobble=False)
def clock():
    ticks = "".join(line(f"M{100+68*math.cos(a):.1f} {100+68*math.sin(a):.1f}L{100+80*math.cos(a):.1f} {100+80*math.sin(a):.1f}", 7 if k % 3 else 11, W) for k, a in ((k, k * math.pi / 6) for k in range(12)))
    return svg(200, 200, ell(100, 100, 92, 92, W, 0, extra='opacity=".16"') + ell(100, 100, 90, 90, "none", 9, W) + ticks, wobble=False)
def clock_hand(): return svg(200, 200, line("M100 100V44", 10, W) + line("M100 100L132 116", 10, W) + ell(100, 100, 9, 9, W, 0), wobble=False)
def sentry_ball(ink=IN):
    b = ell(0, 0, 44, 44, STEEL, ink) + flat("M-41 8Q0 30 41 8A42 42 0 0 1 -41 8Z", STEELD) + line("M-43 0H43", 5, INK if ink else SLATE)
    return b + ell(0, 0, 14, 14, "#E0483E", ink) + (ell(0, 0, 44, 44, "none", ink) if ink else "")
def sentry_gun(ink=OUT):
    b = shape("M84 38H176V76H84Z", SLATE, ink) + shape("M168 32H196V82H168Z", STEEL, ink) + flat("M86 60H166V74H86Z", SLATED)
    return b + shape("M30 57A40 40 0 0 1 110 57A40 40 0 0 1 30 57Z", STEEL, ink) + flat("M33 64Q70 88 107 64Q102 92 70 94Q38 92 33 64Z", STEELD) + ell(70, 57, 17, 17, INK if ink else SLATED, 0)
def sentry_foot(): return svg(160, 120, shape("M66 26H94L100 78H60Z", SLATE) + shape("M22 112Q26 78 60 76H100Q134 78 138 112Z", STEEL) + flat("M26 110Q28 98 40 94H120Q132 98 134 110Z", STEELD))
def bolt_part(): return svg(140, 80, flat("M6 40Q58 14 96 12A28 28 0 0 1 96 68Q58 66 6 40Z", "#FF8A2A", 'opacity=".75"') + flat("M34 40Q74 22 98 22A18 18 0 0 1 98 58Q74 58 34 40Z", "#FFD05A") + ell(100, 40, 11, 11, WHITE, 0), wobble=False)
def ant_body(ink=4):
    legs = line("M38 54L28 74M46 56L46 76M54 54L64 72", 4.5, INK if ink else "#7A1F28")
    b = legs + ell(24, 44, 19, 14, "#C23B3B", ink) + ell(46, 44, 11, 10, "#C23B3B", ink) + ell(70, 40, 15, 14, "#C23B3B", ink)
    return b + line("M76 28Q82 14 92 14M70 27Q72 14 80 8", 4, INK if ink else "#7A1F28") + ell(75, 38, 5.5, 6.5, WHITE, 0) + ell(77, 38, 2.6, 3.4, INK, 0)
def ant(): return svg(100, 84, ant_body(), wobble=False)
def ant_wings(): return svg(100, 84, group(ell(36, 26, 9, 22, "#DDF4FF", 3, extra='opacity=".85"'), "rotate(-28 40 40)") + group(ell(52, 26, 8, 20, "#DDF4FF", 3, extra='opacity=".85"'), "rotate(16 46 40)"), wobble=False)
def dome_bubble():
    g = '<radialGradient id="d"><stop offset=".55" stop-color="#B58CFF" stop-opacity=".05"/><stop offset=".88" stop-color="#A678FF" stop-opacity=".22"/><stop offset="1" stop-color="#C9A9FF" stop-opacity=".6"/></radialGradient>'
    shine = line("M96 118A150 150 0 0 1 168 66", 14, WHITE, 'opacity=".75"') + line("M78 154A150 150 0 0 1 84 140", 14, WHITE, 'opacity=".75"')
    return svg(400, 400, g + ell(200, 200, 190, 190, "url(#d)", 0) + ell(200, 200, 189, 189, "none", 7, "#D9C2FF") + shine, wobble=False)
def dome_net():
    hexes = ""
    for r in range(-5, 6):
        for q in range(-5, 6):
            x, y = 200 + 52 * (q + r / 2), 200 + 45 * r
            if math.hypot(x - 200, y - 200) > 162: continue
            hexes += "M" + "L".join(f"{x+26*math.cos(math.radians(60*k+30)):.1f} {y+26*math.sin(math.radians(60*k+30)):.1f}" for k in range(6)) + "Z"
    return svg(400, 400, line(hexes, 3.5, W), wobble=False)
SLIME = "M4 96C6 44 60 6 125 6C190 6 244 44 246 96C250 132 226 176 196 188Q125 200 54 188C24 176 0 132 4 96Z"
def suit():
    ears = shape("M36 48L40 4L84 22Z", "#23233A") + shape("M214 48L210 4L166 22Z", "#23233A")
    hole = "M34 92C44 62 100 62 116 84C132 62 206 62 216 92C218 124 176 134 140 126Q125 118 110 126C76 134 32 124 34 92Z"
    b = f'<path d="{SLIME}{hole}" fill="#2B2B45" fill-rule="evenodd" stroke="{INK}" stroke-width="{OUT}" stroke-linejoin="round"/>'
    return svg(250, 200, ears + b + flat("M30 158Q125 186 220 158Q208 180 194 184Q125 196 56 184Q40 178 30 158Z", "#1D1D31"), wobble=False)
def suit_lines(): return svg(250, 200, line("M125 16V52M96 24L108 54M154 24L142 54M22 116L44 140L92 148L125 166L158 148L206 140L228 116M92 148L84 182M158 148L166 182", 7, W), wobble=False)
def veil():
    g = '<radialGradient id="v" cy=".4"><stop offset=".3" stop-color="#C8FBFF" stop-opacity=".1"/><stop offset="1" stop-color="#58DDF5" stop-opacity=".75"/></radialGradient>'
    tail = "M4 96C6 44 60 6 125 6C190 6 244 44 246 96C250 140 240 176 226 196Q208 172 188 190Q168 204 150 186Q126 170 104 188Q84 204 62 188Q42 172 24 196C8 172 0 132 4 96Z"
    return svg(250, 206, g + flat(tail, "url(#v)") + line(tail, 7, "#E3FDFF", 'opacity=".9"'), wobble=False)
PUFF = "M58 142C22 146 6 112 28 92C14 58 56 34 84 50C98 14 156 8 176 42C206 22 252 44 244 82C276 92 270 140 234 140C214 158 180 154 166 146C140 162 96 160 58 142Z"
def cloud_of(fill, dark, brow, ink=OUT):
    eyes = eye(116, 92, 19, 23, 4, 4, 7, brow, 1) + eye(172, 92, 19, 23, -4, 4, 7, brow, -1)
    return shape(PUFF, fill, ink) + flat("M34 118Q80 146 140 132Q200 146 254 112Q262 134 234 137C214 154 180 151 166 142C140 158 96 156 60 139C40 142 32 130 34 118Z", dark) + (shape(PUFF, "none", ink) if ink else "") + eyes
def cloud(): return svg(280, 170, cloud_of("#8FA0BC", "#6F809E", .55), wobble=False)
def cloud_dark(): return svg(280, 170, cloud_of("#4A5472", "#363E5A", 1), wobble=False)
def rainbow():
    c = ("#F0504A", "#FF9A35", "#FFD945", "#4BCB62", "#42A5F5", "#A566EE"); w = 200 / 6
    fade = '<linearGradient id="r"><stop offset="0" stop-color="#fff" stop-opacity=".0"/><stop offset=".08" stop-color="#fff"/><stop offset=".92" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient><mask id="m"><rect width="200" height="100" fill="url(#r)"/></mask>'
    return svg(200, 100, fade + f'<g mask="url(#m)">' + "".join(f'<rect x="{k*w:.1f}" width="{w+1:.1f}" height="100" fill="{x}"/>' for k, x in enumerate(c)) + '<rect x="88" width="24" height="100" fill="#fff" opacity=".45"/></g>', wobble=False)
def flip_ring(): return svg(400, 400, "".join(f'<path d="M{200+186*math.cos(a):.1f} {200+186*math.sin(a):.1f}A186 186 0 0 1 {200+186*math.cos(a+.36):.1f} {200+186*math.sin(a+.36):.1f}" fill="none" stroke="#fff" stroke-width="9" stroke-linecap="round"/>' for a in (k * math.pi / 6 for k in range(12))), wobble=False)
def chevron(): return svg(100, 100, line("M20 46L50 18L80 46M20 80L50 52L80 80", 14, W), wobble=False)
def target(): return svg(200, 200, ell(100, 100, 62, 62, "none", 13, W) + ell(100, 100, 15, 15, W, 0) + line("M100 14V60M100 140V186M14 100H60M140 100H186", 13, W), wobble=False)
def rocket(ink=OUT):
    b = shape("M30 20L10 4V62L32 78Z", "#E0483E", ink) + shape("M90 20L110 4V62L88 78Z", "#E0483E", ink)
    b += shape("M28 22Q28 8 60 8Q92 8 92 22V104Q92 142 60 170Q28 142 28 104Z", "#F2F4F8", ink) + flat("M74 10Q90 12 89 24V104Q88 138 62 164Q76 136 76 104Z", "#CBD3DF")
    b += shape("M30 112H90Q86 146 60 170Q34 146 30 112Z", "#E0483E", ink) + ell(60, 66, 17, 17, "#4FB9F2", IN if ink else 0) + ell(55, 60, 5, 5, WHITE, 0)
    return b
def flame(): return svg(100, 120, flat("M24 110Q8 70 34 44Q36 62 46 62Q42 28 58 6Q62 34 76 54Q92 80 76 110Z", FLAME) + flat("M36 112Q28 86 44 70Q46 82 52 82Q54 64 60 54Q74 80 66 112Z", "#FFE27A"), wobble=False)
at = lambda draw, w, h, x, y, wob=False: lambda: svg(w, h, group(draw(), f"translate({x} {y})"), wobble=wob)
THINGS = {"swap_ball": (at(swap_ball, 110, 110, 55, 55), 110, 110), "swirl": (swirl, 200, 200), "clock": (clock, 200, 200), "clock_hand": (clock_hand, 200, 200),
    "sentry_ball": (at(sentry_ball, 110, 110, 55, 55), 110, 110), "sentry_gun": (at(sentry_gun, 220, 114, 0, 0), 220, 114), "sentry_foot": (sentry_foot, 160, 120), "bolt": (bolt_part, 140, 80),
    "ant": (ant, 100, 84), "ant_wings": (ant_wings, 100, 84), "dome_bubble": (dome_bubble, 400, 400), "dome_net": (dome_net, 400, 400), "suit": (suit, 250, 200), "suit_lines": (suit_lines, 250, 200), "veil": (veil, 250, 206),
    "cloud": (cloud, 280, 170), "cloud_dark": (cloud_dark, 280, 170), "rainbow": (rainbow, 200, 100), "flip_ring": (flip_ring, 400, 400), "chevron": (chevron, 100, 100), "target": (target, 200, 200),
    "rocket": (at(rocket, 120, 180, 0, 2), 120, 180), "flame": (flame, 100, 120)}

# ---- icons: flat and chunky, no ink
YEL, YELD = "#F4F13A", "#C9C61E"
def blob(fill, dark=None, k=1):  # a simple slime from the front
    b = flat("M20 150C8 90 60 40 125 40C190 40 242 90 230 150C224 178 190 184 125 184C60 184 26 178 20 150Z", fill)
    if dark: b += flat("M22 156Q125 182 228 156C222 180 188 184 125 184C62 184 28 180 22 156Z", dark)
    return b
def eyes(x=125, y=104, s=1, pup=INK): return ell(x - 34 * s, y, 24 * s, 28 * s, WHITE, 0) + ell(x + 34 * s, y, 20 * s, 26 * s, WHITE, 0) + ell(x - 28 * s, y, 8 * s, 10 * s, pup, 0) + ell(x + 38 * s, y, 7 * s, 9 * s, pup, 0)
def arrow_arc(r, a0, a1, w, tone):
    x0, y0, x1, y1 = 140 + r * math.cos(a0), 140 + r * math.sin(a0), 140 + r * math.cos(a1), 140 + r * math.sin(a1); big = 1 if a1 - a0 > math.pi else 0
    t = a1 + math.pi / 2; head = f"M{x1+w*1.5*math.cos(t):.1f} {y1+w*1.5*math.sin(t):.1f}L{x1+w*1.25*math.cos(a1):.1f} {y1+w*1.25*math.sin(a1):.1f}L{x1-w*1.25*math.cos(a1):.1f} {y1-w*1.25*math.sin(a1):.1f}Z"
    return f'<path d="M{x0:.1f} {y0:.1f}A{r} {r} 0 {big} 1 {x1:.1f} {y1:.1f}" fill="none" stroke="{tone}" stroke-width="{w}"/>' + flat(head, tone)
def icon_swap_shot(): return icon(group(swap_ball(1.35, 0), "translate(140 140)") + arrow_arc(108, math.pi * 1.08, math.pi * 1.75, 24, VIOLET) + arrow_arc(108, math.pi * .08, math.pi * .75, 24, MINT))
def icon_rewind():
    face = ell(140, 140, 74, 74, "#F4FFF6", 0) + "".join(line(f"M{140+58*math.cos(a):.1f} {140+58*math.sin(a):.1f}L{140+66*math.cos(a):.1f} {140+66*math.sin(a):.1f}", 7, GREEND) for a in (k * math.pi / 2 for k in range(4))) + line("M140 96V140L168 156", 13, GREEND)
    return icon(face + group(arrow_arc(104, -math.pi * .35, math.pi * 1.15, 24, GREEN), "translate(280 0) scale(-1 1)"))
def icon_decoy(): return icon(group(blob("#F4F13A66") + eyes(), "translate(-18 20) scale(.92)").replace('#F4F13A66"', '#F4F13A" opacity=".42"') + group(blob(YEL, YELD) + eyes(), "translate(70 62) scale(.86)") + "".join(flat(f"M{x} {y-18}Q{x+3} {y-3} {x+18} {y}Q{x+3} {y+3} {x} {y+18}Q{x-3} {y+3} {x-18} {y}Q{x-3} {y-3} {x} {y-18}Z", GREEN) for x, y in ((40, 52), (222, 70), (34, 226))))
def icon_sentry(): return icon(group(flat("M66 26H94L100 78H60Z", SLATE) + flat("M22 118Q26 78 60 76H100Q134 78 138 118Z", STEELD), "translate(0 106) scale(1.15)") + group(sentry_gun(0), "translate(12 30) rotate(-10 70 57) scale(1.15)") + ell(94, 96, 12, 12, "#E0483E", 0) + group(bolt_part().split("</defs>")[1].replace("</svg>", ""), "translate(196 22) rotate(-10) scale(.55)"))
def icon_ant_swarm():
    wing = ell(38, 18, 10, 24, "#DDF4FF", 0, extra='transform="rotate(-28 40 40)"') + ell(54, 18, 9, 22, "#BCE6FA", 0, extra='transform="rotate(16 46 40)"')
    one = wing + ant_body(0); return icon("".join(group(one, t) for t in ("translate(20 44) scale(1.0)", "translate(160 20) scale(.86)", "translate(74 118) scale(1.5)")))
def icon_force_dome(): return icon(ell(140, 140, 112, 112, "#8E5BE0", 0, extra='opacity=".35"') + ell(140, 140, 108, 108, "none", 14, "#C9A9FF") + group(blob(YEL, YELD) + eyes(), "translate(78 88) scale(.5)") + line("M66 104A84 84 0 0 1 112 62", 13, WHITE) + flat("M252 40L206 58L222 74L196 100L208 112L234 86L250 102Z", ORANGE))
def icon_payback():
    head = flat("M46 92L52 22L112 58Z", "#2B2B45") + flat("M234 92L228 22L168 58Z", "#2B2B45") + group(blob("#2B2B45", "#1D1D31"), "translate(2 20) scale(1.1)")
    look = flat("M66 132Q104 118 126 150Q88 170 66 132Z", WHITE) + flat("M214 132Q176 118 154 150Q192 170 214 132Z", WHITE)
    return icon(flat(burst(140, 146, 138, 104, 12, 6, 0, .1), VIOLET) + head + look + line("M140 74V112M112 80L124 112M168 80L156 112M84 184L140 204L196 184", 9, "#C9A2FF"))
def icon_storm_cloud(): return icon(flat("M150 128L92 208H132L112 272L190 182H148L176 128Z", GOLD) + group(cloud_of("#7787A6", "#5B6A89", 1, 0).replace(f'stroke="{INK}"', 'stroke="none"'), "translate(2 6)"))
def icon_sky_beam():
    c = ("#F0504A", "#FF9A35", "#FFD945", "#4BCB62", "#42A5F5", "#A566EE")
    return icon("".join(flat(f"M{70+k*23.4:.1f} 12H{70+(k+1)*23.4+1:.1f}L{52+(k+1)*29.4+1:.1f} 262H{52+k*29.4:.1f}Z", x) for k, x in enumerate(c)) + group(blob(YEL, YELD) + eyes(), "translate(82 70) rotate(-10 125 110) scale(.48)") + line("M112 226L140 200L168 226M112 254L140 228L168 254", 13, WHITE))
def icon_phase():
    tail = "M20 150C8 90 60 40 125 40C190 40 242 90 230 150C230 190 224 210 214 232Q196 206 178 224Q160 240 142 220Q125 204 108 220Q90 240 72 224Q54 206 36 232C26 210 20 190 20 150Z"
    return icon(group(flat(tail, "#7FE9F7") + flat("M20 150C8 90 60 40 125 40C96 60 62 110 64 168Q62 200 54 214Q46 216 36 232C26 210 20 190 20 150Z", "#4CC8E0") + eyes(), "translate(28 0) scale(.9)") + flat("M4 236H92V262H4ZM188 236H276V262H188Z", "#9A6B43") + flat("M4 226H92V242H4ZM188 226H276V242H188Z", "#7ED957"))
def icon_upside_down(): return icon(ell(140, 140, 118, 118, "#FFC48C", 0) + group(blob(YEL, YELD) + eyes(), "translate(236 234) scale(-.8 -.8) translate(-5 40)") + line("M58 240L88 208L118 240M58 272L88 240L118 272", 0, WHITE) + "".join(line(f"M{x-20} {y+18}L{x} {y}L{x+20} {y+18}", 14, ORANGE) for x, y in ((52, 212), (52, 236), (228, 212), (228, 236), (140, 226), (140, 250))))
def icon_rocket_rain():
    r = lambda t: group(rocket(0) + flat("M34 14Q22 -20 42 -46Q48 -30 56 -34Q56 -56 66 -72Q82 -44 90 -30Q98 -8 88 14Z", FLAME) + flat("M46 14Q42 -8 56 -20Q62 -32 68 -38Q80 -10 74 14Z", "#FFE27A"), t)
    return icon(r("translate(30 66) rotate(14 60 90) scale(.62)") + r("translate(170 44) rotate(14 60 90) scale(.62)") + r("translate(92 86) rotate(14 60 90) scale(.92)"))
ICONS.update({"swap_shot": icon_swap_shot, "rewind": icon_rewind, "decoy": icon_decoy, "sentry": icon_sentry, "ant_swarm": icon_ant_swarm, "force_dome": icon_force_dome, "payback": icon_payback, "storm_cloud": icon_storm_cloud, "sky_beam": icon_sky_beam, "phase": icon_phase, "upside_down": icon_upside_down, "rocket_rain": icon_rocket_rain})
MOD_ICONS.update({n: .84 for n in ICONS})
FORMS.update({f"part_hand_{n}": (lambda d: lambda: svg(240, 240, group(d(), "translate(80 160)")))(d) for n, d in HANDS.items()})
FORMS.update({f"part_{n}": f for n, (f, w, h) in THINGS.items()})
MOD_PARTS.update({f"hand_{n}": (240, 240) for n in HANDS}); MOD_PARTS.update({n: (w, h) for n, (f, w, h) in THINGS.items()})
