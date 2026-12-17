"""Turns the player's own captures into the report's labelled side-by-sides and readability figures.

    python Tools/art/compare.py <shots folder> <clips folder>

Every picture is cut out of an unretouched capture of the built player (-shots, -clips); only labels are added.
"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "docs", "screenshots")
FONT = os.path.join(ROOT, "Assets", "ChicagoLab", "Resources", "Lab", "Fonts", "Fredoka.ttf")
LOOKS = (("current", "Existing style"), ("overhead", "Overhead 0° figures"), ("pixelpeople", "Pixel people"), ("hybrid", "Hybrid: pixel people + props"))
BACK, INK = (20, 20, 24), (240, 228, 200)


def label(text, size=26):
    font = ImageFont.truetype(FONT, size)
    w = int(font.getlength(text)) + 24
    img = Image.new("RGB", (w, size + 16), BACK)
    ImageDraw.Draw(img).text((12, 5), text, font=font, fill=INK)
    return img


def grid(tiles, cols, name, gap=8, quality=91):
    top = 42                                    # the labels stand above the pictures, not on them
    w, h = tiles[0][1].size[0], tiles[0][1].size[1] + top
    rows = (len(tiles) + cols - 1) // cols
    page = Image.new("RGB", (cols * w + (cols + 1) * gap, rows * h + (rows + 1) * gap), BACK)
    for i, (text, img) in enumerate(tiles):
        x, y = gap + (i % cols) * (w + gap), gap + (i // cols) * (h + gap)
        page.paste(img, (x, y + top))
        page.paste(label(text), (x, y))
    page.save(os.path.join(OUT, name), quality=quality, subsampling=0)
    print(name, page.size, os.path.getsize(os.path.join(OUT, name)) // 1024, "KB")


def lab(img):
    c = np.asarray(img.convert("RGB")).astype(np.float64) / 255
    c = np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
    xyz = c @ np.array([[.4124, .2126, .0193], [.3576, .7152, .1192], [.1805, .0722, .9505]]) / np.array([.9505, 1, 1.089])
    f = np.where(xyz > .008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def main(shots, clips):
    os.makedirs(OUT, exist_ok=True)
    shot = lambda n: Image.open(os.path.join(shots, n + ".png")).convert("RGB")

    # the same four people, three ways
    wide, close = shot("lineup_wide_day_current"), shot("lineup_close_day_current")
    rows = [("A  Current: baked, tilted 10°", 282), ("B  Overhead: baked, 0°", 492), ("C  Pixel art", 676)]
    grid([(t, wide.crop((200, y, 1600, y + 110))) for t, y in rows], 1, "01_lineup_game_scale.png")
    grid([(t, close.crop((400, y, 1920, y + 190))) for t, y in (("A  Current: baked, tilted 10°", 40), ("B  Overhead: baked, 0°", 464), ("C  Pixel art", 826))], 1, "02_lineup_2x.png")

    four = lambda base, box, name, size=None: grid([(t, (shot(f"{base}_{k}").crop(box) if size is None else shot(f"{base}_{k}").crop(box).resize(size, Image.LANCZOS))) for k, t in LOOKS], 2, name)
    four("street_wide_night", (540, 270, 1500, 810), "03_street_night_game_scale.jpg")
    four("street_wide_day", (540, 270, 1500, 810), "04_street_day_game_scale.jpg")
    four("street_close_night", (300, 260, 1500, 860), "05_street_night_2x.jpg")
    four("speakeasy_wide_night", (340, 160, 1590, 920), "06_speakeasy_game_scale.jpg")
    four("cemetery_gate_night", (480, 90, 1440, 810), "07_cemetery_gate_night_game_scale.jpg")
    pair = lambda base, box, name: grid([(t, shot(f"{base}_{k}").crop(box)) for k, t in (LOOKS[0], LOOKS[3])], 1, name)
    pair("cemetery_graves_day", (200, 140, 1720, 900), "08_cemetery_graves_2x.jpg")
    grid([(h.capitalize(), shot(f"cemetery_block_{h}_current").resize((1280, 720), Image.LANCZOS)) for h in ("day", "dusk", "night")], 1, "09_cemetery_block_hours.jpg")
    grid([("Driving zoom 0.97: 1 art pixel = 1.6 screen pixels", shot("street_driving_night_hybrid").crop((700, 330, 1180, 600)).resize((1440, 810), Image.NEAREST)),
          ("On-foot zoom 1.2: exactly 2 screen pixels", shot("street_wide_night_hybrid").crop((760, 300, 1240, 570)).resize((1440, 810), Image.NEAREST))], 1, "10_pixel_zoom_3x.png")
    for n in ("street_wide_night_current", "street_wide_night_hybrid", "speakeasy_wide_night_hybrid", "cemetery_chapel_day_current", "cemetery_chapel_night_hybrid", "cemetery_gate_night_current", "cemetery_block_dusk_current"):
        shot(n).save(os.path.join(OUT, "full_" + n + ".jpg"), quality=90, subsampling=0)

    # how far people stand out from what is behind them, without their shadows: a soft shadow would pull the average down
    table = {}
    for base in ("street_wide_day", "street_wide_dusk", "street_wide_night", "speakeasy_wide_night", "cemetery_gate_day", "cemetery_gate_night"):
        line = {}
        for k, _ in LOOKS:
            a = shot(f"{base}_{k}_bare")
            b = shot(f"{base}_{'hybrid' if k == 'hybrid' else 'current'}_empty")
            on = np.abs(np.asarray(a).astype(int) - np.asarray(b).astype(int)).max(-1) > 8
            d = np.sqrt(((lab(a)[on] - lab(b)[on]) ** 2).sum(-1))
            line[k] = {"deltaE": round(float(d.mean()), 1), "pixels": int(on.sum())}
        table[base] = line
        print(base, line)
    with open(os.path.join(OUT, "readability.json"), "w", encoding="utf8") as f:
        json.dump(table, f, indent=1)

    # moving pictures
    def film(inputs, graph, name, fps, colours=160):
        args = ["ffmpeg", "-y", "-loglevel", "error"]
        for i in inputs:
            args += ["-framerate", str(fps), "-i", os.path.join(clips, i)]
        args += ["-filter_complex", graph + f",split[a][b];[a]palettegen=max_colors={colours}:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle", "-loop", "0", os.path.join(OUT, name)]
        subprocess.run(args, check=True)
        print(name, os.path.getsize(os.path.join(OUT, name)) // 1024, "KB")
    film(["walk_%03d.png"], "[0:v]crop=1560:700:20:100,scale=1200:-1:flags=lanczos", "walk_cycles.gif", 12.5, 96)
    for scene, box in (("street", "640:400:300:150"), ("speakeasy", "640:400:240:110"), ("cemetery", "640:400:320:230")):
        film([f"{scene}_current_%03d.png", f"{scene}_hybrid_%03d.png"], f"[0:v]crop={box}[l];[1:v]crop={box}[r];[l][r]hstack,fps=12.5", f"motion_{scene}_current_vs_hybrid.gif", 25)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
