"""Turns the player's own captures into the report's labelled side-by-sides, contrast figures and turning figures.

    python Tools/art/compare.py <shots folder> <clips folder> <tour folder>

Every picture is cut out of an unretouched capture of the built player (-shots, -clips, -tour); only labels are added.
The pictures of v0.1 and v0.2 in docs/screenshots were made by the versions of this script in commits 7b6efa4 and 70f6385.
"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "docs", "screenshots", "v0.3")
FONT = os.path.join(ROOT, "Assets", "ChicagoLab", "Resources", "Lab", "Fonts", "Fredoka.ttf")
PEOPLE = (("painted10", "1  Painted, 10°"), ("painted0", "2  Painted, 0°"), ("pixel10", "3  Pixel, 10°"), ("pixel0", "4  Pixel, 0°"))
CARS = (("painted", "5  Painted"), ("refined", "6  Refined"), ("pixel", "7  Pixel"), ("hybrid", "8  Hybrid"))
SIZES = (("100", "100 %: the lab so far"), ("110", "110 %"), ("120", "120 %"))
ENDS = (("painted10_painted_100", "1 + 5: all painted, cars at 100 %"), ("pixel0+_pixel_120", "4 + 0 + 7 + 9: all pixel art, people at 0°, cars at 120 %"))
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

    # ---- how far people stand out from what is behind them, without their shadows, among painted and among pixel things
    raw = lambda n: np.asarray(shot(n)).astype(int)
    def where(a, b, t=4):                       # the area they cover, small holes closed
        m = Image.fromarray((np.abs(raw(a) - raw(b)).max(-1) > t).astype(np.uint8) * 255)
        return m.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    def measure(a, b, mask):
        d = np.sqrt(((lab(shot(a)) - lab(shot(b))) ** 2).sum(-1))
        on = np.asarray(mask) > 0
        rim = on & ~(np.asarray(mask.filter(ImageFilter.MinFilter(9))) > 0)         # the outer 4 screen pixels
        return {"all": round(float(d[on].mean()), 1), "edge": round(float(d[rim].mean()), 1), "pixels": int(on.sum())}
    table = {}
    for view, seen, skies in (("street_wide", "day", ("day", "night", "night_rain")), ("street_north", "day", ("day", "night")), ("speakeasy_wide", "night", ("night",))):
        for things in ("painted", "pixel"):
            name = lambda sky, k: f"m_{view}_{sky}_{things}_{k}"
            masks = {k: where(name(seen, k), name(seen, "nobody")) for k, _ in PEOPLE}
            for sky in skies:
                table[f"{view}_{sky}_{things}"] = {k: measure(name(sky, k), name(sky, "nobody"), masks[k]) for k, _ in PEOPLE}
    print("people: contrast, against painted at 10 degrees, the same at the edge, area covered")
    for view, line in table.items():
        base = line["painted10"]
        print(f"{view:34}", "  ".join(f"{k} {v['all']:5} {100 * v['all'] / base['all'] - 100:+4.0f}% {100 * v['edge'] / base['edge'] - 100:+4.0f}% {100 * v['pixels'] / base['pixels'] - 100:+4.0f}%" for k, v in line.items()))
    for k, _ in PEOPLE:
        print(f"mean {k}", " ".join(f"{part} {np.mean([100 * v[k][part] / v['painted10'][part] - 100 for v in table.values()]):+.0f}%" for part in ("all", "edge", "pixels")))

    # ---- how evenly cars turn: what changes on the screen from one half degree to the next
    frame = lambda n: np.asarray(Image.open(os.path.join(clips, n + ".png")).convert("RGB")).astype(float)
    turning = {}
    for mode in ("steps", "smooth"):
        film = [frame(f"spin_{mode}_{i:03}") for i in range(180)]
        for car, cut in (("pixel", np.s_[:, :600]), ("hybrid", np.s_[:, 600:])):
            d = np.array([np.abs(b[cut] - a[cut]).mean() for a, b in zip(film, film[1:])])
            turning[f"{car}_{mode}"] = {"median": round(float(np.median(d)), 2), "largest": round(float(d.max()), 2), "frames_without_change": round(float((d < .05).mean()), 2)}
            print("turning", car, mode, turning[f"{car}_{mode}"])
    with open(os.path.join(OUT, "measured.json"), "w", encoding="utf8") as f:
        json.dump({"people_contrast": table, "turning": turning}, f, indent=1)

    # ---- pictures
    twice = lambda img: img.resize((img.width * 2, img.height * 2), Image.NEAREST)
    line = shot("lineup_wide_day_painted10+_pixel_120")
    grid([(t, twice(line.crop((232, 198 + i * 198, 1084, 282 + i * 198)))) for i, (_, t) in enumerate(PEOPLE)], 1, "01_people_2x.png")
    grid([(t, shot(f"street_wide_night_{k}+_pixel_120").crop((600, 290, 1560, 830))) for k, t in PEOPLE], 2, "02_people_street_night.jpg")
    grid([(t, shot(f"street_close_day_{k}+_pixel_120").crop((300, 260, 1260, 860))) for k, t in PEOPLE], 2, "03_people_street_day_2x.jpg")
    grid([(t, shot(f"speakeasy_close_night_cut_{k}+_pixel_120").crop((480, 160, 1440, 860))) for k, t in PEOPLE], 2, "04_people_speakeasy_2x.jpg")
    grid([(t, shot(f"street_wide_day_pixel0+_pixel_{k}").crop((260, 420, 1660, 860))) for k, t in SIZES], 1, "05_sizes_street.jpg")
    grid([(t, shot(f"speakeasy_garage_night_cut_pixel0+_pixel_{k}").crop((770, 330, 1350, 960))) for k, t in SIZES], 3, "06_sizes_garage.jpg")
    grid([("7  Pixel:  100 %,  110 %,  120 %  and  150 %, the size in ChicagoUnity (U005)", shot("lineup_sizes_day_pixel0+_pixel_100").crop((130, 440, 1760, 720))),
          ("5  Painted: the same sizes", shot("lineup_sizes_day_pixel0+_painted_100").crop((130, 440, 1760, 720)))], 1, "07_sizes_and_the_game.jpg")
    grid([(t, shot(f"street_wide_day_pixel0+_{k}_120").crop((600, 350, 1560, 890))) for k, t in CARS], 2, "08_four_cars_120.jpg")
    two = lambda base, box, name: grid([(t, shot(f"{base}_{k}").crop(box)) for k, t in ENDS], 1, name)
    two("street_wide_night_rain", (300, 250, 1740, 830), "09_painted_and_pixel_rain.jpg")
    two("speakeasy_wide_night_cut", (160, 100, 1760, 1000), "10_painted_and_pixel_speakeasy.jpg")
    two("cemetery_gate_day", (240, 240, 1680, 1000), "11_painted_and_pixel_cemetery.jpg")
    for n, to in (("tour_05_split_rain", "12_split_screen_rain.jpg"), ("tour_06_garage_split", "13_split_screen_garage.jpg"), ("tour_01_keys", "14_keys.jpg")):
        Image.open(os.path.join(tour, n + ".png")).convert("RGB").save(os.path.join(OUT, to), quality=90, subsampling=0)

    # ---- moving pictures; WebP, because the 256 colours of a GIF would change the art being compared
    def film(inputs, graph, name, fps):
        args = ["ffmpeg", "-y", "-loglevel", "error"]
        for i in inputs:
            args += ["-framerate", str(fps), "-i", os.path.join(clips, i)]
        args += ["-filter_complex", graph, "-c:v", "libwebp_anim", "-quality", "82", "-compression_level", "6", "-loop", "0", os.path.join(OUT, name)]
        subprocess.run(args, check=True)
        print(name, os.path.getsize(os.path.join(OUT, name)) // 1024, "KB")
    film(["walk_%03d.png"], "[0:v]crop=1100:1080:60:0,fps=12.5", "people_walking.webp", 25)
    film(["spin_steps_%03d.png", "spin_smooth_%03d.png"], "[0:v][1:v]vstack,fps=15", "turning_v02_above_v03_below.webp", 30)
    film(["ride_steps_%03d.png", "ride_smooth_%03d.png"], "[0:v]crop=640:640:220:220[l];[1:v]crop=640:640:220:220[r];[l][r]hstack,fps=15", "corner_pixel_v02_left_v03_right.webp", 30)
    film(["ride_hybrid_steps_%03d.png", "ride_hybrid_%03d.png"], "[0:v]crop=640:640:220:220[l];[1:v]crop=640:640:220:220[r];[l][r]hstack,fps=15", "corner_hybrid_v02_left_v03_right.webp", 30)
    film(["indoors_%03d.png"], "[0:v]fps=12.5", "walking_indoors_split_screen.webp", 25)


if __name__ == "__main__":
    main(*sys.argv[1:4])
