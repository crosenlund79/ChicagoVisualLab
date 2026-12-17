"""Pixel-art versions of ChicagoUnity's furniture for the opened buildings:  python Tools/art/make_rooms.py [name ...]

Same size and layout as the painted originals in Resources/Lab/Ref/interiors. Pixel art can't be turned by the engine, so a
piece that stands along another wall is drawn again for that side (NAME_90, NAME_180, NAME_270), always lit from the same side.
The pew and the candle stand exist in no other project: they are drawn once and finished in both treatments.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import BRASS, CREAM, GREEN, INK, IRON, IRON_L, PAPER, RED, WOOD, WOOD_D, WOOD_L  # noqa: E402
import paint_people as pp  # noqa: E402
from propkit import Prop, bleed  # noqa: E402

LEATHER, VELVET, STEEL, TIN = "8a3a22", "8e1f28", "8d939c", "b9c4cc"
ROOM = {}


def piece(w, h, *turns, own=False):
    def keep(f):
        ROOM[f.__name__] = (w, h, turns, own, f)
        return f
    return keep


def slab(p, x, y, w, h, z, c, r=0.0, **k):
    with p.at(x, y):
        p.box(w, h, z, c, r=r, over=True, **k)


def dot(p, x, y, r, z, c, **k):
    with p.at(x, y):
        p.disc(r, z, c, over=True, **k)


@piece(22, 22, 90, 180, 270)
def armchair(p):
    p.box(17, 18, 8, LEATHER, r=3.5, bevel=2)
    slab(p, 0, 1.5, 9.5, 12, 7, "a34a2c", r=2, bevel=1.5)
    slab(p, 0, -7, 15, 3.6, 13, "74301c", r=1.6, bevel=1.4)


@piece(52, 19, 90, 180, 270)
def couch(p):
    p.box(48, 15.5, 8, "4a2a20", r=3, bevel=1.8)
    for k in (-1, 0, 1):
        slab(p, k * 12.6, 1.8, 11.8, 9.4, 8.4, "6a3c2c", r=1.2, bevel=1.2)
    slab(p, 0, -5.8, 44, 3.4, 13, "3c2119", r=1.5, bevel=1.4)


@piece(34, 62, 90, 180)
def bed(p):
    p.box(31, 58, 5, IRON, r=1, bevel=.8)
    slab(p, 0, 0, 28, 55, 9, "ddd6c6", r=1, bevel=1.2)
    slab(p, 0, 9, 28, 36, 10.5, "5c6a86", r=1.5, bevel=1.6)
    slab(p, 0, -8.6, 28, 3, 11.4, "7c8aa6", bevel=.8)
    slab(p, 0, -20, 21, 10, 13, "f2eee2", r=3, bevel=3)
    for x in (-8, 0, 7):
        p.line(x, 0, x - 1, 24, .9, 10.8, "465270", over=True, bevel=.3, power=1.3)
    for x in (-14.4, 14.4):
        for y in (-27.6, 27.6):
            dot(p, x, y, 1.5, 15, BRASS, metal=.8)


@piece(96, 56)
def billiard_table(p):
    p.box(92, 52, 12, WOOD, r=3, bevel=1.4)
    p.box(80, 40, 11, "24694a", r=1, over=True, bevel=.6)
    for x in (-39, 0, 39):
        for y in (-19.6, 19.6):
            dot(p, x, y, 2.3, 11.4, "0c0c10", power=1.4)
    p.line(-30, -11, 10, 14, 1.2, 13, "c99a5e", over=True, power=1.6)
    dot(p, -13, 1, 1.6, 14, CREAM, power=1.5)
    for k, c in enumerate((RED, "e0b030", "2f4fa0", "1c1c22", "6a2c7a", GREEN, "d0642c", RED, "e0b030")):
        row, col = ((0, 0), (1, 0), (1, 1), (2, 0), (2, 1), (2, 2), (3, 0), (3, 1), (3, 2))[k]
        dot(p, 20 + row * 2.5, -row * 1.35 + col * 2.7, 1.35, 13.5, c, power=1.2)


@piece(72, 36, 180)
def desk(p):
    p.box(69, 32, 13, "7a4a2a", r=1, bevel=1.3)
    p.box(64, 27.5, 13.3, "8d5834", r=1, over=True, bevel=.4)
    slab(p, 2, 1, 26, 17, 13.8, PAPER, bevel=.3)
    for y in (-3.5, -1, 1.5, 4):
        p.line(-6, y, 9, y, .8, 14, INK, over=True, bevel=.2, power=1.25)
    slab(p, 23, -6, 14, 10, 14.6, "2c4a38", r=.6, bevel=.6)
    slab(p, 23, 7.5, 10, 7, 15, "1d1d22", r=1, bevel=1)
    dot(p, -24, -7, 5.2, 20, "2c7a54", bevel=4)
    dot(p, -24, -7, 1.5, 22, "f4e6b0", light=.97, power=1.4)


@piece(30, 24, 90, 180, 270)
def cabinet(p):
    p.box(27, 20, 22, WOOD_D, r=.6, bevel=1.2)
    p.box(23, 16, 22.2, WOOD, over=True, bevel=.4)
    with p.at(-1, 0, -7):
        p.box(13, 8, 22.8, PAPER, over=True, bevel=.3)
    p.line(-3.5, -1.4, 3, -2.2, .8, 23, INK, over=True, bevel=.2, power=1.3)


@piece(22, 18, 90, 180, 270)
def filing_cabinet(p):
    p.box(19, 15, 20, "5d6b60", r=.8, bevel=1.2)
    for y in (-4.2, 0, 4.2):
        slab(p, 0, y, 16, 3.2, 20.3, "74857a", bevel=.4)
        slab(p, 0, y, 4.4, 1.2, 20.8, TIN, metal=.6, power=1.5)


@piece(50, 50)
def flat_table(p):
    for s in (-1, 1):
        dot(p, 0, 21 * s, 4.4, 6, LEATHER, bevel=2)
        p.line(-5, 23.6 * s, 5, 23.6 * s, 1.5, 12, WOOD, bevel=.6)
    slab(p, 0, 0, 31, 26, 12, "e2ddcf", r=1, bevel=.8)
    for k in range(-2, 3):
        p.line(k * 6, -12, k * 6, 12, 1.1, 12.2, "a8574c", over=True, bevel=.2, power=1.4)
        p.line(-15, k * 5, 15, k * 5, 1.1, 12.2, "a8574c", over=True, bevel=.2, power=1.4)
    slab(p, -4, -2, 11, 8, 12.8, PAPER, bevel=.3)
    for y in (-4, -1.6, .8):
        p.line(-7.5, y, -1, y, .8, 13, INK, over=True, bevel=.2, power=1.3)
    dot(p, 8, -6, 2.5, 14, BRASS, metal=.6)
    dot(p, 9, 5, 1.9, 14, "9db7c4")


@piece(60, 25, 90, 270)
def produce(p):
    rnd = random.Random(3)
    for k, c in enumerate((("b3282a", "c8403a"), ("a07a48", "8a6538"), ("5f9a3a", "7cb24c"))):
        x = -19.2 + k * 19.2
        slab(p, x, 0, 18, 21, 9, WOOD_L, bevel=.8)
        slab(p, x, 0, 14.6, 17.6, 6, WOOD_D, bevel=.4)
        for j in range(11):
            dot(p, x + rnd.uniform(-5.4, 5.4), rnd.uniform(-6.6, 6.6), 2.5, 9 + j * .12, c[j % 2], bevel=2.5)


@piece(44, 13, 90, 180)
def radiator(p):
    for k in range(9):
        slab(p, -17.8 + k * 4.45, 0, 3.6, 9.6, 14, "a9a594", r=1.6, bevel=1.5)
    dot(p, 20.4, 2.4, 1.5, 10, BRASS, metal=.8)


@piece(28, 28)
def sacks(p):
    for x, y, c in ((-5, -5, "cbb98e"), (5.4, -3.4, "d8c79c"), (0, 5.6, "d2c094")):
        dot(p, x, y, 6.9, 9 if y < 0 else 12, c, bevel=6, ry=6.2)
        with p.at(x, y):
            p.line(-3, 0, 3, -.4, 1, 13.4, "8a774c", over=True, bevel=.3, power=1.5)


@piece(20, 20, 180)
def safe(p):
    p.box(17, 17, 18, "2c3038", r=1, bevel=1.4)
    p.box(12.5, 12.5, 18.3, "3a404b", r=1, over=True, bevel=.5)
    dot(p, 0, .5, 3.1, 20, BRASS, metal=.8)
    dot(p, 0, .5, 1.1, 21, IRON, power=1.5)


@piece(118, 20, 90, 180, 270)
def shelf_grocery(p):
    p.box(115, 16.5, 20, WOOD, r=.6, bevel=1)
    p.box(111, 12.5, 18, WOOD_D, over=True, bevel=.4)
    rnd, x = random.Random(21), -53.5
    while x < 53:
        kind = rnd.random()
        if kind < .55:
            for y in (-3.2, 3.2):
                dot(p, x + 2, y, 2.1, 20.5, rnd.choice((RED, GREEN, "c8a03a", "3a5a8a", TIN)), bevel=.8)
                dot(p, x + 2, y, .9, 21, TIN, metal=.6, power=1.3)
            x += 5.2
        else:
            w = rnd.choice((6, 7))
            slab(p, x + w / 2, 0, w, 10.5, 21, rnd.choice((PAPER, "c9a468", "9c4434", "dcd2b4")), bevel=.5)
            p.line(x + 1.5, 0, x + w - 1.5, 0, 1, 21.3, INK, over=True, bevel=.2, power=1.4)
            x += w + 1.2


@piece(96, 24, 90)
def shop_counter(p):
    p.box(93, 20, 14, WOOD, r=1, bevel=1.4)
    p.box(88, 15, 14.3, "8d5834", r=1, over=True, bevel=.4)
    slab(p, -33, -.5, 17, 14, 22, BRASS, r=1, metal=.7, bevel=1.6)
    slab(p, -33, -3.4, 13, 4, 22.6, "2a2a2e", bevel=.4)
    for k in range(4):
        for y in (1.2, 4.2):
            dot(p, -38 + k * 3.3, y, 1.1, 23, CREAM, power=1.4)
    dot(p, 24, 0, 5.8, 17, STEEL, metal=.7, bevel=1.6)
    dot(p, 24, 0, 3.8, 16.6, TIN, metal=.4, bevel=1)
    slab(p, 38.5, 0, 8.6, 14, 15.4, "b98a55", r=2, bevel=1)


@piece(30, 30)
def side_table(p):
    p.disc(13, 10, WOOD_D, bevel=1.4)
    p.disc(10.6, 10.2, CREAM, over=True, bevel=.6)
    for a, c, r in ((30, "9db7c4", 2.2), (150, BRASS, 2.4), (265, RED, 2)):
        dot(p, 5.4 * math.cos(math.radians(a)), 5.4 * math.sin(math.radians(a)), r, 12, c)


@piece(56, 20, 90, 180, 270)
def sideboard(p):
    p.box(53, 16, 15, WOOD_D, r=.8, bevel=1.2)
    p.box(49, 12.5, 15.2, WOOD, over=True, bevel=.4)
    for k, c in enumerate(("3a6a44", "c08a36", "8a3a1e", "c08a36", "3a6a44")):
        dot(p, -20 + k * 5.4, -1.6, 2, 21, c)
        dot(p, -20 + k * 5.4, -1.6, .8, 22, CREAM, power=1.3)
    for k in range(3):
        dot(p, 10 + k * 4.2, 2.6, 1.6, 17, TIN, power=1.2)
    slab(p, 20, -2.4, 8, 5.4, 17, "8d5834", r=.6)


@piece(26, 24, 90, 180, 270)
def stove(p):
    p.box(23, 20, 15, "23262d", r=1, bevel=1.3)
    for x in (-5.2, 5.2):
        for y in (-4.4, 4.4):
            with p.at(x, y):
                p.ring(3.2, 1.1, 15.4, STEEL, over=True, bevel=.4)
    dot(p, 5.2, -4.4, 3.9, 19, TIN, metal=.7, bevel=1.2)
    p.line(8, -6.4, 11.4, -9, 1.3, 19, IRON_L, over=True)


@piece(46, 24, 90, 180, 270)
def wardrobe(p):
    p.box(43, 20.5, 30, WOOD_D, r=.8, bevel=1.3)
    p.box(39, 16.5, 30.3, WOOD, over=True, bevel=.5)
    p.line(0, -8, 0, 8, .9, 30.5, WOOD_D, over=True, bevel=.2, power=1.5)
    slab(p, 10, 0, 14, 12.6, 31, "a8c4d0", r=.6, bevel=.5)
    p.line(6, 4, 13, -4, 1.4, 31.2, "dcecf0", over=True, bevel=.2, power=1.3)
    for x in (-1.9, 1.9):
        dot(p, x, 1, 1, 31, BRASS, metal=.8, power=1.5)


@piece(92, 26, 90, 180, 270)
def workbench(p):
    p.box(89, 22, 13, "8a6236", r=.6, bevel=1.2)
    for y in (-5.2, 0, 5.2):
        p.line(-43, y, 43, y, .8, 13.1, "6a4826", over=True, bevel=.2, power=1.25)
    slab(p, -32, 4.4, 13, 8, 16, STEEL, r=.6, metal=.5)
    for a, c in ((-8, STEEL), (4, WOOD_L), (15, STEEL)):
        p.line(a - 4, -6, a + 4, 6, 1.5, 14.6, c, over=True, metal=.7 if c == STEEL else 0, power=1.4)
    with p.at(30, -1):
        p.ring(4.6, 2.2, 15.4, "3c4048", over=True, bevel=.9)


@piece(32, 25, 90, 270)
def barber_chair(p):
    p.box(25, 17, 9, TIN, r=3, metal=.5, bevel=1.6)
    slab(p, -1, 0, 16, 13, 11, VELVET, r=3, bevel=2.4)
    slab(p, -12, 0, 6, 8.4, 13, "a82c34", r=2, bevel=1.8)
    slab(p, 13, 0, 5, 10, 6, TIN, r=1, metal=.6)
    for y in (-8, 8):
        slab(p, -1, y, 13, 2.6, 13, CREAM, r=1, bevel=.8)


@piece(150, 20, 180)
def barber_counter(p):
    p.box(147, 17, 13, "e4dfd0", r=1, bevel=1.2)
    slab(p, 0, -6.6, 147, 3.4, 22, "a8c4d0", bevel=.6)
    rnd = random.Random(5)
    for k in range(15):
        x = -67 + k * 9.6
        if k % 3 == 1:
            p.line(x - 2.4, 2.6, x + 2.6, .6, 1.2, 13.8, STEEL, over=True, metal=.6, power=1.5)
        else:
            dot(p, x, 1.6, 2.1, 17, rnd.choice(("6a3a8a", "3a7a4a", "c08a36", "3a6a9a", CREAM)))
            dot(p, x, 1.6, .8, 18, TIN, power=1.3)


@piece(74, 28)
def altar(p):
    p.box(71, 24, 15, "e8e2d2", r=.6, bevel=1)
    slab(p, 0, 9.4, 71, 5.4, 15.2, RED, bevel=.6)
    p.line(-34, 6.4, 34, 6.4, 1.1, 15.6, BRASS, over=True, metal=.7, power=1.4)
    slab(p, 0, -2, 19, 10, 16.4, PAPER, r=.4, bevel=.4)
    p.line(0, -7, 0, 3, 1, 16.6, "8d8778", over=True, bevel=.2, power=1.5)
    for x in (-26, 26):
        dot(p, x, -2.4, 3.4, 17, BRASS, metal=.8, bevel=1.4)
        dot(p, x, -2.4, 1.3, 24, "fff0b8", light=.98, power=1.6)


@piece(18, 14)
def radio(p):
    p.box(15, 11, 12, WOOD, r=3, bevel=1.8)
    slab(p, 0, 1.2, 8, 4, 12.3, "e0c890", r=.6, bevel=.4)


@piece(34, 15, own=True)
def pew_short(p):
    p.box(31, 11.5, 6, "7a4a2a", r=.6, bevel=1)
    slab(p, 0, -1.6, 27.4, 5.4, 6.2, "8d5834", bevel=.5)
    slab(p, 0, 4.2, 31, 2.4, 13, "5a341c", bevel=.6)
    for x in (-14.6, 14.6):
        slab(p, x, 0, 2, 11.5, 11, "5a341c", bevel=.5)


@piece(26, 13, own=True)
def candle_stand(p):
    p.box(21, 6.5, 12, IRON, r=1, bevel=1)
    for k in range(5):
        x = -8 + k * 4
        dot(p, x, 0, 1.4, 14, "e8dfc4", bevel=.6)
        dot(p, x, 0, .8, 16, "ffdf90", light=.98, power=2)


def main():
    wanted = set(sys.argv[1:])
    for name, (w, h, turns, own, draw) in ROOM.items():
        if wanted and name not in wanted:
            continue
        for turn in (0, *turns):
            p = Prop(*((h + 5, w + 5) if turn % 180 else (w + 5, h + 5)), seed=len(name))
            with p.at(0, 0, turn):
                draw(p)
            for t in ("Pixel", "Painted") if own else ("Pixel",):
                os.makedirs(os.path.join(pp.OUT, t), exist_ok=True)
                img = bleed(p.pixel()) if t == "Pixel" else p.painted()
                img.save(os.path.join(pp.OUT, t, name + (f"_{turn}" if turn else "") + ".png"), optimize=True)
        print(name, end=" ", flush=True)
    print()


if __name__ == "__main__":
    main()
