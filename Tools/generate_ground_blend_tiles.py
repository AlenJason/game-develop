"""Map 3 – tile chuyển tiếp dual-grid giữa các nền (Docs/_specs/level07-ground-blend.md).

Mỗi tile hiển thị có 4 góc = tâm 4 ô logic (TL, TR, BL, BR). Trạng thái góc với lớp chất liệu T:
0 = nền thấp hơn (lộ ra), 1 = T, 2 = nền cao hơn (T vẽ kín bên dưới, lớp trên phủ).
Tên file: blend_<T>_<s_TL><s_TR><s_BL><s_BR>.png. Pixel lấy từ tile gốc, alpha 0/255.

python3 Tools/generate_ground_blend_tiles.py
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image

TILES = Path("Assets/BreakoutIsle/Art/Environment/City/Tiles")
OUT = TILES / "Blend"
# chất liệu → (tile gốc, có nền cao hơn không, kiểu mảnh vụn)
TERRAINS = {
    "concrete": ("concrete", True, "chips"),
    "asphalt": ("asphalt", True, "chunks"),
    "cobble": ("cobblestone", True, "stones"),
    "dirt": ("dirt_alley", False, "clods"),
}
AMP, BAND, HOLE = 0.28, 0.34, 0.08  # biên độ lượn, bề rộng dải mảnh vụn, dải mép sờn (đơn vị trường 0..1)


# Tile gốc kèm biến thể cùng chất liệu; bản "ground_*" đã làm phẳng sáng tối tầm thấp để lặp không lộ lưới ô.
SOURCES = {"concrete": ("concrete_cracked", "concrete_oil_stain"), "asphalt": ("asphalt_cracked", "asphalt_puddle"),
           "cobblestone": ("cobblestone_puddle",), "dirt_alley": (), "sewer_floor": ()}


def low_pass(a, r=6):
    """Trung bình hộp quấn vòng (tile tuần hoàn) bán kính r."""
    acc = np.zeros_like(a)
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            acc += np.roll(a, (dy, dx), axis=(0, 1))
    return acc / (2 * r + 1) ** 2


def flatten_sources():
    """Bỏ vệt sáng/tối theo ô (viền tối, góc sáng) của tile AI, giữ nguyên chi tiết pixel và vết bẩn của biến thể."""
    for base, variants in SOURCES.items():
        a = np.asarray(Image.open(TILES / f"{base}.png").convert("RGB"), dtype=np.float64)
        low = low_pass(a)
        drift = low - low.mean(axis=(0, 1))
        flat = a - drift  # còn sọc 1–3 px ở mép ô (vd hàng dưới cùng của đất tối hơn): trừ lệch trung bình theo hàng/cột
        drift += flat.mean(axis=1, keepdims=True) - flat.mean(axis=(0, 1))
        flat = a - drift
        drift += flat.mean(axis=0, keepdims=True) - flat.mean(axis=(0, 1))
        # Bê tông: vạch ron và đốm sỏi sáng của tile gốc lặp lại mỗi 32 px thành lưới → nén độ lệch của các pixel đó.
        # Chỉ chạm pixel nổi bật của tile gốc, nên vết nứt / vết dầu của biến thể vẫn còn.
        detail = a - low
        loud = (np.abs(detail.mean(axis=2)) > 14)[..., None] if base == "concrete" else np.zeros((32, 32, 1), bool)
        calm = np.clip(detail, -6, 6) - detail
        if base == "sewer_floor":  # ron + đốm sáng phiến đá lặp mỗi ô: giữ dáng phiến, nén còn nửa độ tương phản
            loud, calm = (np.abs(detail.mean(axis=2)) > 10)[..., None], -0.5 * detail
        for name in (base,) + variants:
            v = np.asarray(Image.open(TILES / f"{name}.png").convert("RGB"), dtype=np.float64)
            v = np.where(loud & (np.abs(v - a).sum(axis=2, keepdims=True) < 30), v + calm, v)
            Image.fromarray(np.clip(v - drift, 0, 255).astype(np.uint8)).save(OUT / f"ground_{name}.png")


def lattice(n, seed):
    rnd = random.Random(seed)
    return [[rnd.uniform(-1, 1) for _ in range(n)] for _ in range(n)]


PERIOD = 64  # 2×2 tile: mỗi tổ hợp có 4 bản theo (x chẵn/lẻ, y chẵn/lẻ) để mép thẳng dài không lặp mỗi ô


def value_noise(x, y, grid):
    """Nhiễu giá trị tuần hoàn chu kỳ PERIOD px (lưới n×n quấn vòng) → nối khít qua cạnh tile."""
    n = len(grid)
    gx, gy = x * n / PERIOD, y * n / PERIOD
    ix, iy = math.floor(gx), math.floor(gy)
    fx, fy = gx - ix, gy - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b = grid[iy % n][ix % n], grid[iy % n][(ix + 1) % n]
    c, d = grid[(iy + 1) % n][ix % n], grid[(iy + 1) % n][(ix + 1) % n]
    return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy


COARSE, FINE = lattice(8, 7), lattice(16, 11)  # chung mọi chất liệu: lớp dưới/lớp trên cùng một ranh giới


def noise(x, y):
    return 0.7 * value_noise(x, y, COARSE) + 0.3 * value_noise(x, y, FINE)


def bilerp(c, x, y):
    u, v = (x + 0.5) / 32.0, (y + 0.5) / 32.0  # y ảnh hướng xuống: hàng 0 sát TL/TR
    tl, tr, bl, br = c
    return (tl * (1 - u) + tr * u) * (1 - v) + (bl * (1 - u) + br * u) * v


def shade(c, k):
    return tuple(min(255, max(0, int(v * k))) for v in c)


def make(src, states, kind, seed, spill, ox, oy):
    rnd = random.Random(seed)
    roll = [[rnd.random() for _ in range(32)] for _ in range(32)]
    present = [1 if s else 0 for s in states]
    own = [1 if s == 1 else 0 for s in states]

    def field(x, y):
        return bilerp(present, x, y) + AMP * noise(x + ox, y + oy)

    px, out = src.load(), Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    o = out.load()
    for y in range(32):
        for x in range(32):
            s = field(x, y)
            if s < 0.5:
                continue
            if s < 0.5 + HOLE and roll[y][x] < 0.3:  # mép sờn: lỗ nhỏ lộ nền dưới
                continue
            rim = any(field(x + dx, y + dy) < 0.5 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            o[x, y] = shade(px[x, y], 0.88 if rim else 1.0) + (255,)

    # Khúc nối (phía nền thấp, chỉ chỗ mép T giáp nền thấp): mảng loang của T theo nhiễu tuần hoàn riêng từng chất
    # liệu (nối liền qua cạnh tile), dày sát mép rồi tan dần; thêm vài viên vụn sáng trên-trái, tối dưới-phải.
    size = {"clods": 2, "chips": 1, "chunks": 2, "stones": 3}[kind]
    for y in range(32):
        for x in range(32):
            s = field(x, y)
            if o[x, y][3] or not (0.5 - BAND <= s < 0.5) or bilerp(own, x, y) < 0.5 * bilerp(present, x, y):
                continue
            t = (s - (0.5 - BAND)) / BAND  # 0 xa mép → 1 sát mép
            if 0.5 + 0.5 * value_noise(x + ox, y + oy, spill) > 1.08 - 0.8 * t:
                o[x, y] = shade(px[x, y], 0.92) + (255,)
                continue
            if not (1 <= x <= 31 - size and 1 <= y <= 31 - size) or roll[y][x] >= 0.008 + 0.05 * t:
                continue
            w = size if roll[x][y] < 0.6 else max(1, size - 1)
            base = shade(px[x, y], 1.1)
            for dy in range(w):
                for dx in range(w):
                    if o[x + dx, y + dy][3] or (w == 3 and (dx, dy) in ((0, 0), (2, 0), (0, 2), (2, 2))):
                        continue
                    k = 1.22 if dx + dy == 0 else 0.62 if dx + dy == 2 * (w - 1) and w > 1 else 1.0
                    o[x + dx, y + dy] = shade(base, k) + (255,)
    return out


def main():
    OUT.mkdir(exist_ok=True)
    flatten_sources()
    count = 0
    for name, (tile, has_higher, kind) in TERRAINS.items():
        src = Image.open(OUT / f"ground_{tile}.png").convert("RGB")
        values = (0, 1, 2) if has_higher else (0, 1)
        spill = lattice(32, sum(map(ord, name)))
        for code in range(3 ** 4):
            states = [(code // 3 ** i) % 3 for i in range(4)]
            if any(s not in values for s in states) or 0 not in states or 1 not in states:
                continue
            key = "".join(map(str, states))
            for vx in (0, 1):
                for vy in (0, 1):  # vy theo hàng ảnh (y xuống)
                    tile_img = make(src, states, kind, sum(map(ord, name)) * 131 + code * 4 + vx * 2 + vy, spill, 32 * vx, 32 * vy)
                    tile_img.save(OUT / f"blend_{name}_{key}_{vx}{vy}.png")
                    count += 1
    print(f"{count} tile -> {OUT}")


if __name__ == "__main__":
    main()
