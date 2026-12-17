"""Turns the player's own captures into the report's labelled side-by-sides and contrast figures.

    python Tools/art/compare.py <shots folder> <clips folder> <tour folder>

Every picture is cut out of an unretouched capture of the built player (-shots, -clips, -tour); only labels are added.
The pictures of v0.1 in docs/screenshots were made by the version of this script in commit 7b6efa4.
"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "docs", "screenshots", "v0.2")
FONT = os.path.join(ROOT, "Assets", "ChicagoLab", "Resources", "Lab", "Fonts", "Fredoka.ttf")
CARS = (("painted", "5  Painted (original)"), ("refined", "6  Refined painted"), ("pixel", "7  Pixel"), ("hybrid", "8  Hybrid"))
PEOPLE = (("current", "1  Current"), ("overhead", "2  Overhead"), ("pixelpeople", "3  Pixel people"), ("hybrid", "4  Pixel people and props"))
PAIRS = (("current_painted", "1 + 5  Current people, painted cars"), ("pixelpeople_refined", "3 + 6  Pixel people, refined cars"),
         ("pixelpeople_pixel", "3 + 7  Pixel people, pixel cars"), ("hybrid_hybrid", "4 + 8  Pixel people and props, hybrid cars"))
ENDS = (("current_painted", "1 + 5  Painted"), ("hybrid_pixel", "4 + 7  Pixel people, furniture and cars"))
BACK, INK = (20, 20, 24), (240, 228, 200)


def label(text, size=26):
    font = ImageFont.truetype(FONT, size)
    img = Image.new("RGB", (int(font.getlength(text)) + 24, size + 16), BACK)
    ImageDraw.Draw(img).text((12, 5), text, font=font, fill=INK)
    return img


def grid(tiles, cols, name, gap=8, quality=90):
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


def main(shots, clips, tour):
    os.makedirs(OUT, exist_ok=True)
    shot = lambda n: Image.open(os.path.join(shots, n + ".png")).convert("RGB")

    # ---- how far cars and people stand out from what is behind them, without their shadows
    raw = lambda n: np.asarray(shot(n)).astype(int)
    def where(a, b, t=4):                       # the area they cover, small holes closed
        m = Image.fromarray((np.abs(raw(a) - raw(b)).max(-1) > t).astype(np.uint8) * 255)
        return m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    def measure(a, b, mask):
        d = np.sqrt(((lab(shot(a)) - lab(shot(b))) ** 2).sum(-1))
        on = np.asarray(mask) > 0
        rim = on & ~(np.asarray(mask.filter(ImageFilter.MinFilter(9))) > 0)         # the outer 4 screen pixels
        return {"all": round(float(d[on].mean()), 1), "edge": round(float(d[rim].mean()), 1), "pixels": int(on.sum())}
    table = {"cars": {}, "people": {}}
    for view, seen, skies in (("street_wide", "day", ("day", "dusk", "night", "night_rain")), ("speakeasy_front", "day", ("day", "night", "night_rain")),
                              ("cemetery_gate", "day", ("day", "night", "night_rain")), ("speakeasy_garage", "night", ("night",))):
        masks = {k: where(f"m_{view}_{seen}_cars_{k}", f"m_{view}_{seen}_cars_none") for k, _ in CARS}
        for sky in skies:
            table["cars"][f"{view}_{sky}"] = {k: measure(f"m_{view}_{sky}_cars_{k}", f"m_{view}_{sky}_cars_none", masks[k]) for k, _ in CARS}
    nobody = lambda k: "hybrid" if k == "hybrid" else "current"
    for view, seen, skies in (("street_wide", "day", ("day", "night", "night_rain")), ("street_north", "day", ("day", "night")), ("cemetery_nave", "night", ("night",))):
        masks = {k: where(f"m_{view}_{seen}_people_{k}", f"m_{view}_{seen}_nobody_{nobody(k)}") for k, _ in PEOPLE}
        for sky in skies:
            table["people"][f"{view}_{sky}"] = {k: measure(f"m_{view}_{sky}_people_{k}", f"m_{view}_{sky}_nobody_{nobody(k)}", masks[k]) for k, _ in PEOPLE}
    for kind, names, base in (("cars", CARS, "painted"), ("people", PEOPLE, "current")):
        print("\n" + kind, "| contrast, and against", base, "| the same at the edge")
        for view, line in table[kind].items():
            print(f"{view:28}", "  ".join(f"{k} {line[k]['all']:5} {100 * line[k]['all'] / line[base]['all'] - 100:+4.0f}% edge {line[k]['edge']:5} {100 * line[k]['edge'] / line[base]['edge'] - 100:+4.0f}%" for k, _ in names))
    with open(os.path.join(OUT, "contrast.json"), "w", encoding="utf8") as f:
        json.dump(table, f, indent=1)

    # ---- pictures
    box = (310, 220, 1640, 740)
    grid([("Rows: 5 painted, 6 refined, 7 pixel, 8 hybrid.  By day, game scale", shot("lineup_cars_day_current_painted").crop(box)),
          ("Under a lamp in the rain at night", shot("lineup_cars_night_rain_current_painted").crop(box))], 1, "01_cars_game_scale.png")
    grid([("2x", shot("lineup_carsclose_day_current_painted").crop((440, 140, 1920, 930)))], 1, "02_cars_2x.png")
    four = lambda base, box, name: grid([(t, shot(f"{base}_{k}").crop(box)) for k, t in PAIRS], 2, name)
    four("street_wide_night", (600, 350, 1560, 890), "03_street_night.jpg")
    four("street_wide_day", (600, 350, 1560, 890), "04_street_day.jpg")
    four("street_wide_night_rain", (600, 350, 1560, 890), "05_street_rain.jpg")
    four("street_close_night_rain", (300, 200, 1620, 900), "06_street_rain_2x.jpg")
    two = lambda base, box, name, ends=ENDS: grid([(t, shot(f"{base}_{k}").crop(box)) for k, t in ends], 1, name)
    grid([("V off: roofs on", shot("street_north_day_current_painted")), ("V on: cutaway", shot("street_north_day_cut_current_painted"))], 1, "07_cutaway_day.jpg")
    two("street_north_night_cut", (0, 60, 1500, 640), "08_rooms_north_night.jpg")
    two("street_south_night_cut", (0, 540, 1720, 1080), "09_rooms_south_night.jpg")
    grid([(t, shot(f"speakeasy_garageclose_night_cut_{k}").crop((480, 260, 1440, 1000))) for k, t in PAIRS], 2, "10_garage_2x.jpg")
    two("cemetery_nave_night_cut", (560, 60, 1360, 800), "11_chapel_2x.jpg")
    for n, to in (("tour_05_split_rain", "12_split_screen_rain.jpg"), ("tour_06_garage_split", "13_split_screen_garage.jpg"), ("tour_04_split_roofs_one_side", "14_split_screen_roofs.jpg"), ("tour_01_keys", "15_keys.jpg")):
        Image.open(os.path.join(tour, n + ".png")).convert("RGB").save(os.path.join(OUT, to), quality=90, subsampling=0)

    # ---- moving pictures; WebP, because the 256 colours of a GIF would change the art being compared
    def film(inputs, graph, name, fps):
        args = ["ffmpeg", "-y", "-loglevel", "error"]
        for i in inputs:
            args += ["-framerate", str(fps), "-i", os.path.join(clips, i)]
        args += ["-filter_complex", graph, "-c:v", "libwebp_anim", "-quality", "82", "-compression_level", "6", "-loop", "0", os.path.join(OUT, name)]
        subprocess.run(args, check=True)
        print(name, os.path.getsize(os.path.join(OUT, name)) // 1024, "KB")
    film(["spin_%03d.png"], "[0:v]crop=1240:260:20:70", "cars_turning.webp", 12.5)
    film(["corner_painted_%03d.png", "corner_pixel_%03d.png"], "[0:v]crop=640:480:320:120[l];[1:v]crop=640:480:320:120[r];[l][r]hstack,fps=12.5", "rain_painted_vs_pixel.webp", 25)
    film(["indoors_%03d.png"], "[0:v]fps=12.5", "walking_indoors_split_screen.webp", 25)


if __name__ == "__main__":
    main(*sys.argv[1:4])
