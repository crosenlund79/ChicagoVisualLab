"""Draws the lab's props:  python Tools/art/make_props.py [name ...]

Street and speakeasy props exist in ChicagoUnity, so only their pixel-art counterparts are made (same size, same layout).
The cemetery is new to both styles, so each of its props is drawn once and finished twice: Painted/ and Pixel/.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from propkit import Prop, bleed  # noqa: E402
import paint_people as pp  # noqa: E402

WOOD, WOOD_L, WOOD_D = "6e4126", "8f5a34", "45281a"
IRON, IRON_L = "24262c", "4a4f5a"
BRASS = "d9ac4a"
STONE, STONE_L, STONE_D, MOSS = "8d8f8c", "b4b4ac", "5c6062", "56683f"
PAPER, INK = "e6dfc8", "57534a"
RED, CREAM, GREEN = "b3282a", "efe6d0", "2f6b46"

BOTH, PIXEL = [], []


def both(f):
    BOTH.append(f)
    return f


def pixel(f):
    PIXEL.append(f)
    return f


# ------------------------------------------------------------------ the street


@pixel
def hydrant():
    p = Prop(18, 18, scale=0.82)
    p.box(13.5, 4.6, 5, RED, r=2, bevel=1.4)
    for s in (-1, 1):
        with p.at(6.2 * s, 0):
            p.box(2.2, 5.6, 5.4, "8e1c22", r=.8)
    p.disc(5.0, 8, RED, bevel=3)
    p.ring(4.0, 1.1, 9, "e0563f")
    p.disc(1.9, 11, BRASS, metal=.8, bevel=1)
    yield "hydrant", p


@pixel
def lamp_base():
    p = Prop(14, 14, scale=0.76)
    p.disc(5.6, 3, IRON, bevel=2)
    p.ring(4.0, 1.2, 4, IRON_L)
    p.disc(2.3, 8, IRON_L, bevel=1)
    yield "lamp_base", p


@pixel
def lamp_head():
    p = Prop(24, 24, scale=0.86)
    pts = [(9 * math.cos(math.radians(22.5 + 45 * k)), 9 * math.sin(math.radians(22.5 + 45 * k))) for k in range(8)]
    p.poly(pts, 4, "3a3d46", bevel=1.5)
    p.poly([(x * .78, y * .78) for x, y in pts], 4, "f4d58a", bevel=1, over=True, light=.95)
    p.poly([(x * .48, y * .48) for x, y in pts], 7, IRON, bevel=2, over=True)
    p.disc(1.4, 10, IRON_L, bevel=1)
    yield "lamp_head", p


@pixel
def mailbox():
    p = Prop(18, 18, scale=0.86)
    p.box(12, 9, 9, "3c5b3a", r=3.2, bevel=3)
    with p.at(0, -1):
        p.box(8, 2.2, 10, "7d9b62", over=True)
    with p.at(0, 3.2):
        p.box(9, 1.2, 8, "22351f", over=True)
    yield "mailbox", p


@pixel
def trash_can():
    p = Prop(20, 20, scale=0.85)
    p.disc(7.2, 7, "7d828a", bevel=1.6)
    p.ring(6.0, 1.1, 7.2, "a7adb5")
    p.disc(4.8, 8, "8a9098", bevel=2.5)
    p.box(6, 2, 10, "4a4f58", r=1, over=True)
    yield "trash_can", p


@pixel
def call_box():
    p = Prop(20, 20, scale=0.85)
    p.box(11, 11, 10, "27468a", r=2, bevel=2)
    p.box(7, 7, 10.4, "3c62b4", r=1, bevel=1, over=True)
    p.disc(1.9, 12, "f0d070", metal=.8)
    yield "call_box", p


@pixel
def crate():
    p = Prop(28, 28, scale=0.92)
    p.box(22, 22, 14, WOOD_L, bevel=1)
    for k in (-1, 0, 1):
        with p.at(0, 5.6 * k - 2.8 + 2.8):
            p.line(-10, 3.2, 10, 3.2, .9, 14.1, WOOD, over=True, bevel=.2, power=1.4)
    p.line(-9, -9, 9, 9, 2.6, 15, "a86d42", over=True)
    for x, y, w, h in ((0, -9.6, 22, 2.8), (0, 9.6, 22, 2.8), (-9.6, 0, 2.8, 22), (9.6, 0, 2.8, 22)):
        with p.at(x, y):
            p.box(w, h, 15.4, "a86d42", over=True)
    yield "crate", p


@pixel
def barrel():
    p = Prop(22, 22, scale=0.88)
    p.disc(8.6, 12, WOOD, bevel=1.4)
    p.ring(8.0, 1.3, 13, IRON_L)
    p.disc(6.6, 11.5, WOOD_L, bevel=.5, over=True)
    for k in (-3.6, -1.2, 1.2, 3.6):
        p.line(k, -5.4, k, 5.4, .7, 11.6, WOOD_D, over=True, bevel=.2, power=1.5)
    p.disc(1.3, 12.4, IRON, over=True)
    yield "barrel", p


@pixel
def newsstand():
    p = Prop(50, 36, scale=0.93)
    p.box(44, 26, 10, WOOD_D, bevel=1)
    with p.at(0, 5.5):
        p.box(41, 13, 10.5, WOOD, over=True)
    for i, c in enumerate((PAPER, "e9e2cc", PAPER, "d9b9a0", PAPER, "b8c6cf", PAPER)):
        with p.at(-17.1 + i * 5.7, 6):
            p.box(4.7, 9.4, 11.5, c, bevel=.4, over=True)
            p.line(-1.6, -3, 1.6, -3, 1, 11.7, "3a3832", over=True, bevel=.2, power=1.6)
            p.box(2.6, 2.6, 11.7, "8d8778", over=True, bevel=.2)
    with p.at(0, -7.5):
        p.box(46, 13, 17, "2f5f4c", bevel=2)
        for k in range(-3, 4):
            with p.at(k * 6.6, 0):
                p.box(2.6, 13, 17.4, "4c8a70", over=True, bevel=.4)
    yield "newsstand", p


@pixel
def newspaper():
    """Loose sheets on the pavement: pixel art can't be turned freely, so each lie is drawn at its own angle."""
    for i, (kind, turn) in enumerate((("open", -8), ("open", 24), ("folded", 62), ("folded", -35), ("scrap", 10), ("scrap", 48))):
        p = Prop(22, 22, seed=i)
        with p.at(0, 0, turn):
            if kind == "open":
                p.box(16, 11, .9, PAPER, bevel=.5)
                p.line(0, -5.4, 0, 5.4, 1, 1, "b9b29c", over=True, bevel=.2)
                for s in (-1, 1):
                    p.line(4 * s - 2.4, -3.4, 4 * s + 2.4, -3.4, 1.5, 1, "3a3832", over=True, bevel=.2, power=1.5)
                    for y in (-.8, 1.2, 3.2):
                        p.line(4 * s - 2.6, y, 4 * s + 2.4, y, .8, 1, "8d8778", over=True, bevel=.2, power=1.3)
            elif kind == "folded":
                p.box(12, 8, 1.4, PAPER, bevel=.6)
                p.line(-4, -1.8, 4, -1.8, 1.5, 1.5, "3a3832", over=True, bevel=.2, power=1.5)
                p.line(-4, .8, 1, .8, .8, 1.5, "8d8778", over=True, bevel=.2, power=1.3)
                p.line(-4, 2.4, 3, 2.4, .8, 1.5, "8d8778", over=True, bevel=.2, power=1.3)
            else:
                p.poly([(-5, -3), (3, -4), (5, 2), (-2, 4)], .8, "d8d0b8", bevel=.6)
                p.line(-2, -.5, 2.4, -.8, .8, .9, "8d8778", over=True, bevel=.2, power=1.4)
        yield f"newspaper_{i}", p


# ------------------------------------------------------------------ the speakeasy


def chair_at(p, z=6):
    """A bentwood chair, its back at the top, as the game's."""
    p.disc(5.0, z, "8c3a2c", bevel=2.2)
    p.ring(4.6, 1.1, z, WOOD, bevel=.5)
    # the bentwood back: an arc of short strokes
    last = None
    for k in range(-4, 5):
        a = math.radians(-90 + k * 17)
        q = 6.6 * math.cos(a), 6.6 * math.sin(a)
        if last:
            p.line(*last, *q, 1.9, z + 6, WOOD_L if k < 1 else WOOD, bevel=.7)
        last = q


@pixel
def chair():
    for i in range(8):
        p = Prop(20, 20)
        with p.at(0, 0, i * 45):
            chair_at(p)
        yield f"chair_{i}", p


@pixel
def table_club():
    p = Prop(60, 60)
    for a in (-72, 44, 171):
        r = 19
        with p.at(r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), a + 90):
            chair_at(p, 5)
    p.disc(14, 10, CREAM, bevel=2)
    p.ring(13.2, .9, 10.1, "cfc3a6", over=True, bevel=.3)
    for a in (20, 140, 260):
        with p.at(8.6 * math.cos(math.radians(a)), 8.6 * math.sin(math.radians(a))):
            p.disc(1.9, 12, "9db7c4", bevel=.8)
            p.disc(1.0, 11.8, "b86a2c", over=True)
    p.disc(4.2, 14, BRASS, metal=.8, bevel=1.5)
    p.disc(3.0, 16, "ffe2a0", bevel=2, light=.97, over=True)
    yield "table_club", p


@pixel
def card_table():
    p = Prop(54, 54)
    for s in (-1, 1):
        with p.at(17.5 * s, 0, 90 * s):
            chair_at(p, 5)
    p.disc(14.5, 10, WOOD, bevel=1.6)
    p.disc(12.4, 9.6, "1f6b48", bevel=.6, over=True)
    for i in range(5):
        with p.at(-5.4 + i * 2.7, 4.6, -6):
            p.box(2.3, 3.6, 10, CREAM, over=True, bevel=.2)
            p.box(1, 1, 10.1, RED if i % 2 else "26262c", over=True, bevel=.1, power=1.5)
    for i, c in enumerate((RED, "2f4fa0", CREAM, RED)):
        with p.at(3 + (i % 2) * 2.8, -6 + (i // 2) * 2.6):
            p.disc(1.35, 11, c, bevel=.5)
    with p.at(-5.5, -5):
        p.disc(1.9, 12, "c8d6dc", bevel=.6)
        p.disc(1.1, 11.8, "b86a2c", over=True)
    yield "card_table", p


@pixel
def stool():
    p = Prop(16, 16, scale=0.85)
    p.disc(6, 8, "c9ccd2", bevel=1.2, metal=.8)
    p.disc(4.8, 9, RED, bevel=3)
    yield "stool", p


@pixel
def bar_counter():
    p = Prop(184, 28, seed=4)
    p.box(178, 20, 12, WOOD, r=2, bevel=1.4)
    with p.at(0, -1.2):
        p.box(172, 12.5, 12.4, "8a4a2a", r=1, over=True, bevel=.8)
    for y in (-5, -1.6, 2):
        p.line(-84, y, 84, y, .7, 12.5, "74391f", over=True, bevel=.2, power=1.2)
    p.line(-87, 7.6, 87, 7.6, 1.7, 13.4, BRASS, metal=.9, over=True)
    with p.at(-74, -1):
        p.box(17, 10, 17, "33363e", r=1, bevel=1.4)
        with p.at(0, 1.8):
            p.box(11, 3.6, 17.4, BRASS, metal=.8, over=True)
        with p.at(0, -2.4):
            p.box(9, 2.2, 17.4, "e8e2cc", over=True)
    rnd = random.Random(7)
    for k in range(11):
        x = -56 + k * 13 + rnd.uniform(-3, 3)
        with p.at(x, rnd.uniform(-3.5, 2.5)):
            if k % 4 == 2:
                p.disc(2.2, 20, "2c5a3c" if k % 8 == 2 else "6a3418", bevel=1.4)
                p.disc(1, 22, BRASS, metal=.8, over=True)
            else:
                p.disc(1.9, 14.5, "b9cbd4", bevel=.5)
                p.disc(1.1, 14.2, "c07a30", over=True)
    yield "bar_counter", p


@pixel
def back_bar():
    p = Prop(184, 22, seed=5)
    p.box(178, 16, 14, WOOD_D, r=1, bevel=1)
    with p.at(0, -6.4):
        p.box(178, 2.4, 22, WOOD, over=True)
    rnd = random.Random(11)
    colours = ["2f6b46", "8a3a1e", "c08a36", "d8d2bc", "7a1f2a", "3a5a8a", "5a3418", "a9b8a0"]
    for row, y in enumerate((-2.2, 3.4)):
        x = -84.0
        while x < 85:
            r = rnd.choice((1.7, 2.0, 2.0, 2.3))
            with p.at(x + r, y):
                p.disc(r, 19 - row * 2, rnd.choice(colours), bevel=r)
                p.disc(.75, 21 - row * 2, rnd.choice(("e8dcb8", BRASS, "2a2420")), over=True, power=1.3)
            x += 2 * r + rnd.choice((.7, .7, 1.2, 2.6))
    yield "back_bar", p


@pixel
def piano():
    p = Prop(60, 44)
    with p.at(-25.5, 0):
        p.box(5.5, 14, 6, WOOD_D, r=1, bevel=1.4)
    black = "20222c"
    p.poly([(-18, -16), (6, -16), (18, -12), (25, -3), (25, 5), (17, 11), (4, 15), (-18, 16)], 12, black, bevel=1.4)
    p.poly([(-11, -13), (5, -13), (15.5, -9.6), (21.5, -2), (21.5, 3.6), (15, 8.4), (3, 12), (-11, 13)], 13, "30344a", bevel=1, over=True)
    p.poly([(-9, -11), (2, -11), (13, -8), (11.5, -5.5), (1, -8), (-9, -8)], 13.2, "6d78a0", bevel=.4, over=True)
    with p.at(-15.5, 0):
        p.box(6, 30, 12.6, CREAM, over=True, bevel=.6)
        for k in range(10):
            with p.at(1.1, -13.2 + k * 2.95):
                p.box(3.6, 1.2, 13, "17171c", over=True, bevel=.2, power=1.3)
    yield "piano", p


@pixel
def bandstand():
    p = Prop(64, 116)
    p.disc(57, 5, WOOD, ry=56, bevel=1.6)
    edge = 30
    with p.at(edge, 0):
        p.disc(57, 5, WOOD, ry=55, bevel=1.6)
        p.disc(51.5, 5.4, "7c1f2c", ry=50, bevel=1, over=True)
        p.ring(47, 1.4, 5.6, "a8343c", ry=45.5, over=True, bevel=.3)
    p.M[(p.x > edge) | (((p.x - edge) / 57) ** 2 + (p.y / 55) ** 2 > 1)] = 0
    p.H[p.M == 0] = 0
    for y in (-32, 24):
        with p.at(2, y):
            p.box(5, 8, 12, "2a2a30")
            with p.at(1.6, 0):
                p.box(2.6, 7, 12.4, PAPER, over=True)
    with p.at(14, 38):
        p.disc(7.5, 14, "d8dade", metal=.6, bevel=1.2)
        p.disc(6, 13.6, "b23434", over=True, bevel=2)
    with p.at(4, 32):
        p.disc(4, 17, BRASS, metal=.9, bevel=2)
    yield "bandstand", p


@pixel
def microphone():
    p = Prop(20, 20, scale=0.88)
    p.disc(5, 2, IRON, bevel=1.5)
    p.disc(3, 12, "9aa0aa", metal=.8, bevel=1.5)
    with p.at(2.6, 0):
        p.box(4, 5.4, 14, "c8ccd4", r=1.2, metal=.8)
        p.line(.6, -1.8, .6, 1.8, .9, 14.4, IRON, over=True, bevel=.2, power=1.5)
    yield "microphone", p


@pixel
def rug():
    p = Prop(76, 50)
    for r, c in ((35, "a8803c"), (30.5, "8c2430"), (25, "3f6283"), (19.5, "a8803c"), (14, "8c2430"), (8.5, "c9b27a")):
        p.disc(r, .6, c, ry=r * .62, bevel=.5, over=True)
    yield "rug", p, False


@pixel
def palm():
    p = Prop(32, 32, scale=0.92)
    p.disc(5.5, 8, "9a5a34", bevel=1)
    p.disc(4.2, 7.6, "3a2a1c", over=True)
    for k in range(9):
        a = math.radians(k * 40 + 8)
        c, s = math.cos(a), math.sin(a)
        r = 12.6 if k % 2 else 10.6
        for t in range(5):
            u0, u1 = t / 5, (t + 1) / 5
            p.line(c * r * u0, s * r * u0, c * r * u1, s * r * u1, 4.2 - 2.9 * abs(u0 - .35), 20 - 9 * u0 * u0 + k % 3, "3f8046" if k % 2 else "2d6238", bevel=1.6)
        p.line(c * 2, s * 2, c * r * .8, s * r * .8, .7, 23, "7fb45c", bevel=.3, over=True)
    yield "palm", p


@pixel
def coat_rack():
    p = Prop(20, 20, scale=0.92)
    p.disc(2, 26, WOOD, bevel=1)
    for a, c in ((20, "3a4056"), (140, "5c4632"), (255, "2c2c32")):
        with p.at(4.6 * math.cos(math.radians(a)), 4.6 * math.sin(math.radians(a)), a):
            p.disc(4.6, 18, c, ry=3, bevel=2.4)
    with p.at(-2.4, -2.4):
        p.disc(3.8, 24, "5c3f29", bevel=.8)
        p.disc(2, 26, "72503a", bevel=1.4)
    yield "coat_rack", p


@pixel
def spittoon():
    p = Prop(14, 14, scale=0.8)
    p.disc(4.6, 5, BRASS, metal=.9, bevel=1.8)
    p.disc(2.2, 4, "3a2a12", over=True)
    yield "spittoon", p


# ------------------------------------------------------------------ the cemetery (both treatments)


def slab(p, w, h, arch=True, c=STONE, moss=0, tall=26, deep=4.5):
    """A standing stone, shown as the figures are: leaning back a little, so its face can be read."""
    f = p.arch if arch else (lambda ww, hh, z, col, **k: p.poly([(-ww / 2, -hh), (ww / 2, -hh), (ww / 2, 0), (-ww / 2, 0)], z, col, **k))
    with p.at(0, h / 2 + 1.5):
        p.box(w + 4, 5.5, 3, STONE_D, r=1)
    with p.at(0, h / 2 - deep):
        f(w, h, tall, STONE_L if c == STONE else c, bevel=1.2)
    with p.at(0, h / 2):
        f(w - .6, h - 1, tall, c, bevel=.8, over=True, light=.62)
    if moss:
        rnd = random.Random(moss)
        for _ in range(5):
            x, y = rnd.uniform(-w / 2, w / 2), rnd.uniform(-h * .1, h / 2)
            with p.at(x, y):
                hit = p.M > 0
                p.disc(rnd.uniform(1, 2.2), tall + .4, MOSS, over=True, bevel=.5, light=.7)
                new = (p.M > 0) & ~hit
                p.M[new] = 0
                p.H[new] = 0


def words(p, ys, w, y0=0):
    for y, k in ys:
        p.line(-w * k, y + y0, w * k, y + y0, 1.0, 27, "4b4e4e", over=True, bevel=.2, power=1.5, light=.6)


@both
def grave_round():
    for i, (w, h, m) in enumerate(((17, 17, 0), (15, 15, 3), (19, 19, 5))):
        p = Prop(28, 30, seed=20 + i)
        slab(p, w, h, moss=m)
        words(p, ((-3.2, .22), (0, .3), (3, .24)), w)
        yield f"grave_round_{i}", p


@both
def grave_square():
    for i, (w, h, m) in enumerate(((18, 14, 0), (22, 17, 7))):
        p = Prop(32, 30, seed=30 + i)
        slab(p, w, h, arch=False, c="7c8286", moss=m)
        words(p, ((-2.4, .3), (.6, .36), (3.4, .2)), w)
        yield f"grave_square_{i}", p


@both
def grave_cross():
    for i, c in enumerate((STONE, "a29c8c")):
        p = Prop(28, 36, seed=40 + i)
        with p.at(0, 11):
            p.box(17, 7, 4, STONE_D, r=1)
            p.box(12, 5.5, 8, STONE, r=1, bevel=1.4)
        for lift, colour, light in ((-3, STONE_L, None), (0, c, .64)):
            with p.at(0, lift):
                for w, h, y in ((5, 25, -2), (17, 5, -7)):
                    with p.at(0, y):
                        p.box(w, h, 28, colour, bevel=1, over=lift == 0, light=light)
        if i:
            p.ring(5.2, 1.6, 28, c, bevel=.4, light=.6)
        yield f"grave_cross_{i}", p


@both
def grave_obelisk():
    p = Prop(30, 46, seed=50)
    with p.at(0, 12):
        p.box(22, 15, 5, STONE_D, r=1)
        p.box(17, 11.5, 11, STONE, r=.5, bevel=1.2)
    p.poly([(-4, -18), (4, -18), (5.8, 10), (-5.8, 10)], 40, "8a8c8a", bevel=.8, light=.62)
    p.poly([(-4, -18), (-1, -18), (-2.2, 10), (-5.8, 10)], 40.2, STONE_L, bevel=.5, over=True, light=.9)
    p.poly([(0, -22), (4, -18), (-4, -18)], 46, STONE_L, bevel=.4, over=True, light=.97)
    words(p, ((3, .16), (6, .2)), 17)
    yield "grave_obelisk", p


@both
def grave_ledger():
    for i in range(2):
        p = Prop(28, 46, seed=60 + i)
        p.box(20, 38, 4, STONE_D, r=1, bevel=1)
        p.box(17, 35, 6, STONE if i else "96928a", r=1, bevel=1.4, over=True)
        if i:
            p.line(0, -13, 0, -3, 2, 6.8, STONE_L, over=True, bevel=.5)
            p.line(-3.4, -10, 3.4, -10, 2, 6.8, STONE_L, over=True, bevel=.5)
        else:
            p.line(-6, -14, 6, -14, 1, 6.1, "4b4e4e", over=True, bevel=.2, power=1.5)
        for y, k in ((2, 5.5), (5, 4), (8, 5), (11, 3)):
            p.line(-k, y, k, y, 1, 6.1, "4b4e4e", over=True, bevel=.2, power=1.5)
        yield f"grave_ledger_{i}", p


@both
def angel():
    """The stone angel at the middle of the paths."""
    p = Prop(50, 54, seed=70)
    with p.at(0, 12):
        p.box(30, 22, 6, STONE_D, r=1.5, bevel=1.5)
        p.box(24, 17, 14, STONE, r=1, bevel=1.5)
    for s in (-1, 1):
        for k, (dx, dy, r, rr, a) in enumerate(((11, 1, 9, 3.6, -74), (11, -7, 11, 4.6, -56))):
            with p.at(dx * s, dy, a * s):
                p.disc(r, 32 + k * 2, ("a4a69e", "c2c2b8")[k], ry=rr, bevel=3)
    with p.at(0, 4):
        p.disc(6.4, 34, "787c7a", ry=10.5, bevel=4)
        p.line(0, -2, 0, 8, 1.1, 36, "565a5a", bevel=.5, over=True)
    with p.at(0, 0):
        p.disc(3.4, 41, "c2c2b8", ry=2.2, bevel=1.5)
    with p.at(0, -9):
        p.disc(4.6, 46, "cfcfc4", bevel=3.6)
    yield "angel", p


@both
def tomb():
    p = Prop(40, 58, seed=75)
    p.box(32, 50, 5, STONE_D, r=1, bevel=1.5)
    p.box(27, 45, 15, STONE, r=1, bevel=1.5)
    p.box(22, 40, 18, STONE_L, r=1, bevel=4, over=True)
    p.line(0, -15, 0, 8, 3, 19, STONE, over=True, bevel=1)
    p.line(-5.5, -8, 5.5, -8, 3, 19, STONE, over=True, bevel=1)
    yield "tomb", p


@both
def mound():
    p = Prop(26, 46, seed=80)
    p.disc(10, 4, "5a4430", ry=19, bevel=8)
    rnd = random.Random(3)
    for _ in range(26):
        a, r = rnd.uniform(0, 6.28), rnd.uniform(0, .85)
        with p.at(9 * r * math.cos(a), 17 * r * math.sin(a)):
            p.disc(rnd.uniform(.8, 1.7), 5, rnd.choice(("6f573e", "443323", "7c6448")), bevel=1)
    yield "mound", p


@both
def flowers():
    for i, cs in enumerate((("d8d4c4", "c9b7d8"), ("c23a44", "e6a0a0"))):
        p = Prop(16, 16, seed=85 + i)
        with p.at(0, 0, -30 + 70 * i):
            for k in range(-2, 3):
                p.line(0, 5, k * 1.6, -2, 1, 2, "3f6a3a", bevel=.4)
            for k in range(7):
                with p.at(-3.6 + (k % 4) * 2.4, -3.6 + (k // 4) * 2.5):
                    p.disc(1.6, 4, cs[k % 2], bevel=1.2)
        yield f"flowers_{i}", p


@both
def urn():
    p = Prop(26, 26, seed=90)
    p.box(16, 16, 8, STONE, r=1, bevel=1.5)
    p.disc(7, 16, STONE_L, bevel=1.4)
    p.disc(5.2, 15, "33261a", over=True)
    rnd = random.Random(5)
    for k in range(13):
        a, r = k * 2.4, 1.5 * math.sqrt(k)
        with p.at(r * math.cos(a), r * math.sin(a)):
            p.disc(1.7, 17 + rnd.random(), rnd.choice(("48753f", "5d8a4a", "b9485a", "e2d6c0")), bevel=1.3)
    yield "urn", p


@both
def bench():
    p = Prop(52, 22, seed=95)
    for s in (-1, 1):
        with p.at(20 * s, 0):
            p.box(2.4, 15, 6, IRON, r=1)
    for k in range(3):
        with p.at(0, -1 + k * 3.6):
            p.box(46, 2.8, 8, WOOD_L if k % 2 else "7f5132", bevel=.6)
    with p.at(0, -6):
        p.box(46, 2.4, 15, WOOD, bevel=.8)
    yield "bench", p


def crown(p, r, hue, seed, lumps, z=60, flat=.9):
    """Clumps of leaves, the big ones first and the small ones on top; hue runs from shadow to sunlit."""
    rnd = random.Random(seed)
    for size, count, up in ((.30, lumps, 0), (.17, lumps * 4, 5), (.09, lumps * 9, 9)):
        for k in range(count):
            a, q = k * 2.39996 + size * 40, r * (1 - size) * math.sqrt((k + .5) / count)
            x, y = q * math.cos(a) + rnd.uniform(-2, 2), q * math.sin(a) * flat + rnd.uniform(-2, 2)
            lit = (-x * .55 - y * .835) / r + rnd.uniform(-.45, .45)     # the side towards the light is the sunlit one
            tone = hue[0] if lit < -.35 else hue[1] if lit < .2 else hue[2] if lit < .62 else hue[3]
            s = r * size * rnd.uniform(.8, 1.15)
            with p.at(x, y, rnd.uniform(0, 180)):
                p.disc(s, z + up - q * .25 + rnd.uniform(0, 5), tone, ry=s * rnd.uniform(.62, .95), bevel=s, dome=s * .55)


@both
def tree():
    for i, (r, hue, lumps) in enumerate(((50, ("264a2e", "33623a", "417545", "5e8f4c"), 14), (43, ("3b4a27", "52622e", "6c7434", "92903e"), 12),
                                         (46, ("5c361d", "7c4a22", "9a6228", "bf8636"), 13))):
        p = Prop(r * 2 + 18, r * 2 + 18, seed=100 + i)
        crown(p, r, hue, 40 + i, lumps)
        yield f"tree_{i}", p


@both
def yew():
    """The dark clipped cones beside the gate and the chapel."""
    p = Prop(40, 40, seed=110)
    for k in range(5):
        r = 16 - k * 3
        for j in range(11 - k):
            a = j * 2 * math.pi / (11 - k) + k * .3
            with p.at(r * .72 * math.cos(a), r * .72 * math.sin(a)):
                p.disc(4.6 - k * .3, 12 + k * 9, ("1f4034", "274c3a", "2f5a41")[(j + k) % 3], bevel=4, dome=2.5)
    p.disc(2, 58, "4f8058", bevel=2)
    yield "yew", p


@both
def shrub():
    for i in range(2):
        p = Prop(34, 28, seed=115 + i)
        crown(p, 14 - i * 2, ("234528", "2f5935", "3f7040", "5f8a4a"), 60 + i, 6, z=12, flat=.72)
        yield f"shrub_{i}", p


@both
def tuft():
    for i in range(3):
        p = Prop(14, 12, seed=120 + i)
        rnd = random.Random(70 + i)
        for k in range(6 + i):
            x = rnd.uniform(-4, 4)
            p.line(x, 3, x + rnd.uniform(-2, 2), -2.5 - rnd.random() * 2, 1.15, 2 + rnd.random(), rnd.choice(("3f6c36", "558246", "2f5630")), bevel=.5)
        yield f"tuft_{i}", p, False


@both
def leaves():
    for i in range(3):
        p = Prop(38, 30, seed=125 + i)
        rnd = random.Random(80 + i)
        for k in range(15):
            with p.at(rnd.gauss(0, 7), rnd.gauss(0, 5), rnd.uniform(0, 180)):
                p.disc(1.9, .6, rnd.choice(("a8682c", "8a4a22", "c0903a", "6e4a28")), ry=1.15, bevel=.6)
        yield f"leaves_{i}", p, False


@both
def pier():
    """A gate pier's cap: the stone below it is built in the scene."""
    p = Prop(30, 30, seed=130)
    p.box(24, 24, 4, STONE, r=1, bevel=2)
    p.box(18, 18, 6, STONE_L, r=1, bevel=4)
    p.disc(6.5, 12, STONE_L, bevel=6, dome=6)
    yield "pier", p


@both
def lantern():
    """A low iron lantern for the paths."""
    p = Prop(18, 18, seed=135)
    p.box(11, 11, 5, IRON, r=1.5, bevel=1.5)
    p.box(7.4, 7.4, 5.2, "f2cf86", r=.5, over=True, light=.95)
    p.line(-3.7, 0, 3.7, 0, .9, 6, IRON, over=True, bevel=.2, power=1.4)
    p.line(0, -3.7, 0, 3.7, .9, 6, IRON, over=True, bevel=.2, power=1.4)
    p.disc(1.9, 9, IRON_L, bevel=1)
    yield "lantern", p


def main():
    wanted = set(sys.argv[1:])
    for kinds, treatments in ((PIXEL, ("Pixel",)), (BOTH, ("Pixel", "Painted"))):
        for f in kinds:
            if wanted and f.__name__ not in wanted:
                continue
            for name, p, *ground in f():
                ground = ground[0] if ground else True
                for t in treatments:
                    folder = os.path.join(pp.OUT, t)
                    os.makedirs(folder, exist_ok=True)
                    img = bleed(p.pixel(ground, outline=ground or f is rug)) if t == "Pixel" else p.painted(ground)
                    img.save(os.path.join(folder, name + ".png"), optimize=True)
            print(f.__name__, end=" ", flush=True)
    print()


if __name__ == "__main__":
    main()
