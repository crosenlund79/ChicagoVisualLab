"""Draws the lab's cars in their three new treatments:  python Tools/art/make_cars.py [name ...]

The painted originals (Resources/Lab/Ref/cars, copied unchanged from ChicagoUnity) are the first treatment. Every car is
traced here once, part by part, from its original at the same size, and that one model drives the rest:

  Refined/cars/NAME   the original painting, cleaned and redrawn sharper: the paint's grain and scratches smoothed, the form
                      shaded from the model, a dark line where two parts meet, a firm outline. Turned freely, like the original.
  Pixel/cars/NAME     pixel art: 64 directions, each drawn for itself so that the light stays put. The lab turns the nearest
                      drawing by what is left, at most 2.8 degrees. NAME_110 to NAME_180 are the same car 10 to 80 % larger.
  Hybrid/cars/NAME    only the small hard parts of the pixel car (chrome, glass, lamps, louvres, tyres, signs), in the same
                      directions and sizes, to lie over the painted body.

Sizes are map pixels, the nose to the right, the middle of the picture at 0, 0.
"""
import contextlib
import math
import multiprocessing
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from propkit import ART, OVER, RES, Prop, bleed  # noqa: E402
import paint_people as pp  # noqa: E402

DIRS, COLS, CELL = 64, 8, 112
REFERENCE = {"sedan_maroon": (1.5,)}    # the size ChicagoUnity (U005) draws its cars, shown once in the line-up
SIZES = (1.0, 1.1, 1.2, 1.3, 1.4, 1.5, 1.6, 1.7, 1.8)     # each drawn for itself on the same pixel grid: a stretched drawing would have larger pixels than everything round it
CHROME, LENS, LAMP, TYRE, WHITE = "8e96a2", "efe0ae", "b8262a", "17171b", "dcd8cc"
GLASS, GLASS_L, GLASS_D, SEAM = "5b8aa6", "a9d2e2", "2b4258", "17130f"
P = ART                     # one art pixel: lines lie half a pixel off the middle, so they fill one row and not parts of two
CARS = {}


def cell(size):
    return 2 * math.ceil(CELL * size / 2)


def car(width):
    def keep(f):
        CARS[f.__name__] = (width, f)
        return f
    return keep


class Car(Prop):
    """A prop with a car's shapes: long curved parts given by their two edges, and a note of which parts are details."""

    def __init__(self, turn=0, size=1.0):
        self.size = size
        super().__init__(cell(size) * ART - .01, cell(size) * ART - .01, scale=size)
        self.details, self.strokes = set(), set()     # strokes: fine work the hybrid leaves to the painting
        self._turn = turn
        self._enter = self.at(0, 0, turn)
        self._enter.__enter__()

    @contextlib.contextmanager
    def near(self, x0, y0, x1, y1):
        """Works only on the samples round this box (a car is hundreds of small strokes on a large sheet)."""
        x, y = self.x, self.y
        a, b, c, d = x[0, 1] - x[0, 0], x[1, 0] - x[0, 0], y[0, 1] - y[0, 0], y[1, 0] - y[0, 0]
        k = a * d - b * c
        at = [((d * (u - x[0, 0]) - b * (v - y[0, 0])) / k, (a * (v - y[0, 0]) - c * (u - x[0, 0])) / k) for u in (x0, x1) for v in (y0, y1)]
        js, ws = zip(*at)
        box = np.s_[max(0, int(min(ws)) - 3):max(0, int(max(ws)) + 4), max(0, int(min(js)) - 3):max(0, int(max(js)) + 4)]
        whole = self.x, self.y, self.H, self.M, self.S
        self.x, self.y, self.H, self.M, self.S = (f[box] for f in whole)
        yield
        self.x, self.y, self.H, self.M, self.S = whole

    def disc(self, r, z, hexa, ry=None, **k):
        with self.near(-r, -(ry or r), r, ry or r):
            return super().disc(r, z, hexa, ry=ry, **k)

    def ring(self, r, width, z, hexa, ry=None, **k):
        with self.near(-r - width * 2, -(ry or r) - width * 2, r + width * 2, (ry or r) + width * 2):
            return super().ring(r, width, z, hexa, ry=ry, **k)

    def box(self, w, h, z, hexa, r=0.0, **k):
        with self.near(-w / 2, -h / 2, w / 2, h / 2):
            return super().box(w, h, z, hexa, r=r, **k)

    def line(self, x0, y0, x1, y1, width, z, hexa, **k):
        with self.near(min(x0, x1) - width, min(y0, y1) - width, max(x0, x1) + width, max(y0, y1) + width):
            return super().line(x0, y0, x1, y1, width, z, hexa, **k)

    def poly(self, points, z, hexa, **k):
        xs, ys = zip(*points)
        with self.near(min(xs), min(ys), max(xs), max(ys)):
            return super().poly(points, z, hexa, **k)

    def snap(self, x):
        """The middle of the art pixel `x` falls in, for marks one pixel wide in a car drawn larger."""
        return x if self.size == 1 else (math.floor(x * self.size / P) + .5) * P / self.size

    def detail(self, hexa, metal=0.0, power=1.0):
        self.details.add(self.mat(hexa, metal, power))

    def loft(self, edge, z, crown, hexa, side=0, inner=None, detail=False, metal=0.0, power=1.0, over=False, light=None):
        """A long part: `edge` is its outline as (x, y) along the car; alone it is mirrored about the middle line, with
        `inner` it lies between the two on one `side`. It bulges by `crown` across its width."""
        ex, ey = zip(*edge)
        if inner is None:
            hi = np.interp(self.x, ex, ey)
            lo, y = -hi, self.y
        else:
            ix, iy = zip(*inner)
            hi, lo, y = np.interp(self.x, ex, ey), np.interp(self.x, ix, iy), self.y * side
        wide = np.maximum(hi - lo, 1e-3)
        t = (y - lo) / wide * 2 - 1
        on = (np.abs(t) <= 1) & (self.x >= ex[0]) & (self.x <= ex[-1])
        height = z + crown * np.sqrt(np.clip(1 - .94 * t * t, 0, 1))
        # the ends roll off as well
        run = np.minimum(self.x - ex[0], ex[-1] - self.x)
        height -= crown * .8 * np.clip(1 - run / 4.5, 0, 1) ** 2
        hit = on & ((height >= self.H - .01) | over)
        self.H[hit] = height[hit]
        self.M[hit] = self.mat(hexa, metal, power)
        self.S[hit] = -1 if light is None else light
        if detail:
            self.detail(hexa, metal, power)
        return hit

    def both(self, draw):
        for s in (-1, 1):
            draw(s)

    def quad(self, a, b, c, d, z, hexa, detail=True, **k):
        """Four corners, in either order."""
        pts = list(dict.fromkeys((a, b, c, d)))
        if sum((q[0] - p[0]) * (q[1] + p[1]) for p, q in zip(pts, pts[1:] + pts[:1])) > 0:
            pts.reverse()
        self.poly(pts, z, hexa, over=True, **k)
        if detail:
            self.detail(hexa, k.get("metal", 0.0), k.get("power", 1.0))

    def stroke(self, x0, y0, x1, y1, width, z, hexa, power=1.5, metal=0.0, detail=True, **k):
        self.line(x0, y0, x1, y1, width, z, hexa, over=True, bevel=k.pop("bevel", .25), power=power, metal=metal, **k)
        if detail:
            self.detail(hexa, metal, power)

    def spot(self, x, y, r, z, hexa, ry=None, metal=0.0, power=1.4, light=None, bevel=None):
        with self.near(x - r, y - (ry or r), x + r, y + (ry or r)), self.at(x, y):
            self.disc(r, z, hexa, ry=ry, over=True, metal=metal, power=power, light=light, bevel=bevel or r)
        self.detail(hexa, metal, power)

    def slab(self, x, y, w, h, z, hexa, r=0.0, detail=False, metal=0.0, power=1.0, **k):
        with self.near(x - w / 2, y - h / 2, x + w / 2, y + h / 2), self.at(x, y):
            self.box(w, h, z, hexa, r=r, over=True, metal=metal, power=power, **k)
        if detail:
            self.detail(hexa, metal, power)


# ------------------------------------------------------------------ the small cars: one chassis, as in the game


def chassis(p, paint, fender, board):
    front = [(5.5, 9.8), (8, 13.2), (12, 14.7), (15, 15.8), (20, 16.6), (24, 16.9), (30, 16.2), (34, 14.5), (37, 11.2), (38.6, 8.4)]
    rear = [(-35.7, 11.6), (-34.5, 13.5), (-32, 15.3), (-29, 16.5), (-20, 16.5), (-18.6, 15.2), (-16, 13.4), (-13.6, 10.1)]
    for s in (-1, 1):
        p.slab(-3, 11.6 * s, 26, 3.0, 3, board, bevel=.5)
        p.slab(-20.6, 16.2 * s, 3, 1.6, 2.5, TYRE)     # no detail of the hybrid's: it would stand out past the painted wing
        p.loft(front, 4, 6.5, fender, side=s, inner=[(5.5, 9.5), (30, 9.2), (38.6, 8.2)])
        p.loft(rear, 4, 6.5, fender, side=s, inner=[(-35.7, 11.2), (-34.7, 9.5), (-13.6, 9.9)])


def louvres(p, x, count, y, z, paint):
    # every second art pixel, whatever the car's size: a larger car has more of them
    for k in range(round(count * p.size)):
        at = (round(x * p.size / P) + k * 2 + .5) * P / p.size
        p.stroke(at, y - 1.2, at, y + 1.2, .95, z, pale(paint, .42), power=1.4, detail=False)
    p.strokes.add(p.mat(pale(paint, .42), 0.0, 1.4))


def glass(p, a, b, c, d, z, streak=True):
    """A pane, with the sky's light lying across one end of it."""
    p.quad(a, b, c, d, z, GLASS, bevel=.3)
    if streak:
        y = a[1] * .42
        p.stroke(a[0] + .5, y, b[0] - .4, y - 1.6, 2.0, z + .2, GLASS_L, power=1.2)


def nose(p, from_x, paint):
    """Grille, headlamps, bumper, the bonnet's chrome line and its louvres."""
    last = None
    for k in range(-5, 6):
        y = k * 1.62
        q = 38.7 - 2.9 * (k / 5) ** 2, y
        if last:
            p.stroke(*last, *q, 1.5, 8, CHROME, metal=.8, power=1.5)
        last = q
    p.quad((32.6, -4.4), (35.4, -3.3), (35.4, 3.3), (32.6, 4.4), 13, CHROME, metal=.8, bevel=.8)
    p.quad((35.3, -3.3), (37.3, 0), (37.3, 0), (35.3, 3.3), 12, WHITE, bevel=.6)
    for y in (-2.9, -.98, .98, 2.9):
        p.stroke(32.9, y, 35, y, .8, 13.2, "4a4e58", power=1.5)
    p.stroke(from_x, P / 2, 31.5, P / 2, .9, 16.5, CHROME, metal=.8, power=1.5)
    p.stroke(30, P / 2, 33.4, P / 2, 1.3, 17, WHITE, power=1.6)
    for s in (-1, 1):
        p.spot(31.8, 7.7 * s, 2.7, 11, "69707c", metal=.8, power=1.3)
        p.spot(32.6, 7.7 * s, 1.7, 12.5, LENS, light=.9, power=1.5, bevel=.6)
        louvres(p, 15.2, 7, 5.6 * s, 14, paint)


def tail_lamps(p, x, y, r=1.45):
    for s in (-1, 1):
        p.spot(x, y * s, r, 9, LAMP, power=1.5, light=.8)


def speedster(p, paint, fender, board):
    chassis(p, paint, fender, board)
    p.loft([(-37.6, .5), (-37, 3.2), (-35.5, 6), (-33, 7.9), (-28, 9), (-20, 9.7), (-12, 10.2), (0, 10.2), (6, 9.8), (14, 8.9), (22, 7.4), (28, 6), (32.6, 4.7)], 7, 8.5, paint)
    nose(p, 6.8, paint)


def cabriolet(p, paint, fender, seat, top):
    """The open car: cockpit, bench, wheel, folded top, a spare on each side."""
    speedster(p, paint, fender, fender)
    p.slab(-5.3, 0, 17.2, 17.2, 9, "2c1b14", r=3.2, bevel=.6)
    p.slab(-10.3, 0, 6.6, 15, 12, seat, r=2.6, bevel=2.4)
    p.stroke(-13, 0, -7.4, 0, .8, 12.2, SEAM, power=1.2, detail=False)
    p.slab(-16.4, 0, 4.7, 16, 14.5, top, r=1.2, bevel=1.4)
    with p.at(-2.4, -4.1):
        p.ring(2.6, 1.0, 13, "0f0f12", ry=3.1, over=True, power=1.6)
    p.detail("0f0f12", 0, 1.6)
    for s in (-1, 1):
        p.stroke(3.3, 8 * s, 6.1, 0, 1.25, 17, GLASS_L, power=1.6)
        p.spot(12.7, 11.6 * s, 3.5, 12, TYRE, ry=3.1, power=1.2)
        p.spot(12.7, 11.6 * s, 2.3, 12.4, WHITE, ry=1.9, power=1.3, bevel=.6)
        p.spot(12.7, 11.6 * s, .9, 12.8, "8d939c", power=1.2)
    p.spot(-31, 0, 1.25, 16, "7c828c", metal=.8, power=1.4)
    tail_lamps(p, -35.4, 7.2)


@car(80)
def coupe(p):
    cabriolet(p, "e9ddb4", "8e2129", "b02a2a", "b3936a")


@car(80)
def coupe_b(p):
    cabriolet(p, "2c5b41", "2a2b30", "c08d52", "b3936a")


@car(80)
def lefty(p):
    """The closed coupe: black, a cream roof, exhaust pipes out of the bonnet, a trunk on the rack."""
    speedster(p, "2f2f38", "3a3a44", "2b2b32")
    for s in (-1, 1):
        # the gold line along the belt
        for a, b in (((-31, 8.4), (-12, 9.2)), ((6, 8.0), (28, 6.0))):
            p.stroke(a[0], a[1] * s, b[0], b[1] * s, .7, 17, "8a7c58", power=1.3)
        for k in range(3):
            p.stroke(16.6 + k * 3.15, 6.5 * s, 18.8 + k * 3.15, 9.4 * s, 1.15, 15, CHROME, metal=.8, power=1.8)
        p.spot(4.1, 8 * s, 1.1, 14, CHROME, metal=.8, power=1.6)
    p.slab(-7.2, 0, 18.4, 16.4, 16, GLASS_D, r=4, detail=True, bevel=1.2)
    p.slab(-15.5, 0, 1.6, 7.2, 16.2, GLASS, detail=True)
    glass(p, (1.6, -7), (4.8, -5.9), (4.8, 5.9), (1.6, 7), 16)
    p.slab(-7, 0, 14.8, 14.2, 17, "eadfbd", r=3.6, dome=3.2, bevel=6)
    p.slab(-36.7, 0, 4.4, 11.8, 12, "744423", r=.8, detail=True, bevel=1)
    for y in (-3.8, 3.8):
        p.stroke(-38.6, y, -34.8, y, .9, 12.3, "b8a58c", power=1.5)
    tail_lamps(p, -35.1, 7.4)


def saloon(p, paint, roof, fender=None):
    """The small closed body the police and the cabs drive."""
    chassis(p, paint, fender or paint, "2c2c30")
    p.slab(-37.3, 0, 4.2, 12, 11, paint, r=1.3, bevel=1.5)
    p.loft([(-35.8, 5.6), (-35, 7), (-32.5, 9), (-14.5, 9.9), (4.5, 9.9), (10, 9.4), (18, 8.4), (26, 6.8), (32.7, 4.6)], 7, 8, paint)
    nose(p, 10, paint)
    p.stroke(-26, -8, -26, 8, .7, 15.5, SEAM, power=1.2, detail=False)
    p.slab(-5.2, 0, 21, 18.2, 17.5, roof, r=2.6, dome=3, bevel=7)
    glass(p, (5.1, -8.6), (9.5, -7), (9.5, 7), (5.1, 8.6), 17)
    p.quad((-19, -5.8), (-16.6, -6.6), (-16.6, 6.6), (-19, 5.8), 17, GLASS_D, bevel=.3)
    for s in (-1, 1):
        p.slab(-38.1, 9 * s, 1.3, 5, 7, "8d939c", r=.6, detail=True, power=1.5)
    tail_lamps(p, -33.9, 11.4, 1.5)


def belt(p, colour=GLASS_D):
    for s in (-1, 1):
        p.slab(-5, 10 * s, 19, 1.5, 16, colour, detail=True, power=1.3)


@car(80)
def police(p):
    saloon(p, "262b39", "262b39")
    belt(p)
    # eighteen pixels are too few for the word POLICE: the white roof and a star have to say it
    p.slab(-4.2, 0, 17.6, 12.6, 21, WHITE, r=1, detail=True, bevel=.4)
    with p.at(-4.2, 0):
        for k in range(5):
            a = math.radians(-90 + 72 * k)
            p.line(0, 0, 3.6 * math.cos(a), 3.6 * math.sin(a), 1.7, 21.4, "2a3350", over=True, bevel=.2, power=1.4)
    p.detail("2a3350", 0, 1.4)
    p.spot(28.4, -12.6, 2.2, 13, CHROME, metal=.8)
    p.spot(28.4, -12.6, 1.5, 14, LAMP, light=.9, power=1.7)
    p.spot(8.4, -10.6, 1.3, 14, CHROME, metal=.8, power=1.6)


@car(80)
def taxi(p):
    saloon(p, "dca32a", "27262a")
    # two art pixels to a check, an odd number of checks
    wide, n = 2.22 / p.size, round((9 * p.size - 1) / 2) * 2 + 1
    for s in (-1, 1):
        for k in range(n):
            p.slab(p.snap(-5.02 - (n - 1) / 2 * wide) + k * wide, 10.4 * s, wide, 1.9, 16, WHITE if k % 2 else "1c1c20", detail=True, power=1.1)
    p.slab(-4.4, 0, 8, 7.2, 22.5, "e8dcae", r=.8, detail=True, light=.8, bevel=.6)
    for k in (-1, 0, 1):        # nor do the four letters of TAXI fit: three dark marks, as a sign looks from far off
        p.slab(p.snap(-4.4) + k * 2 * P / p.size, 0, 1.0, 2.4, 23, "2a2620", detail=True, power=1.5)


# ------------------------------------------------------------------ the big sedan


def sedan(p, paint, dark, insert, spare, light):
    front = [(7, 12), (10, 13.1), (14, 15), (20, 16.2), (26, 16.4), (32, 15.5), (36, 13.6), (38.6, 11.2)]
    rear = [(-37.7, 11.6), (-36, 14), (-32, 15.8), (-28, 16.4), (-23, 16.2), (-19, 14.3), (-16, 11.9)]
    for s in (-1, 1):
        p.slab(-3.5, 13.7 * s, 28.4, 2.8, 3, "1e1e22", bevel=.4)
        # the dark valley between bonnet and wing
        p.quad((11.5, 6.8 * s), (33.4, 5.4 * s), (33.4, 10.6 * s), (11.5, 11.3 * s), 5, dark, detail=False, bevel=.5)
        p.loft(front, 5, 6.5, paint, side=s, inner=[(7, 11.6), (20, 10.8), (30, 10.4), (38.6, 10.5)])
        p.loft(rear, 5, 6.5, paint, side=s, inner=[(-37.7, 10.9), (-16, 11.3)])
        p.slab(-42.1, 9.2 * s, 1.5, 6.2, 8, CHROME, detail=True, metal=.8, power=1.5)
    p.slab(-40.8, 0, 4.8, 12.4, 11, TYRE, r=1.6, detail=True, bevel=1.4)
    p.slab(-40.2, 0, 2.6, 10.4, 12, spare, r=1.2, bevel=1.2)
    p.loft([(11.4, 7), (33.2, 5.7)], 10, 6.5, paint)
    p.loft([(-37.8, 6), (-37, 9), (-35, 10.6), (-24, 10.9), (-17.5, 11.9), (-15, 12.7), (4, 12.7), (8, 11.2), (11.8, 8.8)], 9, 7, paint)
    for x, h in ((-24.6, 10.4), (-34, 8.6)):
        p.stroke(x, -h, x, h, .75, 16.5, SEAM, power=1.15, detail=False)
    p.stroke(-33.2, -1.4, -33.2, 1.4, 1, 17, CHROME, metal=.8)
    p.slab(-7.8, 0, 25.4, 19.4, 19, paint, r=3.6, dome=2.8, bevel=6)
    p.slab(-7.6, 0, 15, 12.8, 22, insert, r=2.6, bevel=.5)
    for k in range(-2, 3):
        p.stroke(-13.6, k * 2.4, -1.6, k * 2.4, .7, 22.2, pale(insert, .72), power=1.25, detail=False)
    glass(p, (5.2, -10), (9.4, -9.1), (9.4, 9.1), (5.2, 10), 18)
    glass(p, (-24.3, -5), (-21.2, -5.8), (-21.2, 5.8), (-24.3, 5), 18, False)
    # grille, twin bumper bars on their brackets
    p.quad((33, -5.7), (36.6, -4.6), (36.6, 4.6), (33, 5.7), 14, CHROME, metal=.8, bevel=.7)
    p.quad((36.5, -4.6), (38.7, 0), (38.7, 0), (36.5, 4.6), 13, WHITE, bevel=.6)
    for y in (-4, -2.2, 0, 2.2, 4):
        p.stroke(33.4, y, 36, y, .85, 14.2, "4a4e58", power=1.5)
    for bar, deep in ((40.4, 1.2), (42.9, 1.4)):
        last = None
        for k in range(-6, 7):
            q = bar - deep * (k / 6) ** 2, k * 2.0
            if last:
                p.stroke(*last, *q, 1.35, 9, CHROME, metal=.8, power=1.4)
            last = q
    p.stroke(12, P / 2, 31.5, P / 2, .9, 17.2, CHROME, metal=.8, power=1.5)
    p.stroke(31, P / 2, 34, P / 2, 1.3, 17.6, WHITE, power=1.6)
    for s in (-1, 1):
        p.slab(-7, 11.1 * s, 14.8, 1.5, 18, GLASS, detail=True, power=1.4 if p.size == 1 else 2.4)
        p.stroke(40.2, 4.9 * s, 42.4, 4.9 * s, 1.2, 9.4, "8d939c", power=1.4)
        p.spot(34.8, 8.6 * s, 2.3, 12, "69707c", ry=2.1, metal=.8, power=1.3)
        p.slab(37, 8.6 * s, 1.7, 3.6, 12.6, LENS, r=.6, detail=True, light=.9, power=1.6)
        p.spot(-35.7, 13.3 * s, 1.55, 12, CHROME, metal=.6, power=1.3)
        p.spot(-35.7, 13.3 * s, 1.1, 12.6, LAMP, light=.8, power=1.9 if p.size == 1 else 3.5)     # or the larger cars lose them to the chrome
        louvres(p, 14.4, 8, 4.7 * s, 16, paint)
        p.stroke(-15, 12.2 * s, 4, 12.2 * s, .6, 17, light, power=1.2, detail=False)


def pale(hexa, k):
    return "".join(f"{min(255, int(int(hexa[i:i + 2], 16) * k)):02x}" for i in (0, 2, 4))


@car(93.96)
def sedan_maroon(p):
    sedan(p, "a3292d", "332a27", "5a453d", "a3292d", "b8695a")


@car(93.96)
def sedan_black(p):
    sedan(p, "433b38", "2e2724", "2b2523", "a3292d", "5b5049")


# ------------------------------------------------------------------ treatments


def original(name):
    return Image.open(os.path.join(pp.OUT, "Ref", "cars", name + ".png")).convert("RGBA")


def drawing(job):
    """One direction of one car: the whole pixel car, and its details alone."""
    name, size, n = job
    p = Car(n * 360 / DIRS, size)
    CARS[name][1](p)
    p.H *= size                                 # a larger car is higher too: the same slopes, the same light
    img = p.pixel(True)
    m, _, _ = pp.vote(p.M, p.light(), p.H, {k: v[2] for k, v in p.info.items()})
    a = np.asarray(img).copy()
    a[~np.isin(m, list(p.details))] = 0
    return bleed(img), bleed(Image.fromarray(a, "RGBA"))


def sheets(name, size, pool):
    c = cell(size)
    sheet = [Image.new("RGBA", (COLS * c, DIRS // COLS * c)) for _ in range(2)]
    for n, pair in enumerate(pool.imap(drawing, [(name, size, n) for n in range(DIRS)])):
        for into, img in zip(sheet, pair):
            into.paste(img, (n % COLS * c, n // COLS * c))
    return sheet


def refined(name):
    """The original painting at twice its size: smooth paint, the model's form, clean joints and a firm outline."""
    src = original(name)
    w, h = src.width * 2, src.height * 2
    big = np.asarray(src.convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")).astype(np.float32)
    rgb, alpha = big[..., :3], big[..., 3] / 255
    p = Car()
    CARS[name][1](p)
    k = CARS[name][0] / w                       # map pixels to a texel
    xs = np.clip(((np.arange(w) + .5) * k - CARS[name][0] / 2 + p.w / 2) * RES, 0, p.M.shape[1] - 1).astype(int)
    ys = np.clip(((np.arange(h) + .5) * k - h * k / 2 + p.h / 2) * RES, 0, p.M.shape[0] - 1).astype(int)
    m, H = p.M[np.ix_(ys, xs)], p.H[np.ix_(ys, xs)]
    details = np.isin(m, list(p.details | p.strokes))

    # the paint loses its grain and scribbled dents, the small parts keep every stroke
    img = Image.fromarray(rgb.clip(0, 255).astype(np.uint8))
    calm = np.asarray(img.filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32)
    hard = pp.blur(Image_dilate(details, 7) * 255.0, 1.2)[..., None] / 255
    rgb = calm * (1 - hard) + rgb * hard

    # the form, from straight above, so it stays right whichever way the car is turned
    gy, gx = np.gradient(smooth(H, 1.8), k)
    flat = 1 / np.sqrt(1 + (gx * gx + gy * gy) * .55)
    rgb *= (0.62 + 0.5 * flat)[..., None]
    rgb += (np.clip(flat - .93, 0, 1) * 160 * (pp.blur((H > 14) * 255.0, 3) / 255))[..., None]

    # a dark line wherever two parts meet
    joint = np.zeros((h, w), bool)
    for dx, dy in ((1, 0), (0, 1)):
        other, high = pp.shift(m, dx, dy), pp.shift(H, dx, dy)
        joint |= (m > 0) & (other > 0) & (m != other) & (np.abs(H - high) > .12) & ~details & ~pp.shift(details, dx, dy)
    rgb *= (1 - .62 * np.clip(pp.blur(joint * 255.0, .8) / 255 * 1.5, 0, 1))[..., None]

    # sharper, a little more contrast and colour
    soft = np.stack([pp.blur(rgb[..., c], 1.6) for c in range(3)], -1)
    rgb = (rgb + (rgb - soft) * .9)
    grey = rgb.mean(-1, keepdims=True)
    rgb = ((grey + (rgb - grey) * 1.12) * 1.08 - 4).clip(0, 255)

    # the outline: firm and even, just outside the shape
    solid = Image.fromarray(((alpha > .55) * 255).astype(np.uint8))
    body = np.asarray(solid.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.7))).astype(np.float32) / 255
    ring = np.asarray(solid.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(.7))).astype(np.float32) / 255
    out_a = np.clip(ring * 1.15, 0, 1)
    out = rgb * body[..., None] + np.array([11, 10, 15]) * (1 - body)[..., None]
    return Image.fromarray(np.concatenate([out, out_a[..., None] * 255], -1).clip(0, 255).astype(np.uint8), "RGBA")


def Image_dilate(mask, size):
    return np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(size))) > 0


def smooth(a, r):
    """A Gaussian blur that keeps fractions: eight bits would leave terraces on the paint."""
    n = int(3 * r + 1)
    g = np.exp(-np.arange(-n, n + 1) ** 2 / (2 * r * r))
    g /= g.sum()
    for axis in (0, 1):
        pad = [(n, n) if k == axis else (0, 0) for k in (0, 1)]
        a = np.apply_along_axis(lambda v: np.convolve(v, g, "valid"), axis, np.pad(a, pad, mode="edge"))
    return a


def fit(name):
    """How closely the traced model covers the original's silhouette."""
    src = np.asarray(original(name))[..., 3] > 150
    h, w = src.shape
    p = Car()
    CARS[name][1](p)
    k = CARS[name][0] / w
    xs = (((np.arange(w) + .5) * k - CARS[name][0] / 2 + p.w / 2) * RES).astype(int)
    ys = (((np.arange(h) + .5) * k - h * k / 2 + p.h / 2) * RES).astype(int)
    mine = p.M[np.ix_(ys, xs)] > 0
    return (src & mine).sum() / (src | mine).sum()


def save(folder, name, img):
    os.makedirs(os.path.join(pp.OUT, folder, "cars"), exist_ok=True)
    img.save(os.path.join(pp.OUT, folder, "cars", name + ".png"), optimize=True)


def main():
    # a few hundred megabytes each: more of them than this only fill the memory
    with multiprocessing.Pool(min(5, os.cpu_count() or 1), maxtasksperchild=40) as pool:
        names = sys.argv[1:] or list(CARS)
        for name, img, overlap in zip(names, pool.imap(refined, names), pool.imap(fit, names)):
            save("Refined", name, img)
            print(f"{name}: silhouette overlap with the original {overlap:.3f}", flush=True)
        for name in names:
            for size in sorted(set(SIZES + REFERENCE.get(name, ()))):
                full, over = sheets(name, size, pool)
                end = "" if size == 1 else f"_{size * 100:.0f}"
                save("Pixel", name + end, full)
                save("Hybrid", name + end, over)
                print(f"{name} at {size:.0%}: {full.size}", flush=True)


if __name__ == "__main__":
    main()
