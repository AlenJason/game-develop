"""Con đường đá liền mạch cho Switch Scene Map 2 → 3 (một sprite, không lát theo ô).

Lớp 1: nền đất rừng lộ quanh đường, mép tan vào cỏ, chùm rêu, rễ cây bò ra.  Lớp 2: phiến đá to nhỏ xếp theo hàng, vắt qua ranh giới ô, có khe đất,
rìa sáng trên-trái, bóng dưới, vết nứt, rêu; mép đường đá vỡ/thiếu.  Lớp 3: sỏi + cỏ lún phún.
Màu lấy từ earth_path (đất), moss_paving (đá), grass_dark (rêu/cỏ).

python3 Tools/draw_switch_road.py
"""
import json
import random
from pathlib import Path

from PIL import Image

OUT = Path("Assets/BreakoutIsle/Art/Environment/Forest/Props/switch0607_road.png")
MANIFEST = OUT.parent / "props.json"
T = 32
# Phải khớp Road[] trong Assets/BreakoutIsle/Editor/Switch0607SceneBuilder.cs (ô, inclusive). A kéo xuống y=-1 (ra mép map).
ROAD = [(6, -1, 9, 13), (1, 10, 22, 13), (19, 10, 22, 25), (11, 22, 22, 25), (11, 28, 14, 28)]
X0, Y0, X1, Y1 = 0, -1, 24, 32          # vùng sprite theo ô; gốc trái-dưới đặt ở world (X0, Y0)
W, H = (X1 - X0) * T, (Y1 - Y0) * T
TOP = Y1 * T                             # đường dừng ở mép quảng trường đá cuội

DIRT = [(74, 70, 72), (79, 75, 77), (69, 66, 70), (84, 79, 80)]
DIRT_DARK = (58, 56, 61)
STONE = [(64, 85, 95), (70, 93, 103), (61, 82, 92), (75, 97, 108), (66, 88, 98)]
SHADOW, OUTLINE = (40, 52, 60), (30, 38, 45)
MOSS = [(46, 80, 82), (52, 92, 78), (40, 72, 70)]
GRASS = [(58, 104, 80), (72, 120, 84), (46, 86, 74)]
ROOT, ROOT_DARK, ROOT_LIT = (110, 84, 62), (52, 40, 36), (138, 108, 80)
GRASS_TILE = "Assets/BreakoutIsle/Art/Environment/Forest/Tiles/grass_dark.png"

rng = random.Random(607)


def road_dist(px, py):
    """Khoảng cách (px) từ điểm world-pixel tới dải đường; <0 là bên trong (độ sâu)."""
    best = 1e9
    for l, b, r, t in ROAD:
        x0, y0, x1, y1 = l * T, b * T, (r + 1) * T, min((t + 1) * T, TOP)
        if y0 < 0:
            y0 = -10 * T
        dx = max(x0 - px, px - x1, 0)
        dy = max(y0 - py, py - y1, 0)
        out = (dx * dx + dy * dy) ** 0.5
        inside = -min(px - x0, x1 - px, py - y0, y1 - py)
        best = min(best, out if out > 0 else inside)
    return best


def noise(x, y, s=7):
    """Nhiễu giá trị rẻ, mượt theo ô s px."""
    def h(i, j):
        return random.Random(i * 92821 ^ j * 68917 ^ 607).random()
    i, j, fx, fy = x // s, y // s, (x % s) / s, (y % s) / s
    a, b, c, d = h(i, j), h(i + 1, j), h(i, j + 1), h(i + 1, j + 1)
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def build():
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = img.load()
    put = lambda wx, wy, c: px.__setitem__((wx - X0 * T, H - 1 - (wy - Y0 * T)), c + (255,)) \
        if 0 <= wx - X0 * T < W and 0 <= wy - Y0 * T < H else None
    dist = [[road_dist(X0 * T + x, Y0 * T + y) for x in range(W)] for y in range(H)]
    D = lambda wx, wy: dist[wy - Y0 * T][wx - X0 * T] if 0 <= wx - X0 * T < W and 0 <= wy - Y0 * T < H else 1e9
    wy_top = Y0 * T + H

    # 1. Nền đất rừng lộ ra 8–25 px quanh đường, mép tan dần vào cỏ (dither), chùm rêu = chính pixel cỏ.
    grass = Image.open(GRASS_TILE).convert("RGB").load()
    moss_px = lambda wx, wy: grass[wx % T, T - 1 - wy % T]
    for y in range(H):
        for x in range(W):
            wx, wy = X0 * T + x, Y0 * T + y
            if wy >= TOP:
                continue
            reach = 10 + 18 * noise(wx, wy, 17) + 7 * noise(wx + 500, wy, 6) + 3 * noise(wx, wy + 300, 3)
            d = dist[y][x]
            if d >= reach:
                continue
            t = reach - d
            if t < 4 and noise(wx * 2 + 9, wy * 2, 3) > t / 4:
                continue                                   # mép: răng cưa theo mảng, không lấm tấm
            if d > -12 and noise(wx + 77, wy + 33, 6) + 0.3 * noise(wx, wy, 2) > 0.95 - min(t, 20) * 0.004:
                c = moss_px(wx, wy)                        # chùm rêu trên đất / bò lên mép đá
            else:
                c = DIRT[int(noise(wx * 3, wy * 3, 3) * 3.99)]
                if hash01(wy, wx) < 0.05:
                    c = DIRT_DARK
            put(wx, wy, c)

    # 1b. Rễ cây bò từ rừng ra nền đất, hướng về phía đường.
    roots = 0
    while roots < 60:
        wx, wy = X0 * T + rng.randrange(W), Y0 * T + rng.randrange(H)
        d = D(wx, wy)
        if not 14 < d < 34 or wy >= TOP - 4:
            continue
        roots += 1
        gx, gy = D(wx - 2, wy) - D(wx + 2, wy), D(wx, wy - 2) - D(wx, wy + 2)
        n = max(1e-6, (gx * gx + gy * gy) ** 0.5)
        root(put, D, wx, wy, gx / n, gy / n, rng.randint(14, 32))

    # 2. Phiến đá: hàng ngang cao 11–17 px, viên rộng 12–34 px, so le.
    y = Y0 * T
    while y < wy_top:
        h = rng.randint(17, 27)
        x = X0 * T - rng.randint(0, 20)
        while x < X0 * T + W:
            w = rng.randint(20, 44)
            stone(put, D, x, y + rng.randint(-2, 2), w, h + rng.randint(-1, 2))
            x += w
        y += h

    # 3. Sỏi trên đất và cỏ lún phún ở mép/khe.
    for _ in range(1400):
        wx, wy = X0 * T + rng.randrange(W), Y0 * T + rng.randrange(H)
        d = D(wx, wy)
        if wy >= TOP - 2 or d > 18:
            continue
        cur = px[wx - X0 * T, H - 1 - (wy - Y0 * T)]
        if cur[3] == 0 or cur[:3] not in DIRT + [DIRT_DARK] or d > 3 and rng.random() < 0.5:
            continue
        if rng.random() < 0.55:
            put(wx, wy, STONE[3]); put(wx + 1, wy, STONE[0]); put(wx, wy - 1, OUTLINE)
        else:
            g = rng.choice(GRASS)
            for k in range(rng.randint(2, 4)):
                put(wx + k - 1, wy + (k % 2), g)
            put(wx, wy + 2, GRASS[1])
    return img


def hash01(x, y):
    return ((x * 73856093 ^ y * 19349663) & 1023) / 1023


def root(put, D, x, y, dx, dy, length, branch=True):
    """Rễ 1–2 px uốn lượn: thân nâu, bóng tối phía dưới, đầu rễ mảnh dần."""
    import math
    a = math.atan2(dy, dx)
    fx, fy = float(x), float(y)
    for i in range(length):
        a += rng.uniform(-0.35, 0.35)
        fx += math.cos(a); fy += math.sin(a)
        ix, iy = round(fx), round(fy)
        if D(ix, iy) < -6 or iy >= TOP - 1:
            break
        put(ix, iy - 1, ROOT_DARK)
        put(ix, iy, ROOT_LIT if i % 5 == 0 else ROOT)
        if i < length * 0.6:                       # gốc rễ dày 2 px
            put(ix + 1, iy, ROOT); put(ix + 1, iy - 1, ROOT_DARK)
        if branch and i > 3 and rng.random() < 0.08:
            root(put, D, ix, iy, math.cos(a + rng.choice((-0.9, 0.9))), math.sin(a + rng.choice((-0.9, 0.9))),
                 rng.randint(3, 7), False)


def stone(put, D, x, y, w, h):
    gap = 1 + (rng.random() < 0.15)
    cx, cy = x + w / 2, y + h / 2
    depth = -D(int(cx), int(cy))
    if depth < 5:                       # tâm ngoài/sát mép: không đặt
        return
    edge = depth < 16                   # gần mép: hay vỡ, thiếu, lệch
    if rng.random() < (0.22 if edge else 0.05):
        return
    x0, y0, x1, y1 = x + gap, y + gap, x + w - 1, y + h - 1
    if edge and rng.random() < 0.6:     # viên vỡ: thu nhỏ một bên
        side = rng.randrange(4)
        cut = rng.randint(3, max(3, min(w, h) // 2))
        x0 += cut if side == 0 else 0; x1 -= cut if side == 1 else 0
        y0 += cut if side == 2 else 0; y1 -= cut if side == 3 else 0
    if x1 - x0 < 4 or y1 - y0 < 4:
        return
    base = rng.choice(STONE)
    mossy = rng.random() < 0.3
    cut_r = rng.choice((1, 1, 2, 3))
    cells = []
    for yy in range(y0, y1 + 1):
        for xx in range(x0, x1 + 1):
            # bo góc + mép hơi răng cưa
            cxn = min(xx - x0, x1 - xx); cyn = min(yy - y0, y1 - yy)
            if cxn + cyn < cut_r or (cxn == 0 and rng.random() < 0.15):
                continue
            if D(xx, yy) > -1 or yy >= y1 + 1 and False:
                continue
            cells.append((xx, yy))
    if len(cells) < 12:
        return
    s = set(cells)
    for xx, yy in cells:
        c = base
        if (xx, yy - 1) not in s:  # đáy (world y nhỏ = dưới màn hình)
            c = OUTLINE
        elif (xx, yy - 2) not in s:
            c = SHADOW
        elif (xx, yy + 1) not in s or (xx - 1, yy) not in s:
            c = tuple(min(255, v + 12) for v in base)  # rìa sáng trên-trái
        elif (xx + 1, yy) not in s:
            c = SHADOW
        elif mossy and noise(xx, yy, 5) + 0.25 * noise(xx * 3, yy * 3, 2) > 0.78:
            c = MOSS[int(noise(xx * 3, yy, 2) * 2.99)]
        elif yy < y0 + (y1 - y0) * 0.35:
            c = tuple(v - 7 for v in base)  # nửa dưới tối hơn: phiến đá có khối
        elif noise(xx * 4, yy * 4, 2) > 0.8:
            c = tuple(v - 5 for v in base)
        put(xx, yy, c)
    if rng.random() < 0.35 and x1 - x0 > 9:  # vết nứt chéo
        xx, yy = rng.randint(x0 + 3, x1 - 3), y1 - 2
        for _ in range(rng.randint(3, 7)):
            if (xx, yy) in s and (xx, yy - 2) in s:
                put(xx, yy, SHADOW)
            xx += rng.choice((-1, 0, 1)); yy -= 1


def register():
    m = json.loads(MANIFEST.read_text())
    m["props"] = [p for p in m["props"] if p["id"] != OUT.stem]
    m["props"].append({"id": OUT.stem, "file": OUT.name, "size": [W, H], "pixelsPerUnit": T, "pivot": [0.0, 0.0],
                       "anchor": "bottom_left", "role": "ground_decal", "occlusionPolicy": "none"})
    MANIFEST.write_text(json.dumps(m, indent=2, ensure_ascii=False) + "\n")


if __name__ == "__main__":
    build().save(OUT)
    register()
    print(OUT, (W, H))
