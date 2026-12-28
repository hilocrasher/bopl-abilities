"""Drawings for the Stark and Military weapons. All of it our own: no logos, no film designs."""
import math
import night
from ink import *
from icons import icon, rr, RED, REDD, GOLD, GOLDD
from night import hand_of, STEEL, STEELD, SLATE, SLATED, eyes, blob, YEL, YELD, bolt_mark
from extras import FLAME

GLOW, GLOWD, ICE = "#7DEBFF", "#2FB8E6", "#E6FDFF"
OLIVE, OLIVED, KHAKI, KHAKID, WOOD, WOODD = "#7E8F4B", "#5A6833", "#C9B26A", "#A08B48", "#C08F54", "#94683A"
HOT, WARM, EMBER = "#FFE27A", "#FFA531", "#F2562C"
K = f'stroke="{INK}" stroke-width="{IN}"'
def ring(x, y, r, w, c, extra=""): return f'<circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="{c}" stroke-width="{w}" {extra}/>'
def soft(i, d=9): return f'<filter id="{i}" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="{d}"/></filter>'
def lamp(x, y, r, ink=IN):
    """A round light with eight teeth around it."""
    b = ell(x, y, r, r, "#3E5266" if ink else GLOWD, ink)
    b += "".join(line(f"M{x+r*.62*math.cos(a):.1f} {y+r*.62*math.sin(a):.1f}L{x+r*.84*math.cos(a):.1f} {y+r*.84*math.sin(a):.1f}", r * .2, GLOW) for a in (k * math.pi / 4 for k in range(8)))
    return b + ell(x, y, r * .5, r * .5, ICE, 0) + ring(x, y, r * .5, r * .12, GLOW)

# ---- the suit, sized to a slime of 270 by 200
def suit_helmet():
    b = shape("M10 122C6 52 46 8 112 8C178 8 218 52 214 122Q164 140 112 136Q60 140 10 122Z", RED) + flat("M18 122Q62 134 112 130Q164 134 206 120Q202 134 198 134Q160 142 112 140Q60 142 26 133Z", REDD)
    b += shape("M44 126C36 74 58 46 112 46C166 46 188 74 180 126Q146 136 112 132Q78 136 44 126Z", GOLD, IN) + flat("M48 124C58 130 90 128 112 126Q148 130 177 122Q178 126 176 128Q146 137 112 133Q78 137 48 128Z", GOLDD)
    for s in (1, -1): b += group(shape("M9 0L46 -15Q53 2 43 12L18 13Q8 11 9 0Z", ICE, IN), f"translate(112 96) scale({s} 1)")
    return svg(224, 150, b + line("M112 12V44", 8, GOLD) + line("M34 60Q48 26 82 18", 7, "#FF8A78", 'opacity=".8"'), wobble=False)
def pad(): return shape("M12 24Q38 2 72 16Q84 52 66 86Q34 98 10 78Q2 48 12 24Z", RED) + flat("M12 66Q38 82 74 66Q72 80 64 84Q34 94 13 77Z", REDD) + shape("M22 34Q42 20 62 28L60 46Q42 40 24 52Z", GOLD, IN)
def suit_side_l(): return svg(90, 100, pad(), wobble=False)
def suit_side_r(): return svg(90, 100, group(pad(), "translate(90 0) scale(-1 1)"), wobble=False)
def suit_core(): return svg(130, 90, shape("M10 20Q65 2 120 20Q118 66 88 84Q65 90 42 84Q12 66 10 20Z", RED) + flat("M18 52Q65 74 112 52Q104 72 86 81Q65 87 44 81Q26 72 18 52Z", REDD) + lamp(65, 45, 27), wobble=False)
def boots():
    one = shape("M8 8H64Q70 34 78 50Q80 72 72 78H10Q2 72 4 50Z", RED) + shape("M2 62H82V80Q42 90 2 80Z", GOLD, IN) + flat("M10 18H62V28H10Z", GOLD)
    return svg(200, 96, group(one, "translate(4 4)") + group(one, "translate(194 4) scale(-1 1)"), wobble=False)
def fire_jet(): return svg(330, 96, soft("j", 5) + flat("M4 48C10 10 90 2 150 14C220 26 280 40 326 48C280 56 220 70 150 82C90 94 10 86 4 48Z", EMBER, 'filter="url(#j)" opacity=".75"') + flat("M4 48C10 18 80 10 140 22C200 32 250 42 292 48C250 54 200 64 140 74C80 86 10 78 4 48Z", WARM) + flat("M4 48C12 28 70 24 116 32C160 38 200 44 226 48C200 52 160 58 116 64C70 72 12 68 4 48Z", HOT) + flat("M4 48C12 38 50 36 80 41C104 44 122 46 136 48C122 50 104 52 80 55C50 60 12 58 4 48Z", WHITE), wobble=False)

# ---- Stark things
def smart_missile():
    b = shape("M20 4L38 20V44L20 60L10 54V10Z", GOLD, IN) + shape("M22 16H84Q112 20 122 32Q112 44 84 48H22Z", RED, IN + 1) + flat("M24 38H86Q104 38 112 34Q100 45 84 46H24Z", REDD) + shape("M88 17Q112 20 122 32Q112 44 88 47Q80 32 88 17Z", GOLD, IN) + ell(60, 31, 9, 9, GLOW, IN)
    return svg(130, 64, b, wobble=False)
def fist_body(ink=OUT):
    b = shape("M20 54H84V136H20Q8 95 20 54Z", GOLD, ink) + flat("M20 112H84V133H22Z", GOLDD)
    b += shape("M78 34Q120 18 176 26Q222 34 226 92Q226 156 178 164Q120 172 78 156Q66 95 78 34Z", RED, ink) + flat("M76 122Q130 146 224 116Q216 156 178 160Q120 168 80 153Z", REDD)
    for y in (58, 92, 126): b += line(f"M164 {y}Q196 {y-5} 223 {y+2}", IN + 1.5, INK if ink else REDD)
    return b + shape("M88 78Q132 62 164 84Q176 106 150 116Q116 124 92 110Z", RED, IN if ink else 0) + shape("M136 78Q172 78 170 100Q160 116 138 114Z", GOLD, IN if ink else 0)
def rocket_fist(): return svg(330, 190, group(flat("M96 95C70 40 40 44 4 95C40 146 70 150 96 95Z", WARM) + flat("M96 95C80 62 56 66 34 95C56 124 80 128 96 95Z", HOT), "translate(2 0)") + group(fist_body(), "translate(94 0)"), wobble=False)
def nano_blade():
    b = shape("M16 24H58V56H16Q4 40 16 24Z", RED, IN) + shape("M50 14H72V66H50Z", GOLD, IN) + shape("M72 20H300Q366 24 400 40Q366 56 300 60H72Z", GLOW, OUT) + flat("M76 42H380Q346 54 300 56H76Z", GLOWD) + line("M88 30H300", 6, WHITE, 'opacity=".9"')
    return svg(410, 80, b, wobble=False)
def slash():
    grad = f'<linearGradient id="sl" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{GLOW}" stop-opacity="0"/><stop offset=".45" stop-color="{GLOW}" stop-opacity=".75"/><stop offset="1" stop-color="#fff"/></linearGradient>'
    return svg(860, 860, grad + flat(arc_smear(430, 430, 250, 414, -78, 76), "url(#sl)") + flat(arc_smear(430, 430, 372, 414, -60, 77), WHITE, 'opacity=".8"'), wobble=False)
def nano_cell():
    hexa = lambda r: "M" + "L".join(f"{60+r*math.cos(math.radians(60*k+30)):.1f} {60+r*math.sin(math.radians(60*k+30)):.1f}" for k in range(6)) + "Z"
    return svg(120, 120, shape(hexa(52), GLOWD, OUT) + flat(hexa(42), GLOW) + flat(hexa(24), ICE), wobble=False)
def beam_star():
    """Where a beam comes out and where it hits."""
    return svg(300, 300, shape(burst(150, 150, 138, 84, 11, 5, 4, .16), GLOWD, OUT) + flat(burst(150, 150, 118, 76, 11, 5, 4, .16), GLOW) + flat(burst(150, 150, 88, 58, 11, 5, 4, .16), ICE) + ell(150, 150, 46, 46, WHITE, 0), wobble=False)
def reactor(): return svg(190, 180, shape("M34 172L52 112H138L156 172Z", SLATE) + shape("M22 164H168V176H22Z", STEEL, IN) + shape("M95 10A62 62 0 1 1 94.9 10Z", STEEL) + ell(95, 72, 44, 44, SLATED, IN), wobble=False)
def reactor_core(): return svg(120, 120, lamp(60, 60, 50, OUT), wobble=False)
def dashed(dash, w=12): return ring(400, 400, 384, w, GLOW, f'stroke-dasharray="{dash}" stroke-linecap="round"')
def reactor_ring(): return svg(800, 800, ell(400, 400, 384, 384, GLOW, 0, extra='opacity=".13"') + dashed("70 50.6", 10), wobble=False)
def emp_ring(): return svg(800, 800, soft("e", 14) + ring(400, 400, 366, 44, GLOWD, 'filter="url(#e)" opacity=".7"') + ring(400, 400, 376, 14, GLOW) + dashed("26 74.5", 8).replace(GLOW, WHITE), wobble=False)
def daze_star(): return svg(70, 70, shape("M35 6L43 26L64 27L48 41L54 62L35 50L16 62L22 41L6 27L27 26Z", "#FFD945", IN + 1) + flat("M35 14L40 28L30 30Z", WHITE), wobble=False)

# ---- Military things
def tank_hull():
    b = shape("M150 78Q156 24 230 22Q304 24 310 78Z", OLIVE) + flat("M156 66H304L306 76H154Z", OLIVED) + shape("M196 24Q200 8 230 8Q260 8 264 24Z", PLAYER, IN)
    b += shape("M22 122Q26 76 80 72H380Q434 76 438 122L418 164H42Z", OLIVE) + flat("M26 126H434L416 160H44Z", OLIVED) + shape("M66 92H168V112H66Z", PLAYER, IN)
    return svg(460, 230, b + "".join(ell(x, 100, 6, 6, OLIVED, 0) for x in (206, 250, 294, 338, 382)) + line("M92 84Q180 80 240 82", 6, "#A9BA70", 'opacity=".9"'), wobble=False)
def tank_track():
    b = shape("M44 6H356Q394 10 394 46Q394 82 356 86H44Q6 82 6 46Q6 10 44 6Z", SLATED) + "".join(ell(x, 46, 25, 25, STEEL, IN) + ell(x, 46, 9, 9, SLATE, 0) for x in (52, 126, 200, 274, 348))
    return svg(400, 92, b + line("M44 6H356Q394 10 394 46Q394 82 356 86H44Q6 82 6 46Q6 10 44 6Z", 9, "#23293A"), wobble=False)
def tank_gun(): return svg(300, 100, shape("M40 36H244V64H40Z", OLIVED) + shape("M236 28H282V72H236Z", OLIVE) + flat("M60 40H232V48H60Z", OLIVE) + ell(40, 50, 26, 26, OLIVE, OUT), wobble=False)
def tank_bit(): return svg(70, 60, shape("M8 18L40 6L62 26L50 52L16 50Z", OLIVE, IN) + flat("M14 40L54 38L48 49L18 47Z", OLIVED), wobble=False)
def tank_shell(): return svg(130, 70, shape("M10 12H72Q112 18 122 35Q112 52 72 58H10Z", KHAKI) + flat("M13 42H76Q100 42 114 38Q100 52 72 55H13Z", KHAKID) + shape("M10 12H28V58H10Z", GOLDD, IN), wobble=False)
def charge_body(ink=OUT): return "".join(shape(f"M8 {y}H112V{y+26}H8Z", c, ink) for y, c in ((8, KHAKI), (34, KHAKID), (60, KHAKI))) + shape("M42 2H78V92H42Z", SLATE, ink) + line("M22 8Q18 -2 44 14", 5, "#E0483E")
def charge(): return svg(120, 96, charge_body(), wobble=False)
def charge_light(): return svg(60, 60, soft("c", 5) + ell(30, 30, 18, 18, "#FF4B3E", 0, extra='filter="url(#c)" opacity=".8"') + ell(30, 30, 11, 11, "#FF6A58", 0) + ell(27, 27, 4, 4, WHITE, 0), wobble=False)
def flare(): return svg(130, 60, shape("M8 18H92V44H8Z", "#E0483E") + flat("M11 34H90V42H11Z", "#A8302A") + shape("M86 14H104V48H86Z", STEEL, IN) + flat(burst(112, 31, 18, 9, 8, 3), HOT), wobble=False)
def plane_body(ink=OUT):
    b = shape("M20 26L64 74H28L6 52Z", OLIVED, ink) + shape("M8 74Q90 46 250 50Q330 54 348 82Q330 110 250 112Q90 112 8 88Z", OLIVE, ink) + flat("M12 88Q120 98 344 86Q326 106 250 109Q90 109 12 90Z", OLIVED)
    b += shape("M252 54Q300 56 322 72Q290 82 250 78Z", GLOW, IN if ink else 0) + shape("M108 82L196 80L158 142H120Z", OLIVE, ink) + flat("M118 122H170L158 139H122Z", OLIVED)
    return b + ell(84, 80, 15, 15, WHITE, IN if ink else 0) + ell(84, 80, 7, 7, "#E0483E", 0)
def plane(): return svg(360, 150, plane_body(), wobble=False)
def bomb_body(ink=OUT): return shape("M6 6L34 24V46L6 64L14 35Z", SLATE, ink) + shape("M26 22Q56 8 92 14Q122 20 128 35Q122 50 92 56Q56 62 26 48Z", OLIVE, ink) + flat("M30 42Q80 52 124 40Q116 49 92 53Q56 59 30 47Z", OLIVED) + shape("M88 14Q100 35 88 56L98 55Q110 35 98 15Z", GOLD, 0)
def bomb(): return svg(136, 70, bomb_body(), wobble=False)
def bomb_up(): return svg(70, 136, group(bomb_body(), "translate(0 136) rotate(-90)"), wobble=False)
def mortar_mark(): return svg(200, 200, ring(100, 100, 84, 13, "#FF5A44", 'stroke-dasharray="58 30" stroke-linecap="round"') + flat("M88 52H112L107 112H93Z", "#FF5A44") + ell(100, 134, 11, 11, "#FF5A44", 0), wobble=False)
def trip_peg(): return svg(70, 90, shape("M14 84L22 44H48L56 84Z", SLATE, IN + 1) + shape("M18 46Q18 20 35 20Q52 20 52 46Z", OLIVE, IN + 1), wobble=False)
def crate_body(ink=OUT):
    b = shape("M10 10H190V190H10Z", WOOD, ink) + line("M28 28L172 172M172 28L28 172", 20, INK if ink else WOODD) + (line("M30 30L170 170M170 30L30 170", 11, WOODD) if ink else "")
    b += "".join(shape(d, WOODD, IN if ink else 0) for d in ("M10 10H190V36H10Z", "M10 164H190V190H10Z", "M10 36H34V164H10Z", "M166 36H190V164H166Z"))
    return b + ell(100, 100, 34, 34, WHITE, IN if ink else 0) + rr(91, 78, 18, 44, 4, "#3DBE62") + rr(78, 91, 44, 18, 4, "#3DBE62")
def crate(): return svg(200, 200, crate_body(), wobble=False)
def chute_body(ink=OUT):
    b = line("M14 92L130 196L246 92M72 98L130 196L188 98", 5, INK if ink else SLATE) + shape("M8 96Q14 10 130 8Q246 10 252 96Q220 78 191 98Q160 78 130 98Q100 78 69 98Q40 78 8 96Z", WHITE, ink)
    return b + flat("M72 92Q74 30 130 11Q186 30 188 92Q160 76 130 94Q100 76 72 92Z", "#F0604E") + (line("M69 98Q74 30 130 8Q186 30 191 98", IN) if ink else "")
def chute(): return svg(260, 200, chute_body(), wobble=False)
def plank(): return svg(100, 40, shape("M6 8L92 4L94 30L8 34Z", WOOD, IN) + line("M20 18L70 16", 4, WOODD), wobble=False)
def badge(body, tone): return svg(140, 140, ell(70, 70, 60, 60, tone, OUT) + body, wobble=False)
def found_armor(): return badge(shape("M70 30L104 42Q104 88 70 110Q36 88 36 42Z", GOLD, IN) + flat("M70 40V100Q46 84 45 49Z", RED), "#F26B5A")
def found_ready(): return badge(group(flat("M4 -26L-14 4H-1L-6 26L16 -7H2L8 -26Z", HOT) + line("M4 -26L-14 4H-1L-6 26L16 -7H2L8 -26Z", 2.5), "translate(70 70) scale(1.6)"), "#4FB9F2")
def found_missiles(): return badge("".join(group(flat("M-18 -7H8Q18 -4 22 0Q18 4 8 7H-18Z", RED) + line("M-18 -7H8Q18 -4 22 0Q18 4 8 7H-18Z", 3.5), f"translate(70 {y}) rotate(-24)") for y in (46, 70, 94)), KHAKI)
def flash_can_body(ink=OUT): return shape("M14 30H60V108H14Z", STEEL, ink) + flat("M17 34H28V104H17Z", "#D3DBE7") + "".join(ell(37, y, 6, 6, SLATED, 0) for y in (50, 70, 90)) + shape("M22 14H52V32H22Z", SLATE, ink) + shape("M50 12Q74 18 70 52", "none", 6) + ring(16, 16, 9, 5, GOLD)
def flash_can(): return svg(80, 116, flash_can_body(), wobble=False)
def flash_glow(): return svg(400, 400, '<radialGradient id="fg"><stop offset="0" stop-color="#fff"/><stop offset=".4" stop-color="#fff" stop-opacity=".85"/><stop offset="1" stop-color="#FFFBE0" stop-opacity="0"/></radialGradient>' + ell(200, 200, 200, 200, "url(#fg)", 0), wobble=False)
def flash_star(): return svg(400, 400, "".join(group(flat("M0 -196Q12 -14 60 0Q12 14 0 196Q-12 14 -60 0Q-12 -14 0 -196Z", WHITE), f"translate(200 200) rotate({a}) scale({k})") for a, k in ((0, 1), (90, 1), (45, .62), (135, .62))), wobble=False)
def embers(): return svg(190, 120, flat("M10 114Q2 78 28 60Q30 78 42 80Q36 44 62 22Q66 50 80 58Q80 24 104 8Q104 40 122 54Q134 44 134 26Q158 48 152 78Q164 74 166 60Q190 86 178 114Z", EMBER) + flat("M26 114Q22 90 38 78Q44 92 54 92Q52 66 68 50Q74 72 88 78Q90 54 104 40Q108 64 124 76Q134 72 138 62Q152 84 146 98Q158 96 160 88Q170 104 162 114Z", WARM) + flat("M50 114Q50 98 62 88Q72 98 82 98Q86 82 98 72Q106 88 120 96Q128 96 132 90Q140 104 134 114Z", HOT), wobble=False)
def fire_puff(): return svg(110, 110, flat(burst(55, 55, 50, 38, 9, 6, 12, .2), EMBER) + flat(burst(55, 55, 38, 29, 9, 4, 30, .2), WARM), wobble=False)
def fire_puff_hot(): return svg(110, 110, flat(burst(55, 55, 48, 37, 9, 9, 40, .2), WARM) + flat(burst(55, 55, 34, 26, 9, 2, 5, .2), HOT), wobble=False)

# ---- hands: pointing right, wrist at 80,160 of the picture
at_wrist = lambda b, w=240: svg(w, 240, group(b, "translate(80 160)"), wobble=False)
stark = lambda extra="": hand_of(RED, REDD, GOLD, GOLDD, lamp(32, 0, 17) + extra)
army = lambda extra="": hand_of(OLIVE, OLIVED, KHAKI, KHAKID, line("M20 -14H42M20 0H42M20 14H42", 5, OLIVED) + extra)
def hand_stark(): return at_wrist(stark())
def hand_pod():
    pod = shape("M-44 -86H66Q82 -86 82 -70V-44H-44Q-56 -64 -44 -86Z", GOLD) + flat("M-42 -56H80V-47H-42Z", GOLDD) + "".join(ell(68, y, 10, 10, "#E0483E", IN) for y in (-74, -53)) + shape("M-30 -44H20V-30H-30Z", SLATE, IN)
    return at_wrist(stark() + pod)
def hand_wrist(): return at_wrist(stark() + shape("M-46 -64H52L66 -52L52 -40H-46Q-56 -52 -46 -64Z", STEEL) + flat("M-44 -48H56L51 -43H-44Z", STEELD) + ell(60, -52, 11, 11, GLOW, IN) + rr(-30, -60, 40, 9, 4, "#E0483E"))
def hand_army(): return at_wrist(army())
def grip(): return shape("M10 -12H34Q40 20 26 40H4Q-4 18 10 -12Z", OLIVE, IN)
def hand_sniper():
    b = shape("M-62 -20L-14 -26H70V6H-14L-62 22Z", WOOD) + flat("M-58 6L-14 -4H68V4H-14L-58 18Z", WOODD) + shape("M66 -20H214V-4H66Z", SLATE) + shape("M206 -26H240V2H206Z", SLATED) + shape("M-6 -54H66Q76 -46 66 -36H-6Q-16 -46 -6 -54Z", SLATE) + ell(66, -45, 7, 10, "#FF5A44", IN) + line("M10 -36V-26M50 -36V-26", 6)
    return at_wrist(b + grip(), 420)
def hand_shotgun():
    b = shape("M-62 -14L-10 -26H36V10H-10L-60 26Z", WOOD) + flat("M-56 12L-10 -2H34V8H-10L-56 22Z", WOODD) + "".join(shape(f"M30 {y}H176V{y+17}H30Z", SLATE, IN + 1) + ell(176, y + 8.5, 5, 8, INK, 0) for y in (-28, -11)) + shape("M66 -4H128V16H66Z", WOOD, IN)
    return at_wrist(b + grip(), 420)
def hand_flamer():
    b = shape("M-64 -66H8Q24 -66 24 -48Q24 -30 8 -30H-64Q-78 -48 -64 -66Z", "#E0483E") + flat("M-62 -42H20Q16 -33 8 -33H-62Z", "#A8302A") + shape("M-26 -24H92V8H-26Z", STEEL) + flat("M-24 -4H90V6H-24Z", STEELD) + shape("M88 -28H152L170 -36V20L152 12H88Z", SLATE) + ell(172, -8, 9, 13, WARM, IN)
    return at_wrist(b + grip(), 420)
def hand_mortar():
    b = shape("M-46 -32H150V24H-46Q-62 -4 -46 -32Z", OLIVE) + flat("M-44 4H148V21H-44Z", OLIVED) + shape("M140 -40H172V32H140Z", SLATE) + shape("M-6 -34H12V26H-6Z", KHAKI, IN) + shape("M76 -34H94V26H76Z", KHAKI, IN)
    return at_wrist(b + grip(), 420)

SIZES = {"suit_helmet": (224, 150), "suit_side_l": (90, 100), "suit_side_r": (90, 100), "suit_core": (130, 90), "boots": (200, 96), "fire_jet": (330, 96), "smart_missile": (130, 64), "rocket_fist": (330, 190), "nano_blade": (410, 80), "slash": (860, 860),
    "nano_cell": (120, 120), "beam_star": (300, 300), "reactor": (190, 180), "reactor_core": (120, 120), "reactor_ring": (800, 800), "emp_ring": (800, 800), "daze_star": (70, 70), "tank_hull": (460, 230), "tank_track": (400, 92), "tank_gun": (300, 100), "tank_bit": (70, 60), "tank_shell": (130, 70),
    "charge": (120, 96), "charge_light": (60, 60), "flare": (130, 60), "plane": (360, 150), "bomb": (136, 70), "bomb_up": (70, 136), "mortar_mark": (200, 200), "trip_peg": (70, 90), "crate": (200, 200), "chute": (260, 200), "plank": (100, 40),
    "found_armor": (140, 140), "found_ready": (140, 140), "found_missiles": (140, 140), "flash_can": (80, 116), "flash_glow": (400, 400), "flash_star": (400, 400), "embers": (190, 120), "fire_puff": (110, 110), "fire_puff_hot": (110, 110),
    "hand_stark": (240, 240), "hand_pod": (240, 240), "hand_wrist": (240, 240), "hand_army": (240, 240), "hand_sniper": (420, 240), "hand_shotgun": (420, 240), "hand_flamer": (420, 240), "hand_mortar": (420, 240)}

# ---- signs of the two sections
def sign_stark(): return svg(100, 100, ring(50, 50, 39, 8, WHITE) + "".join(line(f"M{50+22*math.cos(a):.1f} {50+22*math.sin(a):.1f}L{50+31*math.cos(a):.1f} {50+31*math.sin(a):.1f}", 9, WHITE) for a in (k * math.pi / 3 + .52 for k in range(6))) + ell(50, 50, 13, 13, WHITE, 0), wobble=False)
def sign_military(): return svg(100, 100, flat("M50 5L62 37L96 38L69 59L79 92L50 72L21 92L31 59L4 38L38 37Z", WHITE), wobble=False)
SIZES["sign_stark"] = SIZES["sign_military"] = (100, 100)

# ---- icons: flat and chunky, no ink
def bare(draw):
    """The same drawing without its ink lines."""
    s = draw().split("</defs>", 1)[1].rsplit("</svg>", 1)[0]
    import re
    return re.sub(rf'stroke="{INK}" stroke-width="[\d.]+"', "", s)
def put(draw, x, y, k=1, turn=0): return group(bare(draw), f"translate({x} {y}) rotate({turn}) scale({k})")
def slime_small(x, y, k): return group(blob(YEL, YELD) + eyes(), f"translate({x} {y}) scale({k})")
RED2, SAND2 = "#E0483E", "#F2D9A2"
GEAR = {
    "suit_up": lambda: icon(put(suit_side_l, 14, 142, 1.1) + put(suit_side_r, 168, 142, 1.1) + put(suit_core, 66, 168, 1.15) + put(suit_helmet, 17, 28, 1.1)),
    "rocket_boots": lambda: icon("".join(flat(f"M{x} 146Q{x-34} 210 {x} 268Q{x+34} 210 {x} 146Z", WARM) + flat(f"M{x} 146Q{x-18} 196 {x} 238Q{x+18} 196 {x} 146Z", HOT) for x in (80, 200)) + put(boots, 6, 34, 1.34)),
    "smart_missiles": lambda: icon("".join(put(smart_missile, x, y, 1.45, -28) for x, y in ((6, 118), (52, 176), (100, 234))) + ring(210, 66, 38, 11, RED2) + line("M210 14V44M210 88V118M158 66H188M232 66H262", 11, RED2)),
    "rocket_fist": lambda: icon(put(rocket_fist, -18, 84, .92, -14)),
    "unibeam": lambda: icon(flat("M96 92L270 40V240L96 188Z", GLOW, 'opacity=".55"') + flat("M96 112L270 88V192L96 168Z", ICE) + lamp(92, 140, 72, 0)),
    "wrist_laser": lambda: icon(ring(140, 140, 100, 34, GLOWD, 'stroke-dasharray="480 148" stroke-linecap="round" transform="rotate(-30 140 140)"') + ring(140, 140, 100, 13, ICE, 'stroke-dasharray="480 148" stroke-linecap="round" transform="rotate(-30 140 140)"') + slime_small(66, 72, .6)),
    "nano_blade": lambda: icon(flat(arc_smear(92, 190, 118, 178, -88, 6), GLOW, 'opacity=".6"') + put(nano_blade, 22, 210, .66, -45)),
    "nano_wall": lambda: icon("".join(put(nano_cell, x, y, .82) for x, y in ((100, 6), (52, 86), (142, 86), (100, 166), (190, 6), (190, 166), (12, 6), (12, 166)))),
    "arc_reactor": lambda: icon(lamp(140, 140, 112, 0) + ring(140, 140, 116, 13, STEEL)),
    "emp": lambda: icon(ring(140, 140, 114, 13, GLOW, 'stroke-dasharray="74 28" stroke-linecap="round"') + ring(140, 140, 86, 9, GLOWD) + group(flat("M4 -26L-14 4H-1L-6 26L16 -7H2L8 -26Z", HOT), "translate(140 140) scale(2.7)")),
    "tank": lambda: icon(put(tank_gun, 128, 58, .56, -14) + put(tank_hull, 4, 66, .59).replace(PLAYER, YEL) + put(tank_track, 20, 164, .6)),
    "sticky_charge": lambda: icon(put(charge, 32, 82, 1.8) + ell(140, 166, 21, 21, "#FF4B3E", 0) + ell(134, 160, 7, 7, WHITE, 0) + line("M196 60Q224 34 252 52M206 88Q230 72 252 84", 11, HOT)),
    "sniper": lambda: icon(ring(140, 140, 98, 17, SLATE) + ell(140, 140, 90, 90, GLOW, 0, extra='opacity=".32"') + line("M140 24V108M140 172V256M24 140H108M172 140H256", 13, SLATE) + ell(140, 140, 12, 12, RED2, 0)),
    "airstrike": lambda: icon(put(plane, 10, 24, .74, -4) + "".join(put(bomb_up, x + 48, y, .72, 180) for x, y in ((76, 236), (136, 262), (196, 236)))),
    "shotgun": lambda: icon("".join(ell(x, y, 11, 11, HOT, 0) for x, y in ((214, 60), (252, 84), (228, 112), (256, 134), (222, 32))) + group(bare(hand_shotgun), "translate(-26 116) rotate(-28) scale(1.0)")),
    "flamethrower": lambda: icon(flat("M110 150Q150 60 232 30Q210 72 262 74Q232 100 266 130Q226 136 238 176Q176 176 110 150Z", EMBER) + flat("M118 146Q160 92 212 72Q202 98 230 106Q210 122 222 144Q170 156 118 146Z", WARM) + flat("M126 142Q160 114 192 106Q190 126 198 134Q166 144 126 142Z", HOT) + group(bare(hand_flamer), "translate(-34 172) rotate(-34) scale(.86)")),
    "mortar": lambda: icon(group(bare(hand_mortar), "translate(-10 226) rotate(-62) scale(.98)") + put(bomb_up, 176, 4, .95, 26) + ell(118, 254, 92, 14, OLIVED, 0)),
    "tripwire": lambda: icon(line("M62 128H218", 13, "#FF5A44") + put(trip_peg, -10, 62, 1.6) + put(trip_peg, 178, 62, 1.6) + flat(burst(140, 128, 66, 34, 9, 4, 8), WARM) + flat(burst(140, 128, 40, 21, 9, 4, 8), HOT)),
    "supply_drop": lambda: icon(put(chute, 28, 6, .86) + put(crate, 78, 144, .62)),
    "flashbang": lambda: icon(group(bare(flash_star), "translate(10 6) scale(.66)") + group(flat(burst(140, 136, 126, 92, 12, 3, 4, .1), HOT), "translate(0 0)").replace('fill="#FFE27A"', 'fill="#FFE27A" opacity=".55"') + put(flash_can, 92, 70, 1.2, 8)),
}
for name, (w, h) in SIZES.items():
    night.FORMS[f"part_{name}"] = globals()[name]
    night.MOD_PARTS[name] = (w, h)
for name, draw in GEAR.items():
    night.ICONS[name] = draw
    night.MOD_ICONS[name] = .92
