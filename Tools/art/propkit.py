"""One design, two treatments.

A Prop is drawn from simple shapes into a height field with a material for every sample. `painted()` finishes it like the
game's own props (smooth light, mottle, soft outline, soft shadow); `pixel()` finishes it as pixel art (five-step ramps,
one-pixel shadows, a tinted outline, a hard shadow). The light is the figures': from the upper left of the screen.
Sizes are map pixels, x right and y down, the origin in the middle.
"""
import contextlib
import math
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paint_people as pp  # noqa: E402

ART = 600 / 540            # map pixels to an art pixel
OVER = 6                   # samples to an art pixel
RES = OVER / ART           # samples to a map pixel
PAINT = 2.2                # texels to a map pixel, as the game's props
KEY = np.array([-0.55, -0.835, 1.35]) / math.sqrt(0.55 ** 2 + 0.835 ** 2 + 1.35 ** 2)


class Prop:
    def __init__(self, w, h, seed=1, scale=1.0):
        # whole, even numbers of art pixels, so the middle of the picture is the corner between four of them
        self.aw, self.ah = (2 * math.ceil(v / ART / 2) for v in (w, h))
        self.w, self.h = self.aw * ART, self.ah * ART
        sw, sh = self.aw * OVER, self.ah * OVER
        self.X, self.Y = np.meshgrid((np.arange(sw) + 0.5) / RES - self.w / 2, (np.arange(sh) + 0.5) / RES - self.h / 2)
        self.H = np.zeros((sh, sw), np.float32)
        self.M = np.zeros((sh, sw), np.int32)
        self.S = np.full((sh, sw), -1, np.float32)      # a fixed light, where a shape asks for one
        self.mats, self.info = {}, {}
        self.x, self.y = self.X / scale, self.Y / scale     # an outline adds a pixel all round: small things are drawn that much smaller
        self.rng = np.random.default_rng(seed)

    def mat(self, hexa, metal=0.0, power=1.0):
        key = (hexa, metal, power)
        if key not in self.mats:
            self.mats[key] = n = len(self.mats) + 1
            self.info[n] = key
        return self.mats[key]

    @contextlib.contextmanager
    def at(self, x=0, y=0, turn=0):
        """Draws the shapes inside moved and turned (degrees, clockwise on screen)."""
        was = self.x, self.y
        a = math.radians(turn)
        dx, dy = self.x - x, self.y - y
        self.x, self.y = dx * math.cos(a) + dy * math.sin(a), -dx * math.sin(a) + dy * math.cos(a)
        yield self
        self.x, self.y = was

    # ---------------------------------------------------------------- shapes

    def put(self, d, z, hexa, bevel=1.0, drop=None, dome=None, metal=0.0, light=None, over=False, power=1.0):
        """d: distance to the edge (negative inside). The edge falls `drop` over `bevel`; a dome bulges instead."""
        inside = d <= 0
        if dome is not None:
            height = z + dome * np.sqrt(np.clip(1 - np.clip(1 + d / max(1e-3, bevel), 0, 1) ** 2, 0, 1))
        else:
            t = np.clip(-d / max(1e-3, bevel), 0, 1)
            height = z - (bevel * 0.8 if drop is None else drop) * (1 - t) ** 2
        hit = inside & ((height >= self.H - 0.01) | over)
        self.H[hit] = height[hit]
        self.M[hit] = self.mat(hexa, metal, power)
        self.S[hit] = -1 if light is None else light
        return hit

    def disc(self, r, z, hexa, ry=None, **k):
        ry = ry or r
        q = np.hypot(self.x / r, self.y / ry)
        return self.put((q - 1) * min(r, ry), z, hexa, **k)

    def ring(self, r, width, z, hexa, ry=None, **k):
        ry = ry or r
        q = (np.hypot(self.x / r, self.y / ry) - 1) * min(r, ry)
        return self.put(np.abs(q) - width / 2, z, hexa, **k)

    def box(self, w, h, z, hexa, r=0.0, **k):
        qx, qy = np.abs(self.x) - w / 2 + r, np.abs(self.y) - h / 2 + r
        return self.put(np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r, z, hexa, **k)

    def line(self, x0, y0, x1, y1, width, z, hexa, **k):
        dx, dy = x1 - x0, y1 - y0
        t = np.clip(((self.x - x0) * dx + (self.y - y0) * dy) / max(1e-6, dx * dx + dy * dy), 0, 1)
        return self.put(np.hypot(self.x - x0 - t * dx, self.y - y0 - t * dy) - width / 2, z, hexa, **k)

    def poly(self, points, z, hexa, **k):
        """Convex, clockwise on screen."""
        d = np.full(self.x.shape, -1e9, np.float32)
        for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
            n = math.hypot(bx - ax, by - ay)
            d = np.maximum(d, ((self.x - ax) * (by - ay) - (self.y - ay) * (bx - ax)) / n)
        return self.put(d, z, hexa, **k)

    def arch(self, w, h, z, hexa, **k):
        """A slab's face: w wide, h tall, its foot at y 0, round at the top."""
        r = w / 2
        top = np.hypot(self.x, np.minimum(self.y + h - r, 0)) - r
        return self.put(np.maximum(top, self.y), z, hexa, **k)

    # ---------------------------------------------------------------- light

    def light(self):
        gy, gx = np.gradient(self.H, 1 / RES)
        gx, gy = np.clip(gx, -2.5, 2.5), np.clip(gy, -2.5, 2.5)
        s = (-gx * KEY[0] - gy * KEY[1] + KEY[2]) / np.sqrt(gx * gx + gy * gy + 1)
        return np.where(self.S >= 0, self.S, s)

    def shadow(self, reach=14, rise=1.9):
        """Where something nearer the light stands in its way (the ground's own shadow included)."""
        dark = np.zeros(self.H.shape, bool)
        ux, uy = 0.55, 0.835
        for k in range(1, int(reach * RES), 2):
            dx, dy = round(ux * k), round(uy * k)
            moved = pp.shift(self.H, dx, dy)
            dark |= moved - k / RES * rise > self.H + 0.8
        return dark

    # ---------------------------------------------------------------- treatments

    def pixel(self, ground=True, outline=True):
        m, l, z = pp.vote(self.M, self.light(), self.H, {n: k[2] for n, k in self.info.items()})
        shade = self.shadow().reshape(self.ah, OVER, self.aw, OVER).mean((1, 3)) > 0.5
        on = m > 0
        step = np.digitize(l, (0.42, 0.66, 0.93)) + 1
        step = np.where(on & shade, np.maximum(step - 2, 1), step)
        out = np.zeros((self.ah, self.aw, 4), np.uint8)
        if ground:
            out[~on & shade] = (8, 8, 20, 105)
        ramps = {n: pp.ramp(k[0], k[1]) for n, k in self.info.items()}
        if outline:
            done = np.zeros(on.shape, bool)
            for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1)):
                near = pp.shift(m, dx, dy)
                edge = ~on & (near > 0) & ~done
                for n, table in ramps.items():
                    hit = edge & (near == n)
                    if hit.any():
                        out[hit] = (*(table[0] * 0.42 + np.array([9, 9, 17])).astype(int), 255)
                done |= edge
        for n, table in ramps.items():
            hit = on & (m == n)
            if hit.any():
                out[hit, :3] = table[np.clip(step[hit], 0, 4)].clip(0, 255)
                out[hit, 3] = 255
        return Image.fromarray(out, "RGBA")

    def painted(self, ground=True, mottle=1.0):
        s = self.light()
        on = self.M > 0
        rgb = np.zeros((*self.M.shape, 3), np.float32)
        for n, k in self.info.items():
            hit = self.M == n
            base = np.array(pp.rgb_of(k[0])) * 255
            gloss = np.clip(s[hit] - 0.86, 0, 1)[:, None] * (420 if k[1] > 0.5 else 110)
            rgb[hit] = base * (0.34 + 0.76 * s[hit][:, None]) + gloss
        dark = pp.blur(self.shadow().astype(np.float32) * 255, RES * 0.7) / 255
        rgb *= (1 - 0.42 * dark)[..., None]
        h, w = self.M.shape
        noise = np.zeros((h, w), np.float32)
        for cell, amount in ((int(RES * 7), 0.07), (int(RES * 1.6), 0.045)):
            n = self.rng.normal(0, 1, (h // cell + 2, w // cell + 2)) * 40 + 128
            noise += (np.asarray(Image.fromarray(n.clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)).astype(np.float32) / 128 - 1) * amount * 2
        rgb = (rgb * (1 + noise * mottle)[..., None]).clip(0, 255)
        size = round(self.w * PAINT), round(self.h * PAINT)
        raw = Image.fromarray(np.concatenate([rgb, on[..., None] * 255.0], -1).astype(np.uint8), "RGBA")
        # the figures' finish works at twice the final size
        big = pp.finish(raw.convert("RGBa").resize((size[0] * 2, size[1] * 2), Image.BOX).convert("RGBA"), 1932)
        top = big.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")
        if not ground:
            return top
        soft = np.maximum(pp.blur((self.shadow() & ~on) * 255.0, RES * 1.6), pp.blur(on * 255.0, RES * 2.2) * 0.45)
        a = Image.fromarray(soft.astype(np.uint8)).resize(size, Image.BILINEAR)
        under = Image.merge("RGBA", (*(Image.new("L", size, v) for v in (6, 6, 12)), a.point(lambda v: int(v * 0.55))))
        return Image.alpha_composite(under, top)


def bleed(img):
    """Colour under the clear pixels, so smooth filtering at a pixel's edge never pulls in black."""
    a = np.asarray(img).copy()
    known = a[..., 3] > 0
    for _ in range(2):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            near = pp.shift(known.astype(int), dx, dy) > 0
            take = near & ~known
            for c in range(3):
                a[..., c] = np.where(take, pp.shift(a[..., c], dx, dy), a[..., c])
            known = known | take
    return Image.fromarray(a, "RGBA")
