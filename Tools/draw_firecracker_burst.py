"""Pháo nổ: 6 khung 64×64 (chớp → tia lửa + xác giấy đỏ → khói tan), pivot ở mặt đất (0.5, 0.25).

Màu ấm giảm bão hoà theo Docs/Phân tích art style dựng city – Eastward.md; vệt sáng theo cụm, không pixel lẻ.
python3 Tools/draw_firecracker_burst.py → Assets/BreakoutIsle/Art/FX/firecracker_burst/
"""
import json
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path("Assets/BreakoutIsle/Art/FX/firecracker_burst")
S, GROUND = 64, 48                      # mặt đất ở hàng 48 (pivot y = 16/64)
CX, CY = 32, 40                         # tâm nổ hơi trên đất
WHITE, YELLOW, ORANGE, EMBER = (255, 246, 214), (250, 206, 110), (226, 128, 60), (160, 64, 40)
PAPER, PAPER_D = (178, 58, 48), (112, 36, 34)
SMOKE, SMOKE_D = (150, 140, 128), (104, 98, 92)


def disc(d, cx, cy, r, color):
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=color)


def star(d, r_in, r_out, n, color, rot=0.0):
    pts = []
    for i in range(n * 2):
        a = rot + math.pi * i / n
        r = r_out if i % 2 == 0 else r_in
        pts.append((CX + math.cos(a) * r, CY + math.sin(a) * r * 0.8))
    d.polygon(pts, fill=color)


def puff(d, rnd, r, color, dark, count):
    for _ in range(count):
        a = rnd.uniform(math.pi, 2 * math.pi)
        rr = rnd.uniform(0.2, 1.0) * r
        x, y = CX + math.cos(a) * rr, CY - 4 + math.sin(a) * rr * 0.7
        s = rnd.randint(4, 7)
        disc(d, x + 1, y + 1, s, dark)
        disc(d, x, y, s, color)


def sparks(d, rnd, r0, r1, n, color, size=1):
    for i in range(n):
        a = 2 * math.pi * i / n + rnd.uniform(-0.15, 0.15)
        r = rnd.uniform(r0, r1)
        x, y = CX + math.cos(a) * r, CY + math.sin(a) * r * 0.8
        d.rectangle((x, y, x + size, y + size), fill=color)


def paper(d, rnd, r0, r1, n):
    for _ in range(n):
        a = rnd.uniform(0, 2 * math.pi)
        r = rnd.uniform(r0, r1)
        x, y = CX + math.cos(a) * r, CY + math.sin(a) * r * 0.8
        d.rectangle((x, y, x + 2, y + 1), fill=PAPER)
        d.point((x, y + 1), fill=PAPER_D)


def frames():
    rnd = random.Random(7)
    out = []
    for i in range(6):
        im = Image.new("RGBA", (S, S))
        d = ImageDraw.Draw(im)
        if i == 0:
            star(d, 3, 8, 4, YELLOW, math.pi / 4)
            disc(d, CX, CY, 4, WHITE)
        elif i == 1:
            star(d, 7, 18, 6, ORANGE, 0.3)
            star(d, 5, 13, 6, YELLOW, 0.8)
            disc(d, CX, CY, 6, WHITE)
            paper(d, rnd, 8, 16, 6)
        elif i == 2:
            puff(d, rnd, 10, SMOKE, SMOKE_D, 5)
            disc(d, CX, CY, 7, ORANGE)
            disc(d, CX, CY, 4, YELLOW)
            sparks(d, rnd, 15, 22, 14, YELLOW, 1)
            paper(d, rnd, 12, 22, 8)
        elif i == 3:
            puff(d, rnd, 14, SMOKE, SMOKE_D, 8)
            disc(d, CX, CY + 1, 3, EMBER)
            sparks(d, rnd, 20, 27, 12, ORANGE, 1)
            paper(d, rnd, 16, 26, 8)
        elif i == 4:
            puff(d, rnd, 16, SMOKE, SMOKE_D, 7)
            sparks(d, rnd, 24, 29, 8, EMBER, 0)
            paper(d, rnd, 18, 28, 5)
        else:
            for _ in range(5):
                x, y = CX + rnd.randint(-12, 12), CY - 8 + rnd.randint(-8, 4)
                disc(d, x, y, rnd.randint(2, 4), SMOKE_D)
            paper(d, rnd, 20, 28, 3)
        a = im.split()[3].point(lambda v: 255 if v > 127 else 0)
        im.putalpha(a)
        out.append(im)
    return out


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    names = []
    for i, im in enumerate(frames()):
        name = f"firecracker_burst_{i:02d}.png"
        im.save(OUT / name)
        names.append(name)
    manifest = dict(effect="firecracker_burst", frames=names, fps=14, loop=False, pixelsPerUnit=32,
                    pivot=[0.5, round((S - GROUND) / S, 4)], filter="Point", mipmaps=False, compression="None",
                    artSource="Tools/draw_firecracker_burst.py")
    (OUT / "effect.json").write_text(json.dumps(manifest, indent=2) + "\n")
    strip = Image.new("RGBA", (S * 6, S), (52, 50, 56, 255))
    for i, im in enumerate(frames()):
        strip.alpha_composite(im, (i * S, 0))
    strip.resize((S * 6 * 4, S * 4), Image.NEAREST).save("/tmp/firecracker_strip.png" if False else OUT.parent / "_strip.png")


if __name__ == "__main__":
    main()
