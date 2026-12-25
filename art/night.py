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
