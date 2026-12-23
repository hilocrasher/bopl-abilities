"""How each ability looks in a match: ink outlines, flat colour, and every transformed slime keeps its face."""
from ink import *
from icons import RED, REDD, GOLD, GOLDD

W, H = 600, 420
STEEL, STEELD, RUBBER = "#DCE4EA", "#8D99A4", "#3A3D42"
def form(body, under=""): return svg(W, H, under + body)
def glow(cx, cy, r, c="#7DF6FF", o=.9):
    i = f"g{int(cx)}_{int(cy)}_{int(r)}"
    return f'<radialGradient id="{i}"><stop offset=".25" stop-color="{c}" stop-opacity="{o}"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></radialGradient><circle cx="{cx}" cy="{cy}" r="{r}" fill="url(#{i})"/>'

def slime(c=PLAYER, brow=0, mouth="smile", dx=8, dy=3):
    """A Bopl-style slime about 300 x 240, feet at y=270."""
    b = shape("M52 270C22 272 10 248 32 234C48 224 50 208 56 190C74 118 124 66 200 66C284 66 332 120 344 190C347 210 352 224 366 234C386 250 370 272 342 270C322 268 314 256 298 261C278 267 274 279 250 277C226 275 222 260 200 261C178 262 172 279 148 277C124 275 120 262 100 262C80 262 74 269 52 270Z", c, 7)
    b += flat("M96 150Q120 104 166 90Q128 118 112 160Q98 168 96 150Z", WHITE, 'opacity=".45"')
    b += eye(192, 146, 33, 37, dx, dy, 8, brow, 1) + eye(270, 148, 28, 33, dx, dy, 7, brow, -1)
    if mouth == "smile": b += line("M208 210Q236 228 262 208", 6)
    m = ""
    if mouth == "yell": m += shape("M206 198Q240 172 272 194Q276 236 242 240Q210 238 206 198Z", "#7A0F1A", 6) + flat("M214 218Q240 204 268 216Q264 236 242 238Q220 236 214 218Z", "#F0222E") + flat("M212 194Q240 178 268 192L264 200Q240 190 216 202Z", WHITE)
    if mouth == "grit": m += shape("M202 196Q240 178 278 192Q282 214 274 222Q240 230 208 224Q198 212 202 196Z", WHITE, 6) + line("M202 208Q240 202 279 206M222 190V226M240 186V227M259 187V225", 4)
    b += group(m, "translate(-6 12)")
    return b

def plain(): return svg(400, 320, slime())

def repulsor():
    s = group(slime(brow=.75, mouth="grit"), "translate(-16 112) scale(.76)")
    arm = shape("M232 266C262 262 280 262 300 262L300 306C276 312 250 314 228 306Z", PLAYER, 7)
    glove = shape("M292 246Q318 238 346 244L350 320Q318 328 294 320Z", GOLD) + flat("M296 298L349 298L350 318Q318 326 296 318Z", GOLDD) + line("M292 246Q318 238 346 244L350 320Q318 328 294 320Z", 7)
    glove += shape("M344 240C342 206 350 172 366 158C378 150 390 158 390 170C398 158 414 160 414 176C424 170 434 178 432 192C432 220 430 268 420 300C408 322 372 326 348 316Z", RED)
    glove += flat("M424 196C426 236 420 270 408 300C418 292 428 240 428 200Z", REDD) + line("M390 170C386 186 385 200 386 214M414 176C411 192 410 206 410 218", 5) + flat("M368 160C377 154 387 160 387 170V178C380 172 370 172 362 178C363 170 364 164 368 160Z", GOLD) + shape("M352 262C338 244 336 222 346 212C358 206 364 220 372 236Z", GOLD, 6)
    palm = glow(428, 254, 56) + ell(424, 254, 15, 31, GOLD, 6) + ell(427, 254, 10, 23, CYAN, 0) + ell(429, 254, 6, 14, WHITE, 0)
    hand = group(arm + glove, "translate(-46 0)")
    beam = flat("M392 238L520 244V264L392 270Z", CYAN) + flat("M392 248L520 251V257L392 260Z", WHITE)
    rings = "".join(f'<ellipse cx="{x}" cy="254" rx="{r*.3}" ry="{r}" fill="none" stroke="{WHITE}" stroke-width="6"/>' for x, r in ((420, 34), (448, 25)))
    boom = glow(530, 254, 70, "#7DF6FF", .9) + shape(burst(526, 254, 62, 38, 10, 5, 8, .14), CYAN, 7) + flat(burst(526, 254, 41, 26, 9, 8, 0, .14), WHITE)
    return form(hand + s + beam + group(palm, "translate(-46 0)") + rings + boom)

def shield():
    def spin(r, a0, a1, w, o):
        p = [(300 + r*math.cos(math.radians(a)), 214 + r*math.sin(math.radians(a))) for a in (a0, a1)]
        return f'<path d="M{p[0][0]:.1f} {p[0][1]:.1f}A{r} {r} 0 0 1 {p[1][0]:.1f} {p[1][1]:.1f}" fill="none" stroke="{WHITE}" stroke-width="{w}" stroke-linecap="round" opacity="{o}"/>'
    b = spin(176, 128, 206, 11, .95) + spin(198, 140, 190, 8, .6) + spin(176, 34, 66, 9, .8)
    disc = shape("M322 58A148 148 0 1 1 321.9 58Z", PLAYER, 9) + ell(322, 206, 117, 117, STEEL, 6) + flat("M239 289A117 117 0 0 0 405 289L388 272A93 93 0 0 1 256 272Z", STEELD) + ell(322, 206, 117, 117, "none", 6) + ell(322, 206, 88, 88, PLAYER, 6)
    disc += "".join(ell(322 + 133*math.cos(a), 206 + 133*math.sin(a), 6, 6, INK, 0) for a in (math.pi/4 + k*math.pi/2 for k in range(4)))
    disc += flat("M232 104Q252 86 274 77L280 90Q258 99 242 114Z", WHITE, 'opacity=".9"') + flat("M254 128Q266 117 280 111L285 121Q272 127 262 137Z", WHITE)
    face = eye(288, 190, 27, 30, 6, 5, 7, .85, 1) + eye(356, 190, 27, 30, 2, 5, 7, .85, -1) + shape("M286 242Q322 226 358 240Q360 262 352 266Q322 272 292 266Q284 258 286 242Z", WHITE, 5) + line("M303 237V268M322 233V270M341 235V268", 4)
    clang = shape(burst(478, 92, 68, 29, 8, 11, 12, .2), "#FFE53B", 7) + flat(burst(478, 92, 39, 18, 8, 11, 12, .2), WHITE)
    return form(b + clang + group(disc + face, "translate(-22 8) rotate(-9 322 206)"))

def baton(t, live=True):
    s = shape("M-13 -86H13V70Q0 80 -13 70Z", RUBBER, 7) + flat("M-9 -82H-3V68H-9Z", "#70767E") + shape("M-17 18H17V78Q0 90 -17 78Z", "#232529", 6) + line("M-14 34H14M-14 52H14", 6, CYAN)
    s += (glow(0, -98, 52) if live else "") + shape("M-17 -122Q0 -138 17 -122V-84Q0 -74 -17 -84Z", CYAN, 7) + flat("M-8 -116Q0 -124 8 -116V-92Q0 -86 -8 -92Z", WHITE)
    return group(s, t)

def batons():
    lines = "".join(line(d, 8, WHITE, f'opacity="{o}"') for d, o in (("M20 170H92", .9), ("M-2 226H60", .7), ("M24 284H84", .9), ("M6 330H50", .5)))
    body = group(slime(brow=.8, mouth="yell", dx=10), "translate(70 128) skewX(-14) scale(.8) translate(30 0)")
    sm = arc_smear(300, 236, 164, 232, -88, 34)
    smear = flat(sm, CYAN, 'opacity=".55"') + flat(arc_smear(300, 236, 190, 226, -70, 34), "#A9FAFF") + flat(arc_smear(300, 236, 206, 220, -48, 34), WHITE)
    z = "".join(shape(bolt(*p, 4, 13, 14, k + 2, .3), WHITE, 5) for k, p in enumerate(((470, 86, 512, 46), (528, 176, 580, 160), (520, 286, 566, 318))))
    hands = shape("M334 288C356 276 384 284 388 306C388 326 356 334 336 322Z", PLAYER, 7)
    back = baton("translate(100 196) rotate(-58) scale(.7)") + shape("M118 212C98 204 96 226 112 236C124 242 138 236 140 226Z", PLAYER, 7)
    return form(lines + back + smear + body + baton("translate(410 316) rotate(98) scale(.92)") + hands + z)

def bow():
    lim = "M34 262C44 196 96 130 170 112C202 104 238 104 270 112C344 130 396 196 406 262C414 276 430 270 432 282C434 298 412 306 394 296C376 286 372 268 366 250C350 212 316 188 276 180C240 173 200 173 164 180C124 188 90 212 74 250C68 268 64 286 46 296C28 306 6 298 8 282C10 270 26 276 34 262Z"
    s = line("M46 290L220 372L394 290", 5) + shape(lim, PLAYER, 8)
    s += eye(176, 146, 23, 22, 5, 3, 6.5, .8, 1, sw=5) + eye(264, 146, 23, 22, -5, 3, 6.5, .8, -1, sw=5)
    s += line("M82 196L104 222M116 164L132 194M358 196L336 222M324 164L308 194", 6)
    def arrow(kind, L=300):
        a = shape(f"M-8 0H8V{L}H-8Z", PLAYER, 6) + shape(f"M-8 {L-22}L-32 {L+2}V{L+24}L0 {L+4}L32 {L+24}V{L+2}L8 {L-22}Z", PLAYER, 6)
        return a + group(inktip(kind), "rotate(-90) translate(-4 0)")
    return form(group(s, "") + group(arrow("explosive"), "translate(220 86)") + group(arrow("fire", 190), "translate(482 104) scale(.82)") + group(arrow("gravity", 190), "translate(548 104) scale(.82)"))

def inktip(kind):
    if kind == "explosive": return shape(burst(36, 0, 50, 30, 9, 4, 0, .1), "#FFE08A", 6) + ell(36, 0, 25, 25, "#E5383B", 6) + ell(29, -8, 7, 5, WHITE, 0)
    if kind == "fire": return glow(36, 0, 62, "#FF9A3D", .8) + shape("M86 0C86 24 64 36 42 32C26 30 8 38 -16 28C-4 20 -6 12 -28 4C-10 2 -10 -6 -22 -20C-2 -14 2 -22 0 -42C16 -28 30 -36 48 -31C70 -26 86 -18 86 0Z", "#FF6A13", 6) + flat("M74 0C74 14 60 21 46 18C32 16 24 20 10 15C16 10 12 5 2 2C12 0 12 -5 8 -13C18 -9 22 -12 26 -21C34 -15 40 -18 50 -17C64 -14 74 -10 74 0Z", "#FFD23F") + ell(54, 0, 11, 9, WHITE, 0)
    return glow(36, 0, 58, "#A56BFF", .9) + ell(36, 0, 34, 34, "#6A25D9", 6) + line("M36 0m-12 0a12 12 0 0 1 24 0a19 19 0 0 1 -38 0a26 26 0 0 1 40 -20", 6, "#D9B8FF")

def mjolnir():
    sky = flat(bolt(392, -30, 304, 96, 5, 26, 46, 9, .6), "#7DF6FF", 'opacity=".55" filter="url(#glow)"') + shape(bolt(392, -30, 304, 96, 5, 26, 38, 9, .6), "#BDFBFF", 7) + flat(bolt(392, -30, 304, 96, 5, 26, 15, 9, .6), WHITE)
    handle = shape("M272 246H328V376Q300 386 272 376Z", "#8A5733", 7) + line("M275 292L325 272M275 324L325 304M275 356L325 336", 7) + shape("M260 372Q300 360 340 372V394Q300 408 260 394Z", STEELD, 7)
    head = shape("M150 92H450L478 118V228L450 254H150L122 228V118Z", PLAYER, 9)
    cap = lambda s: shape(f"M{300-s*150} 92L{300-s*178} 118V228L{300-s*150} 254H{300-s*118}V92Z", STEEL, 8) + flat(f"M{300-s*174} 196H{300-s*122}V250H{300-s*149}L{300-s*174} 227Z", STEELD)
    head += cap(1) + cap(-1) + line("M150 92H450L478 118V228L450 254H150L122 228V118ZM182 92V254M418 92V254", 8)
    face = eye(262, 164, 31, 34, 5, 6, 8, .95, 1) + eye(342, 164, 31, 34, -5, 6, 8, .95, -1) + line("M270 228Q300 212 334 226", 7)
    z = "".join(shape(bolt(*p, 4, 12, 15, k + 3, .3), "#BDFBFF", 5) for k, p in enumerate(((112, 150, 50, 112), (116, 230, 58, 268), (488, 140, 552, 110), (486, 236, 548, 282))))
    return form(glow(300, 172, 250, "#BDFBFF", .55) + z + handle + group(head + face, "") + sky)

def hulk(owner=PLAYER):
    G, GD, GL = "#3DBB2F", "#2A8F22", "#74E35C"
    body = "M92 356C58 360 40 330 62 308C78 292 74 262 80 224C94 118 176 44 300 44C424 44 506 118 520 224C526 262 522 292 538 308C560 330 542 360 508 356C486 354 478 340 456 346C430 354 424 366 392 364C362 362 354 346 326 348C300 350 290 366 258 364C226 362 218 346 190 346C162 346 126 354 92 356Z"
    b = shape(body, owner, 44, owner) + shape(body, G, 9) + flat("M500 210C512 262 508 296 526 314C540 330 530 348 508 346C488 344 478 332 456 338C444 341 436 345 428 349C470 300 480 250 470 160Q492 180 500 210Z", GD)
    b += flat("M150 120Q186 80 240 66Q196 100 170 142Q146 150 150 120Z", GL)
    b += eye(240, 176, 42, 34, 9, 6, 9, 1.05, 1, 7) + eye(360, 176, 42, 34, -9, 6, 9, 1.05, -1, 7)
    b += shape("M176 116Q236 118 300 158Q364 118 424 116Q436 134 420 148Q360 146 300 186Q240 146 180 148Q164 134 176 116Z", GD, 8)
    b += shape("M220 250Q300 220 380 250Q392 292 372 306Q300 322 228 306Q208 292 220 250Z", "#7A0F1A", 8) + shape("M226 254Q300 228 374 254L370 272Q300 256 230 272Z", WHITE, 5) + shape("M230 302Q300 288 370 302Q300 318 230 302Z", WHITE, 5) + line("M262 245V264M300 240V261M338 245V264", 4)
    fist = lambda x, s: group(shape("M-58 -34Q-52 -62 -10 -62Q46 -64 60 -30Q70 22 44 50Q0 66 -44 50Q-68 20 -58 -34Z", owner, 40, owner) + shape("M-58 -34Q-52 -62 -10 -62Q46 -64 60 -30Q70 22 44 50Q0 66 -44 50Q-68 20 -58 -34Z", G, 8) + line("M-22 14V50M8 16V54M36 10V46", 6) + flat("M-44 -30Q-34 -48 -6 -50Q-22 -38 -28 -24Z", GL), f"translate({x} 330) scale({s} 1)")
    puff = "".join(ell(x, y, r, r * .8, WHITE, 6) for x, y, r in ((22, 384, 26), (62, 396, 22), (538, 396, 22), (578, 384, 26)))
    crack = line("M150 404L190 396L214 410L262 400M340 402L382 412L410 398L456 406", 7)
    return form(group(b + crack + puff + fist(86, 1) + fist(514, -1), "translate(33 22) scale(.89)"))

FORMS = {"slime": plain, "repulsor": repulsor, "shield": shield, "batons": batons, "bow": bow, "mjolnir": mjolnir, "hulk_smash": hulk}
