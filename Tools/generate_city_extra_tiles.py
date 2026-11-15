"""Map 3 (Thành phố cảng) – tile bổ sung ghép từ 16 tile City sinh bằng AI.

Không vẽ texture mới: mọi bề mặt lấy nguyên pixel từ tile City (và earth_path của Forest cho hẻm đất),
chỉ thêm mép/vạch sơn/lưới cống bằng cách làm sáng/tối chính texture đó → giữ đúng bảng màu, độ nhiễu
và hướng sáng trên-trái (Docs/_specs/art-style.md). Ranh giới nằm giữa ô (16 px), mọi chi tiết lặp
theo chu kỳ chia hết 32 nên tile vẫn liền mạch dọc theo cạnh.

Quy ước tên như curb_* / shore_*: <tên>_top = đất liền ở nửa trên, nước/vật liệu kia ở nửa dưới.

python3 Tools/generate_city_extra_tiles.py
"""
import random
from pathlib import Path

from PIL import Image

ENV = Path("Assets/BreakoutIsle/Art/Environment")
CITY = ENV / "City/Tiles"
SIDES = ("top", "bottom", "left", "right")


def load(name, folder=CITY):
    return Image.open(folder / f"{name}.png").convert("RGB")


def shade(c, k, cool=0):
    """Nhân độ sáng; cool>0 đẩy về xanh lạnh như vùng tối của theme."""
    r, g, b = (min(255, max(0, int(v * k))) for v in c)
    return (max(0, r - cool), g, min(255, b + cool))


def mix(a, b, t):
    return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


def lum(c):
    return (c[0] * 299 + c[1] * 587 + c[2] * 114) // 1000


def dist(side, x, y):
    """(khoảng cách vào phần đất liền, khoảng cách vào phần kia) tính từ ranh giới giữa ô."""
    return {"top": (15 - y, y - 16), "bottom": (y - 16, 15 - y),
            "left": (15 - x, x - 16), "right": (x - 16, 15 - x)}[side]


def edge(land, low, side, face_k=0.55, joint=8):
    """Mép bờ: đất liền (cao) ↔ mặt thấp (nước). Chỉ cạnh quay về nam/đông mới lộ mặt đứng (góc 3/4)."""
    a, b, out = land.load(), low.load(), Image.new("RGB", (32, 32))
    o = out.load()
    face = {"top": 4, "left": 2}.get(side, 0)  # chiều dày mặt đứng nhìn thấy
    for y in range(32):
        for x in range(32):
            dl, dw = dist(side, x, y)
            along = x if side in ("top", "bottom") else y
            if dl >= 0:
                c = a[x, y]
                if dl == 0:  # gờ mép bắt sáng; cạnh hướng về nguồn sáng (trên/trái) sáng hơn
                    c = shade(c, 1.38 if side in ("bottom", "right") else 1.22)
                elif dl == 1 and side in ("bottom", "right"):
                    c = shade(c, 1.12)
            elif dw < face:
                c = shade(a[x, (y + 16) % 32] if side == "top" else a[(x + 16) % 32, y], face_k, 6)
                if along % joint == 0 or dw == face - 1:
                    c = shade(c, 0.6, 4)  # mạch đá / chân tường ướt
            else:
                c = b[x, y]
                k = dw - face
                if k == 0:
                    c = shade(c, 0.5, 4)  # đường tối sát chân bờ
                elif k < 3 and side in ("top", "left"):
                    c = shade(c, 0.75, 4)  # bóng đổ về nam/đông
            o[x, y] = c
    return out


def jag_edge(land, low, side, seed):
    """Mép mòn không đều (bê tông vỡ vào hẻm đất); răng cưa lặp chu kỳ 32."""
    rnd = random.Random(seed)
    prof = [rnd.choice((-2, -1, -1, 0, 0, 0, 1, 1, 2)) for _ in range(16)]
    prof = [prof[i // 2] for i in range(32)]
    a, b, out = land.load(), low.load(), Image.new("RGB", (32, 32))
    o = out.load()
    for y in range(32):
        for x in range(32):
            along = x if side in ("top", "bottom") else y
            dl, _ = dist(side, x, y)
            dl += prof[along]
            if dl >= 0:
                c = a[x, y]
                if dl == 0:
                    c = shade(c, 1.25 if side in ("bottom", "right") else 0.62, 4)
            else:
                c = b[x, y]
                if dl == -1:
                    c = shade(c, 0.7, 4)
            o[x, y] = c
    return out


def paint(base, mask, color, seed, wear=0.12):
    """Sơn mờ lên texture: giữ biến thiên sáng của nền, vài pixel pha nền cho cảm giác mòn."""
    rnd = random.Random(seed)
    out = base.copy()
    o, s = out.load(), base.load()
    mean = sum(lum(s[x, y]) for x in range(32) for y in range(32)) / 1024
    for y in range(32):
        for x in range(32):
            if mask(x, y):
                c = shade(color, 1 + (lum(s[x, y]) - mean) / 170)
                o[x, y] = mix(c, s[x, y], 0.55) if rnd.random() < wear else c  # chỗ mòn lộ nền
    return out


def grate(base, box, bars="v"):
    """Lưới thoát nước: khung sáng trên-trái, tối dưới-phải, khe tối."""
    out = base.copy()
    o, s = out.load(), base.load()
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            c = s[x, y]
            if x in (x0, x1) or y in (y0, y1):
                c = shade(c, 1.35) if (x == x0 or y == y0) else shade(c, 0.45, 4)
            else:
                slot = ((x - x0) % 3 == 0) if bars == "v" else ((y - y0) % 3 == 0)
                c = shade(c, 1.05) if slot else (14, 20, 24)
            o[x, y] = c
    return out


def blob(base, cx, cy, rx, ry, fn, seed):
    """Vùng bầu dục mép răng cưa (vũng nước, vết dầu)."""
    rnd = random.Random(seed)
    jit = [rnd.uniform(0.82, 1.1) for _ in range(16)]
    out = base.copy()
    o, s = out.load(), base.load()
    import math
    for y in range(32):
        for x in range(32):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            ang = int((math.atan2(dy, dx) + math.pi) / (2 * math.pi) * 16) % 16
            r = (dx * dx + dy * dy) ** 0.5
            if r <= jit[ang]:
                o[x, y] = fn(s[x, y], x, y, r / jit[ang])
    return out


def puddle(base, seed, cx=15, cy=17):
    water = (34, 52, 60)
    def fn(c, x, y, r):
        c = mix(c, water, 0.62)
        if r > 0.84:
            return shade(c, 0.72, 4)  # mép vũng tối
        if (x + 2 * y) % 9 == 0 and r < 0.6:
            return (92, 128, 138)  # ánh đèn phản chiếu
        if y < cy - 2 and r < 0.75 and (x * 3 + y) % 11 == 0:
            return mix(c, (70, 100, 110), 0.6)
        return c
    return blob(base, cx, cy, 10, 6, fn, seed)


def crack(base, pts, seed):
    out = base.copy()
    o, s = out.load(), base.load()
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n + 1):
            x, y = round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)
            o[x % 32, y % 32] = shade(s[x % 32, y % 32], 0.42, 4)
            o[(x + 1) % 32, (y + 1) % 32] = shade(s[(x + 1) % 32, (y + 1) % 32], 1.15)  # gờ bắt sáng dưới-phải
    return out


def recolor(img, target, strength=0.75):
    """Giữ độ sáng, kéo sắc độ về `target` (đưa đất nâu Forest sang tông xám-nâu của City)."""
    out = img.copy()
    o, s = out.load(), img.load()
    tl = lum(target)
    for y in range(32):
        for x in range(32):
            k = lum(s[x, y]) / tl
            o[x, y] = mix(s[x, y], shade(target, k), strength)
    return out


def is_green(c, t=10):
    return c[1] - c[0] >= t


def grass_reach(grass_side, side):
    """Ma trận (x, y) → khoảng cách tới mép cỏ của grass_<side> (Forest): <0 = trong cỏ, ≥0 = trên đá.
    Profile = số pixel cỏ liền nhau tính từ phía cỏ → bỏ đốm lẻ, lặp đúng chu kỳ của tile gốc nên vẫn liền mạch."""
    g = grass_side.load()
    pos = {"top": lambda a, d: (a, d), "bottom": lambda a, d: (a, 31 - d),
           "left": lambda a, d: (d, a), "right": lambda a, d: (31 - d, a)}[side]
    reach = {}
    for a in range(32):
        n = 0
        while n < 24 and is_green(g[pos(a, n)]):
            n += 1
        for d in range(32):
            reach[pos(a, d)] = d - n
    return reach


def grass_over(stone, sides, inner=False):
    """Mép cỏ ↔ đường đá: giữ nguyên răng cưa cỏ của grass_<side>, thay đất bằng đá.
    Một cạnh = mép thẳng; hai cạnh = góc ngoài (cỏ ở cả hai phía); inner=True = góc trong (cỏ chỉ ở ô góc,
    nơi hai mép giao nhau). Cỏ cao hơn đá: mép trên/trái đổ bóng 2 px xuống đá (sáng trên-trái), dưới/phải 1 px."""
    forest = ENV / "Forest/Tiles"
    grass = {sd: load(f"grass_{sd}", forest) for sd in sides}
    reach = {sd: grass_reach(grass[sd], sd) for sd in sides}
    s, out = stone.load(), Image.new("RGB", (32, 32))
    o = out.load()
    for y in range(32):
        for x in range(32):
            r = {sd: reach[sd][x, y] for sd in sides}
            inside = [sd for sd in sides if r[sd] < 0]
            if (len(inside) == len(sides)) if inner else inside:
                o[x, y] = grass[inside[0]].getpixel((x, y))
                continue
            near = lambda sd: 0 <= r[sd] < (2 if sd in ("top", "left") else 1)
            if inner:  # bóng chỉ dọc theo khối cỏ góc
                dark = any(near(a) and r[b] < 0 for a in sides for b in sides if a != b)
            else:
                dark = any(near(sd) for sd in sides)
            o[x, y] = shade(s[x, y], 0.55, 4) if dark else s[x, y]
    return out


def strip_moss(stone):
    """Bỏ rêu vàng-xanh khỏi moss_paving → đá sạch, rêu thành mạch tối (đoạn đường gần phố)."""
    out = stone.copy()
    o = out.load()
    for y in range(32):
        for x in range(32):
            c = o[x, y]
            if c[1] > c[2] + 2 and is_green(c, 6):
                o[x, y] = shade((52, 64, 74), lum(c) / 70, 2)
    return out


def scatter_leaves(stone, litter):
    """Rải lá khô: lấy đúng cụm lá vàng của leaf_earth (cùng toạ độ → vẫn liền mạch)."""
    out = stone.copy()
    o, l = out.load(), litter.load()
    for y in range(32):
        for x in range(32):
            c = l[x, y]
            if c[1] - c[2] >= 14:
                o[x, y] = c
    return out


def build_forest_path(t):
    """Đường đá rừng → phố: moss_paving (+ lá) → path_moss_clean → cobblestone, đặt sát nhau ở ranh giới ô
    (không cần tile nối giữa ô, mép cỏ path_moss_edge_* / path_cobble_edge_* cũng ghép thẳng)."""
    forest = ENV / "Forest/Tiles"
    moss = load("moss_paving", forest)
    tiles = {"path_moss_clean": strip_moss(moss),
             "path_moss_leaves": scatter_leaves(moss, load("leaf_earth", forest))}
    for sd in SIDES:
        tiles[f"path_moss_edge_{sd}"] = grass_over(moss, [sd])
        tiles[f"path_cobble_edge_{sd}"] = grass_over(t["cobblestone"], [sd])
    for c, (v, h) in CORNERS.items():  # đường rẽ / ngã ba
        tiles[f"path_moss_corner_{c}"] = grass_over(moss, [v, h])
        tiles[f"path_moss_inner_{c}"] = grass_over(moss, [v, h], inner=True)
        tiles[f"path_cobble_inner_{c}"] = grass_over(t["cobblestone"], [v, h], inner=True)  # đường rừng nhập quảng trường
    return tiles


CORNERS = {"tl": ("top", "left"), "tr": ("top", "right"), "bl": ("bottom", "left"), "br": ("bottom", "right")}


def build():
    t = {n: load(n) for n in ("asphalt", "cobblestone", "concrete", "wood_planks", "harbor_water",
                              "sewer_floor", "sewer_water")}
    dirt = recolor(load("earth_path", ENV / "Forest/Tiles"), (92, 82, 74))
    paint_white, paint_yellow = (150, 150, 140), (152, 124, 64)
    tiles = {}
    # Màn 10 – bến cảng: bờ kè bê tông, mép cầu gỗ
    for sd in SIDES:
        tiles[f"quay_edge_{sd}"] = edge(t["concrete"], t["harbor_water"], sd)
    for sd in SIDES:
        tiles[f"dock_edge_{sd}"] = edge(t["wood_planks"], t["harbor_water"], sd, 0.5, 6)
    tiles["concrete_hazard"] = paint(t["concrete"], lambda x, y: (x + y) % 16 < 7, paint_yellow, 10, 0.1)
    tiles["concrete_bay_line"] = paint(t["concrete"], lambda x, y: y in (3, 4), paint_yellow, 11)
    # Màn 8 – cống ngầm
    for sd in SIDES:
        tiles[f"sewer_edge_{sd}"] = edge(t["sewer_floor"], t["sewer_water"], sd, 0.6)
    tiles["sewer_grate"] = grate(t["sewer_floor"], (8, 9, 23, 22), "h")
    # Màn 9 – chợ đêm & trung tâm
    tiles["road_line_h"] = paint(t["asphalt"], lambda x, y: y in (15, 16) and x % 32 < 18, paint_white, 1)
    tiles["road_line_v"] = paint(t["asphalt"], lambda x, y: x in (15, 16) and y % 32 < 18, paint_white, 2)
    tiles["crosswalk_h"] = paint(t["asphalt"], lambda x, y: x % 16 < 8 and 2 <= y <= 29, paint_white, 3)
    tiles["crosswalk_v"] = paint(t["asphalt"], lambda x, y: y % 16 < 8 and 2 <= x <= 29, paint_white, 4)
    tiles["asphalt_drain"] = grate(t["asphalt"], (9, 11, 22, 20))
    tiles["asphalt_puddle"] = puddle(t["asphalt"], 5)
    tiles["asphalt_cracked"] = crack(t["asphalt"], [(0, 9), (7, 12), (12, 11), (17, 17), (24, 18), (31, 25)], 6)
    tiles["cobblestone_puddle"] = puddle(t["cobblestone"], 7, 16, 16)
    # Màn 7 – khu ổ chuột
    tiles["dirt_alley"] = dirt
    for i, sd in enumerate(SIDES):
        tiles[f"alley_edge_{sd}"] = jag_edge(t["concrete"], dirt, sd, 20 + i)
    tiles["concrete_cracked"] = crack(t["concrete"], [(3, 0), (8, 8), (6, 14), (14, 21), (13, 31)], 8)
    oil = (30, 34, 40)
    tiles["concrete_oil_stain"] = blob(
        t["concrete"], 17, 15, 9, 7,
        lambda c, x, y, r: mix(c, oil, 0.55 if r > 0.7 else 0.72) if (x * 7 + y * 3) % 13 else mix(c, (60, 70, 92), 0.6),
        9)
    tiles.update(build_forest_path(t))
    return tiles


GROUPS = [
    ("Màn 10 – Bến cảng", ["quay_edge_top", "quay_edge_bottom", "quay_edge_left", "quay_edge_right",
                          "dock_edge_top", "dock_edge_bottom", "dock_edge_left", "dock_edge_right",
                          "concrete_hazard", "concrete_bay_line"]),
    ("Màn 8 – Cống ngầm", ["sewer_edge_top", "sewer_edge_bottom", "sewer_edge_left", "sewer_edge_right", "sewer_grate"]),
    ("Màn 9 – Chợ đêm & trung tâm", ["road_line_h", "road_line_v", "crosswalk_h", "crosswalk_v",
                                    "asphalt_drain", "asphalt_puddle", "asphalt_cracked", "cobblestone_puddle"]),
    ("Màn 7 – Khu ổ chuột", ["dirt_alley", "alley_edge_top", "alley_edge_bottom", "alley_edge_left",
                            "alley_edge_right", "concrete_cracked", "concrete_oil_stain"]),
    ("Switch Scene Map 2 → 3: đường đá xuyên rừng", [
        "path_moss_leaves", "path_moss_clean",
        "path_moss_edge_top", "path_moss_edge_bottom", "path_moss_edge_left", "path_moss_edge_right",
        "path_moss_corner_tl", "path_moss_corner_tr", "path_moss_corner_bl", "path_moss_corner_br",
        "path_moss_inner_tl", "path_moss_inner_tr", "path_moss_inner_bl", "path_moss_inner_br",
        "path_cobble_edge_top", "path_cobble_edge_bottom", "path_cobble_edge_left", "path_cobble_edge_right",
        "path_cobble_inner_tl", "path_cobble_inner_tr", "path_cobble_inner_bl", "path_cobble_inner_br"]),
]

if __name__ == "__main__":
    tiles = build()
    assert sorted(tiles) == sorted(n for _, g in GROUPS for n in g)
    for name, img in tiles.items():
        assert img.size == (32, 32) and (255, 0, 255) not in (c for _, c in img.getcolors(1024)), name
        img.save(CITY / f"{name}.png")
    print(len(tiles), "tiles ->", CITY)
