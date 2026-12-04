"""10 mẫu nhà tham khảo phong cách Eastward / Quake City (Docs/_specs/eastward-houses.md, Đợt 3).

Xuất vào Art/Environment/City/Props + đăng ký props.json (Docs/_specs/level09-houses.md); preview ở Docs/_specs/art-style/.
Tái dùng toàn bộ module của draw_slum_houses.py (texture từ tile AI, sáng trên-trái, viền 2 lớp, khoá ~40 màu).
Đợt 3: giữ style đợt 1, thêm chi tiết theo cụm (tường, cửa sổ, chân nhà, mái, đồ treo).

python3 Tools/draw_eastward_houses.py
"""
import random
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import draw_slum_houses as S
from draw_slum_houses import (BRICK, BRICKW, CLAY, CONC, CONCW, CORR, LIT, OUT, PLANK, TIN_RUST, TIN_TEAL, WOOD, WOOD_V,
                              House, ac_unit, awning, dish, display_window, drips, floors_up, form_light, glass_door, glow,
                              lantern, lit, moss_base, mul, pipe, plank_door, plant, poster, rail, roof_clay, roof_flat,
                              roof_gable, roof_mono, shuttered_window, sign_board, stall_opening, tank, tires, trash_bag,
                              wall_lamp, wall_wear, window)

PREVIEW = Path("Docs/_specs/art-style/eastward_houses_preview.png")
METAL = (126, 132, 138)


def tex(t, color, dx=0, contrast=0.5):
    """Texture tile AI nhuộm màu; tương phản 0.5 (đợt 3: 0.8) để mảng value lớn của từng mặt nổi lên."""
    return lambda x, y: t.tinted(x + dx, y, color, contrast)


def flat(t):
    """Như t.at nhưng giảm tương phản về màu trung bình của tile."""
    n = t.w * t.h
    avg = tuple(sum(t.px[x, y][c] for x in range(t.w) for y in range(t.h)) / n for c in range(3))
    return tex(t, avg)


PLANK, BRICKW, CONCW = flat(WOOD), flat(BRICK), flat(S.STAIN)


def save(hs, name):
    return hs.save(name)


# ------------------------------------------------------------------ chi tiết đợt 1
def noren(hs, x0, x1, y, color, n=3):
    """Rèm vải chia ô treo trước cửa quán: dải nẹp sáng trên, ô vải xẻ khe, ký hiệu tròn nhạt ở giữa ô."""
    w = (x1 - x0) // n
    for i in range(n):
        a, b = x0 + i * w, x0 + (i + 1) * w - 2
        hs.part(hs.rect(a, y, b, y + 20), lambda X, Y: color, lambda X, Y: 1.15 if Y < y + 3 else 1.0 - 0.25 * (Y - y) / 20)
        cx = (a + b) // 2
        for X in range(cx - 2, cx + 3):
            for Y in range(y + 8, y + 13):
                if (X - cx) ** 2 + (Y - y - 10) ** 2 <= 5:
                    hs.put(X, Y, mul(color, 2.2))
    for X in range(x0 - 2, x1 + 2):
        hs.put(X, y - 1, OUT); hs.put(X, y, mul(WOOD.at(X, 1), 1.2))


def laundry(hs, x0, x1, y, seed):
    """Dây phơi võng giữa hai điểm + quần áo màu xỉn."""
    r = random.Random(seed)
    for X in range(x0, x1 + 1):
        hs.put(X, y + int(3 * (1 - ((X - x0) / max(1, x1 - x0) * 2 - 1) ** 2)), OUT)
    X = x0 + 3
    while X < x1 - 8:
        w, hh = r.randint(5, 9), r.randint(8, 14)
        sag = int(3 * (1 - ((X - x0) / max(1, x1 - x0) * 2 - 1) ** 2))
        c = r.choice(((176, 168, 150), (120, 140, 160), (160, 90, 80), (110, 120, 90), (190, 170, 110)))
        hs.part(hs.rect(X, y + sag + 1, X + w, y + sag + hh), lambda XX, YY, c=c: c, lambda XX, YY: 1.05)
        X += w + r.randint(2, 4)


def vending(hs, x, yb, color=(150, 56, 48)):
    """Máy bán nước: thân màu, ô trưng sáng đèn có hàng chai, khe lấy hàng tối."""
    glow(hs, x + 10, yb - 24, 16, (220, 240, 255), 0.35)
    hs.part(hs.rect(x, yb - 38, x + 20, yb), lambda X, Y: color, lambda X, Y: 1.15 if X < x + 4 else 0.95)
    for Y in range(yb - 34, yb - 16):
        for X in range(x + 3, x + 17):
            hs.put(X, Y, (210, 228, 230) if (Y - yb) % 6 else (120, 130, 140))
    for row in range(3):
        for X in range(x + 4, x + 16, 3):
            hs.put(X, yb - 32 + row * 6, ((70, 110, 170), (200, 80, 60), (90, 150, 90))[(X + row) % 3])
            hs.put(X, yb - 31 + row * 6, (60, 60, 70))
    hs.part(hs.rect(x + 4, yb - 10, x + 16, yb - 6), lambda X, Y: (24, 28, 34), rim=False)


def neon(hs, x0, y0, x1, y1, color, seed):
    """Biển neon: ống sáng 1 px viền khung + nét 'chữ' gấp khúc, quầng sáng màu lên tường."""
    glow(hs, (x0 + x1) // 2, (y0 + y1) // 2, max(x1 - x0, y1 - y0) // 2 + 8, color, 0.4)
    hs.part(hs.rect(x0, y0, x1, y1), lambda X, Y: (30, 26, 36), rim=False)
    hot = tuple(min(255, c + 90) for c in color)
    for X in range(x0 + 2, x1 - 1):
        hs.put(X, y0 + 2, hot); hs.put(X, y1 - 2, hot)
    for Y in range(y0 + 2, y1 - 1):
        hs.put(x0 + 2, Y, hot); hs.put(x1 - 2, Y, hot)
    r = random.Random(seed)
    X = x0 + 5
    while X < x1 - 7:
        a, b = r.randint(y0 + 5, y1 - 7), r.randint(y0 + 5, y1 - 7)
        for Y in range(min(a, b), max(a, b) + 3):
            hs.put(X, Y, hot)
        for XX in range(X, X + 4):
            hs.put(XX, b + 2, hot)
        X += 6


def marquee(hs, x0, y0, x1, y1, seed):
    """Biển rạp phim: bảng sáng kem, viền bóng đèn bật/tắt xen kẽ, hàng 'chữ' khối đỏ (không đọc được)."""
    glow(hs, (x0 + x1) // 2, (y0 + y1) // 2, (x1 - x0) // 2, (255, 210, 140), 0.45)
    hs.part(hs.rect(x0, y0, x1, y1), lambda X, Y: (120, 40, 36), lambda X, Y: 1.05)
    hs.part(hs.rect(x0 + 4, y0 + 4, x1 - 4, y1 - 4), lambda X, Y: LIT[3] if Y < (y0 + y1) // 2 else LIT[2], rim=False)
    for X in range(x0 + 2, x1 - 1, 4):
        for Y in (y0 + 1, y1 - 1):
            hs.put(X, Y, LIT[4] if (X // 4) % 2 else (150, 110, 70))
    r = random.Random(seed)
    for row in range(2):
        gy = y0 + 7 + row * (y1 - y0 - 10) // 2
        X = x0 + 8
        while X < x1 - 10:
            w = r.randint(3, 6)
            for XX in range(X, X + w):
                for Y in range(gy, gy + 4):
                    hs.put(XX, Y, (130, 36, 34))
            X += w + r.choice((2, 2, 6))


def shutter(hs, x0, y0, x1, y1, gap):
    """Cửa cuốn kim loại kéo xuống gần hết, chừa khe `gap` px dưới đáy hắt sáng trong xưởng ra."""
    hs.part(hs.rect(x0 - 3, y0 - 4, x1 + 3, y0), lambda X, Y: (82, 88, 94), lambda X, Y: 1.1)
    hs.part(hs.rect(x0, y0, x1, y1 - gap), lambda X, Y: (112, 118, 122) if (Y - y0) % 4 else (72, 78, 84),
            lambda X, Y: 1.05 - 0.25 * (Y - y0) / (y1 - y0))
    for Y in range(y1 - gap + 1, y1 + 1):
        for X in range(x0, x1 + 1):
            hs.put(X, Y, LIT[2] if Y < y1 - 1 else LIT[1])
    glow(hs, (x0 + x1) // 2, y1, (x1 - x0) // 3, (255, 190, 120), 0.3)
    drips(hs, x0, x1, y0 + 2, x0 + y0, n=3)


def chimney(hs, x, ytop, ybot, w=12):
    hs.part(hs.rect(x, ytop, x + w, ybot), BRICKW, lambda X, Y: 1.15 if X < x + w // 3 else 0.8)
    hs.part(hs.rect(x - 3, ytop - 4, x + w + 3, ytop), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.2)
    for i in range(5):                                              # khói nhạt bay lệch phải
        for d in range(3):
            hs.put(x + w // 2 + i * 2 + d, ytop - 7 - i * 3, (150, 150, 156))


def antenna(hs, x, y0, y1):
    for Y in range(y0, y1):
        hs.put(x, Y, OUT)
    for half, Y in ((8, y0 + 4), (5, y0 + 10)):
        for X in range(x - half, x + half + 1):
            hs.put(X, Y, OUT)


def shelves(hs, x0, y0, x1, y1):
    """Quầy hàng mở sáng đèn: 3 tầng kệ chất hàng màu."""
    hs.part(hs.rect(x0, y0, x1, y1), lambda X, Y: (70, 54, 40), rim=False)
    glow(hs, (x0 + x1) // 2, y0 + 8, (x1 - x0) // 2, (255, 200, 130), 0.55)
    r = random.Random(x0 + y0)
    for k in range(3):
        sy = y0 + 10 + k * (y1 - y0 - 8) // 3
        for X in range(x0 + 2, x1 - 1):
            hs.put(X, sy, mul(WOOD.at(X, 1), 1.1)); hs.put(X, sy + 1, OUT)
        X = x0 + 3
        while X < x1 - 4:
            w, hh = r.randint(2, 4), r.randint(3, 6)
            c = r.choice(((190, 80, 60), (220, 190, 100), (90, 140, 110), (100, 120, 170), (200, 200, 190)))
            for XX in range(X, X + w):
                for Y in range(sy - hh, sy):
                    hs.put(XX, Y, mul(c, 1.1 if XX == X else 0.9))
            X += w + 1


def buckets(hs, x, yb, n=3):
    for i in range(n):
        bx, by = x + (i % 2) * 6, yb - (i // 2) * 9
        hs.part(hs.poly([(bx, by - 8), (bx + 10, by - 8), (bx + 9, by), (bx + 1, by)]), lambda X, Y: WOOD.at(X, Y),
                lambda X, Y: 1.2 if X < bx + 4 else 0.9)
        for X in range(bx + 1, bx + 10):
            hs.put(X, by - 4, (70, 72, 78))


def lived_in(hs, x0, x1, top, base, seed, wear=()):
    form_light(hs, x0, top + 4, x1, base)
    if wear:
        wall_wear(hs, wear, seed)
    drips(hs, x0 + 4, x1 - 4, top + 8, seed, n=5)
    moss_base(hs, x0, x1, base - 1)


# ------------------------------------------------------------------ chi tiết đợt 3
def line(hs, x0, y0, x1, y1, c):
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    for i in range(n + 1):
        hs.put(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)


def wire(hs, x0, y0, x1, y1, sag=6):
    """Dây điện võng (parabol) — nối nhà với cột điện ngoài khung."""
    n = max(1, abs(x1 - x0))
    for i in range(n + 1):
        t = i / n
        hs.put(round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t + sag * 4 * t * (1 - t)), OUT)


def cable_run(hs, x, y0, y1):
    """Bó cáp chạy dọc tường, kẹp sáng mỗi 12 px."""
    for y in range(y0, y1 + 1):
        hs.put(x, y, (46, 50, 58)); hs.put(x + 1, y, (78, 84, 94))
        if (y - y0) % 12 == 0:
            hs.put(x - 1, y, (150, 156, 160)); hs.put(x + 2, y, (150, 156, 160))


def meter_box(hs, x, y):
    """Hộp đồng hồ điện: vỏ xám, mặt kính tròn có kim, khe dưới."""
    hs.part(hs.rect(x, y, x + 10, y + 12), lambda X, Y: (126, 132, 130), lambda X, Y: 1.1 if Y < y + 3 else 0.9)
    for X in range(x + 3, x + 8):
        for Y in range(y + 3, y + 8):
            if (X - x - 5) ** 2 + (Y - y - 5) ** 2 <= 5:
                hs.put(X, Y, (196, 210, 198))
    hs.put(x + 5, y + 4, OUT)
    for X in range(x + 2, x + 9):
        hs.put(X, y + 9, (60, 64, 70))


def mailbox(hs, x, y, color=(150, 50, 44)):
    hs.part(hs.rect(x, y, x + 9, y + 8), lambda X, Y: color, lambda X, Y: 1.15 if Y < y + 2 else 0.95)
    for X in range(x + 2, x + 8):
        hs.put(X, y + 3, OUT)


def stickers(hs, x, y, w, h, seed):
    """Giấy dán/tờ rơi chồng lớp, ngả màu, có dòng 'chữ' tối."""
    r = random.Random(seed)
    for _ in range(6):
        sw, sh = r.randint(3, 6), r.randint(3, 5)
        sx, sy = x + r.randint(0, max(0, w - sw)), y + r.randint(0, max(0, h - sh))
        c = r.choice(((196, 182, 150), (170, 186, 190), (200, 150, 120), (184, 172, 112)))
        for X in range(sx, sx + sw):
            for Y in range(sy, sy + sh):
                hs.put(X, Y, mul(c, 0.72 if Y == sy + sh - 1 else 0.92))
        for X in range(sx + 1, sx + sw - 1):
            hs.put(X, sy + 1, (90, 74, 64))


def sill_plants(hs, x0, x1, y):
    """Hàng chậu cây nhỏ trên bậu cửa sổ."""
    for x in range(x0, x1 - 4, 7):
        hs.part(hs.rect(x, y - 3, x + 4, y), lambda X, Y: (140, 80, 56), lambda X, Y: 1.1 if X < x + 2 else 0.85)
        for X in range(x - 1, x + 6):
            for Y in range(y - 9, y - 3):
                if ((X - x - 2) / 3.6) ** 2 + ((Y - y + 6) / 3) ** 2 <= 1:
                    hs.put(X, Y, (78, 128, 76) if Y < y - 6 and X < x + 3 else (52, 92, 58))


def nobori(hs, x, yb, color, seed):
    """Cờ đứng trước quán: cột sắt, vải dọc có ký tự giả, đế bê tông."""
    for Y in range(yb - 58, yb + 1):
        hs.put(x, Y, (150, 156, 160)); hs.put(x - 1, Y, OUT)
    for X in range(x, x + 12):
        hs.put(X, yb - 56, (150, 156, 160)); hs.put(X, yb - 57, OUT)
    hs.part(hs.rect(x + 1, yb - 55, x + 11, yb - 16), lambda X, Y: color, lambda X, Y: 1.1 - 0.3 * (Y - yb + 55) / 40)
    r = random.Random(seed)
    for gy in range(yb - 51, yb - 22, 7):
        for _ in range(3):
            gx, gw, gh = x + 3 + r.randint(0, 4), r.randint(2, 4), r.randint(1, 3)
            for X in range(gx, min(x + 10, gx + gw)):
                for Y in range(gy, gy + gh):
                    hs.put(X, Y, (236, 222, 190))
    hs.part(hs.rect(x - 4, yb - 3, x + 4, yb), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.1)


def bike(hs, x, yb, color=(150, 56, 48)):
    """Xe đạp dựng chân nhà: hai bánh, khung tam giác, yên, ghi-đông, giỏ trước."""
    for cx in (x + 6, x + 24):
        for Y in range(yb - 13, yb + 1):
            for X in range(cx - 7, cx + 8):
                d = ((X - cx) ** 2 + (Y - yb + 6) ** 2) ** 0.5
                if 4.4 < d <= 6.4:
                    hs.put(X, Y, OUT if d > 5.4 else (96, 102, 110))
        hs.put(cx, yb - 6, (150, 156, 160))
    for a, b in (((x + 6, yb - 6), (x + 13, yb - 14)), ((x + 13, yb - 14), (x + 22, yb - 14)), ((x + 13, yb - 14), (x + 15, yb - 6)),
                 ((x + 15, yb - 6), (x + 22, yb - 14)), ((x + 22, yb - 14), (x + 24, yb - 6)), ((x + 6, yb - 6), (x + 15, yb - 6))):
        line(hs, *a, *b, color)
    for X in range(x + 11, x + 16):
        hs.put(X, yb - 16, OUT)
    line(hs, x + 22, yb - 14, x + 23, yb - 18, OUT)
    for X in range(x + 21, x + 27):
        hs.put(X, yb - 18, OUT)
    hs.part(hs.rect(x + 25, yb - 17, x + 31, yb - 12), lambda X, Y: (120, 92, 60), lambda X, Y: 1.0)


def bench(hs, x, yb, w=24):
    hs.part(hs.rect(x, yb - 9, x + w, yb - 6), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 1.2 if Y == yb - 8 else 0.9)
    for X in (x + 2, x + w - 3):
        hs.part(hs.rect(X, yb - 5, X + 1, yb), lambda XX, YY: (60, 48, 40), rim=False)


def stool(hs, x, yb, color=(150, 56, 48)):
    hs.part({(X, Y) for X in range(x, x + 9) for Y in range(yb - 11, yb - 7) if ((X - x - 4) / 4.5) ** 2 + ((Y - yb + 9) / 2) ** 2 <= 1},
            lambda X, Y: color, lambda X, Y: 1.2 if Y < yb - 9 else 0.9)
    for Y in range(yb - 7, yb + 1):
        hs.put(x + 2, Y, (80, 84, 90)); hs.put(x + 6, Y, (60, 64, 70))


def gas_bottle(hs, x, yb, color=(70, 104, 140)):
    hs.part(hs.poly([(x + 1, yb - 16), (x + 7, yb - 16), (x + 8, yb - 14), (x + 8, yb), (x, yb), (x, yb - 14)]),
            lambda X, Y: color, lambda X, Y: 1.25 if X < x + 3 else 0.9 if X < x + 6 else 0.7)
    hs.part(hs.rect(x + 3, yb - 19, x + 5, yb - 16), lambda X, Y: METAL, rim=False)


def cat(hs, x, yb, c=(38, 36, 44)):
    """Mèo hoang ngồi: thân, đầu, tai, đuôi cong, mắt vàng."""
    for X in range(x, x + 13):
        for Y in range(yb - 12, yb + 1):
            if ((X - x - 6) / 5) ** 2 + ((Y - yb + 3) / 3) ** 2 <= 1 or (X - x - 11) ** 2 + (Y - yb + 7) ** 2 <= 9:
                hs.put(X, Y, c)
    for p in ((x + 9, yb - 10), (x + 9, yb - 11), (x + 13, yb - 10), (x + 13, yb - 11), (x, yb - 4), (x - 1, yb - 5),
              (x - 1, yb - 6), (x - 1, yb - 7), (x, yb - 8)):
        hs.put(*p, c)
    hs.put(x + 10, yb - 7, (220, 200, 90)); hs.put(x + 12, yb - 7, (220, 200, 90))


def roof_vent(hs, x, y):
    hs.part(hs.rect(x, y, x + 8, y + 10), lambda X, Y: (120, 126, 132), lambda X, Y: 1.15 if X < x + 3 else 0.85)
    hs.part(hs.rect(x - 2, y - 3, x + 10, y), lambda X, Y: (140, 146, 150), lambda X, Y: 1.1)
    hs.darken(hs.rect(x + 1, y + 11, x + 10, y + 12), 0.6)


def a_board(hs, x, yb, seed=0):
    """Bảng thực đơn chữ A: khung gỗ, mặt bảng phấn xanh đen, nét phấn nguệch ngoạc."""
    line(hs, x, yb, x + 2, yb - 20, mul(WOOD.at(1, 1), 0.8)); line(hs, x + 13, yb, x + 11, yb - 20, mul(WOOD.at(1, 1), 0.8))
    hs.part(hs.rect(x + 1, yb - 19, x + 12, yb - 5), lambda X, Y: (44, 62, 54), lambda X, Y: 1.0)
    r = random.Random(seed)
    for Y in range(yb - 16, yb - 7, 3):
        for X in range(x + 3, x + 3 + r.randint(4, 8)):
            hs.put(X, Y, (210, 214, 200))


def pennants(hs, x0, x1, y, seed):
    """Dây cờ đuôi nheo vắt ngang."""
    r = random.Random(seed)
    wire(hs, x0, y, x1, y, 3)
    n = max(1, x1 - x0)
    for X in range(x0 + 3, x1 - 3, 6):
        t = (X - x0) / n
        yy = round(y + 12 * t * (1 - t)) + 1
        c = r.choice(((176, 64, 52), (196, 160, 70), (70, 120, 150), (110, 140, 90)))
        for i in range(5):
            for XX in range(X + i // 2, X + 4 - i // 2):
                hs.put(XX, yy + i, mul(c, 1.1 if XX < X + 2 else 0.85))


def drum(hs, x, yb):
    hs.paste("oil_drum_00", x, yb + 1)


# ===================================================================== đợt 4: khối, bóng đổ, viền
# Spec §Đợt 4. Đo đợt 3: mái 79 ≈ tường 86 → mặt trên và mặt trước cùng value nên nhà dẹp. Lớp này không đổi bố cục:
# bọc lại các hàm vẽ (gán đè cùng tên) để thêm ba value cho ba mặt, bóng đổ của đồ nhô ra, độ lõm cửa, viền rõ.
from PIL import ImageChops


class EHouse(House):
    def part(self, cells, color, light=lambda x, y: 1.0, outline=True, rim=True):
        """Như House.part nhưng viền chi tiết trộn 75% về đen (đợt 3: 40%) và rìa sáng/tối mạnh hơn."""
        s = set(cells)
        for x, y in s:
            edge = any(n not in s for n in ((x, y - 1), (x, y + 1), (x - 1, y), (x + 1, y)))
            if outline and edge:
                self.put(x, y, S.blend(lit(color(x, y), 0.4), OUT, 0.75))
                continue
            k = light(x, y)
            if rim and ((x, y - 2) not in s or (x - 2, y) not in s):
                k *= 1.3
            elif rim and ((x, y + 2) not in s or (x + 2, y) not in s):
                k *= 0.72
            self.put(x, y, lit(color(x, y), k))
        return s


def _changed(hs, before):
    box = ImageChops.difference(before, hs.img).getbbox()
    if not box:
        return set()
    a, b = before.load(), hs.px
    return {(x, y) for y in range(box[1], box[3]) for x in range(box[0], box[2]) if a[x, y] != b[x, y]}


def shade_px(hs, x, y, k):
    p = hs.get(x, y)
    if p[3] and p[:3] != OUT:
        hs.put(x, y, lit(p, k))


def casting(fn, dx=2, dy=2, k=0.58):
    """Vật nhô khỏi tường đổ bóng lệch (dx, dy) sang phải-dưới lên mọi pixel phía sau (sáng trên-trái)."""
    def wrapped(hs, *a, **kw):
        before = hs.img.copy()
        g = S.glow, globals()["glow"]                                 # lần 1 tắt quầng sáng: chỉ lấy hình vật thể
        S.glow = globals()["glow"] = lambda *_, **__: None
        try:
            fn(hs, *a, **kw)
        finally:
            S.glow, globals()["glow"] = g
        cells = _changed(hs, before)
        hs.img.paste(before)
        out = fn(hs, *a, **kw)
        for x, y in cells:
            for i in range(1, dx + 1):
                t = (x + i, y + round(dy * i / dx))
                if t not in cells:
                    shade_px(hs, *t, k)
        return out
    return wrapped


def recess(hs, x0, y0, x1, y1):
    """Độ lõm: khung tường đổ bóng 3 px vào mép trên + 2 px mép trái bên trong ô cửa."""
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if y < y0 + 3 or x < x0 + 2:
                shade_px(hs, x, y, 0.55 if y < y0 + 2 else 0.7)


def recessed(fn, inset=0):
    def wrapped(hs, x0, y0, x1, y1, *a, **kw):
        out = fn(hs, x0, y0, x1, y1, *a, **kw)
        recess(hs, x0 + inset, y0 + inset, x1 - inset, y1)
        return out
    return wrapped


def roofed(fn):
    """Mái là mặt trên: sáng hơn tường ≥ 1.3× (ấm lên theo hue shift); bóng mái đổ cứng 8 px xuống tường."""
    def wrapped(hs, x0, x1, y, *a, **kw):
        before = hs.img.copy()
        out = fn(hs, x0, x1, y, *a, **kw)
        for X, Y in _changed(hs, before):
            if Y < y:
                p = hs.get(X, Y)
                if p[:3] != OUT:
                    hs.put(X, Y, lit(p, 1.5))
        hs.darken(hs.rect(x0 + 1, y + 4, x1 - 1, y + 11), 0.72)
        return out
    return wrapped


def floors_up(hs, floors, base):
    y = S.floors_up(hs, floors, base)
    hs.fl = floors
    for f, n in zip(floors, floors[1:]):                              # gờ sàn: đỉnh sáng, mặt trước tối, bóng cứng xuống tầng dưới
        lx0, lx1, t = min(f["x0"], n["x0"]) - 3, max(f["x1"], n["x1"]) + 3, f["top"]
        for X in range(lx0, lx1 + 1):
            shade_px(hs, X, t - 4, 1.45); shade_px(hs, X, t - 3, 1.2); shade_px(hs, X, t, 0.5)
        hs.darken(hs.rect(f["x0"] + 1, t + 1, f["x1"] - 1, t + 5), 0.66)
    return y


def volume(hs):
    """Khối nhà: mép trái đón sáng 3 px, mép phải tối dần 8 px thành một mặt bóng, AO chân tường 4 px."""
    for i, f in enumerate(hs.fl):
        x0, x1, t, b = f["x0"], f["x1"], f["top"], f["bottom"]
        for Y in range(t + 1, b):
            for X in range(x0 + 2, x0 + 5):                         # x0+1 là lớp viền trong của save()
                shade_px(hs, X, Y, 1.3)
            for j in range(8):
                shade_px(hs, x1 - 1 - j, Y, 0.6 + 0.4 * j / 8)
    f = hs.fl[0]
    for j, k in enumerate((0.6, 0.68, 0.76, 0.86)):
        for X in range(f["x0"] + 1, f["x1"]):
            shade_px(hs, X, f["bottom"] - 1 - j, k)


def lived_in(hs, x0, x1, top, base, seed, wear=()):
    volume(hs)
    if wear:
        wall_wear(hs, wear, seed)
    drips(hs, x0 + 4, x1 - 4, top + 12, seed, n=5)
    moss_base(hs, x0, x1, base - 1)


def balcony(hs, x0, x1, y):
    """Ban công là một khối: tấm sàn đua 4 px (mặt trên sáng, mặt dưới tối) + lan can, đổ bóng xuống tường."""
    hs.part(hs.rect(x0 - 3, y + 10, x1 + 3, y + 13), lambda X, Y: CONC.at(X, Y),
            lambda X, Y: 1.45 if Y == y + 11 else 1.1 if Y == y + 12 else 0.6)
    hs.darken(hs.rect(x0, y + 14, x1, y + 18), 0.62)
    casting(rail)(hs, x0, x1, y)


window = recessed(window)
shuttered_window = recessed(shuttered_window)
plank_door = recessed(plank_door)
glass_door = recessed(glass_door)
display_window = recessed(display_window)
roof_clay, roof_mono, roof_gable, roof_flat = map(roofed, (roof_clay, roof_mono, roof_gable, roof_flat))
(ac_unit, sign_board, lantern, meter_box, mailbox, vending, gas_bottle, tires, trash_bag, plant, bench, stool,
 tank, dish, chimney, roof_vent, cat, buckets, drum, laundry, awning, noren, a_board, poster) = map(casting, (
    ac_unit, sign_board, lantern, meter_box, mailbox, vending, gas_bottle, tires, trash_bag, plant, bench, stool,
    tank, dish, chimney, roof_vent, cat, buckets, drum, laundry, awning, noren, a_board, poster))
House = EHouse


# ===================================================================== 10 mẫu
def ramen_machiya():
    hs = House(192, 208)
    base = hs.h - 5
    wood_dark = tex(WOOD, (96, 66, 48))

    def ground(h, f):
        stall_opening(h, 28, f["top"] + 14, 98, f["bottom"] - 2)
        noren(h, 28, 98, f["top"] + 10, (46, 62, 92))
        plank_door(h, 118, f["top"] + 14, 140, f["bottom"] - 1, lit_gap=True)
        lantern(h, 106, f["top"] + 12); lantern(h, 152, f["top"] + 12)
        trash_bag(h, 156, f["bottom"] - 1)
        meter_box(h, 102, f["top"] + 32)
        stickers(h, 143, f["top"] + 28, 9, 14, 13)
        cable_run(h, 172, f["top"] + 2, f["bottom"] - 4)
        stool(h, 40, f["bottom"]); stool(h, 70, f["bottom"])
        cat(h, 176, f["bottom"])

    def upper(h, f):
        window(h, 40, f["top"] + 14, 62, f["top"] + 30, curtain=(140, 60, 50))
        window(h, 120, f["top"] + 14, 142, f["top"] + 30, lit=False)
        sill_plants(h, 38, 66, f["top"] + 33)
        ac_unit(h, 150, f["top"] + 12)
        balcony(h, 30, 162, f["bottom"] - 18)
        laundry(h, 70, 112, f["top"] + 12, 1)
    fl = [dict(x0=16, x1=176, h=64, mat=PLANK, items=[ground]), dict(x0=20, x1=172, h=50, mat=wood_dark, items=[upper])]
    top = floors_up(hs, fl, base)
    rt = roof_clay(hs, 20, 172, top, 40, CLAY, 11)
    chimney(hs, 140, rt - 14, rt + 14, 8)
    roof_vent(hs, 50, rt + 12)
    lived_in(hs, 16, 176, top, base, 12)
    nobori(hs, 5, base, (150, 52, 44), 14)
    wire(hs, 30, top + 2, 0, top + 14)
    return save(hs, "ew_ramen_machiya")


def narrow_tenement():
    hs = House(128, 256)
    base = hs.h - 5
    conc_b = tex(CONC, (104, 108, 104), 5)

    def ground(h, f):
        plank_door(h, 24, f["top"] + 16, 44, f["bottom"] - 1)
        window(h, 64, f["top"] + 18, 84, f["top"] + 34, bars=True)
        poster(h, 90, f["top"] + 14, 10, 14, (90, 110, 150), 3)
        plant(h, 48, f["bottom"] - 1)
        mailbox(h, 48, f["top"] + 22)
        meter_box(h, 90, f["top"] + 36)
        bike(h, 58, f["bottom"])
        gas_bottle(h, 104, f["bottom"])

    def flat(seed, lit_):
        def items(h, f):
            window(h, 30, f["top"] + 12, 52, f["top"] + 28, lit=lit_, curtain=(120, 140, 110) if lit_ else None)
            sill_plants(h, 28, 56, f["top"] + 31)
            ac_unit(h, 70, f["top"] + 14)
            stickers(h, 92, f["top"] + 8, 10, 10, seed + 20)
            balcony(h, 18, 106, f["bottom"] - 16)
            laundry(h, 20, 104, f["bottom"] - 22, seed)
        return items
    fl = [dict(x0=14, x1=114, h=58, mat=CONCW, items=[ground]),
          dict(x0=14, x1=114, h=54, mat=conc_b, items=[flat(2, True)]),
          dict(x0=14, x1=114, h=54, mat=CONCW, items=[flat(3, False)])]
    top = floors_up(hs, fl, base)
    rt = roof_flat(hs, 14, 114, top, 24)
    tank(hs, 74, rt - 12, 22, 24)
    antenna(hs, 30, rt - 18, rt + 8)
    roof_vent(hs, 46, rt + 8)
    pipe(hs, 108, top + 4, base - 6)
    cable_run(hs, 18, top + 6, base - 4)
    lived_in(hs, 14, 114, top, base, 22, [(90, base - 36, 8, 6)])
    wire(hs, 30, rt + 2, 0, rt + 20)
    wire(hs, 114, top + 18, 127, top + 28, 3)
    return save(hs, "ew_narrow_tenement")


def corner_grocery():
    hs = House(192, 176)
    base = hs.h - 5
    cream = tex(CONC, (150, 136, 108))

    def ground(h, f):
        shelves(h, 26, f["top"] + 18, 104, f["bottom"] - 2)
        glass_door(h, 114, f["top"] + 16, 136, f["bottom"] - 1)
        awning(h, 22, 140, f["top"] + 4, 12, ((170, 60, 50), (210, 196, 170)))
        vending(h, 146, f["bottom"] - 1)
        meter_box(h, 150, f["top"] + 8)
        stickers(h, 139, f["top"] + 22, 6, 18, 33)
        gas_bottle(h, 138, f["bottom"])
        a_board(h, 92, f["bottom"], 34)
        cable_run(h, 172, f["top"] + 2, f["bottom"] - 4)
    fl = [dict(x0=16, x1=176, h=68, mat=cream, items=[ground])]
    top = floors_up(hs, fl, base)
    rt = roof_mono(hs, 16, 176, top, 34, (92, 102, 108), 31, patches=1, rocks=0)
    sign_board(hs, 156, rt - 16, 14, 52, (60, 100, 120))
    dish(hs, 40, rt - 6)
    roof_vent(hs, 100, rt + 8)
    cat(hs, 124, rt + 22)
    lived_in(hs, 16, 176, top, base, 32, [(60, top + 8, 10, 5)])
    nobori(hs, 5, base, (60, 100, 120), 35); nobori(hs, 180, base, (150, 52, 44), 36)
    return save(hs, "ew_corner_grocery")


def cinema():
    hs = House(256, 240)
    base = hs.h - 5
    brick_up = tex(BRICK, (118, 70, 58), 7)

    def ground(h, f):
        poster(h, 28, f["top"] + 26, 22, 34, (160, 70, 60), 41); poster(h, 56, f["top"] + 26, 22, 34, (70, 100, 140), 42)
        glass_door(h, 98, f["top"] + 28, 124, f["bottom"] - 1); glass_door(h, 132, f["top"] + 28, 158, f["bottom"] - 1)
        h.part(h.rect(90, f["bottom"] - 3, 166, f["bottom"]), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.15)
        poster(h, 178, f["top"] + 26, 22, 34, (190, 150, 70), 43); poster(h, 206, f["top"] + 26, 22, 34, (110, 80, 130), 44)
        wall_lamp(h, 86, f["top"] + 30); wall_lamp(h, 166, f["top"] + 30)
        stickers(h, 164, f["top"] + 44, 10, 16, 48)
        bench(h, 30, f["bottom"]); bike(h, 194, f["bottom"])

    def upper(h, f):
        window(h, 46, f["top"] + 14, 66, f["top"] + 34, lit=False)
        window(h, 190, f["top"] + 14, 210, f["top"] + 34)
        sill_plants(h, 188, 214, f["top"] + 37)
        ac_unit(h, 150, f["top"] + 20)
        meter_box(h, 80, f["top"] + 20)
        cable_run(h, 228, f["top"] + 2, f["bottom"] - 2)
    fl = [dict(x0=18, x1=238, h=84, mat=BRICKW, items=[ground]), dict(x0=22, x1=234, h=60, mat=brick_up, items=[upper])]
    top = floors_up(hs, fl, base)
    marquee(hs, 40, top + 64, 216, top + 86, 45)                    # biển đè ngang ranh hai tầng
    rt = roof_flat(hs, 22, 234, top, 26)
    sign_board(hs, 100, rt - 46, 20, 84, (150, 44, 40))             # biển dọc nhô cao: ngôi sao của khung hình
    tank(hs, 190, rt - 10, 22, 22, (90, 96, 100))
    roof_vent(hs, 50, rt + 6); roof_vent(hs, 150, rt + 8)
    antenna(hs, 168, rt - 16, rt + 8)
    lived_in(hs, 18, 238, top, base, 46, [(30, top + 40, 10, 6)])
    nobori(hs, 5, base, (150, 52, 44), 49); nobori(hs, 243, base, (190, 150, 70), 50)
    wire(hs, 22, top + 10, 0, top + 24)
    return save(hs, "ew_cinema")


def garage():
    hs = House(208, 160)
    base = hs.h - 5

    def ground(h, f):
        shutter(h, 26, f["top"] + 14, 116, f["bottom"] - 1, 7)
        window(h, 138, f["top"] + 16, 158, f["top"] + 30, bars=True)
        sign_board(h, 130, f["top"] + 2, 40, 8, (190, 150, 60))
        tires(h, 164, f["bottom"] - 1, 3)
        pipe(h, 186, f["top"] + 2, f["bottom"] - 4)
        stickers(h, 40, f["top"] + 26, 34, 14, 54)
        meter_box(h, 172, f["top"] + 18)
        drum(h, 118, f["bottom"])
    fl = [dict(x0=16, x1=192, h=70, mat=tex(CORR, TIN_TEAL), items=[ground])]
    top = floors_up(hs, fl, base)
    rt = roof_gable(hs, 16, 192, top, 44, TIN_RUST)
    hs.part(hs.rect(60, rt - 10, 65, rt + 16), lambda X, Y: (96, 100, 106) if X < 63 else (64, 68, 76), rim=False)   # ống xả
    roof_vent(hs, 120, rt + 14)
    antenna(hs, 160, rt - 12, rt + 14)
    lived_in(hs, 16, 192, top, base, 52)
    gas_bottle(hs, 4, base); cat(hs, 195, base)
    wire(hs, 192, top + 4, 207, top + 14, 3)
    return save(hs, "ew_garage")


def bathhouse():
    hs = House(224, 240)
    base = hs.h - 5
    white = tex(CONC, (150, 146, 136))

    def ground(h, f):
        noren(h, 86, 138, f["top"] + 18, (52, 86, 120), 2)
        plank_door(h, 92, f["top"] + 40, 110, f["bottom"] - 1, lit_gap=True)
        plank_door(h, 114, f["top"] + 40, 132, f["bottom"] - 1, lit_gap=True)
        shuttered_window(h, 40, f["top"] + 26, 62, f["top"] + 42)
        shuttered_window(h, 164, f["top"] + 26, 186, f["top"] + 42, lit=False)
        lantern(h, 76, f["top"] + 18); lantern(h, 144, f["top"] + 18)
        buckets(h, 24, f["bottom"] - 1); plant(h, 196, f["bottom"] - 1)
        poster(h, 74, f["top"] + 34, 9, 12, (70, 100, 140), 63)
        meter_box(h, 146, f["top"] + 48)
        cable_run(h, 200, f["top"] + 2, f["bottom"] - 16)
        bench(h, 40, f["bottom"]); bike(h, 150, f["bottom"])
    fl = [dict(x0=18, x1=206, h=76, mat=white, items=[ground])]
    top = floors_up(hs, fl, base)
    hs.part(hs.rect(18, base - 14, 206, base), BRICKW, lambda X, Y: 0.9)       # chân gạch
    rt = roof_clay(hs, 22, 202, top, 52, (64, 92, 104), 61)
    chimney(hs, 176, rt - 66, rt + 20, 14)
    roof_vent(hs, 60, rt + 14)
    cat(hs, 118, rt + 30)
    lived_in(hs, 18, 206, top, base, 62, [(160, top + 50, 10, 6)])
    nobori(hs, 5, base, (52, 86, 120), 64)
    wire(hs, 206, top + 6, 223, top + 18, 3)
    return save(hs, "ew_bathhouse")


def family_house():
    hs = House(176, 208)
    base = hs.h - 5
    green = tex(CONC, (96, 112, 96))

    def ground(h, f):
        plank_door(h, 30, f["top"] + 16, 50, f["bottom"] - 1)
        wall_lamp(h, 54, f["top"] + 14)
        shuttered_window(h, 100, f["top"] + 18, 122, f["top"] + 34, curtain=(170, 130, 70))
        plant(h, 60, f["bottom"] - 1); plant(h, 140, f["bottom"] - 1)
        mailbox(h, 54, f["top"] + 28)
        meter_box(h, 136, f["top"] + 10)
        bike(h, 70, f["bottom"]); gas_bottle(h, 126, f["bottom"])

    def upper(h, f):
        shuttered_window(h, 46, f["top"] + 14, 66, f["top"] + 30, lit=False)
        ac_unit(h, 116, f["top"] + 16)
        laundry(h, 80, 112, f["top"] + 8, 73)
        pipe(h, 150, f["top"] - 2, base - 10)
    fl = [dict(x0=16, x1=160, h=62, mat=green, items=[ground]), dict(x0=20, x1=156, h=52, mat=tex(CONC, (110, 104, 88), 4), items=[upper])]
    top = floors_up(hs, fl, base)
    rt = roof_clay(hs, 20, 156, top, 40, (120, 84, 66), 71)
    antenna(hs, 58, rt - 22, rt + 6)
    roof_vent(hs, 120, rt + 10)
    cat(hs, 90, rt + 24)
    cable_run(hs, 18, top + 6, base - 4)
    lived_in(hs, 16, 160, top, base, 72, [(80, base - 30, 9, 5)])
    wire(hs, 20, top + 6, 0, top + 18)
    return save(hs, "ew_family_house")


def izakaya_bar():
    hs = House(160, 192)
    base = hs.h - 5
    brick_dark = tex(BRICK, (84, 58, 56))

    def ground(h, f):
        h.part(h.rect(24, f["top"] + 18, 76, f["bottom"] - 1), lambda X, Y: LIT[2] if (X % 6 and (Y - f["top"]) % 6) else (90, 60, 40),
               lambda X, Y: 1.0, rim=False)                             # cửa lùa lưới gỗ sáng đèn
        glow(h, 50, f["top"] + 34, 30, (255, 180, 110), 0.35)
        for i in range(4):
            lantern(h, 22 + i * 18, f["top"] + 6)
        h.paste("crate_stack", 92, f["bottom"] + 1)
        trash_bag(h, 130, f["bottom"] - 1)
        stickers(h, 80, f["top"] + 16, 10, 14, 84)
        stool(h, 30, f["bottom"]); stool(h, 56, f["bottom"])
        a_board(h, 78, f["bottom"], 85)

    def upper(h, f):
        neon(h, 30, f["top"] + 8, 104, f["top"] + 30, (230, 80, 150), 81)
        window(h, 118, f["top"] + 12, 136, f["top"] + 26, lit=False)
        ac_unit(h, 116, f["top"] + 31)
        pennants(h, 16, 110, f["top"] + 33, 86)
        cable_run(h, 108, f["top"] + 2, f["bottom"] - 2)
    fl = [dict(x0=14, x1=146, h=66, mat=brick_dark, items=[ground]), dict(x0=14, x1=146, h=46, mat=tex(CORR, (70, 64, 80)), items=[upper])]
    top = floors_up(hs, fl, base)
    rt = roof_mono(hs, 14, 146, top, 30, TIN_RUST, 82, patches=1, rocks=2)
    sign_board(hs, 128, rt - 8, 12, 40, (60, 140, 150))
    roof_vent(hs, 40, rt + 10)
    lived_in(hs, 14, 146, top, base, 83)
    nobori(hs, 3, base, (150, 52, 44), 87)
    wire(hs, 14, top + 8, 0, top + 20, 3)
    return save(hs, "ew_izakaya_bar")


def stacked_patchwork():
    hs = House(176, 240)
    base = hs.h - 5

    def ground(h, f):
        plank_door(h, 34, f["top"] + 16, 54, f["bottom"] - 1, lit_gap=True)
        window(h, 82, f["top"] + 18, 102, f["top"] + 32)
        poster(h, 116, f["top"] + 16, 12, 16, (140, 90, 60), 91)
        meter_box(h, 134, f["top"] + 20)
        cable_run(h, 24, f["top"] + 2, f["bottom"] - 4)
        gas_bottle(h, 58, f["bottom"]); gas_bottle(h, 67, f["bottom"], (150, 70, 56))
        bike(h, 100, f["bottom"])

    def mid(h, f):
        window(h, 40, f["top"] + 12, 60, f["top"] + 26, curtain=(80, 110, 140))
        ac_unit(h, 120, f["top"] + 14)
        laundry(h, 66, 112, f["bottom"] - 18, 92)
        stickers(h, 16, f["top"] + 10, 14, 20, 95)

    def top_(h, f):
        window(h, 70, f["top"] + 10, 88, f["top"] + 24)
        sill_plants(h, 68, 92, f["top"] + 27)
    fl = [dict(x0=20, x1=150, h=64, mat=BRICKW, items=[ground]),
          dict(x0=12, x1=160, h=50, mat=tex(CORR, TIN_TEAL), items=[mid]),
          dict(x0=34, x1=138, h=42, mat=PLANK, items=[top_])]
    top = floors_up(hs, fl, base)
    rt = roof_mono(hs, 34, 138, top, 28, (98, 90, 84), 93, patches=2, rocks=2)
    tank(hs, 104, rt - 14, 20, 22, (150, 150, 140))
    roof_vent(hs, 50, rt + 10)
    antenna(hs, 70, rt - 14, rt + 8)
    S.ladder(hs, 150, top + 50, base - 64)
    lived_in(hs, 12, 160, top, base, 94)
    cat(hs, 140, base - 65)                                          # mèo ngồi trên gờ tầng
    wire(hs, 138, top + 10, 175, top + 30)
    return save(hs, "ew_stacked_patchwork")


def clock_shop():
    hs = House(144, 208)
    base = hs.h - 5
    painted = tex(WOOD, (116, 76, 62))

    def ground(h, f):
        display_window(h, 22, f["top"] + 22, 84, f["bottom"] - 18)
        glass_door(h, 98, f["top"] + 16, 120, f["bottom"] - 1)
        cx, cy = 90, f["top"] + 10                                    # đồng hồ treo tay sắt thay biển chữ
        for X in range(cx - 6, cx + 8):
            h.put(X, cy - 8, OUT)
        h.part({(X, Y) for X in range(cx - 6, cx + 7) for Y in range(cy - 6, cy + 7) if (X - cx) ** 2 + (Y - cy) ** 2 <= 36},
               lambda X, Y: (220, 210, 180), lambda X, Y: 1.15 if X < cx else 0.85)
        h.put(cx, cy - 3, OUT); h.put(cx, cy - 2, OUT); h.put(cx + 1, cy, OUT); h.put(cx + 2, cy, OUT)
        stickers(h, 26, f["top"] + 4, 30, 10, 102)
        plant(h, 86, f["bottom"] - 1)

    def upper(h, f):
        window(h, 40, f["top"] + 12, 60, f["top"] + 28, curtain=(100, 80, 130))
        window(h, 88, f["top"] + 12, 104, f["top"] + 28, lit=False)
        sill_plants(h, 38, 64, f["top"] + 31)
        ac_unit(h, 64, f["top"] + 16)
        cable_run(h, 122, f["top"] + 2, base - 4)
    fl = [dict(x0=16, x1=128, h=64, mat=painted, items=[ground]), dict(x0=18, x1=126, h=48, mat=tex(WOOD, (90, 96, 92), 6), items=[upper])]
    top = floors_up(hs, fl, base)
    rt = roof_gable(hs, 18, 126, top, 50, (84, 70, 92))
    dish(hs, 96, rt + 2)
    roof_vent(hs, 40, rt + 20)
    antenna(hs, 70, rt - 14, rt + 10)
    lived_in(hs, 16, 128, top, base, 101)
    a_board(hs, 1, base, 103)
    wire(hs, 18, top + 4, 0, top + 16, 3)
    return save(hs, "ew_clock_shop")


# ===================================================================== lưng + hông (Docs/_specs/level09-houses.md)
MEAT, FAT = (150, 52, 44), (196, 184, 156)


def hanging_meat(hs, x, y, kind):
    """Thịt treo móc dưới mái hiên: móc sắt, đùi heo hình giọt (đầu xương kem) hoặc chuỗi xúc xích."""
    for Y in range(y, y + 4):
        hs.put(x, Y, METAL)
    if kind == "sausage":
        for i in range(4):
            hs.part({(X, Y) for X in range(x - 2, x + 3) for Y in range(y + 4 + i * 5, y + 8 + i * 5)},
                    lambda X, Y: mul(MEAT, 1.15), lambda X, Y: 1.15 if X < x else 0.85)
        return
    hs.part({(x + dx, y + 4 + dy) for dy in range(0, 3) for dx in range(-1, 2)}, lambda X, Y: FAT, lambda X, Y: 1.1)
    body = {(x + dx, y + 7 + dy) for dy in range(0, 12) for dx in range(-6, 7) if (dx / (2.5 + dy * 0.35)) ** 2 + ((dy - 6) / 6.5) ** 2 <= 1}
    hs.part(body, lambda X, Y: MEAT if (X + Y) % 7 else FAT, lambda X, Y: 1.2 if X < x - 1 else 0.8 if X > x + 2 else 1.0)


def butcher_shop():
    """Tiệm thịt Màn 9 (miếng thịt nhặt ở quầy trưng trước cửa, Docs/_specs/level09-houses.md): mái hiên sọc đỏ-kem,
    thịt treo dưới hiên, tủ kính bày thịt, biển dọc đỏ; tầng trên ở, phơi đồ."""
    hs = House(176, 208)
    base = hs.h - 5
    tile_wall = tex(CONC, (168, 160, 144))

    def ground(h, f):
        x0, y0, x1, y1 = 22, f["top"] + 30, 92, f["bottom"] - 6           # tủ kính lạnh bày thịt
        glow(h, (x0 + x1) // 2, (y0 + y1) // 2, (x1 - x0) // 2 + 4, (255, 210, 160), 0.3)
        h.part(h.rect(x0 - 3, y0 - 3, x1 + 3, y1 + 2), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 1.05)
        h.part(h.rect(x0, y0, x1, y1 - 1), lambda X, Y: (176, 190, 192), lambda X, Y: 1.15 if (X - Y) % 11 in (0, 1) else 0.95, rim=False)
        for row, Y0 in enumerate((y0 + 4, y0 + 14)):                     # hai tầng khay: tảng thịt, xúc xích, sườn
            for X in range(x0 + 2, x1 - 1):
                h.put(X, Y0 + 7, OUT)
            for i, X in enumerate(range(x0 + 4, x1 - 8, 11)):
                h.part(h.rect(X, Y0 + 2, X + 8, Y0 + 6), lambda XX, YY, k=i + row: MEAT if (XX + YY + k) % 4 else FAT, lambda XX, YY: 1.15 if YY < Y0 + 4 else 0.9)
        plank_door(h, 112, f["top"] + 24, 132, f["bottom"] - 1, lit_gap=True)
        awning(h, 16, 160, f["top"] + 6, 10, ((150, 52, 44), (196, 184, 156)))
        for i, x in enumerate(range(28, 96, 13)):                     # thịt treo dưới hiên
            hanging_meat(h, x, f["top"] + 17, "sausage" if i % 3 == 1 else "ham")
        sign_board(h, 140, f["top"] + 20, 12, 40, (150, 52, 44))
        buckets(h, 146, f["bottom"] - 1, 2)
        meter_box(h, 100, f["top"] + 26)

    def upper(h, f):
        shuttered_window(h, 46, f["top"] + 14, 66, f["top"] + 30)
        shuttered_window(h, 112, f["top"] + 14, 132, f["top"] + 30, lit=False)
        laundry(h, 76, 104, f["top"] + 8, 81)
        ac_unit(h, 142, f["top"] + 34)
    fl = [dict(x0=16, x1=160, h=66, mat=tile_wall, items=[ground]), dict(x0=20, x1=156, h=50, mat=tex(CONC, (110, 104, 88), 4), items=[upper])]
    top = floors_up(hs, fl, base)
    hs.part(hs.rect(16, base - 10, 160, base), BRICKW, lambda X, Y: 0.85)
    rt = roof_clay(hs, 20, 156, top, 40, (110, 60, 52), 82)
    chimney(hs, 128, rt - 20, rt + 16, 12)
    antenna(hs, 50, rt - 20, rt + 6)
    lived_in(hs, 16, 160, top, base, 83)
    wire(hs, 160, top + 6, 175, top + 18, 3)
    return save(hs, "ew_butcher_shop")


def meat_display():
    """Quầy trưng thịt ngoài trời trước tiệm thịt: bàn gỗ, khay đá lạnh, các tảng thịt + cờ giá; miếng thịt nhặt được
    (icon `meat`) đặt trên mặt bàn."""
    hs = House(64, 48)
    base = hs.h - 5
    for x in (10, 52):                                                # chân bàn
        hs.part(hs.rect(x, base - 14, x + 3, base), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 0.8)
    hs.part(hs.rect(6, base - 20, 58, base - 14), lambda X, Y: WOOD.at(X, Y + 2), lambda X, Y: 1.15 if Y < base - 18 else 0.9)
    hs.part(hs.rect(8, base - 26, 56, base - 20), lambda X, Y: (150, 160, 166), lambda X, Y: 1.2 if (X + Y) % 5 else 1.4)   # đá lạnh
    for i, x in enumerate((12, 24, 44)):                              # tảng thịt (chừa giữa bàn cho miếng nhặt được)
        hs.part({(X, Y) for X in range(x, x + 9) for Y in range(base - 30, base - 23) if (X - x - 4) ** 2 / 20 + (Y - base + 26.5) ** 2 / 12 <= 1},
                lambda X, Y: MEAT if (X * 3 + Y) % 6 else FAT, lambda X, Y: 1.2 if Y < base - 27 else 0.95)
    for x in (16, 48):                                                # cờ giá
        for Y in range(base - 38, base - 28):
            hs.put(x, Y, OUT)
        hs.part(hs.rect(x + 1, base - 38, x + 7, base - 34), lambda X, Y: FAT, lambda X, Y: 1.1)
    return save(hs, "meat_display")


def hv_sign(hs, cx, y):
    """Biển cảnh báo điện cao thế: tam giác vàng viền tối, tia sét đen ở giữa."""
    tri = {(cx + dx, y + dy) for dy in range(0, 13) for dx in range(-dy // 2 - 1, dy // 2 + 2)}
    hs.part(tri, lambda X, Y: HAZ_YELLOW, lambda X, Y: 1.15 if X < cx else 0.95)
    for i, (dx, dy) in enumerate(((1, 3), (0, 4), (0, 5), (-1, 6), (0, 6), (1, 6), (0, 7), (-1, 8), (-1, 9))):
        hs.put(cx + dx, y + dy, OUT)


HAZ_YELLOW = (190, 150, 60)


def insulator(hs, x, y):
    """Sứ cách điện: chồng đĩa sứ kem trên chân sắt, dây điện nối ra."""
    for Y in range(y + 8, y + 14):
        hs.put(x, Y, METAL)
    for i in range(3):
        hs.part(hs.rect(x - 3, y + i * 3, x + 3, y + i * 3 + 1), lambda X, Y: FAT, lambda X, Y: 1.15 if X < x else 0.85)


def power_plant():
    """Trạm điện Hẻm điện Màn 9: khối bê tông xanh xám, cửa thép đôi chính giữa (đúng pivot = ô cửa E), biển điện
    cao thế, lưới thông gió, ống cáp chạy dọc tường; mái bằng có 2 máy biến áp + sứ cách điện, dây điện vắt ra hẻm.
    Cầu dao camera gắn trên tường bên trong (Docs/_specs/level09-houses.md)."""
    hs = House(144, 208)
    base = hs.h - 5
    wall = tex(CONC, (104, 116, 116))

    def ground(h, f):
        cx = h.w // 2
        h.part(h.rect(cx - 14, f["top"] + 24, cx + 14, f["bottom"] - 1), lambda X, Y: (92, 100, 108),
               lambda X, Y: 1.2 if X < cx - 11 else 0.8 if X > cx + 11 else 1.0 - 0.15 * ((Y - f["top"]) % 9 == 0))
        for Y in range(f["top"] + 24, f["bottom"]):
            h.put(cx, Y, OUT)
        h.put(cx - 3, f["top"] + 44, LIT[3]); h.put(cx + 3, f["top"] + 44, LIT[3])        # tay nắm
        h.part(h.rect(cx - 18, f["bottom"] - 3, cx + 18, f["bottom"]), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.15)
        hv_sign(h, cx, f["top"] + 8)
        for x0 in (18, 106):                                           # lưới thông gió
            h.part(h.rect(x0, f["top"] + 20, x0 + 20, f["top"] + 36), lambda X, Y: (70, 78, 86) if (Y % 3) else (40, 46, 54),
                   lambda X, Y: 1.0)
        wall_lamp(h, cx - 22, f["top"] + 22)
        meter_box(h, 110, f["top"] + 44)
        cable_run(h, 44, f["top"] + 2, f["bottom"] - 4); cable_run(h, 100, f["top"] + 2, f["bottom"] - 4)
        drum(h, 24, f["bottom"])

    def upper(h, f):
        for x0 in (26, 62, 98):
            window(h, x0, f["top"] + 12, x0 + 18, f["top"] + 24, bars=True, lit=x0 == 62)
        h.part(h.rect(16, f["top"] + 34, 128, f["top"] + 38), lambda X, Y: HAZ_YELLOW if (X // 6) % 2 else (40, 40, 46), lambda X, Y: 1.0)
    fl = [dict(x0=12, x1=132, h=70, mat=wall, items=[ground]), dict(x0=16, x1=128, h=46, mat=wall, items=[upper])]
    top = floors_up(hs, fl, base)
    hs.part(hs.rect(12, base - 10, 132, base), BRICKW, lambda X, Y: 0.85)
    rt = roof_flat(hs, 16, 128, top, 30)
    for x0 in (28, 84):                                                # máy biến áp
        hs.part(hs.rect(x0, rt - 14, x0 + 28, rt + 8), lambda X, Y: (78, 92, 96) if (X - x0) % 5 else (56, 66, 72),
                lambda X, Y: 1.2 if X < x0 + 4 else 0.85 if X > x0 + 24 else 1.0)
        for i in range(3):
            insulator(hs, x0 + 5 + i * 9, rt - 30)
    wire(hs, 37, rt - 30, 0, rt - 12, 5); wire(hs, 111, rt - 30, 143, rt - 12, 5)
    lived_in(hs, 12, 132, top, base, 91)
    return save(hs, "ew_power_plant")


def police_station():
    """Đồn cảnh sát Màn 9: khối bê tông xanh-xám 2 tầng, cửa kính đôi chính giữa (đúng pivot = ô cửa E trong
    Level09SceneBuilder), biển xanh + huy hiệu sao trên cửa, đèn hiệu xanh-đỏ trên mái."""
    hs = House(288, 240)
    base = hs.h - 5
    wall = tex(CONC, (120, 132, 146))
    navy = (40, 64, 112)

    def ground(h, f):
        glass_door(h, 128, f["top"] + 30, 160, f["bottom"] - 1)
        h.part(h.rect(118, f["bottom"] - 3, 170, f["bottom"]), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.15)   # bậc cửa
        h.part(h.rect(112, f["top"] + 6, 176, f["top"] + 22), lambda X, Y: navy, lambda X, Y: 1.1 - 0.25 * (Y - f["top"] - 6) / 16)
        star = {(144 + dx, f["top"] + 14 + dy) for dx in range(-5, 6) for dy in range(-5, 6) if abs(dx) + abs(dy) <= 5 and (abs(dx) <= 1 or abs(dy) <= 1 or abs(dx) == abs(dy))}
        h.part(star, lambda X, Y: (226, 196, 96), lambda X, Y: 1.0, rim=False)
        for x0 in (34, 74, 194, 234):
            window(h, x0, f["top"] + 24, x0 + 20, f["top"] + 44, bars=True, lit=x0 in (74, 194))
        wall_lamp(h, 110, f["top"] + 30); wall_lamp(h, 174, f["top"] + 30)
        poster(h, 60, f["top"] + 48, 10, 14, (70, 100, 140), 71)
        meter_box(h, 216, f["top"] + 50)
        bike(h, 22, f["bottom"]); a_board(h, 186, f["bottom"], 72)

    def upper(h, f):
        for x0 in (34, 74, 114, 154, 194, 234):
            window(h, x0, f["top"] + 14, x0 + 20, f["top"] + 34, lit=x0 not in (114, 234))
        ac_unit(h, 98, f["top"] + 38); ac_unit(h, 218, f["top"] + 38)
        cable_run(h, 264, f["top"] + 2, f["bottom"] - 2)
    fl = [dict(x0=16, x1=272, h=84, mat=wall, items=[ground]), dict(x0=20, x1=268, h=58, mat=wall, items=[upper])]
    top = floors_up(hs, fl, base)
    hs.part(hs.rect(16, base - 12, 272, base), BRICKW, lambda X, Y: 0.85)      # chân gạch
    rt = roof_flat(hs, 20, 268, top, 30)
    for i, c in enumerate(((52, 86, 160), (170, 54, 44))):                    # đèn hiệu trên mái
        glow(hs, 136 + 16 * i, rt + 2, 12, c, 0.5)
        hs.part(hs.rect(130 + 16 * i, rt - 4, 142 + 16 * i, rt + 4), lambda X, Y, c=c: c if Y > rt - 2 else mul(c, 1.3), lambda X, Y: 1.0, rim=False)
    tank(hs, 214, rt - 10, 22, 22, (90, 96, 100))
    antenna(hs, 60, rt - 22, rt + 8)
    roof_vent(hs, 90, rt + 8); roof_vent(hs, 180, rt + 10)
    lived_in(hs, 16, 272, top, base, 73)
    wire(hs, 272, top + 8, 287, top + 20, 3)
    return save(hs, "ew_police_station")


def ew_back(name, w, mat, roof, roof_color, seed):
    """LƯNG nhà cho dãy phía nam một room: tường hậu trơn (không cửa chính), ô thoáng cao, ống nước, cục nóng, hộp
    điện, đồ chất chân tường. Mái là mặt trên sáng nhất như mặt tiền; mép mái nằm trên mép room."""
    hs = House(w, 160)
    base = hs.h - 5
    r = random.Random(seed)

    def items(h, f):
        for i in range(max(1, (w - 60) // 56)):                       # ô thoáng nhỏ trên cao
            x0 = 30 + i * 60 + r.randint(-4, 4)
            window(h, x0, f["top"] + 16, x0 + 12, f["top"] + 26, lit=r.random() < 0.4)
        ac_unit(h, w - 64, f["top"] + 34)
        meter_box(h, 26, f["top"] + 44)
        stickers(h, w // 2 - 6, f["top"] + 40, 14, 16, seed)
        pipe(h, w - 30, f["top"] + 2, f["bottom"] - 2)
        cable_run(h, 20, f["top"] + 4, f["bottom"] - 4)
        trash_bag(h, 40, f["bottom"] - 1)
        if w > 170:
            drum(h, w - 74, f["bottom"])
        gas_bottle(h, w // 2 + 14, f["bottom"])
    fl = [dict(x0=14, x1=w - 15, h=base - 64, mat=mat, items=[items])]
    top = floors_up(hs, fl, base)
    if roof == "tile":
        rt = roof_clay(hs, 18, w - 19, top, 42, roof_color, seed)
        chimney(hs, w // 3, rt - 10, rt + 14, 8)
    elif roof == "flat":
        rt = roof_flat(hs, 14, w - 15, top, 26)
        tank(hs, w - 52, rt - 12, 22, 24, roof_color)
        roof_vent(hs, 40, rt + 8)
    else:
        rt = roof_mono(hs, 14, w - 15, top, 40, roof_color, seed, patches=2, rocks=2)
        antenna(hs, w // 3, rt - 14, rt + 10)
    lived_in(hs, 14, w - 15, top, base, seed)
    return save(hs, name)


def ew_side(name, mat, roof_color, facing, awning_colors, seed):
    """HÔNG nhà cho dãy đông/tây (nóc bắc–nam, đầu hồi quay về camera): tường nam + đầu hồi ở dưới, hai mái dốc
    nhìn từ trên — mái trái hứng sáng, mái phải khuất. Mặt nhà hướng vào room không thấy được nên báo hướng bằng mái
    hiên + đèn lồng nhô ra phía `facing`. Vẽ riêng trái/phải, không lật (giữ sáng trên-trái)."""
    hs = House(96, 192)
    base, wall_top, apex, L = hs.h - 5, hs.h - 68, hs.h - 96, 88
    cx, e0, e1 = 48, 4, 91

    def items(h, f):
        window(h, cx - 9, f["top"] + 18, cx + 9, f["top"] + 32, lit=seed % 2 == 0)
        poster(h, e0 + 9, f["top"] + 24, 8, 12, (150, 70, 52) if seed % 2 else (66, 96, 120), seed)
        meter_box(h, e1 - 26, f["top"] + 38)
        pipe(h, e1 - 12, f["top"] + 2, f["bottom"] - 2)
        trash_bag(h, cx + 10, f["bottom"] - 1)
    fl = [dict(x0=e0 + 6, x1=e1 - 6, h=base - wall_top, mat=mat, items=[items])]
    floors_up(hs, fl, base)
    hs.part(hs.poly([(e0 + 6, wall_top), (cx, apex + 6), (e1 - 6, wall_top)]),     # đầu hồi ván dọc
            lambda x, y: WOOD_V.at(x + seed, y), lambda x, y: 0.95)
    hs.part(hs.rect(cx - 3, apex + 18, cx + 3, apex + 24), lambda x, y: S.INTERIOR, rim=False)
    tin = S.Corr(horizontal=True, rust=0.25)
    slope = (wall_top + 4 - apex) / (cx - e0)
    left = hs.poly([(e0, wall_top + 4), (cx, apex), (cx, apex - L), (e0, wall_top + 4 - L)])
    right = hs.poly([(cx, apex), (e1, wall_top + 4), (e1, wall_top + 4 - L), (cx, apex - L)])
    hs.part(left, lambda x, y: tin.shade(x, int(y + (x - e0) * slope), roof_color),           # mặt trên hứng sáng
            lambda x, y: 1.5 - 0.15 * (y - (apex - L)) / (L + 40))
    hs.part(right, lambda x, y: tin.shade(x, int(y - (x - cx) * slope), roof_color),          # mặt khuất sáng
            lambda x, y: 0.82 - 0.08 * (y - (apex - L)) / (L + 40))
    for y in range(apex - L, apex + 1):                              # nóc: chụp nóc sáng, mép phải tối
        hs.put(cx - 1, y, mul(roof_color, 1.7)); hs.put(cx, y, mul(roof_color, 1.4)); hs.put(cx + 1, y, OUT)
    for x in range(e0 + 6, e1 - 5):                                  # bóng cứng của hai mép mái đổ lên đầu hồi / tường
        edge = wall_top + 4 - (x - e0) * slope if x < cx else apex + (x - cx) * slope
        hs.darken(hs.rect(x, int(edge) + 1, x, int(edge) + 7), 0.66)
    roof_vent(hs, cx - 30 if facing == "right" else cx + 18, apex - L + 30)
    ay = apex - L // 2
    if facing == "right":
        aw = hs.poly([(e1 - 4, ay - 14), (95, ay - 10), (95, ay + 12), (e1 - 4, ay + 14)])
        lamp = (88, ay + 16)
    else:
        aw = hs.poly([(0, ay - 10), (e0 + 4, ay - 14), (e0 + 4, ay + 14), (0, ay + 12)])
        lamp = (2, ay + 16)
    casting(lambda h: h.part(aw, lambda x, y: awning_colors[(y // 4) % 2], lambda x, y: 1.0))(hs)
    lantern(hs, *lamp)
    lived_in(hs, e0 + 6, e1 - 6, wall_top, base, seed)
    return save(hs, name)


BACKS = [lambda: ew_back("ew_back_tile", 176, tex(S.CONC, (150, 136, 108)), "tile", CLAY, 201),
         lambda: ew_back("ew_back_flat", 160, CONCW, "flat", (150, 150, 140), 202),
         lambda: ew_back("ew_back_tin", 192, tex(CORR, TIN_TEAL), "tin", TIN_RUST, 203)]
SIDES = [lambda: ew_side("ew_side_plaster_r", tex(S.CONC, (110, 112, 96)), (150, 82, 62), "right", ((150, 58, 46), (196, 184, 156)), 211),
         lambda: ew_side("ew_side_plaster_l", tex(S.CONC, (110, 112, 96)), (150, 82, 62), "left", ((150, 58, 46), (196, 184, 156)), 212),
         lambda: ew_side("ew_side_wood_r", PLANK, (90, 104, 112), "right", ((52, 80, 116), (180, 170, 150)), 213),
         lambda: ew_side("ew_side_wood_l", PLANK, (90, 104, 112), "left", ((52, 80, 116), (180, 170, 150)), 214)]

HOUSES = [ramen_machiya, narrow_tenement, corner_grocery, cinema, garage,
          bathhouse, family_house, izakaya_bar, stacked_patchwork, clock_shop]


def drop_shadow(im, k=0.6):
    """Bóng nhà đổ lên nền: nén dọc còn 35% rồi xiên sang phải (sáng trên-trái)."""
    w, h = im.size
    hs = int(h * 0.35)
    m = im.getchannel("A").resize((w, hs), Image.NEAREST)
    m = m.transform((w + int(k * hs), hs), Image.AFFINE, (1, k, -k * hs, 0, 1, 0), Image.NEAREST)
    sh = Image.new("RGBA", m.size, (10, 10, 22, 0))
    sh.putalpha(m.point(lambda a: 110 if a else 0))
    return sh


def preview(items, path, per_row=5, gap=12):
    """2 hàng × 5 nhà trên nền dirt_alley, Rook đứng cạnh nhà đầu mỗi hàng để so tỉ lệ, phóng 3×."""
    tile = Image.open(S.TILES / "dirt_alley.png").convert("RGBA")
    rows = [items[i:i + per_row] for i in range(0, len(items), per_row)]
    row_h = [max(im.height for _, im in r) + 16 for r in rows]
    W = max(sum(im.width + gap for _, im in r) for r in rows) + 60
    H = sum(row_h)
    bg = Image.new("RGBA", (W, H))
    for y in range(0, H, 32):
        for x in range(0, W, 32):
            bg.paste(tile, (x, y))
    rook = Image.open("Assets/BreakoutIsle/Art/Characters/RookCivilian/idle/idle.png").convert("RGBA").crop((0, 0, 64, 64))
    y = 0
    for r, rh in zip(rows, row_h):
        foot, x = y + rh - 6, 52
        for _, im in r:
            sh = drop_shadow(im)
            bg.alpha_composite(sh, (x, foot - sh.height + S.FOOT))
            x += im.width + gap
        x = 52
        bg.alpha_composite(rook, (-6, foot - 60))
        for _, im in r:
            bg.alpha_composite(im, (x, foot - im.height + S.FOOT))
            x += im.width + gap
        y += rh
    bg.resize((W * 3, H * 3), Image.NEAREST).save(path)


if __name__ == "__main__":
    only = {"--backs": BACKS, "--sides": SIDES, "--station": [police_station], "--butcher": [butcher_shop, meat_display], "--power": [power_plant]}
    picked = [only[a] for a in sys.argv[1:] if a in only]
    items = [f() for f in (sum(picked, []) if picked else HOUSES + BACKS + SIDES)]
    S.register(items)
    if not picked:
        preview(items, PREVIEW, per_row=6)
    for n, img in items:                                             # kích thước cho Editor/HouseRows.cs (ô, quanh pivot)
        l, t, r, _ = img.getbbox()
        print(f'["{n}"] = ({(img.width / 2 - l) / 32:.3f}f, {(r - img.width / 2) / 32:.3f}f, {(img.height - t - S.FOOT) / 32:.3f}f),')
