"""Paints what the cemetery needs of the detailed, existing-style world (both styles keep it):  python Tools/art/make_world.py

  World/gravel, slate      seamless tiles
  World/chapel_front, chapel_side, chapel_tower (+ _lit)   walls, seen face on, 2 texels to a map pixel
  World/gate, arch, rail   wrought iron, seen face on
"""
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paint_people as pp  # noqa: E402

OUT = os.path.join(pp.OUT, "World")
FONT = os.path.join(pp.OUT, "Fonts", "Fredoka.ttf")
S = 3                       # drawn this much larger, then brought down


def soft(size, cell, seed, wrap=True):
    """Seamless slow noise, -1 to 1."""
    w, h = size
    rng = np.random.default_rng(seed)
    gw, gh = max(2, w // cell), max(2, h // cell)
    g = rng.normal(0, 1, (gh, gw))
    if wrap:
        g = np.tile(g, (3, 3))
        img = Image.fromarray((g * 40 + 128).clip(0, 255).astype(np.uint8)).resize((w * 3, h * 3), Image.BICUBIC).crop((w, h, 2 * w, 2 * h))
    else:
        img = Image.fromarray((g * 40 + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    return np.asarray(img).astype(np.float32) / 128 - 1


def save(a, name):
    os.makedirs(OUT, exist_ok=True)
    img = a if isinstance(a, Image.Image) else Image.fromarray(a.clip(0, 255).astype(np.uint8))
    img.save(os.path.join(OUT, name + ".png"), optimize=True)


def gravel():
    n = 256
    base = np.ones((n, n, 3), np.float32) * np.array([128, 118, 104])
    base *= (1 + soft((n, n), 48, 1) * .10 + soft((n, n), 9, 2) * .08)[..., None]
    img = Image.fromarray(base.clip(0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    rnd = random.Random(5)
    for _ in range(2300):
        x, y, r = rnd.uniform(0, n), rnd.uniform(0, n), rnd.uniform(.7, 1.9)
        v = rnd.choice((.72, .85, 1.05, 1.18, 1.32))
        c = tuple(int(q * v) for q in rnd.choice(((132, 124, 112), (120, 116, 112), (142, 126, 104))))
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                if -4 < x + ox < n + 4 and -4 < y + oy < n + 4:
                    d.ellipse((x + ox - r + .7, y + oy - r * .8 + .9, x + ox + r + .7, y + oy + r * .8 + .9), fill=(64, 58, 54))
                    d.ellipse((x + ox - r, y + oy - r * .8, x + ox + r, y + oy + r * .8), fill=c)
    save(img.filter(ImageFilter.GaussianBlur(.45)), "gravel")


def slate():
    """Roof slates, the eaves at the bottom of the picture."""
    n, rows, across = 256, 16, 12
    img = Image.new("RGB", (n, n))
    d = ImageDraw.Draw(img)
    rnd = random.Random(8)
    h, w = n / rows, n / across
    for r in range(rows):
        for c in range(-1, across + 1):
            x = (c + (r % 2) * .5) * w
            key = (c % across, r)
            rnd.seed(hash(key) & 0xffff)
            v = rnd.uniform(.82, 1.14)
            tone = rnd.choice(((72, 78, 92), (66, 74, 86), (80, 82, 92), (70, 80, 84)))
            d.rectangle((x, r * h, x + w, r * h + h), fill=tuple(int(q * v) for q in tone))
            d.line((x, r * h, x, r * h + h), fill=(36, 38, 48), width=1)
            d.line((x + 1, r * h + h - 3, x + w - 1, r * h + h - 3), fill=tuple(int(min(255, q * v * 1.25)) for q in tone), width=1)
        d.rectangle((0, r * h + h - 2, n, r * h + h), fill=(34, 36, 46))
    a = np.asarray(img).astype(np.float32) * (1 + soft((n, n), 40, 9) * .16 + soft((n, n), 6, 10) * .05)[..., None]
    moss = np.clip(soft((n, n), 30, 12) * 1.6 - .5, 0, .35)[..., None]
    save(a * (1 - moss) + np.array([74, 88, 58]) * moss, "slate")


def stones(w, h, seed, course=16, tone=(150, 146, 134)):
    img = Image.new("RGB", (w * S, h * S), (84, 80, 76))
    d = ImageDraw.Draw(img)
    rnd = random.Random(seed)
    y = h
    row = 0
    while y > 0:
        x = -rnd.uniform(0, 22)
        while x < w:
            q = rnd.uniform(18, 36)
            v = rnd.uniform(.84, 1.12)
            c = tuple(int(t * v + rnd.uniform(-5, 5)) for t in tone)
            d.rounded_rectangle(((x + .6) * S, (y - course + .6) * S, (x + q - .6) * S, (y - .6) * S), 1.6 * S, fill=c)
            d.line(((x + 1.6) * S, (y - course + 1.1) * S, (x + q - 1.6) * S, (y - course + 1.1) * S), fill=tuple(min(255, int(t * 1.16)) for t in c), width=S)
            x += q
        y -= course
        row += 1
    a = np.asarray(img).astype(np.float32) * (1 + soft(img.size, 60 * S // 3, seed, False) * .13 + soft(img.size, 7 * S, seed + 1, False) * .06)[..., None]
    return Image.fromarray(a.clip(0, 255).astype(np.uint8))


def lancet(x, y, w, h):
    """The outline of a pointed window: its foot's middle at (x, y)."""
    pts, r = [(x - w / 2, y), (x - w / 2, y - h + w * .8)], w
    for k in range(9):
        a = math.radians(180 + 60 * k / 8)
        pts.append((x + w / 2 + r * math.cos(a), y - h + w * .8 + r * math.sin(a)))
    for k in range(8, -1, -1):
        a = math.radians(-60 * k / 8)
        pts.append((x - w / 2 + r * math.cos(a), y - h + w * .8 + r * math.sin(a)))
    return pts + [(x + w / 2, y - h + w * .8), (x + w / 2, y)]


GLASS = ((176, 52, 50), (212, 158, 60), (58, 96, 164), (62, 132, 92), (132, 70, 138))


def window(d, g, x, y, w, h, seed, frame=(176, 172, 158)):
    up = lambda q: [(a * S, b * S) for a, b in q]
    d.polygon(up(lancet(x, y + 2, w + 7, h + 6)), fill=tuple(int(v * .62) for v in frame))
    d.polygon(up(lancet(x, y + 1.4, w + 5, h + 4)), fill=frame)
    d.polygon(up(lancet(x, y, w, h)), fill=(34, 38, 52))
    shape = Image.new("L", d.im.size)
    ImageDraw.Draw(shape).polygon(up(lancet(x, y, w, h)), fill=255)
    glass, dark = Image.new("RGB", shape.size, (255, 214, 140)), Image.new("RGB", shape.size, (40, 44, 60))
    gd, dd = ImageDraw.Draw(glass), ImageDraw.Draw(dark)
    rnd = random.Random(seed)
    cell = w / 3
    for i in range(3):
        for j in range(int(h / cell) + 1):
            c = rnd.choice(GLASS)
            box = ((x - w / 2 + i * cell) * S, (y - (j + 1) * cell) * S, (x - w / 2 + (i + 1) * cell) * S, (y - j * cell) * S)
            gd.rectangle(box, fill=tuple(int(min(255, v * .85 + 92 * k)) for v, k in zip(c, (1, .74, .4))), outline=(60, 36, 22), width=2)
            dd.rectangle(box, fill=tuple(int(v * .30 + 22) for v in c), outline=(18, 18, 24), width=2)
    d._image.paste(dark, (0, 0), shape)
    g.paste(glass, (0, 0), shape)


def wall(w, h, seed, draw, name, course=14):
    """Pictures at 2 texels a map pixel: `draw` works in those texels."""
    img = stones(w, h, seed, course)
    light = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    draw(d, light)
    save(img.resize((w, h), Image.LANCZOS), name)
    glow = light.resize((w, h), Image.LANCZOS)
    halo = light.filter(ImageFilter.GaussianBlur(5 * S)).resize((w, h), Image.LANCZOS)
    halo.putalpha(halo.getchannel("A").point(lambda v: int(v * .5)))
    save(Image.alpha_composite(halo, glow), name + "_lit")


def chapel():
    def front(d, g):
        # 224 x 232: a gabled front, 112 map pixels wide; the mesh cuts the gable's slopes
        for x in (6, 218):
            d.rectangle(((x - 8) * S, 70 * S, (x + 8) * S, 232 * S), fill=(132, 128, 118))
            d.line(((x - 8) * S, 70 * S, (x - 8) * S, 232 * S), fill=(176, 172, 160), width=S)
        window(d, g, 44, 196, 19, 62, 21)
        window(d, g, 180, 196, 19, 62, 22)
        d.rectangle((0, 226 * S, 224 * S, 232 * S), fill=(98, 94, 88))

    def side(d, g):
        # 96 x 104: one bay, a window between two half buttresses
        window(d, g, 48, 78, 20, 58, 31)
        for x0, x1 in ((0, 9), (87, 96)):
            d.rectangle((x0 * S, 14 * S, x1 * S, 104 * S), fill=(138, 134, 122))
            d.line((x0 * S, 14 * S, x1 * S, 14 * S), fill=(190, 186, 172), width=2 * S)
        d.line((9 * S, 14 * S, 9 * S, 104 * S), fill=(78, 74, 70), width=S)
        d.rectangle((0, 0, 96 * S, 6 * S), fill=(104, 100, 94))
        d.rectangle((0, 98 * S, 96 * S, 104 * S), fill=(98, 94, 88))

    def tower(d, g):
        # 88 x 280: the tower over the door, 44 map pixels wide, 140 tall
        up = lambda q: [(a * S, b * S) for a, b in q]
        d.polygon(up(lancet(44, 280, 50, 80)), fill=(118, 114, 104))
        d.polygon(up(lancet(44, 280, 42, 73)), fill=(176, 170, 156))
        d.polygon(up(lancet(44, 280, 34, 66)), fill=(74, 46, 28))
        for x in (30, 35, 40, 44, 49, 54, 59):
            d.line((x * S, 226 * S, x * S, 280 * S), fill=(46, 28, 18), width=S)
        d.line((44 * S, 216 * S, 44 * S, 280 * S), fill=(26, 16, 12), width=2 * S)
        for y in (236, 262):
            d.line((29 * S, y * S, 42 * S, y * S), fill=(34, 34, 38), width=2 * S)
            d.line((46 * S, y * S, 59 * S, y * S), fill=(34, 34, 38), width=2 * S)
        # the round window
        for r, c in ((20, (112, 108, 100)), (18, (184, 180, 166)), (14, (34, 38, 52))):
            d.ellipse(((44 - r) * S, (160 - r) * S, (44 + r) * S, (160 + r) * S), fill=c)
        gd = ImageDraw.Draw(g)
        for k in range(8):
            a0 = 45 * k
            c = GLASS[k % 5]
            box = ((44 - 13) * S, (160 - 13) * S, (44 + 13) * S, (160 + 13) * S)
            gd.pieslice(box, a0 + 3, a0 + 42, fill=(*[int(min(255, v * .85 + q)) for v, q in zip(c, (92, 68, 36))], 255))
            d.pieslice(box, a0 + 3, a0 + 42, fill=tuple(int(v * .3 + 22) for v in c))
        gd.ellipse((40 * S, 156 * S, 48 * S, 164 * S), fill=(255, 226, 150, 255))
        # the belfry's louvres
        for x in (26, 62):
            d.polygon(up(lancet(x, 112, 20, 66)), fill=(104, 100, 92))
            d.polygon(up(lancet(x, 110, 14, 58)), fill=(30, 30, 36))
            for y in range(62, 110, 7):
                d.line(((x - 6) * S, y * S, (x + 6) * S, y * S), fill=(92, 88, 82), width=2 * S)
        for y in (30, 122, 194):
            d.rectangle((0, y * S, 88 * S, (y + 5) * S), fill=(170, 166, 152))
            d.rectangle((0, (y + 5) * S, 88 * S, (y + 7) * S), fill=(82, 78, 74))

    wall(224, 232, 3, front, "chapel_front")
    wall(96, 104, 4, side, "chapel_side")
    wall(88, 280, 5, tower, "chapel_tower")


IRON, SHINE = (26, 28, 34, 255), (84, 92, 108, 255)


def iron(w, h, draw, name):
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    draw(ImageDraw.Draw(img))
    save(img.resize((w, h), Image.LANCZOS), name)


def bar(d, x0, y0, x1, y1, t):
    d.line((x0 * S, y0 * S, x1 * S, y1 * S), fill=IRON, width=round(t * S))
    d.line(((x0 - t * .22) * S, (y0 - t * .22) * S, (x1 - t * .22) * S, (y1 - t * .22) * S), fill=SHINE, width=max(1, round(t * S * .25)))


def curl(d, x, y, r, t, start=0, turn=1.0):
    last = None
    for k in range(40):
        a, q = math.radians(start + turn * k * 13), r * (1 - k / 46)
        p = (x + q * math.cos(a), y + q * math.sin(a))
        if last:
            bar(d, *last, *p, t)
        last = p


def ironwork():
    def leaf(d):
        # 80 x 120: one leaf of the gate, its hinge at the left, 40 map pixels wide and 60 tall
        for x in (3, 77):
            bar(d, x, 14, x, 118, 4)
        for y in (34, 72, 112):
            bar(d, 2, y, 78, y, 3)
        for k in range(7):
            x = 13 + k * 9
            top = 12 - 8 * math.sin(math.pi * (k + 1) / 8) + 6
            bar(d, x, top, x, 114, 1.8)
            d.polygon([((x - 2.6) * S, top * S), (x * S, (top - 7) * S), ((x + 2.6) * S, top * S)], fill=SHINE)
        for x, s in ((22, 0), (58, 180)):
            curl(d, x, 53, 11, 1.8, s, 1 if s else -1)
            curl(d, x, 91, 10, 1.8, s, -1 if s else 1)
    iron(80, 120, leaf, "gate")

    def over(d):
        # 240 x 84: the arch above the gates with the cemetery's name
        def y(x, lift=0):
            return 70 - lift - 34 * math.sin(math.pi * x / 240)
        for k in range(48):
            a, b = k * 5, k * 5 + 5
            bar(d, a, y(a), b, y(b), 3.4)
            bar(d, a, y(a, 26), b, y(b, 26), 2.6)
        for k in range(1, 16):
            bar(d, k * 15, y(k * 15), k * 15, y(k * 15, 26), 1.2)
        curl(d, 120 - 12, 8, 8, 2, 0, -1)
        curl(d, 120 + 12, 8, 8, 2, 180, 1)
        font = ImageFont.truetype(FONT, 17 * S)
        text = "ST. BRENDAN'S"
        widths = [d.textlength(c, font=font) / S + 2.2 for c in text]
        x = 120 - sum(widths) / 2
        for c, w in zip(text, widths):
            if c != " ":
                cy = y(x + w / 2, 13)
                for dx, dy, f in ((.8, .8, (12, 12, 16, 255)), (0, 0, (214, 182, 104, 255))):
                    d.text(((x + w / 2 + dx) * S, (cy + dy) * S), c, font=font, fill=f, anchor="mm")
            x += w
        bar(d, 120, 0, 120, 12, 2.4)
        bar(d, 115, 4, 125, 4, 2.4)
    iron(240, 84, over, "arch")

    def rail(d):
        # the fence's top rail from above, 128 x 12: spear heads every 8 map pixels as the game's iron fence
        bar(d, 0, 6, 128, 6, 4)
        for k in range(8):
            x = 8 + k * 16
            d.polygon([((x - 3) * S, 6 * S), (x * S, 2 * S), ((x + 3) * S, 6 * S), (x * S, 10 * S)], fill=SHINE)
    iron(128, 12, rail, "rail")


if __name__ == "__main__":
    gravel()
    slate()
    chapel()
    ironwork()
    print("world art written to", OUT)
