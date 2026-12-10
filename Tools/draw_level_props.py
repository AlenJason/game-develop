"""Bộ props đề xuất theo từng level (mỗi level vài cái), cùng cách vẽ với Tools/draw_proposed_props.py.

python3 Tools/draw_level_props.py   (chạy từ gốc repo)
→ Docs/_specs/art-style/blueprints/props/<tên>.png
→ Docs/_specs/art-style/blueprints/props_by_level.png (bảng tổng) + props_LevelXX.png (từng level)

Cách vẽ (khớp props AI/kitbash hiện có — Docs/_specs/art-style.md):
texture thật từ tile/props đổi màu HLS + làm dịu; hình trụ/elip tô 5 bậc sáng trên-trái; bão hoà ×0.6;
thanh/cán ≥2 px; vết bẩn/gỉ; finish(rim=True) = alpha nhị phân + viền 1 px gần đen + viền tối trong.
"""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import draw_proposed_props as P  # noqa: E402
from draw_proposed_props import HAZARD, IRON, STEEL, cyl, put, ramp, rod, rust_streaks  # noqa: E402
from kitbash_city_props import OL as OL_, ENV, ball_shade, box3, canvas, finish, prop, recolor, shade, soften, tile  # noqa: E402

OUT = P.OUT
FONT = "/System/Library/Fonts/Supplemental/Arial.ttf"
GOLD = [(74, 56, 24), (110, 84, 32), (151, 118, 44), (191, 154, 60), (221, 188, 88)]
WOOD = ramp((150, 124, 96), 0.8)
ROPE = ramp((164, 142, 104), 0.6)
STONE = ramp((112, 124, 128), 0.5)
EMBER = [(70, 30, 22), (120, 48, 26), (176, 84, 40), (220, 140, 70)]


# ---------------------------------------------------------------- helpers
def tex(name, color, sat=0.6, soft=0.45):
    return soften(recolor(tile(name), color, (0.0, 1.0), sat), soft)


def wood(color=(108, 92, 76)):
    return soften(recolor(tile("wood_planks"), color, (0.0, 1.0), 1.2), 0.4)


def metal(color):
    return soften(recolor(prop("locker_closed").crop((36, 56, 62, 82)), color, (0.0, 1.0), 0.5), 0.45)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(im, x, y, c)


def post(im, x, y0, y1, R, w=2):
    cols = [R[3], R[1]] if w == 2 else [R[3], R[2], R[0]]
    for y in range(y0, y1 + 1):
        for j, c in enumerate(cols):
            put(im, x + j, y, c)


def ball(im, cx, cy, rx, ry, R, spec=None, y_max=None):
    ball_shade(im.load(), cx, cy, rx, ry, R, spec, y_max)


def polyfill(im, pts, color_at):
    m = Image.new("L", im.size)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    mp = m.load()
    for y in range(im.height):
        for x in range(im.width):
            if mp[x, y]:
                put(im, x, y, color_at(x, y))


def cylh(im, x0, x1, cy, r, R, end=None):
    """Trụ nằm ngang: sáng phía trên, đầu cắt bên phải là elip có vòng gỗ."""
    for x in range(int(x0), int(x1)):
        for y in range(int(cy - r), int(cy + r) + 1):
            v = (y + 0.5 - cy) / r
            if abs(v) <= 1:
                put(im, x, y, R[4 if v < -0.55 else 3 if v < -0.1 else 2 if v < 0.4 else 1 if v < 0.8 else 0])
    if end:
        rx = max(1.0, r * 0.45)
        for y in range(int(cy - r), int(cy + r) + 1):
            for x in range(int(x1 - rx), int(x1 + rx) + 1):
                d = ((x + 0.5 - x1) / rx) ** 2 + ((y + 0.5 - cy) / r) ** 2
                if d <= 1:
                    put(im, x, y, end[3 if int(math.sqrt(d) * 4) % 2 == 0 else 2] if d > 0.08 else end[1])


def weave(im, box, k=0.78):
    """Đan mây/tre: tối xen kẽ ô 3×2 trên vùng đã có màu."""
    px = im.load()
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < im.width and 0 <= y < im.height and px[x, y][3] and ((x // 3) + (y // 2)) % 2:
                px[x, y] = shade(px[x, y], k)


def grime(im, box, seed, n=12, color=(60, 56, 46)):
    rnd = random.Random(seed)
    px = im.load()
    for _ in range(n):
        x, y = rnd.randint(box[0], box[2]), rnd.randint(box[1], box[3])
        if 0 <= x < im.width and 0 <= y < im.height and px[x, y][3]:
            put(im, x, y, color, 0.45)


def cloth(im, x0, x1, y0, y1, color, seed):
    """Vải phơi vắt qua thanh: nếp gấp dọc, mép dưới gợn sóng, mép trên gập qua thanh."""
    R = ramp(color, 0.65)
    rnd = random.Random(seed)
    phase = rnd.random() * 6
    for x in range(x0, x1 + 1):
        bot = y1 + round(1.5 * math.sin(x * 0.7 + phase))
        for y in range(y0, bot + 1):
            f = (x - x0) % 6
            lvl = 3 if f < 2 else 2 if f < 4 else 1
            if x - x0 < 2:
                lvl += 1
            if y - y0 < 2:
                lvl = 4 if y == y0 else 1
            put(im, x, y, R[min(4, lvl)])


def wheel(im, cx, cy, r=2):
    ball(im, cx, cy, r, r, IRON)
    put(im, cx, cy, STEEL[3])


# ================================================================ LEVEL 01 · nhà tù (phòng giam, văn phòng)
def reception_counter():
    """Quầy tiếp nhận thấp — vật che giữa văn phòng (mặt gỗ, thân thép, sổ ký, chuông, điện thoại)."""
    im = canvas(96, 64)
    yf = box3(im, 8, 60, 80, 9, 22, metal((84, 98, 108)), top_tex=wood((120, 100, 80)), k_top=1.2, k_front=0.95)
    for sx in (28, 48, 68):
        for y in range(yf + 2, 56):
            put(im, sx, y, STEEL[0]); put(im, sx + 1, y, STEEL[3])
    for x in range(9, 87):
        put(im, x, 56, IRON[1]); put(im, x, 57, IRON[0])
    rect(im, 18, yf - 7, 30, yf - 3, (196, 186, 156))
    for yy, ln in ((yf - 6, 9), (yf - 4, 6)):
        for x in range(20, 20 + ln):
            put(im, x, yy, (120, 108, 88))
    rod(im, 31, yf - 8, 35, yf - 3, ramp((60, 70, 110)), 2)
    ball(im, 70, yf - 5, 3, 2, GOLD, spec=(240, 220, 150))
    box3(im, 46, yf - 2, 10, 3, 3, metal((50, 56, 64)))
    rod(im, 46, yf - 8, 55, yf - 8, IRON, 2)
    grime(im, (8, yf, 87, 58), 1)
    return finish(im, rim=True)


def guard_coat_rack():
    """Giá treo áo khoác + mũ lính canh (64×96)."""
    im = canvas(64, 96)
    N = ramp((50, 58, 90), 0.7)
    for fx in (21, 41):
        rod(im, 31, 86, fx, 92, IRON, 2)
    post(im, 30, 14, 88, IRON, 3)
    rod(im, 29, 22, 24, 19, IRON, 2)

    def coat(x, y):
        u = (x - 28) / 18
        c = N[3] if u < 0.25 else N[2] if u < 0.62 else N[1]
        if x == 37 and y > 30:
            c = N[0]
        if y < 27:
            c = N[4] if u < 0.5 else N[3]
        if y == 45:
            c = N[0]
        return c
    polyfill(im, [(31, 23), (43, 23), (47, 60), (27, 60)], coat)
    for by in (32, 38, 51):
        put(im, 39, by, GOLD[4]); put(im, 39, by + 1, GOLD[2])
    put(im, 33, 33, GOLD[3]); put(im, 34, 33, GOLD[2])   # phù hiệu ngực
    ball(im, 31, 11, 7, 3, N)
    for x in range(24, 39):
        put(im, x, 14, IRON[0])
    put(im, 31, 10, GOLD[4])
    return finish(im, rim=True)


def steel_chair():
    """Ghế thép văn phòng nhà tù (64×64)."""
    im = canvas(64, 64)
    m = metal((80, 94, 104))
    for x in range(21, 43):
        for y in range(18, 32):
            put(im, x, y, STEEL[4] if y == 18 else STEEL[0] if y == 31 else STEEL[3] if x < 26 else STEEL[2] if x < 38 else STEEL[1])
    for x in (23, 39):
        post(im, x, 31, 36, STEEL)
    yf = box3(im, 20, 46, 24, 7, 3, m, k_top=1.2)
    for x in (24, 38):
        post(im, x, yf, 54, [shade(c + (255,), 0.7)[:3] for c in STEEL])
    for x in (21, 41):
        post(im, x, 46, 58, STEEL)
    rust_streaks(im, (22, 42), 47, (2, 4), seed=3)
    return finish(im, rim=True)


# ================================================================ LEVEL 02 · nhà ăn, phòng giặt
def food_trolley():
    """Xe đẩy thức ăn inox 2 tầng: nồi canh, khay chồng, bánh mì."""
    im = canvas(64, 64)
    m = metal((96, 108, 114))
    box3(im, 11, 54, 42, 8, 3, m, k_top=1.15)
    for i in range(4):
        ball(im, 17 + i * 8, 46, 3, 2, ramp((160, 126, 84), 0.7))
    yf = box3(im, 11, 34, 42, 8, 3, m, k_top=1.15)
    for i in range(4):
        rect(im, 33, yf - 4 - i * 2, 50, yf - 4 - i * 2, (150, 160, 164) if i % 2 else (118, 128, 134))
    cyl(im, 22, 18, yf - 1, 16, 3, STEEL, bands=(5,), seed=4, tex_name="concrete")
    put(im, 13, 21, STEEL[1]); put(im, 30, 21, STEEL[1])
    for x in (11, 52):
        post(im, x, 26, 58, STEEL)
    wheel(im, 13, 60); wheel(im, 51, 60)
    return finish(im, rim=True)


def laundry_hamper():
    """Xe bao đựng đồ bẩn: bao bố trong khung sắt, đồ tràn miệng, tay áo cam rủ ra."""
    im = canvas(64, 64)
    for x in (15, 47):
        post(im, x, 26, 58, STEEL)
    yf = box3(im, 14, 56, 36, 6, 22, tex("corrugated_wall", (150, 142, 118), 0.5, 0.5), k_top=1.05)
    rect(im, 16, yf - 5, 47, yf - 1, (58, 56, 50))
    for fx in (22, 33, 41):
        for y in range(yf + 2, 54):
            put(im, fx, y, (96, 90, 74), 0.6)
    bundle = prop("laundry_bundle")
    bundle = bundle.crop(bundle.getbbox())
    im.alpha_composite(bundle, (32 - bundle.width // 2, yf - bundle.height + 1))
    rod(im, 40, yf - 1, 43, yf + 9, ramp((176, 100, 60), 0.7), 3)
    wheel(im, 16, 59); wheel(im, 46, 59)
    return finish(im, rim=True)


def drying_rack():
    """Giá phơi đồ: đồ tù cam, khăn trắng, ga xám vắt qua thanh gỗ (96×64)."""
    im = canvas(96, 64)
    for cx in (12, 84):
        rod(im, cx, 20, cx - 6, 58, WOOD); rod(im, cx, 20, cx + 6, 58, WOOD)
    cloth(im, 20, 38, 21, 46, (172, 96, 58), 1)
    for x in range(20, 39):
        put(im, x, 32, (120, 66, 44))   # đường may số tù
    cloth(im, 42, 56, 21, 42, (184, 186, 176), 2)
    for x in range(42, 57):
        put(im, x, 36, (110, 130, 150)); put(im, x, 37, (110, 130, 150))
    cloth(im, 60, 80, 21, 51, (118, 128, 134), 3)
    for x in range(8, 89):
        put(im, x, 19, WOOD[4]); put(im, x, 20, WOOD[2]); put(im, x, 21, WOOD[0])
    return finish(im, rim=True)


# ================================================================ LEVEL 03 · sân tù
def dumbbell_rack():
    im = canvas(64, 64)
    m = metal((70, 80, 88))
    yf = box3(im, 8, 58, 48, 6, 10, m)

    def db(cx, cy, s):
        rod(im, cx - 4, cy - 1, cx + 4, cy - 1, STEEL)
        ball(im, cx - 5, cy, 2, s, IRON); ball(im, cx + 5, cy, 2, s, IRON)
    for cx in (17, 31, 45):
        db(cx, yf - 3, 3)
    yf2 = box3(im, 10, 40, 44, 5, 3, m)
    for cx in (18, 31, 44):
        db(cx, yf2 - 3, 2)
    for x in (8, 54):
        post(im, x, yf2 - 5, 58, STEEL)
    rust_streaks(im, (12, 30, 50), yf + 1, seed=8)
    return finish(im, rim=True)


def basketball_hoop():
    """Cột bóng rổ sân tù: bảng trắng bạc màu, vành cam gỉ, lưới rách, đế bê tông (64×96)."""
    im = canvas(64, 96)
    box3(im, 34, 94, 24, 6, 8, tex("concrete", (110, 114, 112), 0.4, 0.4))
    post(im, 45, 22, 82, STEEL, 3)
    rust_streaks(im, (46,), 30, (4, 10), seed=2)
    rod(im, 46, 19, 37, 19, STEEL)
    board = [(120, 126, 124), (146, 152, 148), (170, 176, 172), (190, 196, 190)]
    for x in range(10, 39):
        for y in range(6, 27):
            edge = x in (10, 38) or y in (6, 26)
            put(im, x, y, STEEL[1] if edge else board[3 if x < 18 and y < 14 else 2 if x < 30 else 1])
    for x in range(19, 30):
        put(im, x, 13, (170, 96, 56)); put(im, x, 22, (170, 96, 56))
    for y in range(13, 23):
        put(im, 19, y, (170, 96, 56)); put(im, 29, y, (170, 96, 56))
    grime(im, (11, 7, 37, 25), 5, 18)
    for t in range(40):
        a = t / 40 * math.pi * 2
        put(im, 24 + 7 * math.cos(a), 29 + 2 * math.sin(a), (190, 104, 56) if math.sin(a) > 0 else (130, 70, 40))
    grey = [(130, 130, 126)] * 5
    for i in (-6, -3, 0, 3, 6):
        rod(im, 24 + i, 30, 24 + i * 0.6, 38, grey, 1)
    return finish(im, rim=True)


# ================================================================ LEVEL 04 · bìa rừng
def wheelbarrow():
    im = canvas(64, 64)
    G = ramp((84, 108, 80), 0.6)
    rod(im, 44, 36, 58, 44, WOOD); rod(im, 46, 32, 60, 37, WOOD)
    polyfill(im, [(14, 34), (47, 34), (42, 50), (20, 50)], lambda x, y: G[3 if x < 24 else 2 if x < 38 else 1] if y > 35 else G[0])
    polyfill(im, [(12, 28), (49, 28), (47, 34), (14, 34)], lambda x, y: G[4])
    polyfill(im, [(15, 29), (46, 29), (45, 33), (16, 33)], lambda x, y: (88, 72, 56) if (x * 7 + y * 3) % 11 else (120, 100, 76))
    cylh(im, 18, 34, 27, 2.5, ramp((104, 90, 76), 0.6), end=WOOD)
    cylh(im, 26, 42, 25, 2.5, ramp((104, 90, 76), 0.6), end=WOOD)
    rod(im, 17, 44, 13, 51, IRON)
    ball(im, 13, 53, 4, 6, IRON); put(im, 13, 53, STEEL[4])
    rod(im, 40, 50, 42, 58, IRON)
    rust_streaks(im, (22, 34), 35, (2, 5), seed=4)
    return finish(im, rim=True)


def cooking_tripod():
    """Kiềng ba chân nấu ăn ở trại: nồi gang treo xích trên vòng đá, than hồng."""
    im = canvas(64, 64)
    ring = [(32 + 12 * math.cos(i / 10 * math.pi * 2), 54 + 4 * math.sin(i / 10 * math.pi * 2)) for i in range(10)]
    for x, y in ring:
        if y < 54:
            ball(im, x, y, 3, 2, STONE)
    rnd = random.Random(3)
    for y in range(52, 57):
        for x in range(24, 41):
            if ((x - 32) / 8) ** 2 + ((y - 54) / 2.5) ** 2 <= 1:
                put(im, x, y, EMBER[rnd.randint(0, 3)])
    rod(im, 32, 10, 30, 47, [shade(c + (255,), 0.7)[:3] for c in WOOD])
    cyl(im, 32, 38, 50, 12, 2, IRON, seed=7, tex_name="concrete")
    for y in range(12, 37):
        put(im, 32, y, IRON[2] if y % 2 else IRON[4])
    rod(im, 32, 10, 16, 58, WOOD); rod(im, 32, 10, 48, 58, WOOD)
    for dx, dy in ((-1, 0), (0, 1), (1, 0), (0, -1), (1, 1)):
        put(im, 32 + dx, 11 + dy, ROPE[3])
    for x, y in ring:
        if y >= 54:
            ball(im, x, y, 3, 2, STONE)
    return finish(im, rim=True)


def sawhorse():
    im = canvas(64, 64)
    for cx in (14, 50):
        rod(im, cx, 36, cx - 5, 58, WOOD); rod(im, cx, 36, cx + 5, 58, WOOD)
    box3(im, 8, 40, 48, 4, 4, wood())
    cylh(im, 4, 44, 28, 5, ramp((96, 84, 74), 0.6), end=WOOD)
    polyfill(im, [(40, 22), (57, 16), (57, 20), (42, 26)], lambda x, y: STEEL[4] if y < 20 else STEEL[3])
    for k in range(0, 16, 2):
        put(im, 42 + k, 25 - k * 0.37, STEEL[0])
    rect(im, 57, 14, 61, 21, WOOD[2]); put(im, 57, 14, WOOD[4])
    rnd = random.Random(2)
    for _ in range(10):
        put(im, rnd.randint(18, 40), rnd.randint(55, 60), (186, 160, 120))
    return finish(im, rim=True)


# ================================================================ LEVEL 05 · đầm lầy
def fish_trap():
    """Lờ bắt cá đan tre nằm trên bùn, buộc dây vào cọc."""
    im = canvas(64, 64)
    for x in range(8, 52):
        for y in range(56, 61):
            if ((x - 30) / 22) ** 2 + ((y - 58) / 2.5) ** 2 <= 1:
                put(im, x, y, (40, 58, 56))
    post(im, 5, 42, 58, WOOD)
    rod(im, 7, 45, 12, 47, ROPE)
    cylh(im, 12, 46, 47, 9, ROPE)
    weave(im, (12, 38, 46, 56))
    for hx in (20, 29, 38):
        for y in range(39, 57):
            if abs(y - 47) <= 8:
                put(im, hx, y, ROPE[4]); put(im, hx + 1, y, ROPE[0])
    for y in range(38, 57):
        for x in range(42, 51):
            d = ((x - 46) / 4) ** 2 + ((y - 47) / 8.5) ** 2
            if d <= 1:
                put(im, x, y, ROPE[3] if d > 0.6 else (30, 26, 22) if d > 0.15 else (50, 44, 34))
    return finish(im, rim=True)


def mooring_post():
    im = canvas(64, 64)
    for t in range(60):
        a = t / 60 * math.pi * 2
        put(im, 30 + 13 * math.cos(a), 58 + 3 * math.sin(a), (70, 104, 106) if math.sin(a) > 0 else (44, 70, 74))
    ell = cyl(im, 30, 18, 58, 14, 3, ramp((104, 90, 76), 0.7), seed=5, tex_name="wood_planks")
    for k in range(4):
        y0 = 30 + k * 3
        for x in range(23, 38):
            e = ell(x)
            if e >= 0:
                put(im, x, y0 + round(e), ROPE[3 if x < 30 else 2]); put(im, x, y0 + 1 + round(e), ROPE[0])
    rod(im, 37, 37, 50, 50, ROPE); rod(im, 50, 50, 58, 58, ROPE)
    for x, y in ((24, 55), (25, 56), (26, 55), (35, 56), (36, 55)):
        put(im, x, y, (70, 100, 72))
    return finish(im, rim=True)


# ================================================================ LEVEL 06 · trạm kiểm lâm
def jerry_cans():
    im = canvas(64, 64)

    def can(x0, yb, color):
        yf = box3(im, x0, yb, 14, 4, 18, metal(color), k_top=1.2)
        R = ramp(color, 0.6)
        rod(im, x0 + 2, yf + 3, x0 + 11, yf + 15, [R[0]] * 5, 1)
        rod(im, x0 + 11, yf + 3, x0 + 2, yf + 15, [R[0]] * 5, 1)
        rod(im, x0 + 3, yf - 7, x0 + 10, yf - 7, IRON)
        for hx in (x0 + 3, x0 + 10):
            put(im, hx, yf - 5, IRON[1]); put(im, hx, yf - 6, IRON[2])
        rust_streaks(im, (x0 + 2, x0 + 12), yf + 1, (2, 5), seed=x0)
        return yf
    can(24, 56, (96, 108, 76))
    can(8, 60, (96, 108, 76))
    yf = can(41, 60, (132, 66, 56))
    ball(im, 44, yf - 6, 2, 2, IRON)
    return finish(im, rim=True)


def picnic_table():
    im = canvas(96, 64)
    w = wood((120, 100, 80))
    box3(im, 10, 22, 76, 3, 2, w)
    yf = box3(im, 14, 40, 68, 14, 3, w, k_top=1.15)
    for x in (31, 48, 65):
        for y in range(yf - 14, yf):
            put(im, x, y, WOOD[0])
    for x in (18, 76):
        post(im, x, yf, 49, WOOD)
    box3(im, 10, 56, 76, 4, 3, w)
    for x in (14, 81):
        post(im, x, 56, 60, WOOD)
    grime(im, (14, yf - 13, 81, yf), 6, 20, (70, 90, 60))
    return finish(im, rim=True)


# ================================================================ LEVEL 07 · xóm trọ
def plastic_stools():
    im = canvas(64, 64)

    def stool(cx, yb, color, n):
        R = ramp(color, 0.65)
        top = yb - 12
        for lx, dx in ((cx - 5, 1), (cx + 4, -1)):
            rod(im, lx, top + 4, lx + dx, yb - 2, [shade(c + (255,), 0.7)[:3] for c in R])
        for lx, dx in ((cx - 8, -1), (cx + 7, 1)):
            rod(im, lx, top + 4, lx + dx, yb, R)
        for i in range(n):
            cyl(im, cx, top - i * 3, top - i * 3 + 4, 18, 3, R, seed=i + cx, tex_name="concrete")
    stool(24, 60, (150, 70, 62), 4)
    stool(47, 60, (70, 96, 130), 1)
    return finish(im, rim=True)


def clay_stove():
    """Bếp lò đất nung đốt than + ấm nước (bếp vỉa hè xóm trọ)."""
    im = canvas(64, 64)
    T = ramp((150, 92, 66), 0.6)
    cyl(im, 30, 34, 58, 22, 4, T, seed=3, tex_name="concrete")
    rnd = random.Random(5)
    for y in range(32, 37):
        for x in range(22, 39):
            if ((x - 30) / 8) ** 2 + ((y - 34) / 2) ** 2 <= 1:
                put(im, x, y, EMBER[rnd.randint(1, 3)])
    for y in range(44, 55):
        for x in range(25, 36):
            if y > 47 or ((x - 30) / 5) ** 2 + ((y - 48) / 4) ** 2 <= 1:
                put(im, x, y, EMBER[rnd.randint(2, 3)] if y > 51 else (30, 20, 18))
    rod(im, 22, 40, 24, 50, [T[0]] * 5, 1)
    cyl(im, 30, 22, 32, 12, 2, IRON, seed=9, tex_name="concrete")
    rod(im, 35, 27, 41, 23, IRON)
    for t in range(16):
        a = t / 15 * math.pi
        put(im, 30 + 5 * math.cos(a), 20 - 3 * math.sin(a), IRON[3])
    return finish(im, rim=True)


def water_jars():
    """Hai lu sành đựng nước, nắp gỗ, gáo dừa (sân sau nhà trọ)."""
    im = canvas(64, 64)
    glaze = ramp((110, 76, 52), 0.7)
    for cx, cy, rx, ry in ((22, 44, 12, 14), (46, 49, 9, 10)):
        ball(im, cx, cy, rx, ry, glaze, spec=(200, 170, 130))
        cyl(im, cx, cy - ry + 1, cy - ry + 4, rx + 1, 2, glaze, seed=cx, tex_name="concrete")
        ball(im, cx, cy - ry, rx // 2 + 1, 2, WOOD)
    rod(im, 47, 38, 56, 34, WOOD)
    ball(im, 45, 39, 3, 2, ramp((120, 96, 70), 0.6))
    return finish(im, rim=True)


# ================================================================ LEVEL 08 · cống ngầm
def sandbag_pile():
    im = canvas(64, 64)
    S = ramp((140, 128, 100), 0.55)

    def bag(cx, cy, w=17, h=9):
        for y in range(int(cy - h / 2), int(cy + h / 2) + 1):
            for x in range(int(cx - w / 2), int(cx + w / 2) + 1):
                nx, ny = (x - cx) / (w / 2), (y - cy) / (h / 2)
                if nx ** 4 + ny ** 4 <= 1:
                    lit = -0.4 * nx - 0.7 * ny + 0.45
                    c = S[max(0, min(4, int(lit * 3 + 2)))]
                    if abs(nx) > 0.85 or abs(x - cx) < 1:
                        c = shade(c + (255,), 0.75)[:3]
                    put(im, x, y, c)
    for cx in (14, 31, 48):
        bag(cx, 55)
    for cx in (22, 40):
        bag(cx, 47)
    bag(31, 39)
    grime(im, (6, 34, 57, 60), 8, 20, (56, 62, 50))
    return finish(im, rim=True)


def hazard_barrier():
    im = canvas(64, 64)
    for cx in (12, 52):
        rod(im, cx, 24, cx - 5, 58, STEEL); rod(im, cx, 24, cx + 5, 58, STEEL)
    Y = ramp(HAZARD)
    for y0, y1 in ((24, 34), (40, 44)):
        for x in range(8, 57):
            for y in range(y0, y1 + 1):
                c = Y[3] if ((x + y) // 5) % 2 else (40, 40, 44)
                if y == y0:
                    c = shade(c + (255,), 1.25)[:3]
                if y == y1:
                    c = shade(c + (255,), 0.6)[:3]
                put(im, x, y, c)
    grime(im, (8, 24, 56, 44), 4, 26)
    amber = [(94, 64, 24), (150, 104, 36), (200, 150, 60), (236, 196, 110), (250, 228, 170)]
    ball(im, 12, 20, 3, 3, amber, spec=(255, 244, 210))
    return finish(im, rim=True)


def cable_drum():
    """Rulô cáp điện gỗ nằm nghiêng, cáp đen quấn lõi, đầu cáp kéo ra sàn."""
    im = canvas(64, 64)
    W = ramp((140, 116, 88), 0.7)
    ball(im, 16, 40, 4, 15, W)
    cylh(im, 16, 44, 40, 10, IRON)
    for x in range(17, 44, 2):
        for y in range(31, 50):
            put(im, x, y, IRON[0], 0.5)
    ball(im, 44, 40, 5, 15, W)
    for y in range(27, 54, 6):
        for x in range(40, 49):
            put(im, x, y, W[0], 0.5)
    ball(im, 44, 40, 2, 4, [(20, 18, 16)] * 5)
    for bx, by in ((44, 30), (44, 50), (41, 40), (47, 40)):
        put(im, bx, by, STEEL[4])
    rod(im, 30, 50, 8, 58, IRON)
    return finish(im, rim=True)


# ================================================================ LEVEL 09 · chợ đêm
def street_food_cart():
    """Xe đồ ăn chợ đêm (96×96), ghép từ market_stall_00: mái bạt sọc răng cưa, đèn lồng đỏ, thân gỗ có ngăn kéo;
    trên quầy: tủ kính bánh bao + chảo xào (khói 1px bị viền thành nét đen nên bỏ); bánh xe gỗ căm, càng kéo bên phải."""
    st = Image.open(ENV / "City/Props/market_stall_00.png").convert("RGBA")
    im = canvas(96, 96)
    # mái bạt: nửa trái mái sạp + đầu mái phải (giữ nguyên sọc, răng cưa), đổi sang tông cam-kem cho khác sạp
    awn = Image.new("RGBA", (64, 19))   # giữ màu gốc đỏ-kem
    awn.alpha_composite(st.crop((3, 9, 55, 28)), (0, 0))
    awn.alpha_composite(st.crop((81, 9, 93, 28)), (52, 0))
    for cx in (12, 70):   # cột gỗ chống mái
        post(im, cx, 26, 62, WOOD)
    im.alpha_composite(awn, (10, 8))
    lan = st.crop((14, 27, 24, 40))   # đèn lồng đỏ của sạp
    lan = lan.crop(lan.getbbox())
    for lx in (14, 66):
        im.alpha_composite(lan, (lx - lan.width // 2, 28))
    # thân quầy: mặt gỗ + ngăn kéo trái + đầu tủ phải của sạp
    body = Image.new("RGBA", (60, 34))
    body.alpha_composite(st.crop((8, 55, 48, 89)), (0, 0))
    body.alpha_composite(st.crop((68, 55, 88, 89)), (40, 0))
    im.alpha_composite(body, (11, 54))
    # tủ kính bánh bao
    for x in range(16, 37):
        for y in range(42, 57):
            edge = x in (16, 36) or y in (42, 56)
            put(im, x, y, WOOD[1] if edge else (150, 176, 180) if (x + 2 * y) % 11 else (196, 214, 214))
    for bx in (21, 26, 31):
        ball(im, bx, 53, 2, 2, ramp((214, 196, 160), 0.5), spec=(240, 232, 214))
    # bếp + chảo xào, khói
    box3(im, 46, 58, 16, 3, 3, metal((60, 64, 70)))
    ball(im, 54, 53, 8, 4, IRON)
    rnd = random.Random(4)
    for y in (50, 51):
        for x in range(48 + (y == 50), 61 - (y == 50)):
            put(im, x, y, [(176, 120, 60), (120, 150, 80), (196, 160, 90), (150, 70, 50)][rnd.randint(0, 3)])
    rod(im, 63, 53, 70, 50, WOOD)
    # càng kéo + bánh xe gỗ căm
    rod(im, 71, 80, 90, 74, WOOD); rod(im, 71, 84, 90, 78, WOOD)
    for cx, r in ((24, 7), (60, 7)):
        for t in range(80):
            a = t / 80 * math.pi * 2
            for rr in (r, r - 1):
                put(im, cx + rr * math.cos(a), 88 + rr * math.sin(a), WOOD[3] if math.sin(a) < 0 else WOOD[1])
        for k in range(4):
            a = k * math.pi / 4
            rod(im, cx - (r - 1) * math.cos(a), 88 - (r - 1) * math.sin(a), cx + (r - 1) * math.cos(a), 88 + (r - 1) * math.sin(a), WOOD, 1)
        ball(im, cx, 88, 2, 2, IRON)
    return finish(im, rim=True)


def ice_cooler():
    """Thùng đá xốp của sạp nước: thân nhựa trắng xỉn, nắp xanh đóng, quai thép, lon nước + khăn trên nắp, vũng nước tan."""
    im = canvas(64, 64)
    for x in range(10, 54):   # vũng nước tan dưới chân
        for y in range(57, 62):
            if ((x - 32) / 22) ** 2 + ((y - 59) / 2.5) ** 2 <= 1:
                put(im, x, y, (58, 74, 84))
    body = tex("concrete", (206, 210, 200), 0.2, 0.6)
    yf = box3(im, 12, 58, 40, 9, 18, body, top_tex=tex("concrete", (84, 120, 136), 0.6, 0.5), k_top=1.15)
    for x in range(12, 52):   # gờ nắp
        put(im, x, yf, (60, 92, 108)); put(im, x, yf + 1, (46, 72, 86))
    for hx in (9, 53):   # quai hai bên
        rod(im, hx, yf + 6, hx, yf + 11, STEEL, 2)
    grime(im, (12, yf + 2, 51, 57), 9, 30, (90, 92, 84))
    for x in range(16, 48):   # vệt nước chảy
        if x % 7 == 2:
            for y in range(yf + 3, yf + 3 + (x % 5) + 4):
                put(im, x, y, (130, 150, 156), 0.5)
    # trên nắp: 2 lon + khăn
    for cx, col in ((22, (150, 64, 54)), (28, (70, 110, 80))):
        cyl(im, cx, yf - 8, yf - 2, 5, 1, ramp(col, 0.6), seed=cx, tex_name="concrete")
    cloth(im, 34, 45, yf - 5, yf - 2, (170, 168, 150), 6)
    return finish(im, rim=True)


def produce_baskets():
    im = canvas(64, 64)

    def basket(cx, yb, w, h, fruit):
        cyl(im, cx, yb - h, yb, w, 3, ROPE, bands=(h // 2,), seed=cx, lid=False)
        weave(im, (cx - w // 2, yb - h, cx + w // 2, yb))
        F = ramp(fruit, 0.7)
        for row in range(3):
            for k in range(-w // 2 + 3, w // 2 - 2, 4):
                ball(im, cx + k + (row % 2) * 2, yb - h - 2 + row * 1.5, 2, 2, F)
    basket(22, 60, 22, 12, (190, 120, 60))
    basket(45, 58, 18, 10, (110, 140, 80))
    ball(im, 34, 59, 2, 2, ramp((190, 120, 60), 0.7))
    return finish(im, rim=True)


# ================================================================ LEVEL 10 · cảng
def rope_coil():
    """Cuộn dây chão lớn trên cầu tàu: vòng xoắn đồng tâm, đầu dây kéo ra."""
    im = canvas(64, 64)
    cx, cy = 30, 48
    for side in (1, 0):   # thân cuộn (tối) rồi mặt trên
        for y in range(30, 62):
            for x in range(8, 54):
                dy = (y - cy - 3 * side) / 0.42
                d = math.hypot(x - cx, dy)
                if 4 <= d <= 21:
                    ring, t = int(d // 3), (d % 3) / 3
                    a = math.atan2(dy, x - cx)
                    lvl = 4 if 0.3 < t < 0.6 else 2 if 0.18 < t < 0.85 else -3   # khe tối giữa các vòng dây
                    lvl += 1 if (a * 6 + ring) % 2 < 1 else 0
                    lvl += 1 if (-(x - cx) - (y - cy)) > 6 else -1 if (x - cx) + (y - cy) > 8 else 0
                    if side:
                        lvl = max(0, lvl - 2)
                    put(im, x, y, ROPE[max(0, min(4, lvl))])
    rod(im, 48, 50, 60, 58, ROPE, 3)
    return finish(im, rim=True)


def pallet_jack():
    im = canvas(64, 64)
    m = metal((60, 66, 72))
    box3(im, 22, 50, 38, 3, 3, m)
    box3(im, 20, 57, 38, 3, 3, m)
    box3(im, 10, 58, 13, 5, 12, metal((132, 62, 52)), k_top=1.2)
    rod(im, 16, 42, 10, 18, IRON)
    rod(im, 4, 18, 15, 18, IRON)
    rect(im, 4, 15, 7, 21, (132, 62, 52))
    wheel(im, 13, 59); wheel(im, 56, 59, 1)
    rust_streaks(im, (12, 20), 47, (2, 5), seed=10)
    return finish(im, rim=True)


def gas_cylinders():
    """Lồng bình khí gas 3 bình (an toàn cầu cảng) (64×96)."""
    im = canvas(64, 96)
    for x in (8, 54):
        post(im, x, 34, 92, STEEL)
    for x in range(8, 57):
        put(im, x, 34, STEEL[4]); put(im, x, 35, STEEL[1])
    for cx, col in ((18, (90, 110, 120)), (32, (96, 118, 96)), (46, (140, 72, 60))):
        R = ramp(col, 0.6)
        cyl(im, cx, 44, 90, 12, 3, R, bands=(6,), seed=cx, lid=False)
        ball(im, cx, 44, 6, 4, R, y_max=44)
        rect(im, cx - 1, 37, cx + 1, 40, IRON[1])
        put(im, cx, 36, IRON[4]); put(im, cx - 2, 38, IRON[3])
    for y in (58, 76):
        for x in range(8, 56):
            put(im, x, y, STEEL[3]); put(im, x, y + 1, STEEL[0])
    for x in range(10, 55, 2):
        put(im, x, 50 + (x % 4 == 0), IRON[3])
    for x in range(8, 57):
        put(im, x, 91, STEEL[2]); put(im, x, 92, STEEL[0])
    return finish(im, rim=True)


# ---------------------------------------------------------------- bước "phong hoá" (khớp props AI/kitbash)
# Đo bằng audit_forest_style.measure(): props gốc ~700 màu, bộ đã duyệt ~360, bộ vẽ tay mảng phẳng chỉ ~67 màu,
# ánh sáng chéo 15 (gốc 23), vài cái sáng quá (104–112, gốc 74). Bước này phủ grain từ tile thật đúng chất liệu,
# tăng sáng trên-trái → tối dưới-phải, kéo độ sáng về 62–76. Viền OL và lớp rim tối bên trong giữ nguyên.
MATERIAL = {
    "reception_counter": "concrete", "guard_coat_rack": "asphalt", "steel_chair": "concrete",
    "food_trolley": "concrete", "laundry_hamper": "asphalt", "drying_rack": "asphalt",
    "dumbbell_rack": "concrete_cracked", "basketball_hoop": "concrete_cracked",
    "wheelbarrow": "roof_tin_rust", "cooking_tripod": "dirt_alley", "sawhorse": "wood_planks",
    "fish_trap": "wood_planks", "mooring_post": "wood_planks", "jerry_cans": "roof_tin_rust", "picnic_table": "wood_planks",
    "plastic_stools": "asphalt", "clay_stove": "dirt_alley", "water_jars": "dirt_alley",
    "sandbag_pile": "dirt_alley", "hazard_barrier": "concrete_cracked", "cable_drum": "wood_planks",
    "ice_cooler": "concrete_oil_stain", "produce_baskets": "wood_planks",
    "rope_coil": "asphalt", "pallet_jack": "roof_tin_rust", "gas_cylinders": "concrete_cracked",
}


def _lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def weather(im, mat, seed=0):
    px = im.load()
    w, h = im.size
    T = tile(mat).convert("L")
    tp = T.load()
    vals = [tp[x, y] for y in range(T.height) for x in range(T.width)]
    mu = sum(vals) / len(vals)
    sd = max(1.0, (sum((v - mu) ** 2 for v in vals) / len(vals)) ** 0.5)
    inner = [(x, y) for y in range(h) for x in range(w)
             if px[x, y][3] and px[x, y] != OL_ and all(0 <= x + dx < w and 0 <= y + dy < h and px[x + dx, y + dy][3]
                                                        and px[x + dx, y + dy] != OL_ for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    if not inner:
        return im
    ncol = len({px[x, y][:3] for x, y in inner})
    k = 0.26 if ncol < 120 else 0.16 if ncol < 400 else 0.08   # mảng càng phẳng càng cần grain
    x0, y0, x1, y1 = im.getbbox()
    bw, bh = max(1, x1 - x0), max(1, y1 - y0)
    ox, oy = seed * 7 % T.width, seed * 13 % T.height
    mean_l = sum(_lum(px[x, y]) for x, y in inner) / len(inner)
    norm = 82 / mean_l if mean_l > 88 else 72 / mean_l if mean_l < 70 else 1.0   # phần trong; tính cả viền sẽ ra ~62–76
    for x, y in inner:
        t = (tp[(x + ox) % T.width, (y + oy) % T.height] - mu) / sd
        g = 1 + k * max(-1.6, min(1.6, t)) / 1.6
        d = ((x - x0) / bw + (y - y0) / bh) / 2          # 0 = trên-trái, 1 = dưới-phải
        f = g * (1 + 0.24 * (0.5 - d) * 2) * norm
        c = px[x, y]
        px[x, y] = tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (255,)
    return im


# ---------------------------------------------------------------- danh sách theo level (đã có + mới)
LEVELS = {
    "Level01_Prison": [("mop_bucket", P.mop_bucket, "xô lau có bánh"), ("reception_counter", reception_counter, "quầy tiếp nhận (vật che)"),
                       ("guard_coat_rack", guard_coat_rack, "giá áo + mũ lính"), ("steel_chair", steel_chair, "ghế thép văn phòng")],
    "Level02_DiningLaundry": [("food_trolley", food_trolley, "xe đẩy thức ăn"), ("laundry_hamper", laundry_hamper, "xe bao đồ bẩn"),
                              ("drying_rack", drying_rack, "giá phơi đồ")],
    "Level03_PrisonYard": [("weight_bench", P.weight_bench, "ghế tập tạ"), ("dumbbell_rack", dumbbell_rack, "giá tạ tay"),
                           ("basketball_hoop", basketball_hoop, "cột bóng rổ")],
    "Level04_ForestEdge": [("chopping_block", P.chopping_block, "thớt bổ củi"), ("wheelbarrow", wheelbarrow, "xe rùa chở củi"),
                           ("cooking_tripod", cooking_tripod, "kiềng nấu ăn"), ("sawhorse", sawhorse, "giá cưa gỗ")],
    "Level05_Swamp": [("hand_pump", P.hand_pump, "bơm tay"), ("fish_trap", fish_trap, "lờ bắt cá"), ("mooring_post", mooring_post, "cọc buộc thuyền")],
    "Level06_RangerStation": [("jerry_cans", jerry_cans, "can xăng"), ("picnic_table", picnic_table, "bàn ăn ngoài trời")],
    "Level07_ShantyTown": [("rain_barrel", P.rain_barrel, "thùng hứng mưa"), ("plastic_stools", plastic_stools, "ghế nhựa"),
                           ("clay_stove", clay_stove, "bếp lò than"), ("water_jars", water_jars, "lu nước")],
    "Level08_Sewer": [("work_lamp", P.work_lamp, "đèn công trường"), ("sandbag_pile", sandbag_pile, "bao cát"),
                      ("hazard_barrier", hazard_barrier, "rào chắn sọc"), ("cable_drum", cable_drum, "rulô cáp")],
    "Level09_NightMarket": [("vending_machine", P.vending_machine, "máy bán nước"), ("street_food_cart", street_food_cart, "xe đồ ăn"),
                            ("ice_cooler", ice_cooler, "thùng đá"), ("produce_baskets", produce_baskets, "rổ trái cây")],
    "Level10_Harbor": [("fish_crates", P.fish_crates, "thùng cá"), ("rope_coil", rope_coil, "cuộn dây chão"),
                       ("pallet_jack", pallet_jack, "xe nâng tay"), ("gas_cylinders", gas_cylinders, "lồng bình gas")],
}


def sheet(rows, title, k=3):
    pad, cw = 20, 96 * k + 20
    ch = 96 * k + 64
    img = Image.new("RGB", (pad + len(rows) * cw, ch + 70), (24, 32, 40))
    d = ImageDraw.Draw(img)
    d.text((pad, 14), title, font=ImageFont.truetype(FONT, 26), fill=(225, 232, 236))
    f, fs = ImageFont.truetype(FONT, 20), ImageFont.truetype(FONT, 15)
    for i, (name, desc, im) in enumerate(rows):
        x0, floor = pad + i * cw, 60 + 96 * k
        d.rectangle([x0, 60, x0 + cw - 20, floor + 6], fill=(36, 46, 56))
        big = im.resize((im.width * k, im.height * k), Image.NEAREST)
        img.paste(big, (x0 + (cw - 20 - big.width) // 2, floor - big.height), big)
        d.text((x0 + 4, floor + 12), name.replace("_", " "), font=f, fill=(230, 200, 120))
        d.text((x0 + 4, floor + 38), f"{desc} · {im.width}×{im.height}", font=fs, fill=(170, 184, 190))
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    sheets = []
    for level, items in LEVELS.items():
        rows = []
        for name, fn, desc in items:
            im = fn()
            if name in MATERIAL:
                im = weather(im, MATERIAL[name], seed=len(name))
            im.save(OUT / f"{name}.png")
            rows.append((name, desc, im))
        s = sheet(rows, level.replace("_", " · ", 1))
        s.save(OUT.parent / f"props_{level.split('_')[0]}.png")
        sheets.append(s)
    W = max(s.width for s in sheets)
    allimg = Image.new("RGB", (W, sum(s.height for s in sheets)), (24, 32, 40))
    y = 0
    for s in sheets:
        allimg.paste(s, (0, y)); y += s.height
    allimg.save(OUT.parent / "props_by_level.png")
    print("ok", sum(len(v) for v in LEVELS.values()), "props")


if __name__ == "__main__":
    main()
