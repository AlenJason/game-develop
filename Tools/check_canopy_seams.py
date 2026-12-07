"""Kiểm tile tán rừng ghép liền mạch, đặt tile đúng như Map2Terrain.PaintCanopy (Assets/BreakoutIsle/Editor/Map2Terrain.cs).

python3 Tools/check_canopy_seams.py               # 3 bản đồ rừng giả, báo mép nối lệch
python3 Tools/check_canopy_seams.py --mosaic m.png  # thêm ảnh ghép (phóng 2×) để nhìn bằng mắt

Mép nối "lệch" khi chênh sáng qua đường nối tile lớn hơn hẳn chênh sáng giữa hai pixel kề nhau bên trong tile,
hoặc khi một bên đặc một bên trong suốt mà pixel đặc không phải viền tối. Exit 1 nếu có lệch.
"""
import argparse, random, statistics as st, sys
from pathlib import Path

from PIL import Image

CANOPY = Path("Assets/BreakoutIsle/Art/Environment/Forest/Tiles/Canopy")
RATIO = 1.6        # chênh sáng qua mép nối tối đa so với bên trong
OUTLINE_LUM = 70   # pixel đặc cạnh pixel trong suốt phải tối hơn mức này (là viền)


def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def forest_map(seed, w=24, h=18):
    """Rừng rậm bao viền + vài khối bụi rậm bên trong, giống Level04–06."""
    rnd = random.Random(seed)
    f = [[x < 2 or y < 2 or x >= w - 2 or y >= h - 2 for x in range(w)] for y in range(h)]
    for _ in range(5):
        x0, y0 = rnd.randrange(3, w - 7), rnd.randrange(3, h - 6)
        for y in range(y0, y0 + rnd.randrange(2, 5)):
            for x in range(x0, x0 + rnd.randrange(2, 6)):
                f[y][x] = True
    return f


def assemble(forest):
    """Image (y xuống) của layer canopy: ô logic (x, y) với y Unity tăng lên trên → hàng ảnh = h-1-y."""
    h, w = len(forest), len(forest[0])
    F = lambda x, y: 1 if 0 <= x < w and 0 <= y < h and forest[h - 1 - y][x] else 0
    img = Image.new("RGBA", ((w + 1) * 32, (h + 1) * 32), (0, 0, 0, 0))
    cache = {}
    for y in range(-1, h):
        for x in range(-1, w):
            key = f"{F(x, y + 1)}{F(x + 1, y + 1)}{F(x, y)}{F(x + 1, y)}"
            if key == "0000":
                continue
            name = f"canopy_{key}_{x & 1}{y & 1}"
            if name not in cache:
                cache[name] = Image.open(CANOPY / f"{name}.png").convert("RGBA")
            img.paste(cache[name], ((x + 1) * 32, (h - 1 - y) * 32))
    return img


def seams(img):
    px = img.load()
    W, H = img.size
    inner, cross, holes = [], [], 0

    def pair(a, b, bucket):
        nonlocal holes
        if a[3] > 0 and b[3] > 0:
            bucket.append(abs(lum(a) - lum(b)))
        elif bucket is cross and (a[3] > 0) != (b[3] > 0):
            solid = a if a[3] > 0 else b
            if lum(solid) > OUTLINE_LUM:
                holes += 1

    for y in range(H):
        for x in range(W - 1):
            pair(px[x, y], px[x + 1, y], cross if (x + 1) % 32 == 0 else inner)
    for y in range(H - 1):
        for x in range(W):
            pair(px[x, y], px[x, y + 1], cross if (y + 1) % 32 == 0 else inner)
    return st.mean(inner), st.mean(cross), holes


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--mosaic")
    a = ap.parse_args()
    ok = True
    for seed in (1, 2, 3):
        img = assemble(forest_map(seed))
        i, c, holes = seams(img)
        good = c <= i * RATIO and holes == 0
        ok &= good
        print(f"map {seed}: chênh trong tile={i:.1f} · qua mép nối={c:.1f} (≤{i * RATIO:.1f}) · mép hở={holes}  "
              + ("✓" if good else "✗"))
        if a.mosaic and seed == 1:
            bg = Image.new("RGBA", img.size, (52, 70, 60, 255))
            bg.alpha_composite(img)
            bg.resize((img.width * 2, img.height * 2), Image.NEAREST).save(a.mosaic)
            print("ảnh ghép →", a.mosaic)
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
