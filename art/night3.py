"""New drawings for version 0.7: bigger, rounder, with ink around them. They replace some of those in night.py."""
from ink import *
from night import *
import night

# ---- Sky Beam
def beam_glow():  # soft to both sides, stretched to the height of the sky
    g = '<linearGradient id="g"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".22" stop-color="#FFF3C4" stop-opacity=".35"/><stop offset=".5" stop-color="#FFFDF0" stop-opacity=".95"/><stop offset=".78" stop-color="#FFF3C4" stop-opacity=".35"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>'
    return svg(256, 64, g + '<rect width="256" height="64" fill="url(#g)"/>', wobble=False)
def ground_ring():  # lies flat, seen from the side
    return svg(300, 110, ell(150, 55, 138, 44, "none", 20, INK) + ell(150, 55, 138, 44, "none", 10, WHITE), wobble=False)
def star(): return svg(100, 100, shape("M50 6Q54 44 94 50Q54 56 50 94Q46 56 6 50Q46 44 50 6Z", WHITE, 5), wobble=False)

# ---- Upside Down
def flip_ring():
    r = 382
    pts = []
    for k in range(120):
        a = 2 * math.pi * k / 120; q = r + 7 * math.sin(a * 10)
        pts.append(f"{400+q*math.cos(a):.1f} {400+q*math.sin(a):.1f}")
    d = "M" + "L".join(pts) + "Z"
    return svg(800, 800, line(d, 19, INK) + line(d, 10, "#FFB45E"), wobble=False)
def leaf(): return svg(110, 80, shape("M8 62Q14 12 100 10Q96 68 34 70Q20 70 8 62Z", "#8FE611", 6) + line("M10 62Q46 50 78 26", 5), wobble=False)
def pebble(): return svg(100, 90, shape("M12 56Q8 22 44 12Q84 8 90 44Q92 76 54 80Q18 82 12 56Z", "#A9714F", 6) + flat("M20 62Q50 76 84 56Q76 74 54 75Q28 77 20 62Z", "#7F5138") + line("M34 30Q46 22 58 26", 5, "#D09A74"), wobble=False)
def drop(): return svg(70, 90, shape("M35 8Q60 42 60 58A25 25 0 0 1 10 58Q10 42 35 8Z", "#4FB9F2", 6) + line("M22 58Q24 68 33 70", 5, WHITE), wobble=False)
def up_arrow(): return svg(130, 130, shape("M65 10L118 62H90V116H40V62H12Z", "#FFB45E", 8) + flat("M65 24L98 57H84V66H46V57H32Z", "#FFD9A3"), wobble=False)

# ---- Force Dome: the inside takes the player's colour, the rim and the shine don't
def dome_bubble():
    g = '<radialGradient id="d"><stop offset=".5" stop-color="#fff" stop-opacity=".10"/><stop offset=".86" stop-color="#fff" stop-opacity=".34"/><stop offset="1" stop-color="#fff" stop-opacity=".8"/></radialGradient>'
    return svg(600, 600, g + ell(300, 300, 288, 288, "url(#d)", 0), wobble=False)
def dome_rim():
    shine = line("M128 190A206 206 0 0 1 236 92", 26, WHITE) + line("M98 266A206 206 0 0 1 108 234", 26, WHITE) + line("M480 398A206 206 0 0 1 420 466", 13, WHITE, 'opacity=".8"')
    return svg(600, 600, ell(300, 300, 288, 288, "none", 13, INK) + ell(300, 300, 276, 276, "none", 9, WHITE, extra='opacity=".85"') + shine, wobble=False)
def ripple(): return svg(200, 200, ell(100, 100, 82, 82, "none", 20, INK) + ell(100, 100, 82, 82, "none", 10, WHITE), wobble=False)

# ---- Ant Swarm: a round little beast with a big face
ANT, ANTD = "#E5484D", "#A92B38"
def ant():
    legs = line("M46 74L36 96M60 78L58 100M74 76L84 96", 7)
    b = legs + ell(34, 58, 27, 22, ANT, 6) + flat("M10 64Q32 82 58 66Q50 79 34 79Q16 78 10 64Z", ANTD)
    b += ell(84, 52, 34, 31, ANT, 6) + flat("M54 62Q82 86 115 60Q106 81 84 82Q62 81 54 62Z", ANTD)
    b += line("M74 24Q72 8 58 8M94 23Q100 8 114 10", 6)
    b += ell(76, 48, 11, 14, WHITE, 4) + ell(100, 48, 10, 13, WHITE, 4) + ell(79, 50, 4.5, 6, INK, 0) + ell(102, 50, 4.5, 6, INK, 0)
    b += line("M64 31L82 37M112 32L95 37", 6) + shape("M80 68Q90 76 101 67L97 76L91 70L86 77Z", WHITE, 3)
    return svg(130, 110, b, wobble=False)
def ant_wings():
    return svg(130, 110, group(ell(38, 40, 13, 26, "#E9F8FF", 5, extra='opacity=".9"'), "rotate(-30 46 66)") + group(ell(56, 38, 12, 25, "#C6EBFB", 5, extra='opacity=".9"'), "rotate(10 52 66)"), wobble=False)

# ---- Sentry: green is swapped for the player's colour
def sentry_gun(ink=7):
    b = shape("M118 50H214V104H118Z", SLATE, ink) + flat("M120 82H212V101H120Z", SLATED) + shape("M204 40H240V114H204Z", STEEL, ink) + flat("M207 88H237V111H207Z", STEELD)
    return b
def sentry_body(): return svg(260, 154, shape("M18 77A64 64 0 0 1 146 77A64 64 0 0 1 18 77Z", W, 7), wobble=False)
def sentry_shade(): return svg(260, 154, flat("M24 88Q82 126 140 88Q134 137 82 138Q30 137 24 88Z", INK, 'opacity=".22"') + line("M40 48Q54 28 78 26", 8, WHITE, 'opacity=".9"'), wobble=False)
def sentry_eye(): return svg(100, 100, ell(50, 50, 38, 40, WHITE, 7), wobble=False)
def sentry_pupil(): return svg(60, 60, ell(30, 30, 18, 21, INK, 0) + ell(24, 22, 6, 7, WHITE, 0), wobble=False)
def sentry_foot(): return svg(220, 120, shape("M84 14H136L146 74H74Z", SLATE, 7) + shape("M18 112Q20 70 70 68H150Q200 70 202 112Z", STEEL, 7) + flat("M23 109Q28 92 50 90H170Q192 92 197 109Z", STEELD) + "".join(ell(x, 92, 7, 7, SLATED, 0) for x in (48, 110, 172)), wobble=False)
def bolt_part(): return svg(170, 100, shape("M8 50Q66 12 118 12A38 38 0 0 1 118 88Q66 88 8 50Z", "#FF8A2A", 6) + flat("M44 50Q86 28 118 28A22 22 0 0 1 118 72Q86 72 44 50Z", "#FFD94D") + ell(120, 50, 12, 12, WHITE, 0), wobble=False)

# ---- Storm Cloud
def cloud(): return svg(280, 170, cloud_of("#9DB0CE", "#7688A8", .55, 7), wobble=False)
def cloud_dark(): return svg(280, 170, cloud_of("#414B6B", "#2C3450", 1, 7), wobble=False)
def rain_drop(): return svg(30, 80, line("M15 10V70", 13, "#1B6FB8") + line("M15 11V69", 8, "#C9F0FF"), wobble=False)

# ---- Phase
def veil():
    g = '<radialGradient id="v" cy=".42" r=".62"><stop offset=".35" stop-color="#E9FEFF" stop-opacity=".3"/><stop offset=".8" stop-color="#6FE6FA" stop-opacity=".62"/><stop offset="1" stop-color="#2FC4EA" stop-opacity=".95"/></radialGradient>'
    tail = "M12 104C14 48 66 12 133 12C200 12 252 48 254 104C260 152 254 196 238 222Q220 194 198 214Q176 234 156 210Q133 190 110 212Q88 234 66 212Q46 194 28 222C12 196 6 152 12 104Z"
    return svg(266, 236, g + flat(tail, "url(#v)") + line(tail, 16, INK) + line(tail, 8, "#D8FBFF"), wobble=False)

# ---- Swap Shot, Rewind
def swirl():
    arms = "".join(group(shape("M100 12C152 12 188 52 188 100C172 64 138 48 100 50C82 48 80 14 100 12Z", W, 8), f"rotate({a} 100 100)") for a in (0, 120, 240))
    return svg(200, 200, arms, wobble=False)
def arrow_tip(): return svg(100, 100, shape("M14 12L90 50L14 88Q32 50 14 12Z", W, 9), wobble=False)
def clock():
    ticks = "".join(line(f"M{120+70*math.cos(a):.1f} {120+70*math.sin(a):.1f}L{120+82*math.cos(a):.1f} {120+82*math.sin(a):.1f}", 7 if k % 3 else 13, INK) for k, a in ((k, k * math.pi / 6) for k in range(12)))
    return svg(240, 240, ell(120, 120, 108, 108, "none", 24, INK) + ell(120, 120, 108, 108, WHITE, 11, W, 'fill-opacity=".45"') + ticks, wobble=False)
def clock_hand(): return svg(240, 240, line("M120 120V58", 13, INK) + line("M120 120L160 140", 13, INK) + ell(120, 120, 12, 12, INK, 0), wobble=False)

# ---- Payback, Rocket Rain
def claws(): return svg(300, 300, group("".join(shape(f"M{x} 30Q{x+66} 130 {x-6} 274Q{x-6} 140 {x} 30Z", WHITE, 8) for x in (78, 142, 206)), "rotate(24 150 150)"), wobble=False)
def target():  # lies flat on the ground
    return svg(260, 120, ell(130, 60, 114, 48, "#FF4B3E", 9) + ell(130, 60, 80, 33, WHITE, 0) + ell(130, 60, 46, 19, "#FF4B3E", 0), wobble=False)
def smoke(): return svg(120, 120, shape("M34 98Q8 94 12 68Q8 42 34 36Q46 10 72 20Q102 18 104 50Q118 78 92 92Q64 112 34 98Z", "#F4F6FA", 6) + flat("M20 76Q50 98 100 78Q94 90 82 92Q58 102 38 94Q22 92 20 76Z", "#CBD3DF"), wobble=False)

THINGS = {"beam_glow": (beam_glow, 256, 64), "ground_ring": (ground_ring, 300, 110), "star": (star, 100, 100), "flip_ring": (flip_ring, 800, 800), "leaf": (leaf, 110, 80), "pebble": (pebble, 100, 90), "drop": (drop, 70, 90), "up_arrow": (up_arrow, 130, 130),
    "dome_bubble": (dome_bubble, 600, 600), "dome_rim": (dome_rim, 600, 600), "ripple": (ripple, 200, 200), "ant": (ant, 130, 110), "ant_wings": (ant_wings, 130, 110),
    "sentry_gun": (lambda: svg(260, 154, sentry_gun(), wobble=False), 260, 154), "sentry_body": (sentry_body, 260, 154), "sentry_shade": (sentry_shade, 260, 154), "sentry_eye": (sentry_eye, 100, 100), "sentry_pupil": (sentry_pupil, 60, 60), "sentry_foot": (sentry_foot, 220, 120), "bolt": (bolt_part, 170, 100),
    "cloud": (cloud, 280, 170), "cloud_dark": (cloud_dark, 280, 170), "rain_drop": (rain_drop, 30, 80), "veil": (veil, 266, 236), "swirl": (swirl, 200, 200), "arrow_tip": (arrow_tip, 100, 100), "clock": (clock, 240, 240), "clock_hand": (clock_hand, 240, 240),
    "claws": (claws, 300, 300), "target": (target, 260, 120), "smoke": (smoke, 120, 120)}
night.FORMS.update({f"part_{n}": f for n, (f, w, h) in THINGS.items()})
night.MOD_PARTS.update({n: (w, h) for n, (f, w, h) in THINGS.items()})
for gone in ("dome_net", "chevron", "rainbow"): night.FORMS.pop(f"part_{gone}"); night.MOD_PARTS.pop(gone)

if __name__ == "__main__":  # one sheet to look at
    import sys
    from render import shoot
    cells = "".join(f'<div style="display:inline-block;margin:6px;text-align:center;font:12px sans-serif">{f().replace("<svg ", "<svg style=max-height:150px;width:auto;height:auto;max-width:190px ", 1)}<br>{n}</div>'.replace('id="', f'id="{n}_').replace('url(#', f'url(#{n}_') for n, (f, w, h) in THINGS.items())
    shoot(f'<body style="background:#4aa8ea;width:1300px">{cells}', sys.argv[1], 1320, 1000)

# ---- icons that follow the new look: flat, no ink
def icon_sentry():
    foot = flat("M84 14H136L146 74H74Z", SLATE) + flat("M18 112Q20 70 70 68H150Q200 70 202 112Z", STEEL) + flat("M23 109Q28 92 50 90H170Q192 92 197 109Z", STEELD)
    body = ell(82, 77, 66, 66, YEL, 0) + flat("M20 92Q82 130 144 92Q136 143 82 143Q28 143 20 92Z", YELD) + ell(94, 70, 40, 42, WHITE, 0) + ell(106, 70, 18, 21, INK, 0) + ell(100, 61, 6, 7, WHITE, 0)
    return icon(group(foot, "translate(0 142) scale(.98)") + group(sentry_gun(0), "translate(26 26) rotate(-8 82 77)") + group(body, "translate(26 26)"))
def flat_ant():
    wings = group(ell(38, 34, 13, 26, "#DDF4FF", 0), "rotate(-30 46 66)") + group(ell(56, 32, 12, 25, "#BCE6FA", 0), "rotate(10 52 66)")
    legs = line("M46 74L36 96M60 78L58 100M74 76L84 96", 7, ANTD)
    b = wings + legs + ell(34, 58, 27, 22, ANT, 0) + flat("M10 64Q32 82 58 66Q50 79 34 79Q16 78 10 64Z", ANTD) + ell(84, 52, 34, 31, ANT, 0) + flat("M54 62Q82 86 115 60Q106 81 84 82Q62 81 54 62Z", ANTD)
    b += line("M74 24Q72 8 58 8M94 23Q100 8 114 10", 6, ANTD) + ell(76, 48, 11, 14, WHITE, 0) + ell(100, 48, 10, 13, WHITE, 0) + ell(79, 50, 5, 7, INK, 0) + ell(102, 50, 5, 7, INK, 0)
    return b + line("M62 30L83 38M114 31L94 38", 7, INK) + flat("M80 68Q90 76 101 67L97 77L91 70L86 78Z", WHITE)
def icon_ant_swarm(): return icon("".join(group(flat_ant(), t) for t in ("translate(4 20) scale(.98)", "translate(150 4) scale(.94)", "translate(52 112) scale(1.52)")))
def icon_sky_beam():
    tones, b = ("#F0504A", "#FFD945", "#4BCB62", "#A566EE"), ""
    b += flat("M66 8H214V262H66Z", WHITE, 'opacity=".4"') + flat("M100 8H180V262H100Z", WHITE, 'opacity=".6"')
    way = lambda k: "M" + "L".join(f"{140 + 66*math.sin(y*.0245 + k*math.pi/2):.1f} {y}" for y in range(8, 264, 5))
    b += "".join(line(way(k), 21, c) for k, c in enumerate(tones))
    return icon(b + group(blob(YEL, YELD) + eyes(), "translate(70 62) rotate(-10 125 110) scale(.58)"))
night.ICONS.update({"sentry": icon_sentry, "ant_swarm": icon_ant_swarm, "sky_beam": icon_sky_beam})
