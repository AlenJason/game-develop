"""Nhà ổ chuột cho Level 07 (Map 3) — top-down 3/4: thấy MÁI (mặt trên, chiếm ~40% chiều cao) + MẶT TIỀN.

Style (Docs/_specs/art-style.md): bề mặt KHÔNG vẽ tay bằng nhiễu (lỗi F1 của props vẽ code) mà lấy pixel
từ chính các tile AI của City (corrugated_wall, brick_wall, wood_planks, concrete, warehouse_wall), nhuộm màu
theo độ sáng, rồi đánh sáng trên-trái theo khối: mái sáng nhất, mặt tiền tối hơn một bậc, bóng dưới mái
hắt, tối dần sát chân (AO). Viền 1 px (16,18,28). Đồ lặt vặt (thùng phuy, thùng gỗ) dán từ prop AI có sẵn.

python3 Tools/draw_slum_houses.py [preview.png]
"""
import json
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ENV = Path("Assets/BreakoutIsle/Art/Environment/City")
PROPS, TILES = ENV / "Props", ENV / "Tiles"
FOOT = 4
OUT = (16, 18, 28)
LIT = [(120, 78, 48), (196, 138, 74), (240, 190, 112), (255, 222, 156), (255, 240, 200)]
INTERIOR = (12, 14, 20)


# ------------------------------------------------------------------ texture từ tile AI
class Tex:
    def __init__(self, name, box=None, rot=False):
        im = Image.open(TILES / f"{name}.png").convert("RGB")
        if box:
            im = im.crop(box)
        if rot:
            im = im.transpose(Image.Transpose.ROTATE_90)
        self.px, self.w, self.h = im.load(), im.width, im.height
        self.mean = sum(lum(self.px[x, y]) for x in range(self.w) for y in range(self.h)) / (self.w * self.h)
        # Prop AI là mảng mịn ít nhiễu: trộn pixel gốc với bản trung bình 3×3 (lặp vòng) để giảm lấm tấm.
        raw = self.px
        self.soft = [[tuple(sum(raw[(x + i) % self.w, (y + j) % self.h][c] for i in (-1, 0, 1) for j in (-1, 0, 1)) / 9
                            for c in range(3)) for y in range(self.h)] for x in range(self.w)]

    def at(self, x, y, keep=0.4):
        r, m = self.px[x % self.w, y % self.h], self.soft[x % self.w][y % self.h]
        return tuple(r[c] * keep + m[c] * (1 - keep) for c in range(3))

    def tinted(self, x, y, color, contrast=1.0):
        k = 1 + (lum(self.at(x, y)) / self.mean - 1) * contrast
        return tuple(c * k for c in color)


def lum(c):
    return 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]


def mul(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3])


def noise(x, y, s, seed=707):
    def h(i, j):
        return random.Random(i * 92821 ^ j * 68917 ^ seed).random()
    i, j, fx, fy = x // s, y // s, (x % s) / s, (y % s) / s
    a, b, c, d = h(i, j), h(i + 1, j), h(i, j + 1), h(i + 1, j + 1)
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def blend(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


def lit(c, k):
    """Ánh sáng có HUE SHIFT (theo phân tích Eastward): tối đi thì ngả tím-xanh lạnh, sáng lên thì ngả vàng ấm,
    thay vì chỉ nhân độ sáng."""
    d = mul(c, k)
    if abs(k - 1) < 0.02:
        return d
    l = lum(d)
    tone = (l * 0.86, l * 0.86, l * 1.3) if k < 1 else (l * 1.16, l * 1.04, l * 0.78)
    return mul(blend(d, tone, min(0.38, abs(1 - k) * 0.9)), 1.0)


class Corr:
    """Tôn sóng như container_00: sóng rộng 6 px đổ sáng mềm, vân lấy nhẹ từ tile AI,
    gỉ chảy thành DÒNG dọc theo sóng (không chấm đều)."""
    PROFILE = (1.16, 1.1, 1.0, 0.9, 0.82, 0.96)
    RUST = (112, 70, 50)

    def __init__(self, base=(70, 84, 92), horizontal=False, rust=0.3):
        self.base, self.hz, self.rust = base, horizontal, rust
        self.tile = Tex("corrugated_wall", (0, 8, 32, 32), rot=horizontal)
        self.mean = 1.0

    def shade(self, x, y, base):
        u, v = (y, x) if self.hz else (x, y)
        k = self.PROFILE[u % 6] * (1 + (lum(self.tile.at(x, y)) / self.tile.mean - 1) * 0.3)
        c = mul(base, k)
        n = noise(u // 3 * 5, v, 13) * 0.8 + 0.2 * noise(u, v, 4)
        if n > 1 - self.rust:
            c = blend(c, mul(self.RUST, k), min(0.75, (n - 1 + self.rust) / self.rust * 1.4))
        return c

    def at(self, x, y):
        return self.shade(x, y, self.base)

    def tinted(self, x, y, color, contrast=1.0):
        return self.shade(x, y, color)


CORR = Corr()
CORR_H = Corr(horizontal=True)
BRICK = Tex("brick_wall", (0, 8, 32, 32))
WOOD = Tex("wood_planks")
WOOD_V = Tex("wood_planks", rot=True)
CONC = Tex("concrete")
STAIN = Tex("warehouse_wall", (0, 10, 32, 32))

TIN_RED, TIN_TEAL, TIN_RUST = (108, 62, 56), (76, 98, 94), (110, 76, 58)
TARP = (52, 80, 116)


class House:
    def __init__(self, w, h):
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.px, self.w, self.h = self.img.load(), w, h

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = tuple(int(v) for v in c[:3]) + (255,)

    def get(self, x, y):
        return self.px[x, y] if 0 <= x < self.w and 0 <= y < self.h else (0, 0, 0, 0)

    def poly(self, pts):
        m = Image.new("1", (self.w, self.h), 0)
        ImageDraw.Draw(m).polygon(pts, fill=1)
        mp = m.load()
        return {(x, y) for y in range(self.h) for x in range(self.w) if mp[x, y]}

    def rect(self, x0, y0, x1, y1):
        return {(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}

    def part(self, cells, color, light=lambda x, y: 1.0, outline=True, rim=True):
        """Tô khối: màu từ texture × ánh sáng; rìa trên/trái sáng 1 px, viền tối."""
        s = set(cells)
        for x, y in s:
            edge = any(n not in s for n in ((x, y - 1), (x, y + 1), (x - 1, y), (x + 1, y)))
            if outline and edge:
                self.put(x, y, blend(lit(color(x, y), 0.45), OUT, 0.4))
                continue
            k = light(x, y)
            if rim and ((x, y - 2) not in s or (x - 2, y) not in s):
                k *= 1.22
            elif rim and ((x, y + 2) not in s or (x + 2, y) not in s):
                k *= 0.8
            self.put(x, y, lit(color(x, y), k))
        return s

    def darken(self, cells, k):
        for x, y in cells:
            p = self.get(x, y)
            if p[3] and p[:3] != OUT:
                self.put(x, y, lit(p, k))

    def beam(self, x0, y0, x1, y1, t, tone=1.0):
        """Thanh gỗ xoay: vân gỗ chạy dọc thanh (lấy mẫu wood_planks theo trục thanh)."""
        dx, dy = x1 - x0, y1 - y0
        n = math.hypot(dx, dy)
        ux, uy = dx / n, dy / n
        ox, oy = -uy * t / 2, ux * t / 2
        cells = self.poly([(x0 + ox, y0 + oy), (x1 + ox, y1 + oy), (x1 - ox, y1 - oy), (x0 - ox, y0 - oy)])

        def col(x, y):
            a = (x - x0) * ux + (y - y0) * uy
            b = (x - x0) * -uy + (y - y0) * ux
            return mul(WOOD.at(int(a), int(b + t) + 2), 1.15 * tone)
        return self.part(cells, col)

    def paste(self, prop, x, y):
        im = Image.open(PROPS / f"{prop}.png").convert("RGBA")
        im = im.crop(im.getbbox())
        self.img.alpha_composite(im, (x, y - im.height))

    def save(self, name):
        a = [[self.px[x, y][3] for y in range(self.h)] for x in range(self.w)]
        for y in range(self.h):
            for x in range(self.w):
                if a[x][y] and any(not (0 <= x + i < self.w and 0 <= y + j < self.h) or not a[x + i][y + j]
                                   for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    self.px[x, y] = OUT + (255,)
                    a[x][y] = 2                                 # đánh dấu viền ngoài
        # Viền 2 lớp như prop AI: ngay trong viền đen là 1 px màu tối cùng tông (~50% độ sáng).
        for y in range(self.h):
            for x in range(self.w):
                if a[x][y] == 255 and any(0 <= x + i < self.w and 0 <= y + j < self.h and a[x + i][y + j] == 2
                                          for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    c = self.px[x, y]
                    if c[:3] != OUT:
                        self.px[x, y] = tuple(int(v) for v in lit(c, 0.5 if (y and a[x][y - 1] != 2) or x == 0 else 0.62)) + (255,)
        # Khóa bảng màu ~40 màu/căn (median cut, không dither) để bề mặt thành CỤM màu thay vì lấm tấm; viền giữ nguyên.
        alpha = self.img.getchannel("A")
        outline = [(x, y) for y in range(self.h) for x in range(self.w) if self.px[x, y][:3] == OUT and self.px[x, y][3]]
        rgb = self.img.convert("RGB").quantize(40, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
        self.img = rgb.convert("RGBA")
        self.img.putalpha(alpha)
        self.px = self.img.load()
        for x, y in outline:
            self.px[x, y] = OUT + (255,)
        self.img.save(PROPS / f"{name}.png")
        return name, self.img


# ------------------------------------------------------------------ chi tiết dùng chung
def wall_light(top, bottom, eave=7):
    """Mặt tiền: tối hơn mái 1 bậc; bóng mái hắt xuống `eave` px đầu; tối dần 8 px sát chân."""
    def f(x, y):
        k = 0.9 - 0.14 * x / 160                                    # sáng trái, tối phải
        if y < top + eave:
            k *= 0.55 + 0.45 * (y - top) / eave
        if y > bottom - 8:
            k *= 1 - 0.35 * (y - (bottom - 8)) / 8
        return k
    return f


def roof_light(top, bottom):
    return lambda x, y: 1.22 - 0.3 * (y - top) / max(1, bottom - top) - 0.14 * (x / 160)


def eave(h, x0, x1, y):
    """Mép mái trước: dải tôn dày nhìn từ trước (sáng trên, tối dưới)."""
    for x in range(x0, x1 + 1):
        h.put(x, y, OUT)
        h.put(x, y + 1, mul(CORR.at(x, 3), 1.25))
        h.put(x, y + 2, mul(CORR.at(x, 4), 0.75))
        h.put(x, y + 3, OUT)


def glow(h, cx, cy, r, color=(255, 186, 110), strength=0.55):
    """Ánh đèn trong nhà hắt ra tường quanh cửa sổ (cảnh đêm như ảnh mẫu)."""
    for y in range(cy - r, cy + r + 1):
        for x in range(cx - r - 4, cx + r + 5):
            d = math.hypot((x - cx) * 0.8, y - cy) / r
            p = h.get(x, y)
            if d < 1 and p[3] and p[:3] != OUT:
                h.put(x, y, blend(p, color, strength * (1 - d) ** 1.6))


def window(h, x0, y0, x1, y1, lit=True, bars=False, curtain=None):
    if lit:
        glow(h, (x0 + x1) // 2, (y0 + y1) // 2, max(x1 - x0, y1 - y0) + 6)
    h.part(h.rect(x0 - 3, y0 - 3, x1 + 3, y1 + 4), lambda x, y: WOOD.at(x, y), lambda x, y: 1.05)
    for y in range(y0, y1 + 1):
        t = (y - y0) / max(1, y1 - y0)
        for x in range(x0, x1 + 1):
            if lit:
                c = LIT[4] if t < 0.15 else LIT[3] if t < 0.5 else LIT[2] if t < 0.85 else LIT[1]
                if (x - x0) + (y - y0) in (3, 4, 9):
                    c = LIT[4]                                       # vệt phản chiếu chéo
            else:
                c = (24, 32, 44) if t < 0.5 else (18, 24, 34)
            h.put(x, y, c)
    if curtain:
        for y in range(y0, y1 + 1):
            for x in range(x0, x0 + (x1 - x0) // 2 + 1):
                h.put(x, y, mul(curtain, 0.75 if (x - x0) % 3 == 2 else 1.0 - 0.25 * (y - y0) / (y1 - y0)))
    cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
    for x in range(x0, x1 + 1):
        h.put(x, cy, mul(WOOD.at(x, 1), 0.8))
    for y in range(y0, y1 + 1):
        h.put(cx, y, mul(WOOD.at(1, y), 0.8))
    if bars:
        for x in range(x0 + 1, x1, 3):
            for y in range(y0, y1 + 1):
                h.put(x, y, (40, 46, 54) if y > y0 else (90, 98, 106))
    for x in range(x0 - 3, x1 + 4):                                 # bậu cửa sáng
        h.put(x, y1 + 2, mul(WOOD.at(x, 5), 1.35))


def tarp_door(h, x0, y0, x1, y1, color=TARP):
    h.part(h.rect(x0, y0, x1, y1), lambda x, y: mul(color, (0.78, 1.0, 1.12, 0.95, 0.7, 0.85)[(x - x0) % 6]),
           lambda x, y: 1.0 - 0.3 * (y - y0) / (y1 - y0))
    for x in range(x0 + 1, x1, 6):                                  # gấu rèm rách
        h.put(x, y1, INTERIOR); h.put(x + 1, y1 - 1, INTERIOR)
    h.part(h.rect(x0 - 3, y0 - 3, x1 + 3, y0), lambda x, y: (70, 74, 80))   # thanh treo


def tire(h, cx, cy, r=7):
    ring = {(x, y) for x in range(cx - r - 1, cx + r + 2) for y in range(cy - r, cy + r + 1)
            if 0.38 < ((x - cx) / (r + 0.5)) ** 2 + ((y - cy) / (r * 0.75)) ** 2 <= 1}
    h.part(ring, lambda x, y: (52, 54, 60) if y < cy else (34, 36, 42))


def rock(h, x, y, w):
    h.part(h.poly([(x, y + 3), (x + 2, y), (x + w - 2, y), (x + w, y + 3), (x + w - 1, y + 6), (x + 1, y + 6)]),
           lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.1 if Y < y + 3 else 0.8)


def patch(h, pts, color, top=0, bottom=99):
    cells = h.poly(pts)
    ox = random.Random(len(pts) + pts[0][0]).randrange(32)
    h.part(cells, lambda x, y: CORR.tinted(x + ox, y, color, 1.2), roof_light(top, bottom))
    for x, y in cells:                                              # tấm vá đè lên: bóng 1 px xuống tấm dưới
        if (x, y + 1) not in cells and (x, y + 2) not in cells:
            p = h.get(x, y + 2)
            if p[3]:
                h.put(x, y + 2, mul(p, 0.6))



# ------------------------------------------------------------------ dấu vết sinh hoạt ("lived-in", theo phân tích Eastward)
def drips(h, x0, x1, y, seed, n=6):
    """Vệt ố chảy dọc dưới mép mái / cục máy: cụm 1–2 px, tối ngả lạnh, nhạt dần."""
    r = random.Random(seed)
    for _ in range(n):
        x, ln = r.randint(x0 + 3, x1 - 3), r.randint(6, 18)
        for i in range(ln):
            for dx in (0, 1) if i < ln * 0.6 else (0,):
                p = h.get(x + dx, y + i)
                if p[3] and p[:3] != OUT:
                    h.put(x + dx, y + i, lit(p, 0.78 + 0.18 * i / ln))


def moss_base(h, x0, x1, y):
    """Rêu mọc chân tường: cụm xanh rêu cao 1–4 px, đỉnh sáng hơn."""
    ramp = [(34, 54, 44), (48, 76, 52), (70, 100, 60)]
    for x in range(x0, x1 + 1):
        hgt = int(noise(x, 3, 6) * 5) - 1
        for i in range(max(0, hgt)):
            p = h.get(x, y - i)
            if p[3] and p[:3] != OUT:
                h.put(x, y - i, ramp[min(2, (hgt - i) // 2)] if i < hgt - 1 else ramp[2])


def pipe(h, x, y0, y1):
    """Ống thoát nước 3 px có đai giữ."""
    h.part(h.rect(x, y0, x + 3, y1), lambda X, Y: (104, 112, 120) if X < x + 2 else (66, 72, 82), rim=False)
    for y in range(y0 + 8, y1, 14):
        for X in range(x - 1, x + 5):
            h.put(X, y, OUT); h.put(X, y + 1, (52, 56, 64))


def poster(h, x, y, w, hh, color, seed):
    """Poster dán tường: giấy ố, mảng hình trừu tượng (không có chữ đọc được), góc rách."""
    r = random.Random(seed)
    paper = (196, 182, 150)
    h.part(h.rect(x, y, x + w, y + hh), lambda X, Y: paper if (X + Y) % 9 else (176, 160, 128), lambda X, Y: 0.9)
    h.part(h.rect(x + 2, y + 2, x + w - 2, y + hh // 2 + 1), lambda X, Y: color, lambda X, Y: 1.0)
    for i in range(3):                                              # vạch "chữ" giả
        yy = y + hh // 2 + 3 + i * 2
        if yy < y + hh - 1:
            for X in range(x + 2, x + 2 + r.randint(w // 3, w - 3)):
                h.put(X, yy, (90, 70, 60))
    h.put(x + w - 1, y + hh - 1, lit(paper, 0.6)); h.put(x + w - 2, y + hh - 1, lit(paper, 0.6))


def ac_unit(h, x, y):
    """Cục nóng điều hòa: hộp xám, lưới tản nhiệt, quạt tối, vệt nước chảy xuống tường."""
    h.part(h.rect(x, y, x + 18, y + 12), lambda X, Y: (128, 134, 136) if Y < y + 3 else (100, 106, 110))
    for Y in range(y + 3, y + 11, 2):
        for X in range(x + 2, x + 8):
            h.put(X, Y, (64, 70, 76))
    h.part({(X, Y) for X in range(x + 9, x + 17) for Y in range(y + 2, y + 11) if (X - x - 13) ** 2 + (Y - y - 6) ** 2 <= 14},
           lambda X, Y: (40, 44, 52))
    drips(h, x + 6, x + 12, y + 13, x * 7 + y, n=2)


def sign_board(h, x, y, w, hh, color=(170, 54, 44)):
    """Biển hiệu dọc kiểu khu phố cũ: khung tối, nền màu, 'ký tự' là cụm khối (không đọc được), hắt sáng neon."""
    glow(h, x + w // 2, y + hh // 2, hh // 2 + 6, (255, 120, 90), 0.35)
    h.part(h.rect(x, y, x + w, y + hh), lambda X, Y: color, lambda X, Y: 1.05 - 0.2 * (Y - y) / hh)
    r = random.Random(x * 31 + y)
    for g in range(3):
        gy = y + 3 + g * (hh - 4) // 3
        for _ in range(4):
            gx, gw, gh = x + 2 + r.randint(0, w - 6), r.randint(2, 4), r.randint(1, 3)
            for X in range(gx, min(x + w - 1, gx + gw)):
                for Y in range(gy, min(y + hh - 1, gy + gh)):
                    h.put(X, Y, (240, 222, 180))


def trash_bag(h, x, y):
    """Túi rác buộc túm ở chân tường."""
    h.part({(X, Y) for X in range(x, x + 15) for Y in range(y - 11, y + 1) if ((X - x - 7) / 7.5) ** 2 + ((Y - y + 5) / 6) ** 2 <= 1},
           lambda X, Y: (62, 76, 68), lambda X, Y: 1.35 if Y < y - 6 and X < x + 7 else 0.9)
    h.part(h.rect(x + 6, y - 14, x + 9, y - 10), lambda X, Y: (78, 94, 84))


def plant(h, x, y):
    """Chậu cây: chậu đất nung + cụm lá."""
    h.part(h.poly([(x, y - 6), (x + 9, y - 6), (x + 8, y), (x + 1, y)]), lambda X, Y: (140, 80, 56), lambda X, Y: 1.0)
    h.part({(X, Y) for X in range(x - 2, x + 12) for Y in range(y - 15, y - 5)
            if ((X - x - 4.5) / 6.5) ** 2 + ((Y - y + 10) / 5) ** 2 <= 1 and noise(X, Y, 3) > 0.25},
           lambda X, Y: (60, 104, 66) if noise(X * 2, Y * 2, 3) > 0.5 else (44, 80, 54), lambda X, Y: 1.15 if Y < y - 10 else 0.9)

# ===================================================================== nhà
def shack_tin():
    """Chòi tôn một gian: mái tôn dốc ra trước vá nhiều tấm, đá + lốp chặn mái, ống khói lò;
    tường tôn gỉ, rèm bạt làm cửa, cửa sổ sáng đèn, thùng phuy trước nhà."""
    h = House(160, 160)
    rt, rb, base = 22, 86, 155
    h.part(h.rect(16, rb, 144, base), lambda x, y: CORR.at(x, y), wall_light(rb, base))
    h.part(h.rect(98, rb + 14, 128, base - 14), lambda x, y: CORR.tinted(x + 9, y, TIN_RED, 1.2),
           wall_light(rb, base, 0))                                     # tấm tôn đỏ vá tường
    tarp_door(h, 30, rb + 22, 56, base - 1)
    window(h, 70, rb + 22, 88, rb + 38)
    h.part(h.rect(112, 4, 119, 40), lambda x, y: (96, 104, 112) if x < 115 else (66, 72, 80))   # ống khói lò
    h.part(h.rect(108, 2, 123, 7), lambda x, y: (84, 92, 100))
    h.part(h.poly([(14, rt), (146, rt), (154, rb), (6, rb)]), lambda x, y: CORR.at(x, y), roof_light(rt, rb))
    patch(h, [(60, rt + 4), (100, rt + 2), (104, rt + 34), (62, rt + 36)], TIN_RED, rt, rb)
    patch(h, [(16, rt + 30), (52, rt + 28), (54, rb - 2), (12, rb - 2)], TIN_TEAL, rt, rb)
    patch(h, [(108, rt + 38), (146, rt + 36), (150, rb - 2), (110, rb - 2)], TIN_RUST, rt, rb)
    for x, y, w in ((26, rt + 10, 9), (76, rt + 42, 8), (122, rt + 20, 9), (34, rt + 46, 7)):
        rock(h, x, y, w)
    tire(h, 92, rt + 50)
    eave(h, 6, 154, rb)
    drips(h, 16, 144, rb + 4, 11)
    poster(h, 59, rb + 46, 7, 12, (66, 96, 120), 1)
    pipe(h, 138, rb + 4, base - 2)
    moss_base(h, 16, 144, base - 1)
    trash_bag(h, 17, base - 1)
    h.paste("oil_drum_00", 126, base + 1)
    return h.save("slum_shack_tin")


def hut_stilts():
    """Chòi ván kê cột, mái chữ A: thấy mái sau (hẹp, sáng) + nóc + mái trước (rộng);
    vách ván, gầm nhà tối giữa các cột tách nhà khỏi mặt đất, bậc gỗ lên cửa."""
    h = House(160, 192)
    ridge, rb, floor, base = 40, 98, 160, 187
    h.part(h.rect(18, floor, 142, base - 2), lambda x, y: INTERIOR, rim=False)
    for x in (20, 54, 102, 136):
        h.part(h.rect(x, floor, x + 5, base), lambda X, Y: WOOD_V.at(X, Y), lambda X, Y, x=x: 1.1 if X < x + 2 else 0.8)
    h.beam(24, floor + 4, 54, base - 4, 4, 0.8)
    h.beam(136, floor + 4, 106, base - 4, 4, 0.8)
    h.part(h.rect(18, rb, 142, floor), lambda x, y: WOOD.at(x, y), wall_light(rb, floor))
    h.part(h.rect(14, floor - 2, 146, floor + 3), lambda x, y: WOOD.at(x, y + 7))
    h.part(h.rect(68, rb + 16, 90, floor - 3), lambda x, y: WOOD_V.at(x, y), lambda x, y: 0.75)   # cửa ván dọc
    h.put(86, rb + 38, LIT[3]); h.put(86, rb + 39, OUT)
    window(h, 30, rb + 20, 50, rb + 36)
    window(h, 108, rb + 20, 128, rb + 36)
    for i, y in enumerate((floor + 4, floor + 11, floor + 18)):                 # bậc thang
        h.part(h.rect(66 - 2 * i, y, 92 + 2 * i, y + 5), lambda x, yy: WOOD.at(x, yy + 3), lambda x, yy: 1.05)
    h.part(h.poly([(18, 18), (142, 18), (148, ridge), (12, ridge)]),
           lambda x, y: CORR_H.tinted(x, y, TIN_RUST, 1.1), lambda x, y: 1.22)    # mái sau
    h.part(h.poly([(12, ridge), (148, ridge), (156, rb), (4, rb)]), lambda x, y: CORR.tinted(x, y, TIN_RUST, 1.1),
           roof_light(ridge, rb))                                                 # mái trước
    patch(h, [(96, ridge + 8), (130, ridge + 6), (134, rb - 6), (98, rb - 4)], (88, 96, 104), ridge, rb)
    h.part(h.rect(10, ridge - 3, 150, ridge + 2), lambda x, y: (150, 104, 70) if y < ridge else (100, 66, 46))
    rock(h, 40, ridge + 20, 9)
    rock(h, 108, ridge + 26, 8)
    eave(h, 4, 156, rb)
    drips(h, 18, 142, rb + 4, 12)
    poster(h, 94, rb + 30, 8, 12, (150, 70, 52), 2)
    pipe(h, 136, rb + 4, floor - 2)
    moss_base(h, 14, 146, base)
    return h.save("slum_hut_stilts")


def house_twostorey():
    """Nhà hai tầng chắp vá: mái bằng bê tông có lan can, bồn nước, lốp, dây phơi trên sân thượng;
    tầng trên tôn xanh + ván, tầng trệt gạch có cửa cuốn và mái hiên sọc (tiệm tạp hóa)."""
    h = House(160, 224)
    rt, rb, mid, base = 30, 92, 150, 219
    h.part(h.rect(18, mid, 142, base), lambda x, y: BRICK.at(x, y), wall_light(mid, base, 4))
    h.part(h.rect(26, mid + 20, 72, base), lambda x, y: CORR_H.at(x, y), lambda x, y: 0.9 - 0.2 * (y - mid - 20) / 50)
    h.part(h.rect(26, base - 8, 72, base), lambda x, y: INTERIOR, rim=False)
    for x in range(28, 71):
        h.put(x, base - 7, LIT[1])
    window(h, 92, mid + 24, 130, mid + 42, bars=True)
    h.part(h.poly([(20, mid + 4), (140, mid + 4), (144, mid + 16), (16, mid + 16)]),
           lambda x, y: ((176, 60, 48), (206, 198, 180))[(x // 8) % 2], lambda x, y: 1.1 - 0.25 * (y - mid - 4) / 12)
    for x in range(16, 139, 8):                                      # mép hiên răng cưa
        h.put(x + 3, mid + 17, OUT); h.put(x + 4, mid + 17, OUT); h.put(x + 4, mid + 18, OUT)
    h.part(h.rect(14, rb, 84, mid - 4), lambda x, y: WOOD.at(x, y), wall_light(rb, mid - 4))
    h.part(h.rect(82, rb, 146, mid - 4), lambda x, y: CORR.tinted(x, y, TIN_TEAL, 1.1), wall_light(rb, mid - 4))
    h.part(h.rect(10, mid - 4, 150, mid + 1), lambda x, y: CONC.at(x, y), lambda x, y: 1.05)
    window(h, 30, rb + 18, 52, rb + 38)
    window(h, 100, rb + 18, 128, rb + 38, lit=False, curtain=(170, 58, 46))
    h.part(h.rect(10, rt, 150, rb), lambda x, y: STAIN.at(x, y), roof_light(rt, rb))       # mái bằng + lan can
    h.part(h.rect(18, rt + 6, 142, rb - 4), lambda x, y: mul(CONC.at(x, y), 0.8), roof_light(rt, rb), rim=False)
    for x in range(18, 143):                                         # lan can hắt bóng xuống sàn mái
        h.put(x, rt + 6, OUT); h.put(x, rt + 7, mul(h.get(x, rt + 7), 0.6))
    for y in range(rt + 6, rb - 3):
        h.put(18, y, OUT); h.put(19, y, mul(h.get(19, y), 0.6)); h.put(142, y, OUT)
    cx, top = 118, 4                                                 # bồn nước nhựa xanh
    h.part(h.rect(104, top + 6, 132, rt + 30),
           lambda x, y: mul((60, 98, 150), (0.8, 1.15, 1.0, 0.85, 0.65)[min(4, (x - 104) // 6)]))
    h.part({(x, y) for x in range(104, 133) for y in range(top, top + 13)
            if ((x - cx) / 14.5) ** 2 + ((y - top - 6) / 6.5) ** 2 <= 1}, lambda x, y: (96, 136, 184))
    h.part({(x, y) for x in range(112, 125) for y in range(top + 3, top + 10)
            if ((x - cx) / 6.5) ** 2 + ((y - top - 6) / 3.5) ** 2 <= 1}, lambda x, y: (70, 108, 156))
    tire(h, 40, rt + 26)
    tire(h, 58, rt + 40)
    for x in range(26, 100):                                         # dây phơi trên sân thượng
        h.put(x, rt + 16 + int(4 * math.sin((x - 26) / 74 * math.pi)), OUT)
    for x0, c in ((70, (206, 198, 180)), (82, (110, 140, 96)), (92, (196, 166, 92))):
        y0 = rt + 17 + int(4 * math.sin((x0 + 4 - 26) / 74 * math.pi))
        h.part(h.rect(x0, y0, x0 + 7, y0 + 10), lambda x, y, c=c: c, lambda x, y, y0=y0: 1.1 - 0.3 * (y - y0) / 10)
    for x in range(10, 151):                                         # gờ mái bằng
        h.put(x, rb, OUT); h.put(x, rb + 1, mul(CONC.at(x, 2), 1.2)); h.put(x, rb + 2, mul(CONC.at(x, 3), 0.7))
    h.darken(h.rect(14, rb + 3, 146, rb + 8), 0.65)
    h.paste("oil_drum_00", 134, base + 1)
    sign_board(h, 76, mid + 22, 11, 26)
    ac_unit(h, 62, rb + 20)
    drips(h, 14, 146, rb + 4, 13)
    plant(h, 16, mid - 4); plant(h, 132, mid - 4)
    moss_base(h, 18, 142, base - 1)
    trash_bag(h, 78, base - 1)
    return h.save("slum_house_twostorey")


def shack_collapsed():
    """Chòi sập: mái thủng một mảng (thấy kèo gãy và ruột nhà tối), góc phải mái sụp xuống đất,
    một thanh gỗ chống chéo đỡ mép mái, vách phải đổ, bạt che tạm, đống ván + gạch vụn."""
    h = House(192, 160)
    rt, rb, base = 22, 86, 155
    h.part(h.poly([(16, rb), (110, rb), (118, rb + 22), (128, rb + 14), (140, rb + 40), (150, base), (16, base)]),
           lambda x, y: WOOD.at(x, y), wall_light(rb, base))
    h.part(h.rect(28, rb + 20, 52, base), lambda x, y: INTERIOR, rim=False)
    h.part(h.rect(25, rb + 16, 55, rb + 20), lambda x, y: WOOD.at(x, y + 3), lambda x, y: 1.1)
    h.part(h.poly([(62, rb + 14), (112, rb + 26), (120, base - 10), (66, base - 6)]),
           lambda x, y: mul(TARP, 1.0 if (x + y // 2) % 9 else 0.75), lambda x, y: 1.05 - 0.3 * (y - rb) / 60)
    h.part(h.poly([(14, rt), (110, rt), (114, rb), (6, rb)]), lambda x, y: CORR.at(x, y), roof_light(rt, rb))
    patch(h, [(20, rt + 30), (56, rt + 28), (58, rb - 2), (16, rb - 2)], TIN_RED, rt, rb)
    r = random.Random(4)                                            # lỗ thủng rách lởm chởm (răng cưa ngẫu nhiên)
    hole = h.poly([(80 + math.cos(a) * rr * 20, rt + 26 + math.sin(a) * rr * 16)
                   for a, rr in ((i / 22 * 2 * math.pi, r.uniform(0.55, 1.0) if i % 2 else r.uniform(0.9, 1.15))
                                 for i in range(22))])
    h.part(hole, lambda x, y: mul((22, 24, 30), 1.0 + 0.6 * max(0, 1 - abs(y - rt - 30) / 8) * (x > 78)), rim=False,
           outline=False)                                           # ruột nhà tối, vệt sáng lọt xuống sàn
    h.beam(58, rt + 32, 100, rt + 16, 4, 0.95)                       # kèo gãy chĩa lên
    h.beam(74, rt + 8, 86, rt + 42, 3, 0.85)
    h.beam(66, rt + 14, 90, rt + 26, 3, 0.7)
    for x, y in hole:                                               # mép rách: tôn bật lên sáng
        if (x, y - 1) not in hole and (x, y - 2) not in hole:
            h.put(x, y - 1, (150, 160, 168))
    rock(h, 30, rt + 10, 8)
    eave(h, 6, 114, rb)
    h.part(h.poly([(110, rt), (150, rt + 6), (186, base - 30), (170, base - 12), (114, rb)]),
           lambda x, y: CORR.at(x, y), lambda x, y: 0.98 - 0.35 * (y - rt) / (base - rt))   # mảng mái sụp
    h.darken(h.poly([(116, rb + 2), (168, base - 10), (150, base - 6), (118, rb + 14)]), 0.55)
    h.beam(150, base - 4, 120, rb - 18, 7)                           # thanh gỗ chống chéo
    h.part(h.rect(114, rb - 22, 128, rb - 17), lambda x, y: WOOD.at(x, y + 4), lambda x, y: 1.2)
    h.beam(124, base - 6, 186, base - 16, 5, 0.9)                     # đống vụn
    h.beam(140, base, 176, base - 24, 4, 0.85)
    for x, y, w in ((128, base - 10, 8), (150, base - 14, 7), (166, base - 6, 8), (178, base - 12, 7)):
        h.part(h.poly([(x, y + 3), (x + 1, y), (x + w, y), (x + w, y + 5), (x, y + 6)]),
               lambda X, Y: BRICK.at(X, Y + 2), lambda X, Y: 1.1)
    h.part(h.poly([(156, base - 20), (184, base - 26), (188, base - 14), (160, base - 8)]),
           lambda x, y: CORR.tinted(x, y, TIN_RED, 1.2), lambda x, y: 0.9)
    drips(h, 16, 108, rb + 4, 14)
    moss_base(h, 12, 150, base - 1)
    plant(h, 168, base - 18)                                         # cây dại mọc trên đống đổ nát
    return h.save("slum_shack_collapsed")



# ===================================================================== nhà quay ngang + lưng nhà
def side_house(name, wall, roof_color, facing, w=96, h=192, seed=0):
    """Nhà quay NGANG (nóc chạy bắc–nam) cho dãy hai bên phòng. Góc 3/4 chỉ thấy: hai mái dốc trái/phải nhìn từ trên
    (mái trái hứng sáng, mái phải tối), đầu hồi + tường phía nam ở dưới. Mặt nhà hướng vào phòng không nhìn thấy, nên
    báo hướng bằng mái hiên bạt + đèn treo nhô ra phía `facing` ("left"/"right"). Sáng trên-trái giữ nguyên (không lật)."""
    hs = House(w, h)
    base, wall_top, apex, L = h - 5, h - 68, h - 96, 88
    cx, e0, e1 = w // 2, 4, w - 5
    # tường phía nam + đầu hồi
    hs.part(hs.rect(e0 + 6, wall_top, e1 - 6, base), wall, wall_light(wall_top, base, 5))
    hs.part(hs.poly([(e0 + 6, wall_top), (cx, apex + 6), (e1 - 6, wall_top)]),
            lambda x, y: WOOD_V.at(x + seed, y), lambda x, y: 0.82)
    window(hs, cx - 9, wall_top + 14, cx + 9, wall_top + 28, lit=seed % 2 == 0)
    hs.part(hs.rect(cx - 3, apex + 18, cx + 3, apex + 24), lambda x, y: INTERIOR, rim=False)   # lỗ thông gió đầu hồi
    # hai mái dốc, sóng tôn chạy theo dốc (song song mép nam của mái)
    tin = Corr(horizontal=True, rust=0.35)
    slope = (wall_top + 4 - apex) / (cx - e0)
    left = hs.poly([(e0, wall_top + 4), (cx, apex), (cx, apex - L), (e0, wall_top + 4 - L)])
    right = hs.poly([(cx, apex), (e1, wall_top + 4), (e1, wall_top + 4 - L), (cx, apex - L)])
    hs.part(left, lambda x, y: tin.shade(x, int(y + (x - e0) * slope), roof_color),
            lambda x, y: 1.18 - 0.12 * (y - (apex - L)) / (L + 40))
    hs.part(right, lambda x, y: tin.shade(x, int(y - (x - cx) * slope), roof_color),
            lambda x, y: 0.68 - 0.08 * (y - (apex - L)) / (L + 40))
    for k in (1, 2, 3):                                              # mối nối tấm tôn: đọc ra mái DÀI theo bắc–nam
        for x in range(e0 + 2, e1 - 1):
            yy = (wall_top + 4 - (x - e0) * slope if x < cx else apex + (x - cx) * slope) - k * L // 4 - (k * 3) % 5
            p0 = hs.get(x, int(yy))
            if p0[3] and p0[:3] != OUT:
                hs.put(x, int(yy), mul(p0, 0.55)); hs.put(x, int(yy) - 1, mul(hs.get(x, int(yy) - 1), 1.18))
    for y in range(apex - L, apex + 1):                              # nóc (chụp nóc sáng)
        hs.put(cx - 1, y, mul(roof_color, 1.5)); hs.put(cx, y, mul(roof_color, 1.3)); hs.put(cx + 1, y, OUT)
    r = random.Random(seed)
    for _ in range(3):                                               # đá chặn mái
        yy = r.randint(apex - L + 14, apex - 16)
        rock(hs, r.randint(e0 + 6, cx - 14) if r.random() < 0.5 else r.randint(cx + 4, e1 - 14), yy, 7)
    # mái hiên bạt nhô ra phía mặt nhà + đèn treo
    ay = apex - L // 2
    if facing == "right":
        aw = hs.poly([(e1 - 4, ay - 14), (w - 1, ay - 10), (w - 1, ay + 12), (e1 - 4, ay + 14)])
        lamp = (w - 6, ay + 16)
    else:
        aw = hs.poly([(0, ay - 10), (e0 + 4, ay - 14), (e0 + 4, ay + 14), (0, ay + 12)])
        lamp = (5, ay + 16)
    hs.part(aw, lambda x, y: mul(TARP if seed % 2 else (150, 58, 46), 1.0 if (y // 4) % 2 else 0.8), lambda x, y: 0.95)
    hs.part(hs.rect(lamp[0] - 2, lamp[1], lamp[0] + 2, lamp[1] + 4), lambda x, y: LIT[3], rim=False)
    glow(hs, lamp[0], lamp[1] + 2, 9)
    poster(hs, 14, wall_top + 26, 8, 12, (150, 70, 52) if seed % 2 else (66, 96, 120), seed)
    pipe(hs, e1 - 12, wall_top + 2, base - 2)
    moss_base(hs, e0 + 6, e1 - 6, base - 1)
    trash_bag(hs, cx + 12, base - 1)
    return hs.save(name)


def back_house(name, wall, roof_color, w=160, h=160, seed=0):
    """LƯNG nhà cho dãy phía nam phòng (mặt tiền quay đi). Thấy mái dốc ra xa (tối, ngắn vì nghiêng khỏi camera),
    chỗ gãy mái ở dưới, tường hậu trơn: không cửa chính, chỉ ô thoáng nhỏ, ống thoát nước, cục máy, đồ chất đống."""
    hs = House(w, h)
    rt, rb, base = 22, 64, h - 5
    hs.part(hs.rect(14, rb, w - 15, base), wall, wall_light(rb, base, 5))
    hs.part(hs.poly([(10, rt), (w - 11, rt), (w - 5, rb), (4, rb)]),
            lambda x, y: CORR.tinted(x + seed, y, roof_color), lambda x, y: 0.84 - 0.12 * (y - rt) / (rb - rt) - 0.06 * x / w)
    for x in range(10, w - 10):                                      # mép mái xa (sau) có viền sáng mảnh
        hs.put(x, rt + 1, mul(roof_color, 1.25))
    eave(hs, 4, w - 5, rb)
    r = random.Random(seed)
    for i in range(max(1, (w - 40) // 60)):                          # ô thoáng nhỏ trên cao
        x0 = 30 + i * 64 + r.randint(-6, 6)
        window(hs, x0, rb + 16, x0 + 12, rb + 24, lit=r.random() < 0.5)
    px = w - 30                                                      # ống thoát nước
    hs.part(hs.rect(px, rb + 2, px + 3, base), lambda x, y: (84, 92, 100) if x < px + 2 else (54, 60, 68))
    hs.part(hs.rect(40, base - 22, 64, base - 6), lambda x, y: (96, 104, 108) if y < base - 18 else (70, 76, 82))  # cục máy
    for yy in range(base - 20, base - 7, 3):
        for xx in range(43, 62):
            hs.put(xx, yy, (40, 44, 50))
    drips(hs, 14, w - 15, rb + 4, seed + 20)
    poster(hs, min(70, w - 44), rb + 30, 10, 14, (150, 70, 52), seed)
    moss_base(hs, 14, w - 15, base - 1)
    trash_bag(hs, 18, base - 1)
    return name, hs


def back_tin():
    name, hs = back_house("slum_back_tin", lambda x, y: CORR.at(x, y), (96, 104, 110), seed=3)
    hs.paste("crate_stack", 84, hs.h - 4)
    return hs.save(name)


def back_plank():
    name, hs = back_house("slum_back_plank", lambda x, y: WOOD.at(x, y), TIN_RUST, seed=9)
    hs.paste("oil_drum_01", 96, hs.h - 4)
    return hs.save(name)


# ===================================================================== bộ dựng theo module (10 căn bổ sung)
# Theo phân tích Eastward: nhà ghép từ module (tầng, chất liệu, mái, chi tiết) để nhiều căn khác nhau mà vẫn đồng bộ.
PLANK = lambda x, y: WOOD.at(x, y)
TINW = lambda x, y: CORR.at(x, y)
BRICKW = lambda x, y: BRICK.at(x, y)
CONCW = lambda x, y: STAIN.at(x, y)


def tinted(color):
    return lambda x, y: CORR.tinted(x, y, color)


def floors_up(hs, floors, base):
    """Dựng các tầng từ dưới lên. Mỗi tầng: dict(x0, x1, h, mat, items=[fn(hs, f)]). Sàn bê tông đua ra giữa các tầng."""
    y = base
    for i, f in enumerate(floors):
        f["bottom"], f["top"] = y, y - f["h"]
        hs.part(hs.rect(f["x0"], f["top"], f["x1"], y), f["mat"], wall_light(f["top"], y, 6))
        for item in f.get("items", ()):
            item(hs, f)
        y = f["top"]
        if i < len(floors) - 1:
            n = floors[i + 1]
            hs.part(hs.rect(min(f["x0"], n["x0"]) - 3, y - 4, max(f["x1"], n["x1"]) + 3, y), lambda X, Y: CONC.at(X, Y),
                    lambda X, Y: 1.08)
            hs.darken(hs.rect(f["x0"], y + 1, f["x1"], y + 4), 0.7)
            y -= 4
    return y


def roof_mono(hs, x0, x1, y, depth, color, seed, patches=2, rocks=3):
    """Mái tôn dốc ra trước nhìn từ trên + tấm vá + đá chặn; mép mái hắt bóng xuống tường."""
    rt = y - depth
    hs.part(hs.poly([(x0 + 2, rt), (x1 - 2, rt), (x1 + 8, y), (x0 - 8, y)]), lambda X, Y: CORR.tinted(X + seed, Y, color),
            roof_light(rt, y))
    r = random.Random(seed)
    for _ in range(patches):
        px0 = r.randint(x0 + 4, max(x0 + 5, x1 - 34))
        pw, py = r.randint(22, 32), r.randint(rt + 3, y - 18)
        patch(hs, [(px0, py), (px0 + pw, py - 2), (px0 + pw + 2, py + 15), (px0 + 1, py + 16)],
              r.choice((TIN_RED, TIN_TEAL, TIN_RUST)), rt, y)
    for _ in range(rocks):
        rock(hs, r.randint(x0 + 6, x1 - 14), r.randint(rt + 4, y - 10), r.randint(6, 9))
    eave(hs, x0 - 8, x1 + 8, y)
    hs.darken(hs.rect(x0, y + 4, x1, y + 8), 0.65)
    return rt


def roof_flat(hs, x0, x1, y, depth):
    """Mái bằng bê tông có lan can, nhìn từ trên."""
    rt = y - depth
    hs.part(hs.rect(x0 - 5, rt, x1 + 5, y), lambda X, Y: STAIN.at(X, Y), roof_light(rt, y))
    hs.part(hs.rect(x0 + 2, rt + 5, x1 - 2, y - 4), lambda X, Y: mul(CONC.at(X, Y), 0.8), roof_light(rt, y), rim=False)
    hs.darken(hs.rect(x0 + 3, rt + 6, x1 - 3, rt + 7), 0.6)
    for X in range(x0 - 5, x1 + 6):
        hs.put(X, y, OUT); hs.put(X, y + 1, mul(CONC.at(X, 2), 1.2)); hs.put(X, y + 2, mul(CONC.at(X, 3), 0.7))
    hs.darken(hs.rect(x0, y + 3, x1, y + 7), 0.65)
    return rt


def roof_gable(hs, x0, x1, y, depth, color):
    """Mái chữ A nóc ngang: mái sau hẹp (sáng) + nóc + mái trước rộng."""
    ridge = y - depth + 18
    hs.part(hs.poly([(x0 + 2, y - depth), (x1 - 2, y - depth), (x1 + 4, ridge), (x0 - 4, ridge)]),
            lambda X, Y: CORR_H.tinted(X, Y, color), lambda X, Y: 1.22)
    hs.part(hs.poly([(x0 - 4, ridge), (x1 + 4, ridge), (x1 + 10, y), (x0 - 10, y)]), lambda X, Y: CORR.tinted(X, Y, color),
            roof_light(ridge, y))
    hs.part(hs.rect(x0 - 6, ridge - 3, x1 + 6, ridge + 2), lambda X, Y: mul(color, 1.35) if Y < ridge else mul(color, 0.9))
    eave(hs, x0 - 10, x1 + 10, y)
    hs.darken(hs.rect(x0, y + 4, x1, y + 8), 0.65)
    return y - depth


def plank_door(hs, x0, y0, x1, y1, lit_gap=False):
    hs.part(hs.rect(x0, y0, x1, y1), lambda X, Y: WOOD_V.at(X, Y), lambda X, Y: 0.8)
    hs.put(x1 - 3, (y0 + y1) // 2, LIT[3]); hs.put(x1 - 3, (y0 + y1) // 2 + 1, OUT)
    if lit_gap:
        for Y in range(y0 + 2, y1):
            hs.put(x1 + 1, Y, LIT[2])


def lantern(hs, x, y, color=(196, 60, 44)):
    """Lồng đèn giấy đỏ treo, hắt sáng ấm."""
    glow(hs, x + 3, y + 5, 10, (255, 140, 90), 0.45)
    for Y in range(y - 4, y):
        hs.put(x + 3, Y, OUT)
    hs.part({(X, Y) for X in range(x, x + 7) for Y in range(y, y + 10) if ((X - x - 3) / 3.6) ** 2 + ((Y - y - 5) / 5.2) ** 2 <= 1},
            lambda X, Y: color, lambda X, Y: 1.3 if X < x + 3 else 0.95)
    hs.put(x + 3, y + 10, (220, 180, 90))


def ladder(hs, x, y0, y1):
    for X in (x, x + 9):
        hs.part(hs.rect(X, y0, X + 2, y1), lambda XX, YY: WOOD_V.at(XX, YY), lambda XX, YY: 1.1 if XX == X else 0.85, rim=False)
    for Y in range(y0 + 4, y1, 6):
        for X in range(x + 2, x + 10):
            hs.put(X, Y, mul(WOOD.at(X, 2), 1.15)); hs.put(X, Y + 1, OUT)


def awning(hs, x0, x1, y, depth, colors):
    hs.part(hs.poly([(x0, y), (x1, y), (x1 + 4, y + depth), (x0 - 4, y + depth)]),
            lambda X, Y: colors[(X // 8) % len(colors)], lambda X, Y: 1.1 - 0.25 * (Y - y) / depth)
    for X in range(x0 - 4, x1 + 1, 8):
        hs.put(X + 3, y + depth + 1, OUT); hs.put(X + 4, y + depth + 1, OUT); hs.put(X + 4, y + depth + 2, OUT)
    hs.darken(hs.rect(x0, y + depth + 2, x1, y + depth + 6), 0.65)


def rail(hs, x0, x1, y):
    """Lan can ban công gỗ."""
    for X in range(x0, x1 + 1):
        hs.put(X, y, OUT); hs.put(X, y + 1, mul(WOOD.at(X, 1), 1.2)); hs.put(X, y + 2, OUT)
    for X in range(x0, x1 + 1, 5):
        hs.part(hs.rect(X, y + 3, X + 1, y + 10), lambda XX, YY: WOOD.at(XX, YY), rim=False)


def dish(hs, x, y):
    """Chảo ăng-ten."""
    hs.part(hs.rect(x + 5, y + 6, x + 6, y + 16), lambda X, Y: (80, 86, 92), rim=False)
    hs.part({(X, Y) for X in range(x, x + 13) for Y in range(y, y + 9) if ((X - x - 6) / 6.5) ** 2 + ((Y - y - 4) / 4.5) ** 2 <= 1},
            lambda X, Y: (178, 182, 180), lambda X, Y: 1.1 if X < x + 6 else 0.8)


def tank(hs, x, y, w=24, hh=26, color=(60, 98, 150)):
    hs.part(hs.rect(x, y + 6, x + w, y + hh), lambda X, Y: mul(color, (0.8, 1.15, 1.0, 0.85, 0.65)[min(4, (X - x) * 5 // (w + 1))]))
    hs.part({(X, Y) for X in range(x, x + w + 1) for Y in range(y, y + 13) if ((X - x - w / 2) / (w / 2 + 0.5)) ** 2 + ((Y - y - 6) / 6.5) ** 2 <= 1},
            lambda X, Y: mul(color, 1.5))


def tires(hs, x, y, n=3):
    for i in range(n):
        tire(hs, x + 8, y - 5 - i * 6, 8)


def stall_opening(hs, x0, y0, x1, y1):
    """Quầy mở: trong nhà sáng đèn, kệ, nồi nước dùng bốc hơi, quầy gỗ phía trước."""
    hs.part(hs.rect(x0, y0, x1, y1), lambda X, Y: (60, 44, 34), lambda X, Y: 1.0, rim=False)
    glow(hs, (x0 + x1) // 2, y0 + 10, (x1 - x0) // 2, (255, 190, 120), 0.6)
    for X in range(x0 + 4, x1 - 4):                                 # kệ + chai lọ
        hs.put(X, y0 + 10, (110, 80, 56)); hs.put(X, y0 + 11, OUT)
        if X % 6 == 0:
            for Y in range(y0 + 5, y0 + 10):
                hs.put(X, Y, ((150, 70, 52), (90, 120, 96), (200, 170, 90))[X // 6 % 3])
    hs.part(hs.rect(x0 - 4, y1 - 12, x1 + 4, y1), lambda X, Y: WOOD.at(X, Y + 3), lambda X, Y: 1.1)   # quầy
    hs.part({(X, Y) for X in range(x0 + 10, x0 + 24) for Y in range(y1 - 20, y1 - 12)}, lambda X, Y: (120, 124, 128))  # nồi
    for i in range(6):                                              # hơi nước (cụm sáng nhạt)
        hs.put(x0 + 14 + (i % 3) * 2, y1 - 23 - i * 2, (200, 196, 186))


def noodle_stall():
    hs = House(160, 176)
    base = hs.h - 5
    fl = [dict(x0=16, x1=144, h=60, mat=PLANK, items=[lambda h, f: stall_opening(h, 28, f["top"] + 14, 132, f["bottom"] - 2)]),
          dict(x0=26, x1=134, h=40, mat=tinted(TIN_TEAL), items=[lambda h, f: window(h, 40, f["top"] + 12, 58, f["top"] + 26),
                                                                 lambda h, f: ac_unit(h, 96, f["top"] + 12)])]
    top = floors_up(hs, fl, base)
    awning(hs, 22, 138, fl[0]["top"] + 2, 10, ((60, 110, 104), (206, 198, 180)))
    for x in (30, 76, 122):
        lantern(hs, x, fl[0]["top"] + 16)
    roof_mono(hs, 26, 134, top, 34, (92, 102, 108), 31)
    drips(hs, 26, 134, top + 6, 31); moss_base(hs, 16, 144, base - 1)
    return hs.save("slum_noodle_stall")


def container_home():
    hs = House(160, 160)
    base = hs.h - 5

    def body(h, f):
        for x in (f["x0"] + 1, f["x1"] - 6):                        # góc đúc container
            for y in (f["top"] + 1, f["bottom"] - 6):
                h.part(h.rect(x, y, x + 5, y + 5), lambda X, Y: (60, 34, 32))
        plank_door(h, 26, f["top"] + 14, 50, f["bottom"] - 1, lit_gap=True)
        window(h, 70, f["top"] + 18, 96, f["top"] + 32, bars=True)
        poster(h, 108, f["top"] + 18, 10, 14, (66, 96, 120), 5)
    fl = [dict(x0=12, x1=148, h=66, mat=tinted(TIN_RED), items=[body])]
    top = floors_up(hs, fl, base)
    rt = top - 30                                                    # nóc container nhìn từ trên + bạt phủ
    hs.part(hs.rect(12, rt, 148, top), lambda X, Y: CORR_H.tinted(X, Y, mul(TIN_RED, 1.15)), roof_light(rt, top))
    hs.part(hs.poly([(70, rt + 2), (126, rt + 4), (130, top - 2), (66, top - 4)]), lambda X, Y: mul(TARP, 1.0 if (X + Y) % 9 else 0.8),
            lambda X, Y: 1.05)
    tire(hs, 36, rt + 14); tire(hs, 100, rt + 12)
    for X in range(12, 149):
        hs.put(X, top, OUT)
    drips(hs, 12, 148, top + 2, 32); moss_base(hs, 12, 148, base - 1); trash_bag(hs, 120, base - 1)
    return hs.save("slum_container_home")


def ladder_stilt():
    hs = House(128, 216)
    base = hs.h - 5
    hs.part(hs.rect(14, base - 18, 114, base - 2), lambda X, Y: INTERIOR, rim=False)
    for x in (14, 60, 108):
        hs.part(hs.rect(x, base - 20, x + 5, base), lambda X, Y: WOOD_V.at(X, Y), lambda X, Y, x=x: 1.1 if X < x + 2 else 0.8)
    fl = [dict(x0=12, x1=116, h=54, mat=PLANK, items=[lambda h, f: plank_door(h, 24, f["top"] + 14, 44, f["bottom"] - 2),
                                                       lambda h, f: window(h, 64, f["top"] + 16, 84, f["top"] + 30)]),
          dict(x0=18, x1=110, h=44, mat=lambda x, y: WOOD.at(x + 11, y + 5),
               items=[lambda h, f: window(h, 30, f["top"] + 12, 48, f["top"] + 26, lit=False, curtain=(170, 58, 46)),
                      lambda h, f: plank_door(h, 82, f["top"] + 8, 100, f["bottom"] - 2)])]
    top = floors_up(hs, fl, base - 20)
    rail(hs, 74, 116, fl[1]["bottom"] - 12)
    ladder(hs, 98, fl[1]["bottom"] - 2, base)
    roof_gable(hs, 18, 110, top, 50, TIN_RUST)
    plant(hs, 52, fl[0]["top"] - 4)
    drips(hs, 18, 110, top + 6, 33); moss_base(hs, 12, 116, base - 1)
    return hs.save("slum_ladder_stilt")


def tenement_narrow():
    hs = House(128, 240)
    base = hs.h - 5

    def laundry(h, f):
        y = f["top"] + 8
        for x in range(10, 118):
            h.put(x, y + int(3 * math.sin((x - 10) / 108 * math.pi)), OUT)
        for x0, c in ((60, (206, 198, 180)), (72, (110, 140, 96)), (84, (176, 60, 48)), (96, (196, 166, 92))):
            yy = y + 1 + int(3 * math.sin((x0 + 4 - 10) / 108 * math.pi))
            h.part(h.rect(x0, yy, x0 + 7, yy + 10), lambda X, Y, c=c: c, lambda X, Y, yy=yy: 1.1 - 0.3 * (Y - yy) / 10)
    fl = [dict(x0=14, x1=114, h=56, mat=BRICKW, items=[lambda h, f: plank_door(h, 22, f["top"] + 14, 44, f["bottom"]),
                                                        lambda h, f: window(h, 62, f["top"] + 16, 96, f["top"] + 34, bars=True),
                                                        lambda h, f: sign_board(h, 100, f["top"] + 12, 9, 22, (196, 150, 60))]),
          dict(x0=14, x1=114, h=46, mat=lambda x, y: BRICK.at(x + 5, y), items=[lambda h, f: window(h, 26, f["top"] + 12, 50, f["top"] + 30),
                                                                               lambda h, f: ac_unit(h, 76, f["top"] + 14)]),
          dict(x0=14, x1=114, h=46, mat=lambda x, y: BRICK.at(x + 11, y), items=[lambda h, f: window(h, 66, f["top"] + 12, 96, f["top"] + 30, lit=False, curtain=(66, 96, 120)),
                                                                                lambda h, f: window(h, 22, f["top"] + 12, 40, f["top"] + 30),
                                                                                laundry])]
    top = floors_up(hs, fl, base)
    rt = roof_flat(hs, 14, 114, top, 34)
    dish(hs, 24, rt + 6); tank(hs, 80, rt - 10, 22, 30)
    pipe(hs, 108, top + 4, base - 2)
    drips(hs, 14, 114, top + 6, 34); moss_base(hs, 14, 114, base - 1); trash_bag(hs, 46, base - 1)
    return hs.save("slum_tenement_narrow")


def tarp_shelter():
    hs = House(160, 128)
    base = hs.h - 5
    # bức tường gạch đổ (mép trên răng cưa) làm vách sau
    hs.part(hs.poly([(14, base - 46), (40, base - 50), (52, base - 42), (80, base - 52), (104, base - 44), (128, base - 50),
                     (146, base - 40), (146, base), (14, base)]), BRICKW, wall_light(base - 52, base, 0))
    hs.part(hs.rect(24, base - 30, 136, base), lambda X, Y: (34, 30, 34), rim=False)    # gầm lều tối
    hs.part(hs.rect(32, base - 12, 92, base - 2), lambda X, Y: (150, 140, 118) if (X // 6) % 2 else (128, 118, 100), lambda X, Y: 1.0)  # nệm
    hs.part(hs.rect(108, base - 12, 124, base - 2), lambda X, Y: (90, 94, 98))                       # nồi trên bếp
    glow(hs, 116, base - 2, 10, (255, 140, 80), 0.6)
    for x in (18, 140):                                              # cột tre
        hs.part(hs.rect(x, base - 40, x + 3, base), lambda X, Y: (150, 128, 84), rim=False)
    rt = base - 74                                                   # mái bạt căng nhìn từ trên
    hs.part(hs.poly([(18, rt), (142, rt + 4), (154, base - 32), (6, base - 36)]),
            lambda X, Y: mul(TARP, (1.0, 1.08, 0.92)[(X + Y // 3) // 14 % 3]), roof_light(rt, base - 34))
    for x, y in ((22, rt + 2), (140, rt + 6), (150, base - 33), (10, base - 36)):
        hs.put(x, y, OUT)
    rock(hs, 40, rt + 10, 8); rock(hs, 110, rt + 14, 8)
    hs.darken(hs.rect(24, base - 30, 136, base - 26), 0.6)
    moss_base(hs, 14, 146, base - 1)
    return hs.save("slum_tarp_shelter")


def repair_shop():
    hs = House(192, 176)
    base = hs.h - 5

    def shop(h, f):
        h.part(h.rect(30, f["top"] + 20, 120, f["bottom"]), lambda X, Y: CORR_H.at(X, Y), lambda X, Y: 0.95)  # cửa cuốn
        h.part(h.rect(30, f["bottom"] - 18, 120, f["bottom"]), lambda X, Y: (58, 44, 36), rim=False)        # hé, trong sáng
        glow(h, 75, f["bottom"] - 6, 30, (255, 190, 120), 0.5)
        h.part(h.rect(36, f["bottom"] - 14, 54, f["bottom"] - 2), lambda X, Y: (100, 104, 110))          # thùng đồ nghề
        sign_board(h, 32, f["top"] + 6, 86, 10, (196, 150, 60))
        window(h, 136, f["top"] + 18, 166, f["top"] + 34, bars=True)
        for x in range(20, 172, 9):                                  # vết dầu trên nền trước cửa
            if x % 2:
                h.put(x, f["bottom"], (30, 28, 30))
    fl = [dict(x0=14, x1=178, h=70, mat=CONCW, items=[shop])]
    top = floors_up(hs, fl, base)
    roof_mono(hs, 14, 178, top, 40, (92, 102, 108), 36, patches=3)
    tires(hs, 150, base - 1, 3)
    drips(hs, 14, 178, top + 6, 35); moss_base(hs, 14, 178, base - 1)
    return hs.save("slum_repair_shop")


def pigeon_loft():
    hs = House(160, 208)
    base = hs.h - 5
    fl = [dict(x0=18, x1=142, h=58, mat=PLANK, items=[lambda h, f: tarp_door(h, 28, f["top"] + 18, 52, f["bottom"] - 1, (150, 58, 46)),
                                                       lambda h, f: window(h, 70, f["top"] + 18, 92, f["top"] + 32),
                                                       lambda h, f: poster(h, 110, f["top"] + 18, 10, 14, (120, 140, 96), 7)]),
          dict(x0=24, x1=136, h=42, mat=lambda x, y: CORR.tinted(x, y, (98, 106, 112)),
               items=[lambda h, f: window(h, 36, f["top"] + 12, 56, f["top"] + 26), lambda h, f: window(h, 96, f["top"] + 12, 116, f["top"] + 26, lit=False)])]
    top = floors_up(hs, fl, base)
    rt = roof_flat(hs, 24, 136, top, 36)
    # chuồng bồ câu: hộp gỗ có lưới, vài con chim
    hs.part(hs.rect(36, rt - 14, 80, rt + 16), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 1.1)
    hs.part(hs.rect(40, rt - 4, 76, rt + 12), lambda X, Y: (28, 30, 36) if (X + Y) % 3 else (110, 116, 120), rim=False)
    for x, y in ((50, rt - 18), (64, rt - 17)):
        hs.part(hs.rect(x, y, x + 5, y + 3), lambda X, Y: (200, 200, 196))
    dish(hs, 108, rt + 4)
    hs.part(hs.rect(124, rt - 30, 125, rt + 14), lambda X, Y: (90, 96, 102), rim=False)         # cột ăng-ten
    for y in (rt - 28, rt - 20):
        for X in range(118, 132):
            hs.put(X, y, (90, 96, 102))
    drips(hs, 24, 136, top + 6, 37); moss_base(hs, 18, 142, base - 1); trash_bag(hs, 120, base - 1)
    return hs.save("slum_pigeon_loft")


def water_house():
    hs = House(160, 192)
    base = hs.h - 5
    fl = [dict(x0=16, x1=144, h=72, mat=CONCW, items=[lambda h, f: plank_door(h, 66, f["top"] + 26, 90, f["bottom"]),
                                                       lambda h, f: window(h, 28, f["top"] + 14, 44, f["top"] + 24, bars=True),
                                                       lambda h, f: window(h, 112, f["top"] + 14, 128, f["top"] + 24, lit=False),
                                                       lambda h, f: pipe(h, 52, f["top"] - 20, f["bottom"] - 2),
                                                       lambda h, f: pipe(h, 100, f["top"] - 20, f["bottom"] - 8),
                                                       lambda h, f: ac_unit(h, 108, f["top"] + 34)])]
    top = floors_up(hs, fl, base)
    rt = roof_flat(hs, 16, 144, top, 40)
    tank(hs, 30, rt - 18, 30, 40); tank(hs, 96, rt - 10, 24, 32, (150, 150, 146))
    for X in range(60, 96):                                          # ống nối hai bồn
        hs.put(X, rt + 12, (84, 92, 100)); hs.put(X, rt + 13, OUT)
    drips(hs, 16, 144, top + 6, 38, n=9); moss_base(hs, 16, 144, base - 1)
    return hs.save("slum_water_house")


def shrine_house():
    hs = House(128, 168)
    base = hs.h - 5

    def altar(h, f):
        plank_door(h, 50, f["top"] + 16, 74, f["bottom"])
        h.part(h.rect(84, f["top"] + 30, 106, f["top"] + 34), lambda X, Y: (120, 50, 40))       # kệ thờ đỏ
        h.part(h.rect(88, f["top"] + 20, 102, f["top"] + 30), lambda X, Y: (150, 120, 70))      # khám nhỏ
        for x in (89, 99):                                           # nến
            h.part(h.rect(x, f["top"] + 26, x + 1, f["top"] + 29), lambda X, Y: (230, 220, 200), rim=False)
            h.put(x, f["top"] + 25, LIT[4])
        glow(h, 95, f["top"] + 26, 12, (255, 170, 90), 0.5)
        window(h, 20, f["top"] + 18, 38, f["top"] + 32, lit=False)
    fl = [dict(x0=14, x1=114, h=60, mat=lambda x, y: WOOD.at(x + 3, y), items=[altar])]
    top = floors_up(hs, fl, base)
    roof_gable(hs, 14, 114, top, 48, TIN_TEAL)
    lantern(hs, 30, top + 10); lantern(hs, 90, top + 10)
    plant(hs, 18, base - 1); plant(hs, 104, base - 1)
    drips(hs, 14, 114, top + 6, 39); moss_base(hs, 14, 114, base - 1)
    return hs.save("slum_shrine_house")


def stacked_shack():
    hs = House(160, 224)
    base = hs.h - 5
    # chòi dưới (tôn) + mái riêng lộ phía trái
    lower = dict(x0=12, x1=110, h=54, mat=TINW, items=[lambda h, f: tarp_door(h, 22, f["top"] + 16, 44, f["bottom"] - 1),
                                                      lambda h, f: window(h, 62, f["top"] + 16, 80, f["top"] + 30)])
    top0 = floors_up(hs, [lower], base)
    roof_mono(hs, 12, 110, top0, 26, (98, 106, 112), 41, patches=1, rocks=1)
    # chòi trên lệch phải, đua ra trên giằng gỗ chéo
    hs.beam(150, base, 128, top0 - 4, 5)
    hs.beam(120, top0 + 20, 146, top0 - 4, 4, 0.85)
    upper = dict(x0=58, x1=150, h=46, mat=PLANK, items=[lambda h, f: window(h, 72, f["top"] + 12, 92, f["top"] + 28),
                                                        lambda h, f: plank_door(h, 116, f["top"] + 8, 134, f["bottom"] - 2)])
    hs.part(hs.rect(54, top0 - 6, 154, top0 - 1), lambda X, Y: WOOD.at(X, Y + 2), lambda X, Y: 1.05)     # sàn chòi trên
    top1 = floors_up(hs, [upper], top0 - 6)
    roof_mono(hs, 58, 150, top1, 34, TIN_RUST, 42)
    ladder(hs, 112, top0 - 4, base)
    drips(hs, 58, 150, top1 + 6, 40); moss_base(hs, 12, 110, base - 1); trash_bag(hs, 88, base - 1)
    return hs.save("slum_stacked_shack")


EXTRA = [noodle_stall, container_home, ladder_stilt, tenement_narrow, tarp_shelter, repair_shop, pigeon_loft, water_house,
         shrine_house, stacked_shack]


# ===================================================================== bổ sung cho dãy lưng nhà (màn 7, đợt 2)
# Dãy phía nam chỉ có 2 mẫu lưng nhà cùng cỡ nên copy-paste lộ rõ (Nguyên tắc sắp xếp nhà phố §2: hai căn kề nhau khác
# nhau ≥ 2 yếu tố). Ba mẫu dưới khác bề rộng (6 / 4 / 3 ô), chiều cao (5.5 / 6.5 / 4.5 ô) và vật liệu (gạch / bê tông /
# ván), cùng bộ module back_house nên vẫn đồng bộ.
def back_brick():
    name, hs = back_house("slum_back_brick", BRICKW, TIN_RUST, w=192, h=176, seed=13)
    ac_unit(hs, 120, 100)
    pipe(hs, 66, 66, hs.h - 30)
    hs.paste("oil_drum_00", 150, hs.h - 4)
    return hs.save(name)


def back_tall():
    """Lưng nhà ống 2 tầng: tường bê tông cao, hai hàng ô thoáng, sàn đua giữa tầng, cục máy trên cao."""
    name, hs = back_house("slum_back_tall", CONCW, (92, 100, 104), w=128, h=208, seed=17)
    mid = 130
    hs.part(hs.rect(11, mid, 116, mid + 3), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.08)
    hs.darken(hs.rect(14, mid + 4, 113, mid + 7), 0.7)
    window(hs, 30, mid + 18, 44, mid + 28, lit=True, bars=True)
    window(hs, 76, mid + 18, 90, mid + 28, lit=False)
    ac_unit(hs, 86, 92)
    return hs.save(name)


def back_narrow():
    name, hs = back_house("slum_back_narrow", lambda x, y: WOOD.at(x + 5, y), TIN_TEAL, w=96, h=144, seed=21)
    hs.paste("crate_stack", 50, hs.h - 4)
    return hs.save(name)


def pawn_sign():
    """Biển hiệu đứng trước cửa tiệm cầm đồ: cột gỗ, bảng đỏ viền vàng với biểu tượng 3 quả cầu vàng (dấu hiệu tiệm cầm
    đồ, không cần chữ), đèn lồng hắt sáng ấm — để cửa vào được nổi hơn cửa trang trí (Nguyên tắc tạo map §6)."""
    hs = House(48, 104)
    base = hs.h - 5
    hs.beam(23, base, 23, 30, 5)                                     # cột
    hs.part(hs.rect(16, base - 4, 30, base), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.0)    # chân đế
    gold, red = (214, 168, 74), (150, 44, 38)
    glow(hs, 24, 30, 22, (255, 170, 100), 0.4)
    hs.part(hs.rect(6, 8, 41, 52), lambda X, Y: gold, lambda X, Y: 1.15 - 0.3 * (Y - 8) / 44)  # viền vàng
    hs.part(hs.rect(9, 11, 38, 49), lambda X, Y: red, lambda X, Y: 1.05 - 0.25 * (Y - 11) / 38, outline=False)
    for cx, cy in ((17, 22), (30, 22), (23.5, 36)):                  # 3 quả cầu
        ball = {(x, y) for x in range(int(cx) - 5, int(cx) + 6) for y in range(cy - 5, cy + 6)
                if (x - cx) ** 2 + (y - cy) ** 2 <= 30}
        hs.part(ball, lambda X, Y: gold, lambda X, Y: 1.3 if (X < cx and Y < cy) else 0.85)
    for x in range(14, 34):                                          # thanh treo 3 quả cầu
        hs.put(x, 15, (120, 92, 44))
    lantern(hs, 36, 56)
    drips(hs, 9, 38, 50, 51, n=3)
    return hs.save("pawn_sign")


NEW = [back_brick, back_tall, back_narrow, pawn_sign]


# ===================================================================== đạo cụ lấp khoảng trống + bóng đổ (màn 7, đợt 3)
def trash_pile():
    """Đống rác góc hẻm: 3 túi buộc túm, lốp xe cũ, giấy vụn — chi tiết theo cụm, không pixel lẻ."""
    hs = House(64, 40)
    base = hs.h - 5
    tire(hs, 46, base - 5, 9)
    for x, y in ((6, base), (20, base - 2), (13, base - 9)):
        trash_bag(hs, x, y)
    for x, y, c in ((34, base, (196, 182, 150)), (40, base - 1, (150, 70, 52)), (4, base - 1, (196, 182, 150))):
        hs.part(hs.rect(x, y - 2, x + 4, y), lambda X, Y, c=c: c, rim=False)
    return hs.save("trash_pile")


def tire_stack():
    """Chồng lốp cạnh tiệm sửa xe / bãi xe tải."""
    hs = House(40, 48)
    tires(hs, 2, hs.h - 4, 4)
    tire(hs, 30, hs.h - 9, 8)
    return hs.save("tire_stack")


def pawn_shelf():
    """Kệ gỗ tiệm cầm đồ: 3 tầng đồ cầm cố (radio, đồng hồ, đèn, bình gốm, hộp nữ trang) — kể chuyện 'ai sống ở đây'."""
    hs = House(64, 80)
    base = hs.h - 5
    hs.part(hs.rect(4, 8, 59, base), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 0.8)                   # khung
    hs.part(hs.rect(8, 12, 55, base - 4), lambda X, Y: (40, 30, 26), rim=False, outline=False)       # lòng kệ tối
    for y in (32, 54, base - 4):                                                                      # mặt kệ
        hs.part(hs.rect(6, y, 57, y + 3), lambda X, Y: WOOD.at(X, Y + 1), lambda X, Y: 1.2)
    # tầng trên: radio + đồng hồ tròn
    hs.part(hs.rect(10, 19, 28, 31), lambda X, Y: (120, 110, 96), lambda X, Y: 1.1)
    hs.part(hs.rect(12, 21, 19, 29), lambda X, Y: (60, 56, 52) if (X + Y) % 2 else (90, 84, 76), rim=False)
    hs.part({(x, y) for x in range(36, 51) for y in range(17, 32) if (x - 43) ** 2 + (y - 24) ** 2 <= 42},
            lambda X, Y: (214, 168, 74), lambda X, Y: 1.2 if X < 43 else 0.85)
    hs.part({(x, y) for x in range(38, 49) for y in range(19, 30) if (x - 43) ** 2 + (y - 24) ** 2 <= 20},
            lambda X, Y: (224, 216, 196), rim=False)
    hs.put(43, 21, OUT); hs.put(43, 22, OUT); hs.put(44, 24, OUT); hs.put(45, 24, OUT)
    # tầng giữa: đèn bàn + bình gốm xanh
    hs.part(hs.rect(12, 38, 26, 44), lambda X, Y: (170, 120, 70), lambda X, Y: 1.15)
    hs.part(hs.rect(18, 44, 20, 53), lambda X, Y: (110, 90, 60), rim=False)
    glow(hs, 19, 46, 9, (255, 190, 120), 0.45)
    hs.part({(x, y) for x in range(34, 50) for y in range(38, 54) if ((x - 42) / 7) ** 2 + ((y - 47) / 7) ** 2 <= 1},
            lambda X, Y: (66, 104, 120), lambda X, Y: 1.25 if X < 41 and Y < 46 else 0.85)
    # tầng dưới: hộp nữ trang đỏ + thỏi vàng
    hs.part(hs.rect(10, 62, 28, base - 5), lambda X, Y: (150, 44, 38), lambda X, Y: 1.1)
    hs.part(hs.rect(34, 66, 52, base - 5), lambda X, Y: (214, 168, 74), lambda X, Y: 1.2 if Y < 69 else 0.9)
    return hs.save("pawn_shelf")


def shadow_blob():
    """Bóng đổ dưới chân nhà / đồ vật: elip 2 bậc alpha phẳng (không gradient mịn, đúng pixel art), màu viền tối
    ngả lạnh (16,18,28) như hue-shift của bóng. Không qua House.save (không viền, không khóa màu)."""
    w, h = 64, 16
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y in range(h):
        for x in range(w):
            d = ((x + 0.5 - w / 2) / (w / 2)) ** 2 + ((y + 0.5 - h / 2) / (h / 2)) ** 2
            if d <= 1:
                px[x, y] = OUT + (120 if d < 0.55 else 70,)
    img.save(PROPS / "shadow_blob.png")
    return "shadow_blob", img


NEW2 = [trash_pile, tire_stack, pawn_shelf, shadow_blob]


# ===================================================================== tiệm cầm đồ nhìn từ ngoài (màn 7, đợt 5)
# Tiệm cầm đồ là nhà buôn bán nên KHÁ GIẢ HƠN xóm ổ chuột một bậc (Phân tích art style dựng city – Eastward §2.5: mỗi đạo
# cụ kể chuyện — chủ tiệm có của ăn của để): mái ngói thay tôn, tường vữa sơn có chân gạch thay ván/tôn chắp vá, cửa kính
# gỗ, tủ kính trưng đồ cầm sáng đèn, cửa chớp + bồn hoa, ít vá víu và rêu hơn. Vẫn cùng bộ module, ánh sáng trên-trái,
# viền 2 lớp và khóa ~40 màu như mọi căn khác để không lạc tông.
# Shading (đợt 6): tường vữa hạ 1–2 bậc sáng cho cùng value với xóm (mặt tiền tối vừa, cửa sổ sáng đèn là điểm sáng
# nhất — nguyên tắc 1 "đọc được trước"), texture vữa đậm hơn (bẩn theo cụm), ngói âm dương thay hàng gạch.
CLAY = (142, 74, 56)
PLASTER = (128, 108, 86)
PLASTER_UP = (102, 110, 102)
SHUTTER = (56, 96, 88)


def roof_clay(hs, x0, x1, y, depth, color, seed):
    """Mái ngói đất nung dốc ra trước, nhìn từ trên (theo phân tích Eastward: khối → value → màu → sáng/tối → bẩn):
    - Ngói âm dương: các CỘT ngói tròn chạy dọc mái, tụ nhẹ về phía nóc theo hình thang của mái; mỗi cột sáng mép trái,
      tối mép phải (sáng trên-trái), không so le như gạch.
    - Mỗi hàng 8 px: mép viên trên đè lên viên dưới → 1 px gờ sáng + 2 px bóng đổ.
    - Mái sáng ở nóc, tối dần về diềm (roof_light) và tối hơn bên phải; vài viên thay mới (đỏ hơn), rêu/ố bám theo cụm ở
      các hàng dưới gần máng nước, không chấm lẻ.
    - Hai mép dốc có diềm gỗ 2 px (sáng bên trái, tối bên phải) để cạnh xiên gọn thay vì răng cưa."""
    rt = y - depth
    left = lambda Y: x0 + 2 - 10 * (Y - rt) / depth
    right = lambda Y: x1 - 2 + 10 * (Y - rt) / depth
    cols = max(8, round((x1 - x0) / 8))
    profile = (1.2, 1.12, 1.04, 0.98, 0.92, 0.86, 0.76, 0.6)
    r = random.Random(seed)
    fresh = {(r.randrange(cols), r.randrange(depth // 8)) for _ in range(5)}       # viên thay mới

    def col(X, Y):
        u = (X - left(Y)) / max(1.0, right(Y) - left(Y)) * cols
        c, t = int(u), int((u % 1) * 8)
        row, v = divmod(Y - rt, 8)
        k = profile[min(7, t)]
        if v == 0:
            k *= 1.18
        elif v in (1, 2):
            k *= 0.7 if v == 1 else 0.86
        base = CORR_H.tinted(X + seed, Y, color, 0.35)
        if (c, row) in fresh:
            base = blend(base, (170, 80, 54), 0.45)
        grime = noise(X, Y, 6, seed + 3)
        if row >= depth // 8 - 2 and grime > 0.6:                     # rêu/ố đọng ở các hàng sát máng
            base = blend(base, (70, 84, 58), 0.5 * (grime - 0.6) / 0.4 + 0.15)
        return mul(base, k)
    cells = hs.part(hs.poly([(x0 + 2, rt), (x1 - 2, rt), (x1 + 8, y), (x0 - 8, y)]), col, roof_light(rt, y), rim=False)
    for Y in range(rt + 1, y):                                       # diềm gỗ hai mép dốc
        lx = min(X for X in range(x0 - 10, x0 + 6) if (X, Y) in cells)
        rx = max(X for X in range(x1 - 6, x1 + 10) if (X, Y) in cells)
        hs.put(lx + 1, Y, mul(WOOD.at(lx, Y), 1.3)); hs.put(lx + 2, Y, mul(WOOD.at(lx, Y), 1.05))
        hs.put(rx - 1, Y, mul(WOOD.at(rx, Y), 0.6)); hs.put(rx - 2, Y, mul(WOOD.at(rx, Y), 0.8))
    for X in range(x0 + 3, x1 - 2):                                  # bờ nóc: gờ ngói úp sáng
        hs.put(X, rt + 1, mul(color, 1.35)); hs.put(X, rt + 2, mul(color, 1.1))
    for X in range(x0 - 8, x1 + 9):                                  # diềm gỗ mép mái + máng nước
        hs.put(X, y, OUT); hs.put(X, y + 1, mul(WOOD.at(X, 2), 1.2)); hs.put(X, y + 2, mul(WOOD.at(X, 4), 0.8)); hs.put(X, y + 3, OUT)
    hs.darken(hs.rect(x0, y + 4, x1, y + 9), 0.6)                    # bóng mái đổ lên tường (AO dưới mái)
    return rt


def wall_wear(hs, spots, seed):
    """Vữa bong theo mảng nhỏ lộ gạch bên dưới (mép trên sáng, mép dưới tối) — nhà khá giả nhưng đã cũ.
    `spots` = [(x, y, w, h)] đặt tay vào chỗ tường trống, không đè cửa sổ / biển."""
    for cx, cy, w, hh in spots:
        cells = {(X, Y) for X in range(cx, cx + w) for Y in range(cy, cy + hh)
                 if noise(X, Y, 3, seed) > 0.32 and hs.get(X, Y)[3] and hs.get(X, Y)[:3] != OUT}
        for X, Y in cells:
            hs.put(X, Y, lit(BRICK.at(X, Y), 0.85))
        for X, Y in cells:
            if (X, Y - 1) not in cells:
                hs.put(X, Y - 1, lit(hs.get(X, Y - 1), 1.18))       # mép vữa trên bắt sáng
            if (X, Y + 1) not in cells:
                hs.put(X, Y + 1, lit(hs.get(X, Y + 1), 0.7))        # mép dưới đổ bóng


def form_light(hs, x0, y0, x1, y1):
    """Khối nhà: góc trái bắt sáng 2 px, 8 px mép phải lùi vào bóng (sáng trên-trái), chân tường tối (AO)."""
    for Y in range(y0, y1 + 1):
        for X in range(x0, x1 + 1):
            p = hs.get(X, Y)
            if not p[3] or p[:3] == OUT:
                continue
            k = 1.0
            if X <= x0 + 2:
                k = 1.12
            elif X >= x1 - 8:
                k = 1 - 0.22 * (X - (x1 - 8)) / 8
            if Y >= y1 - 3:
                k *= 0.78
            if k != 1.0:
                hs.put(X, Y, lit(p, k))


def display_window(hs, x0, y0, x1, y1):
    """Tủ kính trưng đồ cầm: trong sáng đèn ấm, bóng đồ vật (đàn guitar, đồng hồ, radio, khay nhẫn) — kể chuyện tiệm."""
    glow(hs, (x0 + x1) // 2, (y0 + y1) // 2, (x1 - x0) // 2 + 4, (255, 196, 120), 0.32)
    hs.part(hs.rect(x0 - 3, y0 - 3, x1 + 3, y1 + 4), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 1.05)
    for Y in range(y0, y1 + 1):
        t = (Y - y0) / max(1, y1 - y0)
        for X in range(x0, x1 + 1):
            hs.put(X, Y, LIT[3] if t < 0.4 else LIT[2] if t < 0.78 else LIT[1])
    dark, mid = (58, 38, 30), (92, 62, 44)
    gx = x0 + 10                                                     # đàn guitar dựng
    hs.part({(X, Y) for X in range(gx - 6, gx + 7) for Y in range(y1 - 16, y1 - 1) if ((X - gx) / 6.5) ** 2 + ((Y - y1 + 8) / 7.5) ** 2 <= 1},
            lambda X, Y: mid, lambda X, Y: 1.2 if X < gx else 0.9)
    hs.part(hs.rect(gx - 1, y0 + 3, gx + 1, y1 - 14), lambda X, Y: dark, rim=False)
    cx, cy = x0 + 30, y0 + 9                                         # đồng hồ treo
    hs.part({(X, Y) for X in range(cx - 6, cx + 7) for Y in range(cy - 6, cy + 7) if (X - cx) ** 2 + (Y - cy) ** 2 <= 36},
            lambda X, Y: (214, 168, 74), lambda X, Y: 1.2 if X < cx else 0.85)
    hs.put(cx, cy - 3, dark); hs.put(cx, cy - 2, dark); hs.put(cx + 1, cy, dark); hs.put(cx + 2, cy, dark)
    hs.part(hs.rect(x0 + 40, y1 - 14, x0 + 58, y1 - 2), lambda X, Y: (110, 70, 48), lambda X, Y: 1.1)   # radio
    hs.part(hs.rect(x0 + 43, y1 - 11, x0 + 50, y1 - 5), lambda X, Y: dark, rim=False)
    for X in range(x0 + 4, x1 - 3):                                 # kệ + khay nhẫn lấp lánh
        hs.put(X, y1 - 1, mul(WOOD.at(X, 1), 0.9))
        if X % 5 == 0 and x0 + 22 < X < x0 + 38:
            hs.put(X, y1 - 3, (255, 236, 170))
    for X in range(x0, x1 + 1):                                      # vệt phản chiếu chéo trên kính
        Y = y0 + (X - x0) // 2
        if Y <= y1 and (X - x0) % 23 < 3:
            hs.put(X, Y, LIT[4])
    for X in range(x0 - 3, x1 + 4):
        hs.put(X, y1 + 2, mul(WOOD.at(X, 5), 1.35))


def glass_door(hs, x0, y0, x1, y1):
    """Cửa gỗ hai cánh có ô kính trên sáng đèn, tay nắm đồng."""
    hs.part(hs.rect(x0 - 2, y0 - 3, x1 + 2, y1), lambda X, Y: mul(WOOD.at(X, Y), 0.8), lambda X, Y: 1.0)
    mx = (x0 + x1) // 2
    hs.part(hs.rect(x0, y0, x1, y1), lambda X, Y: WOOD_V.at(X, Y), lambda X, Y: 0.95 - 0.15 * (Y - y0) / (y1 - y0))
    for X0, X1 in ((x0 + 2, mx - 2), (mx + 2, x1 - 2)):
        for Y in range(y0 + 3, y0 + 17):
            for X in range(X0, X1 + 1):
                hs.put(X, Y, LIT[3] if Y < y0 + 9 else LIT[2])
    for Y in range(y0, y1 + 1):
        hs.put(mx, Y, OUT)
    for X in (mx - 3, mx + 2):
        hs.put(X, y0 + 24, (230, 190, 100)); hs.put(X, y0 + 25, (150, 110, 50))


def wall_lamp(hs, x, y):
    glow(hs, x + 2, y + 4, 14, (255, 190, 120), 0.5)
    hs.part(hs.rect(x, y, x + 5, y + 7), lambda X, Y: (60, 64, 70))
    hs.part(hs.rect(x + 1, y + 2, x + 4, y + 6), lambda X, Y: LIT[3], rim=False)


def hanging_pawn_sign(hs, x, y):
    """Biển treo tay sắt: ba quả cầu vàng (dấu hiệu tiệm cầm đồ, không có chữ)."""
    for X in range(x, x + 22):
        hs.put(X, y, OUT); hs.put(X, y + 1, (70, 72, 78))
    for i, (cx, cy) in enumerate(((x + 10, y + 8), (x + 19, y + 8), (x + 14.5, y + 16))):
        for Y in range(y + 2, int(cy) - 3):
            hs.put(int(cx), Y, (70, 72, 78))
        ball = {(X, Y) for X in range(int(cx) - 4, int(cx) + 5) for Y in range(cy - 4, cy + 5) if (X - cx) ** 2 + (Y - cy) ** 2 <= 17}
        hs.part(ball, lambda X, Y, cx=cx, cy=cy: (214, 168, 74), lambda X, Y, cx=cx, cy=cy: 1.3 if (X < cx and Y < cy) else 0.85)


def shuttered_window(hs, x0, y0, x1, y1, lit=True, curtain=None):
    window(hs, x0, y0, x1, y1, lit=lit, curtain=curtain)
    for X0 in (x0 - 11, x1 + 4):                                     # cửa chớp gỗ sơn xanh mở hai bên
        hs.part(hs.rect(X0, y0 - 3, X0 + 7, y1 + 3), lambda X, Y: SHUTTER, lambda X, Y: 1.1 if (Y - y0) % 3 else 0.75)
    hs.part(hs.rect(x0 - 4, y1 + 4, x1 + 4, y1 + 8), lambda X, Y: WOOD.at(X, Y), lambda X, Y: 1.0)   # bồn hoa
    for X in range(x0 - 3, x1 + 4):
        if noise(X, y1, 2) > 0.3:
            hs.put(X, y1 + 3, (64, 110, 66) if X % 3 else (196, 92, 84))


def pawn_house():
    hs = House(240, 240)
    base = hs.h - 5
    plaster = lambda X, Y: CONC.tinted(X, Y, PLASTER, 0.8)
    plaster_up = lambda X, Y: CONC.tinted(X + 9, Y, PLASTER_UP, 0.8)

    def ground(h, f):
        h.part(h.rect(f["x0"], f["bottom"] - 16, f["x1"], f["bottom"]), BRICKW, wall_light(f["bottom"] - 16, f["bottom"], 0))
        display_window(h, 32, f["top"] + 22, 100, f["bottom"] - 20)
        glass_door(h, 114, f["top"] + 16, 138, f["bottom"] - 1)
        h.part(h.rect(108, f["bottom"] - 3, 144, f["bottom"]), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.15)   # bậc thềm
        awning(h, 28, 142, f["top"] + 4, 12, ((48, 92, 84), (214, 200, 170)))
        wall_lamp(h, 146, f["top"] + 18)
        hanging_pawn_sign(h, 152, f["top"] + 24)
        shuttered_window(h, 180, f["top"] + 24, 202, f["top"] + 40, curtain=(150, 52, 44))
        plant(h, 100, f["bottom"] - 1); plant(h, 141, f["bottom"] - 1)

    def upper(h, f):
        shuttered_window(h, 50, f["top"] + 14, 72, f["top"] + 32, curtain=(150, 52, 44))
        shuttered_window(h, 164, f["top"] + 14, 186, f["top"] + 32, lit=False)
        ac_unit(h, 104, f["top"] + 18)
        pipe(h, 210, f["top"] - 2, base - 18)
    fl = [dict(x0=20, x1=220, h=76, mat=plaster, items=[ground]), dict(x0=24, x1=216, h=58, mat=plaster_up, items=[upper])]
    top = floors_up(hs, fl, base)
    rt = roof_clay(hs, 24, 216, top, 46, CLAY, 3)
    hs.part(hs.rect(176, rt - 12, 192, rt + 18), BRICKW, lambda X, Y: 1.15 if X < 182 else 0.8)   # ống khói gạch
    hs.part(hs.rect(173, rt - 15, 195, rt - 11), lambda X, Y: CONC.at(X, Y), lambda X, Y: 1.2)
    for Y in range(rt - 24, rt + 6):                                 # cột ăng-ten TV
        hs.put(60, Y, OUT)
    for X in range(52, 69):
        hs.put(X, rt - 20, OUT)
    for X in range(55, 66):
        hs.put(X, rt - 14, OUT)
    form_light(hs, 20, top + 4, 220, base)
    wall_wear(hs, [(124, top + 34, 11, 6), (200, top + 8, 9, 5), (152, base - 40, 10, 6)], 43)
    drips(hs, 24, 216, top + 9, 41, n=6)                               # ố dưới máng
    drips(hs, 46, 76, top + 41, 44, n=2); drips(hs, 160, 190, top + 41, 45, n=2)   # ố dưới bậu cửa sổ
    moss_base(hs, 20, 100, base - 1); moss_base(hs, 150, 220, base - 1)
    return hs.save("pawn_house")


def pawn_backdoor():
    """Kho sau tiệm: gạch, mái bằng có lan can, cửa sắt sơn xám có khe sáng, đèn lồng sắt — lối vào từ hẻm sau C7."""
    hs = House(128, 136)
    base = hs.h - 5

    def body(h, f):
        door = (50, f["top"] + 14, 74, f["bottom"] - 1)
        h.part(h.rect(door[0] - 3, door[1] - 3, door[2] + 3, door[3]), lambda X, Y: CONC.at(X, Y), lambda X, Y: 0.9)
        h.part(h.rect(*door), lambda X, Y: (96, 102, 108) if (Y - door[1]) % 6 else (70, 76, 82),
               lambda X, Y: 1.1 - 0.3 * (Y - door[1]) / (door[3] - door[1]))
        for Y in range(door[1] + 2, door[3]):
            h.put(door[2] + 1, Y, LIT[2])
        h.put(door[2] - 4, (door[1] + door[3]) // 2, (220, 220, 210))
        wall_lamp(h, 59, f["top"] + 3)
        h.paste("crate_stack", 80, f["bottom"] + 1)
        pipe(h, 20, f["top"] - 2, f["bottom"] - 4)
    fl = [dict(x0=14, x1=114, h=62, mat=BRICKW, items=[body])]
    top = floors_up(hs, fl, base)
    roof_flat(hs, 14, 114, top, 26)
    drips(hs, 14, 114, top + 4, 61, n=4); moss_base(hs, 14, 114, base - 1)
    return hs.save("pawn_backdoor")


def low_house():
    """Nhà một gian thấp (≤ 3 ô) thay lán bạt: đủ thân nhà — tường ván vá tôn, cửa ván, cửa sổ sáng, mái tôn dốc thấp."""
    hs = House(160, 112)
    base = hs.h - 5

    def body(h, f):
        h.part(h.rect(96, f["top"] + 4, 140, f["bottom"]), lambda X, Y: CORR.tinted(X, Y, TIN_TEAL), wall_light(f["top"], f["bottom"]))
        plank_door(h, 28, f["top"] + 12, 48, f["bottom"] - 1, lit_gap=True)
        window(h, 66, f["top"] + 14, 86, f["top"] + 28)
        poster(h, 110, f["top"] + 14, 10, 14, (150, 70, 60), 9)
        trash_bag(h, 120, f["bottom"] - 1)
    fl = [dict(x0=16, x1=144, h=52, mat=PLANK, items=[body])]
    top = floors_up(hs, fl, base)
    roof_mono(hs, 16, 144, top, 30, TIN_RUST, 52, patches=2, rocks=2)
    drips(hs, 16, 144, top + 6, 53, n=3); moss_base(hs, 16, 144, base - 1)
    return hs.save("slum_low_house")


NEW3 = [pawn_house, pawn_backdoor, low_house]


# ===================================================================== mái tôn phủ lô trống (màn 7, đợt 4)
def roof_tiles():
    """Tile mái tôn 32×32 nhìn từ trên, làm theo mái tôn thật ở xóm lao động:
    - 1 tile = 1 tấm tôn rộng ~1 m: mép chồng dọc (side lap) ở x=0 — gờ sáng + vệt bóng sang phải (sáng trên-trái).
    - Sóng chu kỳ 8 px (chia hết 32), đỉnh sóng có highlight lệch trái, rãnh tối sâu.
    - Tấm dài ~3 m nên đường chồng NGANG (end lap) chỉ có ở 1/3 số hàng (biến thể _lap), không phải mỗi tile.
    - Đinh vít chạy thành hàng theo xà gồ, đóng trên đỉnh sóng (biến thể _nails, _lap); gỉ loang quanh mũ đinh
      và CHẢY XUỐNG theo rãnh (hướng dốc mái), đọng nhiều ở mép chồng.
    - Gỉ nền theo rãnh sóng (nước chảy ở rãnh), nhiễu tuần hoàn 32 px để ghép liền mọi biến thể.
    - Mỗi tấm lệch sáng ±5%: mái nhìn như ghép từ tấm cũ/mới. Thêm tấm vá + đồ chặn mái (đá, gạch, lốp xe).
    Biến thể không có chi tiết nào cắt qua mép trên/dưới nên xếp chồng tự do; builder chọn theo hàng (xà gồ liền)."""
    src = Image.open(TILES / "corrugated_wall.png").convert("RGB")
    sp = src.load()
    mean = sum(lum(sp[x, y]) for x in range(32) for y in range(32)) / 1024
    wave = (0.72, 0.9, 1.12, 1.22, 1.08, 0.97, 0.87, 0.78)      # rãnh → sườn sáng → đỉnh → sườn khuất
    rust_dk, rust_or = (88, 50, 36), (138, 80, 46)

    def pn(x, y, s, seed):                                      # value noise tuần hoàn 32 px
        n = 32 // s
        def h(i, j):
            return random.Random((i % n) * 92821 ^ (j % n) * 68917 ^ seed).random()
        i, j, fx, fy = x // s, y // s, (x % s) / s, (y % s) / s
        return (h(i, j) * (1 - fx) + h(i + 1, j) * fx) * (1 - fy) + (h(i, j + 1) * (1 - fx) + h(i + 1, j + 1) * fx) * fy

    def rusty(c, t, k):
        return blend(c, mul(rust_or if k > 1.05 else rust_dk, k), max(0.0, min(0.85, t)))

    def sheet(base, rust, seed, kind):
        img = Image.new("RGB", (32, 32))
        px = img.load()
        r = random.Random(seed)
        tint = 1 + r.uniform(-0.05, 0.05)
        ny, ly = 9, 21
        nails = {3 + 8 * i: r.randint(5, 13) for i in range(4)}   # x đỉnh sóng → độ dài vệt gỉ
        for y in range(32):
            for x in range(32):
                k = wave[x % 8] * (1 + (lum(sp[x, 8 + y % 24]) / mean - 1) * 0.1 + (pn(x, y, 2, seed) - 0.5) * 0.08) * tint
                c = mul(base, k)
                valley = 1.0 if x % 8 in (7, 0, 1) else 0.45
                t = (pn(x // 2 * 2, y, 8, seed % 3 + 11) * 0.7 + pn(x, y, 4, seed) * 0.3 - (1 - rust)) / rust * valley
                c = rusty(c, t * 1.1, k)
                if kind != "plain":
                    row = ly - 3 if kind == "lap" else ny
                    for nx, ln in nails.items():
                        if x == nx and row < y <= row + ln:            # gỉ chảy xuống theo sườn từ mũ đinh
                            c = rusty(c, 0.8 * (1 - (y - row) / ln) ** 0.7, k)
                        elif abs(x - nx) + abs(y - row) == 1:          # quầng gỉ quanh đinh
                            c = rusty(c, 0.75, k)
                    if kind == "lap":
                        if ly - 3 < y < ly:
                            c = rusty(c, 0.35 * (y - ly + 3) / 3 + rust * 0.4, k)   # nước đọng trước mép chồng
                        elif y == ly:
                            c = lit(c, 1.32)                           # mép tấm trên: gờ sáng
                        elif y == ly + 1:
                            c = lit(c, 0.52)                           # bóng tấm trên đổ xuống
                        elif y == ly + 2:
                            c = lit(c, 0.8)
                if x == 0:
                    c = lit(c, 1.22)                                   # mép chồng dọc
                elif x == 1:
                    c = lit(c, 0.62)
                px[x, y] = tuple(int(v) for v in c)
        if kind != "plain":
            row = ly - 3 if kind == "lap" else ny
            for nx in nails:
                px[nx, row] = (214, 212, 198)                          # mũ đinh (long đền) bắt sáng
        return img

    def shade_box(px, x0, y0, x1, y1, k=0.55):                       # bóng đổ xuống-phải của vật đặt trên mái
        for y in range(y0, y1):
            for x in range(x0, x1):
                if 0 <= x < 32 and 0 <= y < 32:
                    px[x, y] = tuple(int(v) for v in lit(px[x, y], k))

    def patch(px, x0, y0, w, h, color):
        shade_box(px, x0 + 2, y0 + 2, x0 + w + 2, y0 + h + 2)
        for y in range(y0, y0 + h):
            for x in range(x0, x0 + w):
                k = wave[(x + 4) % 8]                                  # sóng lệch nửa chu kỳ: tấm vá đặt chéo lớp
                c = mul(color, k)
                if pn(x, y, 4, 77) > 0.6:
                    c = rusty(c, 0.6, k)
                if y == y0:
                    c = lit(c, 1.3)
                elif y == y0 + h - 1 or x == x0 + w - 1:
                    c = lit(c, 0.7)
                px[x, y] = tuple(int(v) for v in c)
        for x, y in ((x0 + 1, y0 + 1), (x0 + w - 2, y0 + 1), (x0 + 1, y0 + h - 2), (x0 + w - 2, y0 + h - 2)):
            px[x, y] = (190, 188, 178)

    def rock(px, x0, y0, w=5, h=4, col=(118, 116, 110)):
        shade_box(px, x0 + 1, y0 + 2, x0 + w + 1, y0 + h + 1)
        for dy in range(h):
            for dx in range(w):
                if (dx in (0, w - 1)) and (dy in (0, h - 1)):
                    continue
                k = 1.25 if dy == 0 or dx == 0 else 0.7 if dy == h - 1 or dx == w - 1 else 1.0
                px[x0 + dx, y0 + dy] = mul(col, k)

    def tire(px, cx, cy):
        for y in range(cy - 5, cy + 10):
            for x in range(cx - 5, cx + 10):
                if math.hypot(x - cx - 1.5, y - cy - 2.5) <= 7 and 0 <= x < 32 and 0 <= y < 32:
                    px[x, y] = tuple(int(v) for v in lit(px[x, y], 0.55))
        for y in range(cy - 7, cy + 8):
            for x in range(cx - 7, cx + 8):
                d = math.hypot(x - cx + 0.5, y - cy + 0.5)
                if 3.2 < d <= 7:
                    ang = math.atan2(y - cy, x - cx)
                    k = 1 + 0.45 * -math.cos(ang - math.radians(225 - 180))  # sáng phía trên-trái của vành ngoài
                    if d > 6.2:
                        k *= 0.7
                    elif d < 4:
                        k = 2.0 - k                                    # vành trong ngược sáng
                    tread = 0.85 if int((ang + 4) * 6) % 2 and d > 5 else 1.0
                    px[x, y] = mul((34, 34, 40), k * tread)
                elif d <= 3.2:
                    px[x, y] = tuple(int(v) for v in lit(px[x, y], 0.55))   # lòng lốp: mái tối

    colours = (("blue", (84, 96, 106), 0.42), ("rust", TIN_RUST, 0.62), ("teal", TIN_TEAL, 0.46))
    out = []
    for ci, (cname, base, rust) in enumerate(colours):
        for ki, kind in enumerate(("plain", "nails", "lap")):
            name = f"roof_tin_{cname}" + ("" if kind == "plain" else f"_{kind}")
            out.append((name, sheet(base, rust, ci * 10 + ki + 1, kind)))
    grey = (84, 96, 106)
    img = sheet(grey, 0.32, 41, "plain")
    px = img.load()
    patch(px, 6, 7, 17, 13, TIN_RED)
    rock(px, 23, 4); rock(px, 9, 23, 6, 4, (104, 100, 96))
    out.append(("roof_tin_patch", img))
    img = sheet(grey, 0.32, 42, "nails")
    px = img.load()
    tire(px, 13, 14)
    for x, y, c in ((24, 22, (120, 62, 48)), ):                      # nửa viên gạch
        rock(px, x, y, 6, 4, c)
    out.append(("roof_tin_tire", img))
    res = []
    for name, im in out:
        im = im.quantize(24, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
        im.save(TILES / f"{name}.png")
        res.append((name, im))
    return res


def roof_field(tiles, w=14, h=9):
    """Ghép mái giống Level07SceneBuilder: cùng màu theo khối 7×5, hàng xà gồ liền (plain/nails/lap theo y), thỉnh
    thoảng 1 tấm khác màu và đồ chặn mái."""
    img = Image.new("RGB", (w * 32, h * 32))
    for cy in range(h):
        for cx in range(w):
            hsh = random.Random(cx * 7919 ^ cy * 104729).random()
            blk = random.Random((cx // 7) * 31 ^ (cy // 5) * 17).random()
            col = "blue" if blk < 0.6 else "rust" if blk < 0.85 else "teal"
            if hsh < 0.08:
                col = ("blue", "rust", "teal")[int(hsh * 100) % 3]
            kind = ("", "_nails", "_lap")[(cy + int(blk * 3)) % 3]
            name = f"roof_tin_{col}{kind}"
            if hsh > 0.96:
                name = "roof_tin_patch" if hsh > 0.98 else "roof_tin_tire"
            img.paste(tiles[name], (cx * 32, cy * 32))
    return img


# ===================================================================== tường tôn ổ chuột (màn 7)
FENCE_W = 256                                                      # 1 dải = 8 ô, lặp vòng liền mép


def fence_strip(seed):
    """Một DẢI tường tôn 256×64 (8 ô × 2 ô) ghép từ tấm tôn nhặt nhạnh — cắt thành 8 tile nối tiếp nhau.
    Bố cục theo tường tôn xóm nghèo thật:
    - Tấm KHÔNG đều: rộng 10–40 px (có mảnh vụn hẹp), cao lệch nhau, có tấm hơi nghiêng; chồng lên nhau 2–7 px theo
      thứ tự lộn xộn, thỉnh thoảng hở khe thấy tối phía sau.
    - Mép trên mỗi tấm một kiểu: bằng nhưng lượn theo sóng, cắt xiên, rách lởm chởm, góc gập (thấy mặt sau tấm).
    - Vật liệu lẫn lộn: tôn sóng mịn (3–6 px như mái nhà slum_*), tôn sơn bạc màu tróc ra gỉ, tấm ván ép.
    - Cột gỗ đóng phía trước ở vài mối nối (nhô cao hơn tôn), nẹp gỗ ngang đóng đinh, lỗ gỉ thủng, gạch/đá chèn chân.
    Style như nhà slum_*: tương phản sóng thấp, gỉ thành vệt dọc thưa, sáng trên-trái (bóng tấm trước đổ sang phải),
    viền 1 px OUT theo bóng trên, chân tối dần (AO)."""
    W, H = FENCE_W, 64
    r = random.Random(seed)
    col = [[None] * H for _ in range(W)]                            # màu
    zb = [[-1] * H for _ in range(W)]                               # thứ tự lớp (bóng đổ)
    rust_dk, rust_or, mud = (86, 52, 38), (128, 76, 46), (52, 46, 40)

    def pn(x, y, s, sd):                                            # value noise lặp vòng theo trục x (chu kỳ W)
        n = W // s
        def h(i, j):
            return random.Random((i % n) * 92821 ^ j * 68917 ^ sd).random()
        i, j, fx, fy = x // s, y // s, (x % s) / s, (y % s) / s
        return (h(i, j) * (1 - fx) + h(i + 1, j) * fx) * (1 - fy) + (h(i, j + 1) * (1 - fx) + h(i + 1, j + 1) * fx) * fy

    def rusty(c, t, k=1.0):
        return blend(c, mul(rust_or if k > 1.04 else rust_dk, k), max(0.0, min(0.85, t)))

    def put(x, y, c, z):
        x %= W
        if 0 <= y < H:
            col[x][y], zb[x][y] = c, z

    kinds = [("grey", (80, 92, 102)), ("grey", (80, 92, 102)), ("grey", (84, 94, 100)), ("galv", (94, 102, 106)),
             ("rust", TIN_RUST), ("rust", (98, 66, 52)), ("teal", TIN_TEAL), ("paint_red", (112, 58, 50)),
             ("paint_blue", (58, 78, 108)), ("ply", None)]
    x, z, sheets = 0, 0, []
    while x < W:
        kind, base = r.choice(kinds)
        w = r.randint(10, 16) if r.random() < 0.18 else r.randint(24, 40) if kind == "ply" else r.randint(20, 36)
        sheets.append(dict(x0=x, w=w, kind=kind, base=base, z=r.randint(0, 9), top=r.randint(1, 13),
                           shape=r.choice(("flat", "flat", "slant", "slant", "torn", "dog")),
                           slant=r.choice((-1, 1)) * r.randint(2, 7), tilt=r.choice((0, 0, 0, -1, 1, 2, -2)),
                           period=r.choice((3, 4, 4, 6)), rust=r.uniform(0.2, 0.7), seed=r.randrange(1 << 20),
                           foot=r.choice((63, 63, 63, 62, 61))))
        x += w - (r.randint(2, 7) if r.random() > 0.1 else -r.randint(1, 2))   # chồng tấm, hiếm khi hở khe
    # khe hở ở mép vòng: tấm cuối nối lại tấm đầu (vẽ theo x % W nên tự lặp)
    for zi, sh in enumerate(sorted(sheets, key=lambda d: d["z"])):
        sr = random.Random(sh["seed"])
        tops, t = [], sh["top"]
        for u in range(sh["w"]):
            if sh["shape"] == "slant":
                t = sh["top"] + round(sh["slant"] * u / sh["w"])
            elif sh["shape"] == "torn":
                t = max(0, min(16, t + sr.choice((-1, 0, 0, 1))))
            tops.append(t + (0 if sh["kind"] == "ply" else (1 if u % sh["period"] == sh["period"] // 2 else 0)))
        dog = sr.choice(("l", "r")) if sh["shape"] == "dog" else None
        ds = sr.randint(4, 7)
        nails_y = (sr.randint(14, 22), sr.randint(42, 50))
        streaks = {sr.randrange(sh["w"]): sr.randint(6, 26) for _ in range(sr.randint(1, 3))}
        for u in range(sh["w"]):
            for y in range(tops[u], sh["foot"] + 1):
                xx = sh["x0"] + u + round(sh["tilt"] * (y - 32) / 64)
                if sh["kind"] == "ply":
                    c = mul(blend(WOOD_V.at(xx + sh["seed"], y), (100, 88, 72), 0.35), 0.9)
                    k = 1.0
                    if (u + 3) % 13 == 0:
                        c = lit(c, 0.7)                                         # đường ghép lớp ván
                    if pn(xx, y, 8, sh["seed"]) > 0.72:
                        c = blend(c, (44, 40, 36), 0.5)                         # ố nước
                else:
                    ph = u % sh["period"]
                    k = 1 + 0.12 * math.cos(2 * math.pi * (ph - sh["period"] * 0.35) / sh["period"])
                    c = mul(sh["base"], k * (1 + (pn(xx, y, 2, sh["seed"]) - 0.5) * 0.06))
                    n = pn(xx, y // 2, 6, sh["seed"]) * 0.7 + pn(xx, y, 3, sh["seed"] + 1) * 0.3
                    if sh["kind"].startswith("paint"):                          # sơn tróc → lộ gỉ/tôn xám
                        if n > 0.62:
                            c = rusty(mul((84, 92, 98), k), (n - 0.62) * 4, k)
                    elif n > 1 - sh["rust"] * 0.6:
                        c = rusty(c, (n - 1 + sh["rust"] * 0.6) * 3, k)
                    if u in streaks and y - tops[u] < streaks[u]:
                        c = rusty(c, 0.6 * (1 - (y - tops[u]) / streaks[u]), k)   # gỉ chảy từ mép trên
                    for ny in nails_y:
                        if ph == sh["period"] // 2 and ny < y < ny + 7 and (u // sh["period"]) % 2 == 0:
                            c = rusty(c, 0.45 * (1 - (y - ny) / 7), k)
                c = lit(c, 0.98 - 0.16 * y / 63)                                # trên sáng, xuống tối
                if y >= 54:
                    c = blend(c, mud, min(0.6, (y - 54) / 9 * (0.4 + pn(xx, y, 4, 9) * 0.7)))
                if y >= 60:
                    c = lit(c, 0.62 + 0.04 * (63 - y))                          # AO sát đất
                if y == tops[u]:
                    c = lit(c, 1.3)                                             # gờ mép trên
                if u == 0:
                    c = lit(c, 1.15)
                elif u == sh["w"] - 1:
                    c = lit(c, 0.8)
                if dog:                                                         # góc gập: thấy mặt sau, tối hơn
                    du = u if dog == "l" else sh["w"] - 1 - u
                    dy = y - tops[u]
                    if du + dy < ds:
                        continue
                    if du + dy < ds + 3 and du < ds and dy < ds:
                        c = lit(mul(sh["base"] or (96, 84, 70), 0.75), 0.8) if du + dy > ds else OUT
                put(xx, y, c, zi)
            for ny in nails_y:                                                  # đinh
                if sh["kind"] == "ply" or u % (sh["period"] * 2) == sh["period"] // 2:
                    if (u in (2, sh["w"] - 3)) or sh["kind"] != "ply":
                        xx = sh["x0"] + u + round(sh["tilt"] * (ny - 32) / 64)
                        if 2 <= u < sh["w"] - 2 and tops[u] < ny:
                            put(xx, ny, (176, 172, 160), zi)
    zt = len(sheets)
    # lỗ gỉ thủng
    for _ in range(r.randint(1, 2)):
        hx, hy = r.randrange(W), r.randint(26, 50)
        for dx in range(-2, 3):
            for dy in range(-1, 3):
                xx = (hx + dx) % W
                if col[xx][hy + dy] is None:
                    continue
                d = abs(dx) + abs(dy - 0.5)
                if d < 1.6:
                    col[xx][hy + dy] = INTERIOR
                elif d < 3:
                    col[xx][hy + dy] = rusty(col[xx][hy + dy], 0.8, 0.9)
    # nẹp gỗ: lúc ngang (hơi xệ 0–2 px), lúc chéo như thanh giằng đóng vội — mỗi dải trộn cả hai kiểu
    modes = ["flat", "diag"] + [r.choice(("flat", "diag")) for _ in range(r.randint(0, 1))]
    for mode in modes:
        if mode == "flat":
            bx, bw, by = r.randrange(W), r.randint(40, 90), r.randint(26, 38)
            rise = r.choice((-2, -1, 0, 0, 1, 2))
        else:
            bx, bw = r.randrange(W), r.randint(34, 60)
            rise = r.choice((-1, 1)) * r.randint(14, 24)
            by = r.randint(30, 46) if rise < 0 else r.randint(14, 26)
        for u in range(bw):
            y0 = by + round(rise * u / bw)
            for dy in range(5):
                c = mul(blend(WOOD.at(bx + u, by + dy), (92, 74, 56), 0.4), 0.85)   # vân gỗ chạy theo thanh
                c = lit(c, 1.25) if dy == 0 else lit(c, 0.7) if dy == 4 else c
                put(bx + u, y0 + dy, c, zt)
            if u % 23 == 5 or u in (2, bw - 3):
                put(bx + u, y0 + 2, (170, 166, 154), zt)                         # đinh, có cả 2 đầu thanh
    # cột gỗ phía trước ở vài mối nối, nhô cao hơn tôn
    for sh in sheets:
        if r.random() < 0.28:
            px0, top = sh["x0"] - 2, max(0, sh["top"] - r.randint(1, 6))
            for u in range(5):
                for y in range(top, 64):
                    c = mul(blend(WOOD_V.at(px0 + u, y), (84, 66, 50), 0.4), 0.8)
                    c = lit(c, 1.25) if u == 0 else lit(c, 0.68) if u == 4 else c
                    if y == top:
                        c = lit(c, 1.3)
                    if y >= 60:
                        c = lit(c, 0.65)
                    put(px0 + u, y, c, zt + 1)
    # gạch / đá chèn chân
    for _ in range(r.randint(3, 5)):
        gx, gw, gh = r.randrange(W), r.randint(5, 8), r.randint(3, 5)
        gc = r.choice(((112, 60, 48), (104, 102, 98), (92, 88, 84)))
        for u in range(gw):
            for dy in range(gh):
                if (u in (0, gw - 1)) and dy == 0:
                    continue
                k = 1.25 if dy == 0 else 0.7 if dy == gh - 1 or u == gw - 1 else 1.0
                put(gx + u, 64 - gh + dy, mul(gc, k), zt + 2)
    # bóng đổ sang phải từ lớp trước + viền tối theo mép trên
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = img.load()
    for x in range(W):
        for y in range(H):
            c = col[x][y]
            if c is None:
                if y + 1 < H and col[x][y + 1] is not None:
                    px[x, y] = OUT + (255,)
                continue
            z0, z1, z2 = zb[x][y], zb[(x - 1) % W][y], zb[(x - 2) % W][y]
            if z1 > z0 or (y > 0 and col[x][y - 1] is not None and zb[x][y - 1] > z0 + 0 and zb[x][y - 1] >= zt):
                c = lit(c, 0.55)
            elif z2 > z0:
                c = lit(c, 0.78)
            px[x, y] = tuple(int(v) for v in c) + (255,)
    a = img.getchannel("A")
    img = img.convert("RGB").quantize(40, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGBA")
    img.putalpha(a)
    return img


def fence_side_strip(seed, x0=13, offs=(-2, 2)):
    """Tường tôn chạy dọc (bắc–nam) nhìn từ trên-trước: chỉ thấy MÉP TRÊN các tấm — dải 32×128 (4 ô, lặp vòng) gồm
    các đoạn tấm dài ngắn khác nhau, lệch trái phải, chồng mép; tôn thì mép răng cưa theo sóng, ván ép mép thẳng;
    đầu cột gỗ. x0 = cột bắt đầu dải: 13 giữa ô, 1 sát mép trái, 24 sát mép phải (áp vào phía có đường đi)."""
    W, H = 32, 128
    r = random.Random(seed)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    px = img.load()
    y = 0
    while y < H:
        ln = r.randint(10, 34)
        kind = r.choice(("grey", "grey", "rust", "teal", "ply", "galv"))
        base = {"grey": (80, 92, 102), "rust": TIN_RUST, "teal": TIN_TEAL, "ply": (96, 80, 64), "galv": (94, 102, 106)}[kind]
        off, per = r.randint(*offs), r.choice((3, 4, 6))
        for yy in range(y, y + ln + r.randint(1, 3)):
            cx = x0 + off + (0 if kind == "ply" or (yy // per) % 2 else 1)          # mép tôn: răng cưa nhẹ theo sóng
            for i, k in ((-1, None), (0, 1.25), (1, 1.05), (2, 0.92), (3, 0.8), (4, 0.68), (5, None)):
                xx, yw = cx + i, yy % H
                if not 0 <= xx < W:
                    continue
                if k is None:
                    if px[xx, yw][3] == 0:
                        px[xx, yw] = OUT + (255,)
                    continue
                c = mul(base, k)
                if kind != "ply" and random.Random(yy * 31 + i).random() < 0.18:
                    c = blend(c, (112, 68, 46), 0.5)
                px[xx, yw] = tuple(int(v) for v in c) + (255,)
        if r.random() < 0.3:                                           # đầu cột gỗ nhìn từ trên
            for dy in range(5):
                for dx in range(5):
                    c = mul((92, 72, 54), 1.25 if dx == 0 or dy == 0 else 0.7 if dx == 4 or dy == 4 else 1.0)
                    if 0 <= x0 - 1 + off + dx < W:
                        px[x0 - 1 + off + dx, (y + dy) % H] = c + (255,)
        y += ln
    return img


def fence_tiles():
    """3 dải ngang (24 tile mặt tường 32×64, pivot 0.25: nửa trên nhô lên ô phía sau) + 1 dải dọc (4 tile, nội dung
    ở nửa trên vì mép trên của tường dọc chiếu lên đúng 1 ô). Builder đặt theo x/y liên tiếp nên các tấm nối liền."""
    out = []
    for s in range(3):
        strip = fence_strip(7001 + s * 97)
        for i in range(8):
            out.append((f"tin_fence_h{s}_{i}", strip.crop((i * 32, 0, i * 32 + 32, 64))))
    # Dọc: nửa trên = đoạn của chính ô (mép trên chiếu lên 1 ô), 16 px đầu nửa dưới = đoạn của ô kế dưới (trùng pixel
    # với ô đó) để ô cuối chạy xuống chồng lên mép trên rào ngang, không hở khe.
    for suffix, x0, offs in (("", 13, (-2, 2)), ("l", 1, (0, 2)), ("r", 24, (-2, 0))):
        side = fence_side_strip(7301, x0, offs)
        for i in range(4):
            t = Image.new("RGBA", (32, 64), (0, 0, 0, 0))
            t.paste(side.crop((0, i * 32, 32, i * 32 + 32)), (0, 0))
            t.paste(side.crop((0, (i + 1) % 4 * 32, 32, (i + 1) % 4 * 32 + 16)), (0, 32))
            out.append((f"tin_fence_v{suffix}_{i}", t))
    for name, im in out:
        im.save(TILES / f"{name}.png")
    return out


def register(items):
    m = json.loads((PROPS / "props.json").read_text())
    ids = {n for n, _ in items}
    m["props"] = [p for p in m["props"] if p["id"] not in ids]
    for n, img in items:
        m["props"].append({"id": n, "file": f"{n}.png", "size": list(img.size), "pixelsPerUnit": 32,
                           "pivot": [0.5, round(FOOT / img.height, 4)], "anchor": "bottom_center",
                           "role": "building", "occlusionPolicy": "ysort"})
    (PROPS / "props.json").write_text(json.dumps(m, indent=2, ensure_ascii=False) + "\n")


def preview(items, path):
    """Nhà trên nền dirt_alley cạnh Rook + prop AI có sẵn để so tỉ lệ và style, phóng 3×."""
    tile = Image.open(TILES / "dirt_alley.png").convert("RGBA")
    W, H = sum(im.width for _, im in items) + 8 * len(items) + 110, 250
    bg = Image.new("RGBA", (W, H))
    for y in range(0, H, 32):
        for x in range(0, W, 32):
            bg.paste(tile, (x, y))
    foot, x = 236, 8
    for _, img in items:
        bg.alpha_composite(img, (x, foot - img.height + FOOT))
        x += img.width + 8
    rook = Image.open("Assets/BreakoutIsle/Art/Characters/RookCivilian/idle/idle.png").convert("RGBA").crop((0, 0, 64, 64))
    bg.alpha_composite(rook, (60, foot - 58))
    bg.alpha_composite(Image.open(PROPS / "dumpster.png").convert("RGBA"), (W - 100, foot - 90))
    bg.resize((W * 3, H * 3), Image.NEAREST).save(path)


if __name__ == "__main__":
    if "--fence" in sys.argv:
        fence_tiles()
        sys.exit(0)
    if "--roofs" in sys.argv:
        tiles = dict(roof_tiles())
        sheet = roof_field(tiles)
        if len(sys.argv) > 2:
            sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(sys.argv[-1])
        sys.exit(0)
    if "--new" in sys.argv:                                          # chỉ vẽ đợt bổ sung, không đụng các căn cũ
        items = [f() for f in (NEW2 if "--props" in sys.argv else NEW3 if "--pawnshop" in sys.argv else NEW)]
        register(items)
        for n, img in items:
            l, t, r, _ = img.getbbox()
            print(f"{n}: left {(img.width / 2 - l) / 32:.3f} right {(r - img.width / 2) / 32:.3f} height {(img.height - t - FOOT) / 32:.3f}")
        out = [a for a in sys.argv[1:] if not a.startswith("--")]
        if out:
            preview(items, out[0])
        sys.exit(0)
    items = [shack_tin(), hut_stilts(), house_twostorey(), shack_collapsed(),
             side_house("slum_side_tin_r", lambda x, y: CORR.at(x, y), (90, 100, 108), "right", seed=2),
             side_house("slum_side_plank_r", lambda x, y: WOOD.at(x, y), TIN_RUST, "right", seed=5),
             side_house("slum_side_tin_l", lambda x, y: CORR.tinted(x, y, TIN_TEAL), (90, 100, 108), "left", seed=4),
             side_house("slum_side_plank_l", lambda x, y: WOOD.at(x + 7, y), (110, 70, 58), "left", seed=7),
             back_tin(), back_plank()]
    extra = [f() for f in EXTRA]
    items += extra
    register(items)
    for n, img in extra:                                             # bề rộng mái quanh pivot (ô) cho Level07SceneBuilder.HouseExtent
        l, _, r, _ = img.getbbox()
        print(f"{n}: left {(img.width / 2 - l) / 32:.3f} right {(r - img.width / 2) / 32:.3f}")
    if len(sys.argv) > 1:
        preview(items[:10], sys.argv[1])
    if len(sys.argv) > 2:
        preview(extra, sys.argv[2])
    print([n for n, _ in items])
