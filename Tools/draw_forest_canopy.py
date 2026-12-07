"""Map 2 – tileset tán rừng liền (dual-grid) cho khối rừng rậm bao quanh các ô.

Mỗi tile hiển thị có 4 góc = tâm 4 ô logic; góc = 1 nếu ô đó là rừng (thứ tự TL TR BL BR, xem
Map2Terrain.PaintCanopy). 15 tổ hợp × 4 bản (theo ô chẵn/lẻ) cắt từ một kết cấu tán lá tuần hoàn 64 px, nên các
tile nối khít.

Style bám bộ props AI cũ (broadleaf_tree, hiding_bush) — Docs/_specs/map2-art-redraw.md:
- chùm lá hình sao rìa răng cưa 5–7 thuỳ, xếp chồng, chùm phía nam vẽ đè chùm phía bắc;
- mỗi chùm sáng từ trên-trái theo ramp teal-xám lạnh, khe giữa các chùm tối; ~1/8 chùm ngả olive;
- mép khối tán đi theo chùm lá (không phải đường cong trơn), viền charcoal xanh-tím dịu;
- mép phía nam: mặt dưới tán tối, thân cây xám-rêu và bóng đổ bán trong suốt xuống nền.

python3 Tools/draw_forest_canopy.py  →  Art/Environment/Forest/Tiles/Canopy/
"""
import math
import random
from pathlib import Path

from PIL import Image

from generate_ground_blend_tiles import lattice, value_noise

OUT = Path("Assets/BreakoutIsle/Art/Environment/Forest/Tiles/Canopy")
P = 64
# Ramp lá đo từ broadleaf_tree / hiding_bush (tối → sáng).
TEAL = ["#141f27", "#1b2b34", "#23373e", "#264348", "#2f4a4d", "#385c5b", "#49675f", "#587b6c", "#6b8d78", "#7d9e84", "#93b294"]
OLIVE = ["#18252a", "#1f3032", "#2a3d3b", "#35493f", "#415645", "#4f634b", "#5e7052", "#6d7d5a", "#7c8a63", "#8a966d", "#98a279"]
RIM = ["#151b27", "#1e2632", "#26323a"]          # viền ngoài: dưới-phải tối nhất, trên-trái dịu hơn
BARK = ["#2b2a2c", "#3e3b38", "#544e47", "#6b6457", "#7f7a69"]
SHADOW = (10, 18, 22)
NOISE = lattice(8, 23)
JITTER = lattice(4, 71)


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


TEAL, OLIVE, RIM, BARK = ([rgb(c) for c in ramp] for ramp in (TEAL, OLIVE, RIM, BARK))


def leaflet(x, y):
    """Lá con ~4×4 px xếp so le (tuần hoàn 64): đỉnh trên-trái sáng, vạch tối ở đáy → kết cấu "vảy lá" như ảnh AI.
    Lưới lệch (2, 1) px để mép tile 32 px rơi vào giữa lá con; 3 dạng lá chọn theo ô để không thành hàng đều."""
    x, y = x + 2, y + 1
    row = (y % P) // 4
    sx = (x + (2 if row % 2 else 0) + (1 if row % 3 == 2 else 0)) % P
    cell, lx, ly = sx // 4, sx % 4, y % 4
    h = (cell * 73 + row * 151 + cell * row * 7) % 13
    bias = -1 if h < 2 else 1 if h > 10 else 0
    shape = h % 3
    lit = (lx + ly <= 1) if shape == 0 else (lx + ly <= 2 and ly <= 1 and lx <= 1) if shape == 1 else (ly <= 1 and 1 <= lx <= 2 and lx + ly <= 2)
    if lit:
        return 1.6 + bias
    if ly == 3 and lx in ((1, 2) if shape != 2 else (2, 3)):
        return -1.8 + bias * 0.5
    if lx == 3 and ly >= 1:
        return -0.9
    return 0.3 * bias


def canopy_texture():
    """Kết cấu tuần hoàn 64×64: (chỉ số ramp, ramp, độ cao) mỗi pixel. Độ cao ~1 ở tâm chùm, 0 ở khe."""
    rnd = random.Random(11)
    shade = [[1] * P for _ in range(P)]
    ramp = [[0] * P for _ in range(P)]
    height = [[0.0] * P for _ in range(P)]
    clusters = []
    for gy in range(0, P, 11):
        for gx in range(0, P, 13):
            jx = rnd.uniform(-3, 3) + (6.5 if (gy // 11) % 2 else 0)
            clusters.append(dict(x=gx + jx, y=gy + rnd.uniform(-2.5, 2.5), r=rnd.uniform(7.5, 9.5),
                                 lobes=rnd.choice((5, 6, 7)), phase=rnd.uniform(0, 2 * math.pi),
                                 olive=1 if rnd.random() < 0.05 else 0, lift=rnd.choice((0, 0, 0, 1))))
    for i, c in enumerate(clusters):             # đúng 1 chùm olive mỗi chu kỳ 64 px: điểm nhấn, không thành nhịp lặp
        c["olive"] = 1 if i == 9 else 0
    clusters.sort(key=lambda c: c["y"])          # phía nam vẽ sau → nằm trên
    for c in clusters:
        for oy in (-P, 0, P):
            for ox in (-P, 0, P):
                bx, by, r = c["x"] + ox, c["y"] + oy, c["r"]
                for y in range(int(by - r - 2), int(by + r + 3)):
                    for x in range(int(bx - r - 2), int(bx + r + 3)):
                        if not (0 <= x < P and 0 <= y < P):
                            continue
                        dx, dy = x + 0.5 - bx, (y + 0.5 - by) * 1.12
                        d = math.hypot(dx, dy)
                        a = math.atan2(dy, dx)
                        edge = r * (1 + 0.16 * math.cos(c["lobes"] * a + c["phase"]) + 0.06 * math.cos(2 * c["lobes"] * a)) - (0.7 if (x * 5 + y * 3) % 7 == 0 else 0)
                        if d > edge:
                            continue
                        t = d / edge
                        light = (-dx * 0.75 - dy) / r            # trên-trái sáng
                        v = 6.0 + 2.6 * light - 2.0 * t ** 2 + 0.6 * c["lift"] - 1.2 * c["olive"]
                        v += leaflet(x, y) * (1.0 if light > -0.3 else 0.5)
                        if t > 0.9:                              # mép chùm: tối hơn 1–2 bậc, tách chùm khỏi chùm phía sau
                            v = min(v - 1.5, 4.0) - (1 if light < 0 else 0)
                        shade[y][x] = max(1, min(10, round(v)))
                        ramp[y][x] = c["olive"]
                        height[y][x] = max(height[y][x], 1 - t)
    return shade, ramp, height


def bilerp(c, x, y):
    """Nội suy 4 góc bằng smoothstep (độ dốc 0 ở mép tile): ô kề nhau thống nhất được pixel ngay ngoài mép → không hở."""
    u, v = (min(1.0, max(0.0, (k + 0.5) / 32.0)) for k in (x, y))
    u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    tl, tr, bl, br = c
    return (tl * (1 - u) + tr * u) * (1 - v) + (bl * (1 - u) + br * u) * v


def jitter(color, x, y):
    """Lệch màu rất nhẹ theo vùng 4 px (không theo từng pixel) để có nhiều sắc như ảnh AI mà không lấm tấm."""
    j = value_noise(x, y, JITTER) - 0.5
    return tuple(max(0, min(255, round(ch + j * k))) for ch, k in zip(color, (10, 7, 12)))


def make(tex, corners, ox, oy):
    shade, ramp, height = tex

    def field(x, y):
        h = height[(y + oy) % P][(x + ox) % P]
        return bilerp(corners, x, y) + 0.22 * (h - 0.3) + 0.08 * (value_noise(x + ox, y + oy, NOISE) - 0.5)

    raw = lambda x, y: field(x, y) >= 0.5

    def at(x, y):   # khử pixel lẻ: dựa vào field nên cùng kết quả ở hai phía mép nối
        if not raw(x, y):
            return sum(raw(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) >= 3
        return sum(raw(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) >= 2

    out = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    o = out.load()
    for y in range(32):
        for x in range(32):
            gx, gy = x + ox, y + oy
            if at(x, y):
                n4 = (at(x + 1, y), at(x - 1, y), at(x, y + 1), at(x, y - 1))
                if not all(n4):
                    lower_right = not n4[0] or not n4[2]
                    o[x, y] = RIM[0 if lower_right else 2] + (255,)
                    continue
                i = shade[gy % P][gx % P]
                # mặt dưới tán phía nam tối dần
                gap = next((k for k in range(1, 5) if not at(x, y + k)), None)
                if gap is not None:
                    i = max(1, i - (5 - gap))
                colors = OLIVE if ramp[gy % P][gx % P] else TEAL
                o[x, y] = jitter(colors[i], gx, gy) + (255,)
                continue
            # Dưới mép nam của tán: thân cây và bóng đổ.
            above = next((k for k in range(1, 9) if at(x, y - k)), None)
            if above is None or not (at(x - 2, y - above) and at(x + 2, y - above)):
                continue                       # chỉ dưới mép nam thật, không mọc ngang ở mép đông/tây
            col = gx % 16
            if above <= 6 and 6 <= col <= 9:
                if col in (6, 9) or above == 6:
                    o[x, y] = RIM[0] + (255,)
                else:
                    o[x, y] = BARK[3 if col == 7 and above < 3 else 2 if col == 7 else 1] + (255,)
            elif above <= 7:
                o[x, y] = SHADOW + (130 if above <= 4 else 80,)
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
