"""Drawings for the Charged Card: an ordinary playing card with our own sign on it, and what it does when it goes off."""
import night
from ink import *
from icons import icon, rr
from night import hand_of

PINK, PINKD, PALE, HOT, NAVY, NAVYD = "#FF3DA5", "#C21F78", "#FFC2E6", "#FF7CC4", "#3B3F63", "#282B47"

def pip(k=1, x=0, y=0, fill=PINK): return group(flat("M0 -20Q5 -7 17 0Q5 7 0 20Q-5 7 -17 0Q-5 -7 0 -20Z", fill), f"translate({x} {y}) scale({k})")
def face(ink=7):
    """A card, standing, with the middle at 0,0. The sign is a diamond with a slime's eyes."""
    edge = f'stroke="{INK}" stroke-width="{ink}"' if ink else ""
    b = rr(-46, -64, 92, 128, 17, WHITE, edge) + flat("M-42 34Q0 52 42 34V46Q42 60 28 60H-28Q-42 60 -42 46Z", "#FFDCEF")
    b += flat("M0 -40Q10 -16 32 0Q10 16 0 40Q-10 16 -32 0Q-10 -16 0 -40Z", PINK) + flat("M-29 2Q0 14 29 2Q10 16 0 40Q-10 16 -29 2Z", PINKD)
    b += ell(-8, -4, 6.5, 8.5, WHITE, 0) + ell(9, -4, 6.5, 8.5, WHITE, 0) + ell(-6, -3, 2.8, 4, INK, 0) + ell(11, -3, 2.8, 4, INK, 0)
    b += pip(.62, -30, -45) + pip(.62, 30, 45)
    return b + (rr(-46, -64, 92, 128, 17, "none", edge) if ink else "")

def card(): return svg(130, 160, group(face(), "translate(65 80)"), wobble=False)
def card_shine():
    soft = '<filter id="s" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="11"/></filter>'
    glow = rr(56, 41, 128, 158, 34, PINK, 'filter="url(#s)" opacity=".85"') + rr(70, 52, 100, 136, 24, "#FF8ACB")
    return svg(240, 240, soft + glow, wobble=False)
def card_bit(): return svg(60, 60, group(shape("M0 -21Q5 -7 18 0Q5 7 0 21Q-5 7 -18 0Q-5 -7 0 -21Z", HOT, 6) + flat("M0 -10Q3 -3 8 0Q3 3 0 10Q-3 3 -8 0Q-3 -3 0 -10Z", WHITE), "translate(30 30)"), wobble=False)
def card_bang():
    b = shape(burst(150, 150, 132, 78, 11, 5, 8, .14), PINK, 9) + flat(burst(150, 150, 104, 62, 11, 5, 8, .14), HOT)
    return svg(300, 300, b + flat(burst(150, 150, 70, 40, 9, 3, 0, .12), WHITE), wobble=False)
def hand(): return hand_of(NAVY, NAVYD, PINK, PINKD, "".join(ell(56, y, 7, 7, PALE, IN) for y in (-20, 2, 22)))
def card_thumb():  # two fingers around the edge of the card, coming out of the palm
    one = lambda y: flat(f"M22 {y-10}H92A10.5 10.5 0 0 1 92 {y+11}H22Z", NAVY) + line(f"M36 {y-10}H92A10.5 10.5 0 0 1 92 {y+11}H36", OUT)
    return svg(240, 240, group(one(6) + one(27), "translate(80 160)"), wobble=False)

def icon_card():
    wind = "".join(line(d, 17, c) for d, c in (("M14 196Q48 178 84 170", PINK), ("M22 238Q62 214 104 206", HOT), ("M10 152Q30 142 58 138", PALE)))
    glow = group(rr(-62, -80, 124, 160, 32, PINK) + rr(-54, -72, 108, 144, 25, "#FFA6D8"), "translate(162 128) rotate(24) scale(1.2)")
    return icon(wind + glow + group(face(0), "translate(162 128) rotate(24) scale(1.2)") + pip(1.25, 44, 62) + pip(.9, 92, 26, HOT) + pip(1.0, 238, 236, HOT))

night.ICONS["charged_card"] = icon_card
night.MOD_ICONS["charged_card"] = .95
for name, (draw, w, h) in {"hand_card": (lambda: svg(240, 240, group(hand(), "translate(80 160)")), 240, 240), "card": (card, 130, 160), "card_shine": (card_shine, 240, 240),
                           "card_thumb": (card_thumb, 240, 240), "card_bit": (card_bit, 60, 60), "card_bang": (card_bang, 300, 300)}.items():
    night.FORMS[f"part_{name}"] = draw
    night.MOD_PARTS[name] = (w, h)
