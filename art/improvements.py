"""The picture of the Game Improvements mod: a slime that is a bot, and a cursor."""
from ink import *

def improvements():
    B, BD, BL = "#FF9F2E", "#DB7413", "#FFC46F"
    antenna = line("M118 74Q112 48 122 32", 9, "#5B6670") + ell(123, 27, 15, 15, "#FF4F5E", 0) + ell(118, 22, 5, 5, "#FFB3B9", 0)
    body = flat("M34 186C20 104 62 62 122 62C184 62 222 106 210 186C224 206 214 220 192 214C178 226 160 226 148 214C132 228 110 228 96 214C82 226 62 226 52 214C30 220 20 204 34 186Z", B)
    shade = flat("M172 78C206 98 218 138 210 186C224 206 214 220 192 214C186 219 179 222 172 222C196 180 196 122 172 78Z", BD)
    shine = f'<ellipse cx="74" cy="92" rx="22" ry="11" fill="{BL}" transform="rotate(-32 74 92)"/>'
    plate = '<rect x="50" y="108" width="140" height="62" rx="31" fill="#2C333B"/>'
    eyes = ell(88, 139, 17, 19, CYAN, 0) + ell(152, 139, 17, 19, CYAN, 0) + ell(82, 132, 6, 7, WHITE, 0) + ell(146, 132, 6, 7, WHITE, 0)
    smile = line("M104 188Q121 200 138 188", 7, "#8A4508")
    cursor = group(flat("M0 0L0 78L19 61L32 91L49 84L36 55L61 53Z", WHITE, f'stroke="{INK}" stroke-width="8" stroke-linejoin="round" paint-order="stroke"'), "translate(170 152)")
    return svg(256, 256, '<rect width="256" height="256" fill="#5EBEFF"/>' + ell(122, 224, 92, 12, "#3E9FE3", 0) + antenna + body + shade + shine + plate + eyes + smile + cursor, wobble=False)
