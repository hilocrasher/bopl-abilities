"""The picture of the Ability Workshop mod: an ability with two parts on it, and a coin."""
from ink import *

def workshop():
    ball = ell(118, 132, 84, 84, "#16407E", 0) + ell(118, 132, 66, 66, "#1E56A8", 0)
    bolt = flat("M132 78L84 142H114L100 192L154 122H122Z", "#FFE14D", f'stroke="{INK}" stroke-width="8" stroke-linejoin="round" paint-order="stroke"')
    ring = '<circle cx="118" cy="132" r="84" fill="none" stroke="#16203A" stroke-width="9"/>'
    def part(x, y, color, sign):
        return f'<circle cx="{x}" cy="{y}" r="33" fill="{color}" stroke="#16203A" stroke-width="8"/>' + sign
    fast = part(56, 62, "#FF9A2E", line("M44 48L58 62L44 76", 8, "#16203A") + line("M58 48L72 62L58 76", 8, "#16203A"))
    big = part(186, 74, "#8DF0FF", line("M186 57V91", 8, "#16203A") + line("M169 74H203", 8, "#16203A"))
    coin = '<circle cx="194" cy="196" r="40" fill="#FFC83D" stroke="#16203A" stroke-width="8"/><circle cx="194" cy="196" r="20" fill="none" stroke="#B36A00" stroke-width="8"/>'
    return svg(256, 256, '<rect width="256" height="256" fill="#5EBEFF"/>' + ell(122, 232, 92, 10, "#3E9FE3", 0) + ball + bolt + ring + fast + big + coin, wobble=False)
