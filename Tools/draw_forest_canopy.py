"""Map 2 – tileset tán rừng liền (dual-grid) cho khối rừng rậm bao quanh các ô.

Mỗi tile hiển thị có 4 góc = tâm 4 ô logic; góc = 1 nếu ô đó là rừng. 16 tổ hợp × 4 bản (theo ô chẵn/lẻ) cắt từ một
kết cấu tán lá tuần hoàn 64 px, nên các tile nối khít. Mép tán lượn theo nhiễu chung, có viền tối; mép phía nam lộ
thân cây và bóng đổ xuống nền (kiểu dải rừng ở Level 07). Phong cách: viền gần đen, sáng trên-trái, alpha nhị phân
(riêng bóng đổ bán trong suốt như shadow_blob).

python3 Tools/draw_forest_canopy.py  →  Art/Environment/Forest/Tiles/Canopy/
"""
import math
import random
from pathlib import Path

from PIL import Image

from generate_ground_blend_tiles import lattice, value_noise

OUT = Path("Assets/BreakoutIsle/Art/Environment/Forest/Tiles/Canopy")
P = 64
OUTLINE = (13, 20, 24, 255)
LEAF = [(22, 44, 40), (30, 60, 52), (40, 78, 64), (56, 98, 76), (78, 122, 90)]
TRUNK = [(46, 34, 28), (70, 52, 40), (92, 70, 52)]
NOISE = lattice(8, 23)


def canopy_texture():
    """Periodic 64x64 leaf mass: overlapping round clusters, lit from the upper left, lower clusters drawn on top."""
    rnd = random.Random(5)
    tex = [[None] * P for _ in range(P)]
    blobs = []
    for gy in range(0, P, 11):
        for gx in range(0, P, 12):
            blobs.append((gx + rnd.uniform(-3, 3) + (6 if (gy // 11) % 2 else 0), gy + rnd.uniform(-2, 2), rnd.uniform(7.0, 9.5)))
    blobs.sort(key=lambda b: b[1])
    for cx, cy, r in blobs:
        for oy in (-P, 0, P):
            for ox in (-P, 0, P):
                bx, by = cx + ox, cy + oy
                for y in range(int(by - r - 1), int(by + r + 2)):
                    for x in range(int(bx - r - 1), int(bx + r + 2)):
                        if not (0 <= x < P and 0 <= y < P):
                            continue
                        dx, dy = x - bx, y - by
                        d = math.hypot(dx, dy * 1.1)
                        edge = r - (1.2 if (x * 7 + y * 13) % 5 == 0 else 0)
                        if d > edge:
                            continue
                        if d > edge - 1:
                            tex[y][x] = 0  # cluster rim
                            continue
                        light = (-dx - dy) / r + rnd.uniform(-0.25, 0.25)
                        i = 4 if light > 0.95 else 3 if light > 0.35 else 2 if light > -0.3 else 1
                        tex[y][x] = i
    for y in range(P):
        for x in range(P):
            if tex[y][x] is None:
                tex[y][x] = 0
    return tex


def bilerp(c, x, y):
    u, v = (x + 0.5) / 32.0, (y + 0.5) / 32.0
    tl, tr, bl, br = c
    return (tl * (1 - u) + tr * u) * (1 - v) + (bl * (1 - u) + br * u) * v


def make(tex, corners, ox, oy):
    def field(x, y):
        return bilerp(corners, x, y) + 0.3 * value_noise(x + ox, y + oy, NOISE)

    out = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    o = out.load()
    inside = [[field(x, y) >= 0.5 for x in range(32)] for y in range(32)]

    def at(x, y):
        if 0 <= x < 32 and 0 <= y < 32:
            return inside[y][x]
        return field(x, y) >= 0.5

    for y in range(32):
        for x in range(32):
            if inside[y][x]:
                rim = not (at(x + 1, y) and at(x - 1, y) and at(x, y + 1) and at(x, y - 1))
                if rim:
                    o[x, y] = OUTLINE
                else:
                    i = tex[(y + oy) % P][(x + ox) % P]
                    # the mass darkens towards its southern edge (canopy underside)
                    if not at(x, y + 3):
                        i = max(0, i - 1)
                    o[x, y] = LEAF[i] + (255,)
                continue
            # Below a canopy edge: trunks and a soft shadow on the ground.
            above = next((k for k in range(1, 10) if at(x, y - k)), None)
            if above is None:
                continue
            gx = (x + ox) % 16
            if above <= 8 and 5 <= gx <= 9:
                o[x, y] = OUTLINE if gx in (5, 9) or above == 8 else (TRUNK[2] if gx == 6 else TRUNK[1] if gx == 7 else TRUNK[0]) + (255,)
            elif above <= 9:
                o[x, y] = (8, 14, 14, 120 if above <= 5 else 70)
    return out


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    tex = canopy_texture()
    count = 0
    for code in range(1, 16):
        corners = [(code >> i) & 1 for i in range(4)]  # TL, TR, BL, BR
        key = "".join(map(str, corners))
        for vx in (0, 1):
            for vy in (0, 1):
                make(tex, corners, 32 * vx, 32 * vy).save(OUT / f"canopy_{key}_{vx}{vy}.png")
                count += 1
    print(f"{count} tile -> {OUT}")


if __name__ == "__main__":
    main()
