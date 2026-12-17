"""Finishes the baker's raw sheets (Library/LabBake) into the lab's figure sheets.

    python Tools/art/paint_people.py

  t10_ID.png -> Resources/Lab/People10   10 degrees: the port's own version of the game's sheets (a check on the port)
  t00_ID.png -> Resources/Lab/People0    0 degrees: genuine top-down
  px_ID.png  -> Resources/Lab/PeoplePixel   pixel art at 10 degrees
  p0_ID.png  -> Resources/Lab/PeoplePixel0  pixel art at 0 degrees

The painted finish is the original's own recipe (DudeThatsMyCar, tools/character_baker/paint.py): a soft outline in the
figure's own colour, a slightly darker inner edge, a slow mottle, halved to 128 px cells and cropped to 80 x 90.

The pixel art is not a shrunken picture. Each art pixel is decided from the 3D figure's data: which material fills most of
its 6 x 6 samples (small things that tell who somebody is count for more), which step of that material's hand-tuned ramp
its light falls on, whether something above throws a shadow on it, and whether it is on the figure's edge.
"""
import colorsys
import glob
import json
import os

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RAW_DIR = os.path.join(ROOT, "Library", "LabBake")
OUT = os.path.join(ROOT, "Assets", "ChicagoLab", "Resources", "Lab")
DIRS, POSES = 16, 10

# ------------------------------------------------------------------ the painted finish

EDGE = np.array([34.0, 26.0, 22.0])


def blur(a, r):
    return np.asarray(Image.fromarray(a.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32)


def finish(src, seed):
    a = np.asarray(src).astype(np.float32)
    rgb, alpha = a[..., :3], a[..., 3] / 255.0
    h, w = alpha.shape
    safe = np.maximum(alpha, 1e-3)[..., None]
    rgb = np.where(alpha[..., None] > 0, np.clip(rgb / np.where(alpha[..., None] < 1, safe, 1), 0, 255), rgb)
    sil = Image.fromarray((alpha * 255).astype(np.uint8))
    inner = np.asarray(sil.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.0))).astype(np.float32) / 255
    rgb = rgb * (0.84 + 0.16 * inner[..., None])
    noise = np.random.default_rng(seed).normal(0, 1, (h // 16 + 2, w // 16 + 2)).astype(np.float32)
    mottle = np.asarray(Image.fromarray((noise * 40 + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)).astype(np.float32) / 128 - 1
    rgb = rgb * (1 + mottle[..., None] * 0.06)
    rgb[..., 0] += mottle * 3
    rgb[..., 2] -= mottle * 3
    rgb = rgb.clip(0, 255)
    hard = Image.fromarray(((alpha > 0.25) * 255).astype(np.uint8))
    grown = np.asarray(hard.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.9))).astype(np.float32) / 255
    around = np.stack([blur(rgb[..., i] * alpha, 2) for i in range(3)], -1) / np.maximum(blur(alpha * 255, 2) / 255, 1e-3)[..., None]
    edge, edge_a = around * 0.32 + EDGE * 0.68, grown * 0.78
    out_a = alpha + edge_a * (1 - alpha)
    out = (rgb * alpha[..., None] + edge * (edge_a * (1 - alpha))[..., None]) / np.maximum(out_a, 1e-3)[..., None]
    img = Image.fromarray(np.concatenate([out.clip(0, 255), out_a[..., None] * 255], -1).astype(np.uint8), "RGBA")
    return ImageEnhance.Color(img).enhance(1.1)


def painted(src, seed, top):
    """256 px raw cells to 80 x 90 cells; `top` is where the crop starts (30 keeps the feet where the game expects them)."""
    img = finish(src, seed).convert("RGBa").resize((src.width // 2, src.height // 2), Image.LANCZOS).convert("RGBA")
    out = Image.new("RGBA", (POSES * 80, DIRS * 90))
    for r in range(DIRS):
        for c in range(POSES):
            out.paste(img.crop((c * 128 + 24, r * 128 + top, c * 128 + 104, r * 128 + top + 90)), (c * 80, r * 90))
    return out


# ------------------------------------------------------------------ the pixel art

CW, CH, OVER = 48, 54, 6


def rgb_of(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def ramp(hexa, metal=0.0):
    """Five steps from shadow to light. Shadows lean to blue and gain colour, lights lean to amber: the two lights of the city's nights."""
    h, s, v = colorsys.rgb_to_hsv(*rgb_of(hexa))
    v = max(v, 0.13)                                   # black cloth still needs room for a shadow
    steps = []
    for k in ((0.44, 0.56, 0.82, 1.0, 1.2) if metal < 0.5 else (0.40, 0.60, 0.90, 1.25, 1.6)):
        cold, warm = max(0.0, 1 - k) * 0.42, max(0.0, k - 1) * 0.5
        r, g, b = colorsys.hsv_to_rgb(h, min(1, s * (1.0 + cold * 0.35)), min(1, v * k + (0.02 if k < 1 else 0.03)))
        r, g, b = r * (1 - cold * 0.55), g * (1 - cold * 0.28), b * (1 - cold * 0.05) + cold * 0.05
        r, g = r + warm * 0.10, g + warm * 0.06
        steps.append([min(1, x) * 255 for x in (r, g, b)])
    return np.array(steps, np.float32)


# the policeman's cap is as dark as his coat: in the round its gloss tells them apart, in five flat steps only its colour can
LIFTED = {"111529": "40434f"}


def weight(v, share):
    """Small, telling things win an art pixel with fewer samples than cloth does; seams and creases never do."""
    light = max(rgb_of(v["hex"]))
    if v["metal"] > 0.5:
        return 1.9
    if share < 0.03 and light > 0.55:
        return 1.9
    if share < 0.012 and v["rough"] >= 0.89:
        return 0.35
    return 1.3 if light > 0.75 and share < 0.2 else 1.0


def vote(number, light, height, weights):
    """Blocks of OVER x OVER samples to one: the winning material, its mean light, the mean height."""
    h, w = number.shape
    H, W = h // OVER, w // OVER
    n = number.reshape(H, OVER, W, OVER).transpose(0, 2, 1, 3).reshape(H, W, -1)
    l = light.reshape(H, OVER, W, OVER).transpose(0, 2, 1, 3).reshape(H, W, -1)
    z = height.reshape(H, OVER, W, OVER).transpose(0, 2, 1, 3).reshape(H, W, -1)
    best, score = np.zeros((H, W), np.int32), np.zeros((H, W), np.float32)
    for m in np.unique(n):
        if m == 0:
            continue
        s = (n == m).sum(-1) * weights.get(int(m), 1.0)
        best, score = np.where(s > score, m, best), np.maximum(s, score)
    solid = (n > 0).sum(-1) >= OVER * OVER * 0.42
    best = np.where(solid, best, 0)
    mine = n == best[..., None]
    count = np.maximum(mine.sum(-1), 1)
    return best, (l * mine).sum(-1) / count, (z * mine).sum(-1) / count


def shift(a, dx, dy, fill=0):
    out = np.full_like(a, fill)
    h, w = a.shape
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


def pixels(raw, info):
    a = np.asarray(raw).astype(np.int32)
    number, light, height = np.where(a[..., 3] > 127, a[..., 0], 0), a[..., 1] / 255.0, a[..., 2] / 255.0 * 2
    total = max(1, (number > 0).sum())
    weights = {int(k): weight(v, (number == int(k)).sum() / total) for k, v in info.items()}
    ramps = {int(k): ramp(LIFTED.get(v["hex"].lower(), v["hex"]), v["metal"]) for k, v in info.items()}
    out = np.zeros((DIRS * CH, POSES * CW, 4), np.uint8)
    for r in range(DIRS):
        for c in range(POSES):
            box = np.s_[r * CH * OVER:(r + 1) * CH * OVER, c * CW * OVER:(c + 1) * CW * OVER]
            m, l, z = vote(number[box], light[box], height[box], weights)
            on = m > 0
            # light falls from the upper left: four plain steps, no dither
            step = np.digitize(l, (0.40, 0.60, 0.84)) + 1
            # whatever stands well above its upper-left neighbour throws a one pixel shadow on the lower right
            for dx, dy in ((1, 1), (0, 1)):
                above = shift(z, dx, dy)
                step = np.where(on & (above - z > 0.12) & (shift(m, dx, dy) > 0), np.maximum(step - (2 if dx else 1), 1), step)
            # raised edges: lit towards the light, a step darker away from it (a brim is flat, this is what makes it round)
            lit = on & (z - shift(z, 1, 1) > 0.12) & (z > 0.9) & (step >= 2)
            away = on & (z - shift(z, -1, -1) > 0.12) & (z > 1.2) & ~lit
            step = np.where(lit, np.minimum(step + 1, 4), np.where(away, np.maximum(step - 1, 1), step))
            # lone pixels of cloth join their neighbours' step
            same = sum(((shift(step, dx, dy) == step) & (shift(m, dx, dy) == m)).astype(int) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            middle = np.median(np.stack([shift(step, dx, dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]), 0).astype(int)
            alone = on & (same == 0) & (shift(m, 1, 0) == m) & (shift(m, -1, 0) == m)
            step = np.where(alone, np.clip(middle, 1, 4), step)
            rgb = np.zeros((CH, CW, 3), np.float32)
            for k, table in ramps.items():
                hit = m == k
                if hit.any():
                    rgb[hit] = table[np.clip(step[hit], 0, 4)]
            # the outline: outside the figure, its neighbour's darkest step pushed towards night blue; thinner to the light
            outline = np.zeros((CH, CW), bool)
            colour = np.zeros((CH, CW, 3), np.float32)
            for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1)):
                near = shift(m, dx, dy)
                edge = ~on & (near > 0) & ~outline
                for k, table in ramps.items():
                    hit = edge & (near == k)
                    if hit.any():
                        colour[hit] = table[0] * 0.42 + np.array([9, 9, 17])
                outline |= edge
            cell = np.zeros((CH, CW, 4), np.uint8)
            cell[..., :3] = np.where(on[..., None], rgb, colour).clip(0, 255)
            cell[..., 3] = np.where(on | outline, 255, 0)
            out[r * CH:(r + 1) * CH, c * CW:(c + 1) * CW] = cell
    return Image.fromarray(out, "RGBA")


def main():
    for kind in ("People0", "People10", "PeoplePixel", "PeoplePixel0"):
        os.makedirs(os.path.join(OUT, kind), exist_ok=True)
    for path in sorted(glob.glob(os.path.join(RAW_DIR, "t10_*.png"))):
        who = os.path.basename(path)[4:-4]
        painted(Image.open(path).convert("RGBA"), 1932 + len(who), 30).save(os.path.join(OUT, "People10", who + ".png"), optimize=True)
        painted(Image.open(path.replace("t10_", "t00_")).convert("RGBA"), 1932 + len(who), 19).save(os.path.join(OUT, "People0", who + ".png"), optimize=True)
        with open(path.replace("t10_", "px_").replace(".png", ".json"), encoding="utf8") as f:
            info = json.load(f)
        for raw, kind in (("px_", "PeoplePixel"), ("p0_", "PeoplePixel0")):
            sheet = pixels(Image.open(path.replace("t10_", raw)).convert("RGBA"), info)
            sheet.save(os.path.join(OUT, kind, who + ".png"), optimize=True)
            flat = np.asarray(sheet).reshape(-1, 4)
            print(who, kind, sheet.size, "colours", len(np.unique(flat[flat[:, 3] > 0], axis=0)))


if __name__ == "__main__":
    main()
