"""How each ability looks in a match. Rules taken from studying Bopl's style:
thin clean ink outlines on characters and objects, flat colour with no shine, and NO outline on effects.
Forms named part_* are the pieces drawn on top of the game's own animated slime."""
from ink import *
from icons import RED, REDD, GOLD, GOLDD

W, H = 600, 420
STEEL, STEELD, RUBBER, ICE = "#DCE4EA", "#8D99A4", "#3A3D42", "#8DF8FF"
def form(body): return svg(W, H, body)
def glow(cx, cy, r, c=ICE, o=.8):
    i = f"g{int(cx)}_{int(cy)}_{int(r)}"
    return f'<radialGradient id="{i}"><stop offset=".2" stop-color="{c}" stop-opacity="{o}"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></radialGradient><circle cx="{cx}" cy="{cy}" r="{r}" fill="url(#{i})"/>'
def zap(x0, y0, x1, y1, n=5, amp=16, w=16, seed=1, taper=.25):
    """Lightning: cyan edge, white core, no ink."""
    return flat(bolt(x0, y0, x1, y1, n, amp, w, seed, taper), CYAN) + flat(bolt(x0, y0, x1, y1, n, amp, w * .45, seed, taper), WHITE)
def star(cx, cy, r, c, seed=5, n=11):
    return flat(burst(cx, cy, r, r * .5, n, seed, 8, .3), c) + flat(burst(cx, cy, r * .66, r * .34, n, seed + 3, 0, .3), WHITE)
def tilted(cx, cy, a, **k): return group(eye(cx, cy, **k), f"rotate({a} {cx} {cy})")

def slime(mouth="smile", angry=0):
    """Our own Bopl-style slime, for previews only. In a match the game's own slime is used."""
    b = shape("M66 262C44 266 42 244 62 239C78 235 86 228 84 218C56 190 50 148 72 110C98 66 150 48 202 50C264 52 314 86 328 136C336 172 322 200 290 214C282 222 288 230 298 238C306 252 290 263 272 256C250 248 238 252 222 262C200 274 184 268 168 258C150 248 132 250 112 261C98 268 82 262 66 262Z", PLAYER)
    b += eye(160, 134, 45, 48, 12, -8, 9, angry, 1) + tilted(270, 122, -24, rx=25, ry=41, dx=5, dy=-8, pr=8, brow=angry * .8, side=-1)
    if mouth == "smile": return b + shape("M208 168Q226 176 244 164Q246 196 228 198Q208 196 208 168Z", "#D9707A", IN) + flat("M211 171Q226 177 242 168L241 177Q226 184 212 180Z", WHITE)
    return b + shape("M204 178Q230 160 256 174Q262 212 234 218Q206 214 204 178Z", "#D9707A", IN) + flat("M208 179Q230 165 253 176L251 185Q230 177 210 189Z", WHITE)
def plain(): return svg(400, 320, slime())

def glove():
    """Side view, palm to the right. Wrist at 0,0."""
    g = shape("M-52 -34Q-24 -42 2 -36L6 36Q-24 44 -48 36Z", GOLD) + flat("M-49 12L4 12L5 33Q-24 41 -46 33Z", GOLDD) + shape("M-52 -34Q-24 -42 2 -36L6 36Q-24 44 -48 36Z", "none")
    g += shape("M0 -40C-2 -74 6 -108 22 -122C34 -130 46 -122 46 -110C54 -122 70 -120 70 -104C80 -110 90 -102 88 -88C88 -60 86 -12 76 20C64 42 28 46 4 36Z", RED)
    g += flat("M80 -84C82 -44 76 -10 64 18C74 12 84 -40 84 -80Z", REDD) + flat("M24 -120C33 -126 43 -120 43 -110V-102C36 -108 26 -108 18 -102C19 -110 20 -116 24 -120Z", GOLD)
    g += line("M46 -110C42 -94 41 -80 42 -66M70 -104C67 -88 66 -74 66 -62") + shape("M8 -18C-6 -36 -8 -58 2 -68C14 -74 20 -60 28 -44Z", GOLD)
    return g + ell(80, -26, 15, 31, GOLD) + ell(83, -26, 10, 23, CYAN, 0) + ell(85, -26, 6, 14, WHITE, 0)
def blast(x0, x1, y):
    b = glow(x0 + 4, y, 46) + flat(f"M{x0} {y-9}L{x1} {y-6}V{y+6}L{x0} {y+9}Z", CYAN) + flat(f"M{x0} {y-4}L{x1} {y-3}V{y+3}L{x0} {y+4}Z", WHITE)
    return b + "".join(f'<ellipse cx="{x0+d}" cy="{y}" rx="{r*.3}" ry="{r}" fill="none" stroke="{WHITE}" stroke-width="5"/>' for d, r in ((26, 32), (54, 23)))
def repulsor():
    return form(group(slime("yell", .75), "translate(-20 126) scale(.76)") + group(glove(), "translate(282 300) scale(.9)") + blast(364, 520, 277) + glow(524, 277, 76, o=.9) + star(524, 277, 66, CYAN))

def shield():
    def spin(r, a0, a1, w, o):
        p = [(300 + r*math.cos(math.radians(a)), 214 + r*math.sin(math.radians(a))) for a in (a0, a1)]
        return f'<path d="M{p[0][0]:.1f} {p[0][1]:.1f}A{r} {r} 0 0 1 {p[1][0]:.1f} {p[1][1]:.1f}" fill="none" stroke="{WHITE}" stroke-width="{w}" stroke-linecap="round" opacity="{o}"/>'
    disc = shape("M322 58A148 148 0 1 1 321.9 58Z", PLAYER, 7) + ell(322, 206, 118, 118, STEEL) + flat("M239 289A117 117 0 0 0 405 289L389 273A94 94 0 0 1 255 273Z", STEELD) + ell(322, 206, 118, 118, "none") + ell(322, 206, 92, 92, PLAYER)
    disc += "".join(ell(322 + 133*math.cos(a), 206 + 133*math.sin(a), 5, 5, INK, 0) for a in (math.pi/4 + k*math.pi/2 for k in range(4)))
    face = eye(284, 188, 32, 33, 9, 3, 7, .85, 1) + tilted(360, 188, -8, rx=25, ry=31, dx=0, dy=3, pr=6.5, brow=.85, side=-1)
    face += shape("M280 240Q322 250 366 232Q362 270 330 274Q288 274 280 240Z", WHITE) + line("M300 246L304 270M322 247V275M344 242L340 272", 3.5)
    return form(spin(172, 128, 206, 10, .95) + spin(192, 140, 190, 7, .6) + spin(172, 34, 66, 8, .8) + star(474, 92, 62, "#FFE53B", 11, 9) + group(disc + face, "translate(-22 8) rotate(-9 322 206)"))

def shield_whole():
    """The shield as one picture. The game's slime shader recolours green but leaves plain greys alone, so the steel is neutral grey."""
    light, dark = "#E6E6E6", "#A0A0A0"
    d = shape("M322 58A148 148 0 1 1 321.9 58Z", PLAYER, 7) + ell(322, 206, 118, 118, light) + flat("M239 289A117 117 0 0 0 405 289L389 273A94 94 0 0 1 255 273Z", dark)
    d += ell(322, 206, 118, 118, "none") + ell(322, 206, 92, 92, PLAYER) + "".join(ell(322 + 105*math.cos(a), 206 + 105*math.sin(a), 5, 5, INK, 0) for a in (math.pi/4 + k*math.pi/2 for k in range(4)))
    d += eye(284, 188, 32, 33, 9, 3, 7, .85, 1) + tilted(360, 188, -8, rx=25, ry=31, dx=0, dy=3, pr=6.5, brow=.85, side=-1)
    d += shape("M280 240Q322 250 366 232Q362 270 330 274Q288 274 280 240Z", WHITE) + line("M300 246L304 270M322 247V275M344 242L340 272", 3.5)
    return svg(320, 320, group(d, "translate(-162 -46)"))
def pointer():
    """A plain white chevron that points right. No outline, like the game's effects."""
    return svg(120, 120, flat("M34 14Q40 8 48 14L92 54Q98 60 92 66L48 106Q40 112 34 106Q30 100 36 92L62 60L36 28Q30 20 34 14Z", WHITE))

def baton():
    """Upright baton, grip at the bottom, about 210 tall, centred on 0,0."""
    s = shape("M-13 -86H13V70Q0 80 -13 70Z", RUBBER) + flat("M-9 -82H-3V68H-9Z", "#70767E") + shape("M-17 18H17V78Q0 90 -17 78Z", "#232529") + line("M-14 34H14M-14 52H14", 6, CYAN)
    return s + glow(0, -98, 48) + shape("M-17 -122Q0 -138 17 -122V-84Q0 -74 -17 -84Z", CYAN) + flat("M-8 -116Q0 -124 8 -116V-92Q0 -86 -8 -92Z", WHITE)
def swipe(cx, cy, k=1):
    a = lambda r0, r1, a0, a1: arc_smear(cx, cy, r0 * k, r1 * k, a0, a1)
    z = "".join(zap(cx + x0*k, cy + y0*k, cx + x1*k, cy + y1*k, 3, 11, 12, n + 2) for n, (x0, y0, x1, y1) in enumerate(((170, -150, 214, -192), (228, -62, 284, -78), (222, 48, 268, 82))))
    return flat(a(164, 232, -88, 34), CYAN, 'opacity=".55"') + flat(a(190, 226, -70, 34), "#A9FAFF") + flat(a(206, 220, -48, 34), WHITE) + z
def batons():
    lines = "".join(line(d, 7, WHITE, f'opacity="{o}"') for d, o in (("M20 190H92", .9), ("M-2 246H60", .7), ("M24 300H84", .9)))
    hand = lambda x, y: shape(f"M{x-28} {y}C{x-26} {y-22} {x+20} {y-24} {x+26} {y-2}C{x+28} {y+20} {x-20} {y+26} {x-28} {y}Z", PLAYER)
    return form(lines + group(baton(), "translate(112 208) rotate(-58) scale(.7)") + hand(136, 226) + swipe(300, 236) + group(slime("yell", .8), "translate(78 130) skewX(-14) scale(.78) translate(34 0)") + group(baton(), "translate(414 316) rotate(98) scale(.92)") + hand(356, 304))

def inktip(kind):
    if kind == "explosive": return shape("M8 -13L-2 -20V20L8 13Z", GOLD) + ell(34, 0, 27, 27, "#E5383B", OUT) + shape("M59 -9L82 0L59 9Z", "#363636") + line("M34 -27V27", 4) + ell(24, -10, 5, 4, WHITE, 0)
    if kind == "fire": return glow(36, 0, 58, "#FF9A3D", .7) + flat("M86 0C86 24 64 36 42 32C26 30 8 38 -16 28C-4 20 -6 12 -28 4C-10 2 -10 -6 -22 -20C-2 -14 2 -22 0 -42C16 -28 30 -36 48 -31C70 -26 86 -18 86 0Z", "#FF6A13") + flat("M74 0C74 14 60 21 46 18C32 16 24 20 10 15C16 10 12 5 2 2C12 0 12 -5 8 -13C18 -9 22 -12 26 -21C34 -15 40 -18 50 -17C64 -14 74 -10 74 0Z", "#FFD23F") + ell(54, 0, 11, 9, WHITE, 0)
    return glow(34, 0, 56, "#A56BFF", .8) + ell(34, 0, 31, 31, "#6A25D9", OUT) + line("M34 0m-11 0a11 11 0 0 1 22 0a17 17 0 0 1 -34 0a23 23 0 0 1 36 -18", 5, "#D9B8FF")
def arrow(kind, L=300):
    return shape(f"M-8 0H8V{L}H-8Z", PLAYER) + shape(f"M-8 {L-22}L-30 {L+2}V{L+24}L0 {L+4}L30 {L+24}V{L+2}L8 {L-22}Z", PLAYER) + group(inktip(kind), "rotate(-90) translate(-4 0)")
def bow():
    lim = "M34 262C44 196 96 130 170 112C202 104 238 104 270 112C344 130 396 196 406 262C414 276 430 270 432 282C434 298 412 306 394 296C376 286 372 268 366 250C350 212 316 192 276 186C240 182 200 182 164 186C124 192 90 212 74 250C68 268 64 286 46 296C28 306 6 298 8 282C10 270 26 276 34 262Z"
    s = line("M46 290L220 372L394 290", 4) + shape(lim, PLAYER)
    s += eye(170, 148, 28, 25, 7, 3, 6.5, .8, 1) + tilted(266, 148, -6, rx=23, ry=24, dx=-5, dy=3, pr=6, brow=.8, side=-1) + line("M80 200L100 224M112 170L128 196M360 200L340 224M328 170L312 196", 4)
    return form(s + group(arrow("explosive"), "translate(220 86)") + group(arrow("fire", 190), "translate(482 104) scale(.82)") + group(arrow("gravity", 190), "translate(548 104) scale(.82)"))

def mjolnir():
    handle = shape("M272 246H328V376Q300 386 272 376Z", "#8A5733") + line("M275 292L325 272M275 324L325 304M275 356L325 336") + shape("M260 372Q300 360 340 372V394Q300 408 260 394Z", STEELD)
    out = "M150 92H450L478 118V228L450 254H150L122 228V118Z"
    cap = lambda s: flat(f"M{300-s*150} 92L{300-s*178} 118V228L{300-s*150} 254H{300-s*118}V92Z", STEEL) + flat(f"M{300-s*177} 200H{300-s*119}V253H{300-s*149}L{300-s*177} 227Z", STEELD)
    head = shape(out, PLAYER) + cap(1) + cap(-1) + line(out + "M182 92V254M418 92V254", OUT)
    face = eye(256, 162, 35, 36, 9, 5, 8, .9, 1) + tilted(346, 164, -6, rx=28, ry=34, dx=-4, dy=5, pr=7.5, brow=.9, side=-1) + line("M268 230Q300 214 338 228", 5)
    z = "".join(zap(*p, 4, 13, 14, k + 3) for k, p in enumerate(((112, 150, 46, 110), (116, 230, 54, 270), (488, 140, 556, 108), (486, 236, 550, 284))))
    return form(glow(300, 172, 230, ICE, .4) + z + handle + head + face + zap(392, -40, 304, 98, 5, 26, 40, 9, .55))

def hammer_head():
    """The head in the player's colour with neutral grey ends, which the slime shader leaves alone."""
    light, dark = "#E6E6E6", "#A0A0A0"
    out = "M150 92H450L478 118V228L450 254H150L122 228V118Z"
    cap = lambda s: flat(f"M{300-s*150} 92L{300-s*178} 118V228L{300-s*150} 254H{300-s*118}V92Z", light) + flat(f"M{300-s*177} 200H{300-s*119}V253H{300-s*149}L{300-s*177} 227Z", dark)
    head = shape(out, PLAYER) + cap(1) + cap(-1) + line(out + "M182 92V254M418 92V254", OUT)
    face = eye(256, 162, 35, 36, 9, 5, 8, .9, 1) + tilted(346, 164, -6, rx=28, ry=34, dx=-4, dy=5, pr=7.5, brow=.9, side=-1) + line("M268 230Q300 214 338 228", 5)
    return svg(400, 360, group(head + face, "translate(-100 -62)"))
def hammer_handle():
    h = shape("M272 240H328V376Q300 386 272 376Z", "#8A5733") + line("M275 292L325 272M275 324L325 304M275 356L325 336") + shape("M260 372Q300 360 340 372V394Q300 408 260 394Z", STEELD)
    return svg(400, 360, group(h, "translate(-100 -62)"))

HULK, HULKD = "#3DBB2F", "#2A8F22"
HULKBODY = "M104 356C66 362 52 330 74 312C92 298 98 288 92 270C64 220 72 146 124 98C176 54 242 40 306 42C390 44 470 78 504 142C532 196 528 240 508 272C504 290 512 300 528 312C548 332 532 362 496 356C474 352 462 340 440 346C414 354 408 366 380 364C352 362 344 346 318 348C292 350 282 366 252 364C222 362 212 346 184 346C156 346 134 352 104 356Z"
HULKFIST = "M-58 -34Q-52 -62 -10 -62Q46 -64 60 -30Q70 22 44 50Q0 66 -44 50Q-68 20 -58 -34Z"
def hulk_skin():
    b = shape(HULKBODY, HULK) + eye(228, 178, 52, 42, 14, 5, 9, 1.0, 1) + tilted(368, 178, -4, rx=41, ry=39, dx=-10, dy=5, pr=8.5, brow=1.0, side=-1)
    b += shape("M160 112Q236 114 300 160Q362 118 430 116Q444 134 428 148Q362 146 302 188Q234 144 164 146Q146 130 160 112Z", HULKD)
    return b + shape("M214 252Q300 224 386 250Q396 292 374 306Q300 322 226 306Q202 292 214 252Z", "#7A2A33") + shape("M221 256Q300 232 379 254L374 273Q300 257 226 275Z", WHITE, 3.5) + shape("M229 303Q300 288 370 302Q300 317 229 303Z", WHITE, 3.5) + line("M260 247V267M300 242V263M340 247V266", 3.5)
def hulk_fist(): return shape(HULKFIST, HULK) + line("M-22 14V50M8 16V54M36 10V46")
def hulk_rim(d): return shape(d, PLAYER, 27, PLAYER)
def pancake():
    """A flattened slime: dazed eyes, tongue out. In the player's colour, so it can only use plain greys next to that."""
    b = shape("M40 146C10 150 8 118 40 112C58 82 120 60 200 60C280 60 342 82 360 112C392 118 390 150 360 146C330 160 300 148 270 156C236 166 214 152 186 158C150 166 130 150 104 156C80 160 60 152 40 146Z", PLAYER)
    x = lambda cx, cy, r: line(f"M{cx-r} {cy-r*.7}L{cx+r} {cy+r*.7}M{cx+r} {cy-r*.7}L{cx-r} {cy+r*.7}", 8)
    return svg(400, 200, b + x(140, 98, 18) + x(250, 98, 18) + line("M170 128Q196 114 222 128", 6))
def puff(): return svg(140, 140, "".join(ell(x, y, r, r, WHITE, 0) for x, y, r in ((52, 60, 34), (88, 54, 30), (92, 88, 30), (54, 92, 28), (70, 74, 34))))

def hulk(owner=PLAYER):
    fist = lambda x, s: group(shape(HULKFIST, owner, 27, owner) + hulk_fist(), f"translate({x} 330) scale({s} 1)")
    puffs = "".join(ell(x, y, r, r * .8, WHITE) for x, y, r in ((22, 384, 26), (62, 396, 22), (538, 396, 22), (578, 384, 26)))
    return form(group(shape(HULKBODY, owner, 30, owner) + hulk_skin() + line("M160 404L200 396L224 410L270 400M340 402L382 412L410 398L450 406") + puffs + fist(86, 1) + fist(514, -1), "translate(33 22) scale(.89)"))

FORMS = {"slime": plain, "repulsor": repulsor, "shield": shield, "batons": batons, "bow": bow, "mjolnir": mjolnir, "hulk_smash": hulk,
         "part_glove": lambda: svg(240, 240, group(glove(), "translate(80 160)")), "part_hammer": hammer_head, "part_hammer_handle": hammer_handle, "part_hulk_body": lambda: svg(640, 440, group(hulk_skin(), "translate(20 20)")), "part_hulk_rim": lambda: svg(640, 440, group(hulk_rim(HULKBODY), "translate(20 20)")),
         "part_hulk_fist": lambda: svg(180, 180, group(hulk_fist(), "translate(90 96)")), "part_hulk_fist_rim": lambda: svg(180, 180, group(hulk_rim(HULKFIST), "translate(90 96)")),
         "part_pancake": pancake, "part_bang": lambda: svg(300, 300, star(150, 150, 118, "#FFE53B", 11, 9)), "part_puff": puff, "part_pull": lambda: svg(400, 400, ell(200, 200, 188, 188, "none", 0, extra='stroke="#fff" stroke-width="10"')),
         "part_well": lambda: svg(220, 220, glow(110, 110, 104, "#A56BFF", .7) + ell(110, 110, 62, 62, "#6A25D9", OUT) + line("M110 110m-20 0a20 20 0 0 1 40 0a32 32 0 0 1 -64 0a44 44 0 0 1 74 -31", 8, "#D9B8FF") + ell(110, 110, 8, 8, WHITE, 0)),
         **{f"part_tip_{k}": (lambda k=k: svg(140, 140, group(inktip(k), "translate(70 110) rotate(-90)"))) for k in ("explosive", "fire", "gravity")},
         "part_spark": lambda: svg(140, 140, zap(12, 104, 128, 30, 5, 15, 15, 4) + zap(52, 18, 92, 124, 4, 11, 10, 9)), "part_baton": lambda: svg(120, 260, group(baton(), "translate(60 156)")),
         "part_swipe": lambda: svg(320, 460, swipe(20, 236)), "part_beam": lambda: svg(300, 120, blast(40, 296, 60)),
         "part_shield": shield_whole, "part_pointer": pointer,
         "part_ring": lambda: svg(120, 120, f'<ellipse cx="60" cy="60" rx="17" ry="54" fill="none" stroke="{WHITE}" stroke-width="7"/>'),
         "part_orb": lambda: svg(200, 200, glow(100, 100, 98, CYAN, .75) + ell(100, 100, 46, 46, CYAN, 0) + ell(100, 100, 29, 29, WHITE, 0))}
