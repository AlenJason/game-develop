"""Bộ vẽ props rừng Map 2 theo style bộ props AI cũ — Docs/_specs/map2-art-redraw.md.

Mỗi pixel giữ (chất liệu, độ sáng 0..1). Lúc xuất, độ sáng nội suy liên tục trên ramp đo từ props AI cũ
(stump, moss_rock, tent, bear_trap…) + lệch màu nhẹ theo vùng 3 px → nhiều sắc, mượt, không lấm tấm.
Sau đó thêm viền charcoal xanh-tím (dưới-phải đậm hơn) và tùy chọn búi cỏ teal ở chân vật.

Quy ước toạ độ ảnh: x sang phải, y xuống dưới; sáng từ trên-trái.
"""
import math
import random

from PIL import Image


def _hex(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


# Ramp tối → sáng, đo từ props AI cũ (Docs/_specs/map2-art-redraw.md) hoặc suy từ chúng.
RAMPS = {k: [_hex(c) for c in v] for k, v in {
    "wood": ["#272628", "#383430", "#4d453b", "#5f5243", "#72614d", "#887259", "#9c8263", "#b0946f"],
    "bark": ["#1f1f24", "#2e2b2e", "#403b3c", "#4b444a", "#554d45", "#635f51", "#746555", "#867461"],
    "stone": ["#1e2d35", "#273c44", "#314b50", "#3d545a", "#4c6067", "#586e76", "#63787f", "#7a8e97"],
    "concrete": ["#2a3134", "#3a4245", "#4b5355", "#5c6464", "#6c7472", "#7d8580", "#8f968e", "#a2a89c"],
    "moss": ["#24372f", "#2d4439", "#364f48", "#415d4e", "#4e6757", "#5a7963", "#67835e", "#789368"],
    "leaf": ["#141f27", "#1b2b34", "#23373e", "#2f4a4d", "#385c5b", "#49675f", "#587b6c", "#6b8d78", "#7d9e84"],
    "canvas": ["#262819", "#313321", "#4a4c2e", "#565a34", "#64663d", "#717344", "#8d8957", "#a4a362"],
    "paint": ["#172a26", "#1f3a30", "#294a3b", "#335a45", "#40694f", "#4f795a", "#608a66", "#759b74"],
    "metal": ["#191a24", "#2a2b35", "#42444c", "#52544f", "#5c5748", "#6c7471", "#878b81", "#a1a398"],
    "rust": ["#2b1c1e", "#44282d", "#5a3329", "#6f4230", "#85543a", "#9a6a48", "#ad7f58"],
    "rope": ["#3a3226", "#544833", "#6f6043", "#8a7954", "#a39168", "#b9a77c", "#ccbc92"],
    "pole": ["#3b2216", "#5a321c", "#7a4524", "#99592c", "#b06d37", "#c48447", "#d39c5e"],
    "water": ["#0d1c22", "#12262d", "#173139", "#1f3d44", "#2a4a50", "#35585c"],
    "lily": ["#1c2d24", "#253b2c", "#304a33", "#3d5a3b", "#4c6a44", "#5c7b4f", "#6e8c5c", "#85a06e"],
    "petal": ["#6b5560", "#8a6f7a", "#a88b93", "#c2a6aa", "#d7c0bf", "#e7d6cf"],
    "fire": ["#3a1e1a", "#5e2a1e", "#86401f", "#ad5c26", "#c97d34", "#dc9f4c", "#ecc171", "#f8e0a6"],
    "ember": ["#2a1512", "#4a1d14", "#7a2c16", "#a8461c"],
    "glow": ["#5a4320", "#8a6a2c", "#b8903a", "#dcb655", "#f0d27a", "#fbe8a8"],
    "lamp_green": ["#16301f", "#1f4a2b", "#2c6a3a", "#3f8f4c", "#62b565", "#9bd98e"],
    "lamp_red": ["#3a1214", "#5c1a1a", "#862622", "#b0382a", "#d25a3c", "#ec8a62"],
    "lamp_amber": ["#3d2a12", "#5e4116", "#87601e", "#b18428", "#d6aa3e", "#f0cf72"],
    "gauge": ["#0f2430", "#163847", "#1f4e60", "#2c6778", "#3f8090", "#5c9ba8"],
    "gold": ["#4a3818", "#6e5420", "#97762c", "#bf9a3c", "#ddbc58", "#f2dc8a"],
    "spill": ["#11303a", "#163943", "#1f4a52", "#2a5a60", "#3f7378", "#66989a", "#9cc2c0", "#d2e6e0"],
    "dark": ["#0e1116", "#151a20", "#1b2129", "#222a32"],
}.items()}
OUTLINE = (24, 20, 34)


def _lattice(n, seed):
    rnd = random.Random(seed)
    return [[rnd.random() for _ in range(n)] for _ in range(n)]


_J = _lattice(64, 91)


def _vnoise(x, y, cell=3.0):
    gx, gy = x / cell, y / cell
    ix, iy = math.floor(gx), math.floor(gy)
    fx, fy = gx - ix, gy - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    g = lambda a, b: _J[b % 64][a % 64]
    top = g(ix, iy) + (g(ix + 1, iy) - g(ix, iy)) * fx
    bot = g(ix, iy + 1) + (g(ix + 1, iy + 1) - g(ix, iy + 1)) * fx
    return top + (bot - top) * fy


def hash01(*v):
    h = 2166136261
    for k in v:
        h = ((h ^ (int(k) & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    return (h & 0xFFFF) / 65535.0


class Sprite:
    def __init__(self, w, h, seed=1):
        self.w, self.h = w, h
        self.mat = [[None] * w for _ in range(h)]
        self.sh = [[0.0] * w for _ in range(h)]
        self.alpha = [[255] * w for _ in range(h)]
        self.seed = seed
        self.no_outline = set()
        self.light = 0.16

    # ---- primitives -----------------------------------------------------
    def put(self, x, y, mat, s, alpha=255):
        x, y = int(x), int(y)
        if 0 <= x < self.w and 0 <= y < self.h:
            self.mat[y][x] = mat
            self.sh[y][x] = max(0.0, min(1.0, s))
            self.alpha[y][x] = alpha

    def fill(self, inside, shade, mat, box=None):
        """Tô mọi pixel inside(x, y) với độ sáng shade(x, y)."""
        x0, y0, x1, y1 = box or (0, 0, self.w, self.h)
        for y in range(max(0, int(y0)), min(self.h, int(math.ceil(y1)))):
            for x in range(max(0, int(x0)), min(self.w, int(math.ceil(x1)))):
                if inside(x, y):
                    self.put(x, y, mat, shade(x, y))

    def box3q(self, x, y, w, front, top, mat, lit=0.62, grain=None):
        """Khối hộp góc 3/4: mặt trên cao `top` px (sáng), mặt trước cao `front` px (tối dần xuống dưới).
        (x, y) = góc trên-trái của mặt trên."""
        for yy in range(top):
            for xx in range(w):
                s = lit + 0.18 - 0.10 * xx / max(1, w - 1) - 0.06 * yy / max(1, top)
                if yy == 0:
                    s += 0.08
                self.put(x + xx, y + yy, mat, s + (grain(x + xx, y + yy) if grain else 0))
        for yy in range(front):
            for xx in range(w):
                s = lit - 0.12 - 0.22 * yy / max(1, front - 1) - 0.08 * xx / max(1, w - 1)
                if yy == 0:
                    s -= 0.10                      # mép gãy giữa mặt trên và mặt trước
                if xx == 0:
                    s += 0.06
                self.put(x + xx, y + top + yy, mat, s + (grain(x + xx, y + top + yy) if grain else 0))

    def cyl_v(self, cx, top, bottom, r, mat, lit=0.6, cap=None, grain=None):
        """Trụ đứng (cọc gỗ, cột): sáng bên trái, mặt cắt trên là elip `cap`."""
        for y in range(int(top), int(bottom)):
            for x in range(int(cx - r), int(cx + r) + 1):
                u = (x + 0.5 - cx) / r
                if abs(u) > 1:
                    continue
                s = lit + 0.28 * (-u) - 0.18 * u * u - 0.12 * (y - top) / max(1, bottom - top)
                self.put(x, y, mat, s + (grain(x, y) if grain else 0))
        if cap:
            ry = max(1.0, r * 0.45)
            for y in range(int(top - ry), int(top + ry) + 1):
                for x in range(int(cx - r), int(cx + r) + 1):
                    d = ((x + 0.5 - cx) / r) ** 2 + ((y + 0.5 - top) / ry) ** 2
                    if d <= 1:
                        ring = 0.5 + 0.5 * math.cos(math.sqrt(d) * 9)
                        self.put(x, y, cap, 0.62 + 0.18 * ring - 0.15 * d)

    def cyl_h(self, left, right, cy, r, mat, lit=0.6, end=None, grain=None):
        """Khúc gỗ nằm ngang: sáng phía trên, đầu cắt bên phải là elip `end`."""
        for x in range(int(left), int(right)):
            for y in range(int(cy - r), int(cy + r) + 1):
                v = (y + 0.5 - cy) / r
                if abs(v) > 1:
                    continue
                s = lit + 0.26 * (-v) - 0.2 * v * v - 0.06 * (x - left) / max(1, right - left)
                self.put(x, y, mat, s + (grain(x, y) if grain else 0))
        if end:
            rx = max(1.0, r * 0.55)
            for y in range(int(cy - r), int(cy + r) + 1):
                for x in range(int(right - rx), int(right + rx) + 1):
                    d = ((x + 0.5 - right) / rx) ** 2 + ((y + 0.5 - cy) / r) ** 2
                    if d <= 1:
                        ring = 0.5 + 0.5 * math.cos(math.sqrt(d) * 8)
                        self.put(x, y, end, 0.6 + 0.2 * ring - 0.18 * d)

    def ellipse(self, cx, cy, rx, ry, mat, lit=0.6, dome=0.35):
        def shade(x, y):
            u, v = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
            return lit + dome * (-0.6 * u - 0.8 * v) - 0.2 * (u * u + v * v)
        self.fill(lambda x, y: ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1, shade, mat,
                  (cx - rx - 1, cy - ry - 1, cx + rx + 2, cy + ry + 2))

    def poly(self, pts, mat, shade):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]

        def inside(x, y):
            px_, py_ = x + 0.5, y + 0.5
            c = False
            for i in range(len(pts)):
                (ax, ay), (bx, by) = pts[i], pts[i - 1]
                if (ay > py_) != (by > py_) and px_ < (bx - ax) * (py_ - ay) / (by - ay) + ax:
                    c = not c
            return c
        self.fill(inside, shade, mat, (min(xs), min(ys), max(xs) + 1, max(ys) + 1))

    def line(self, x0, y0, x1, y1, mat, s, width=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
        for i in range(n + 1):
            t = i / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            for dx in range(width):
                for dy in range(width):
                    self.put(round(x - width / 2 + dx + 0.5), round(y - width / 2 + dy + 0.5), mat, s)

    def tuft(self, cx, base, height, seed, spread=6, blades=7, mat="leaf"):
        """Búi lá dương xỉ ở chân vật (như stump, moss_rock): lá cong xoè, gân giữa + lá con so le, sáng ở ngọn."""
        rnd = random.Random(seed)
        fronds = []
        for b in range(blades):
            side = -1 if b % 2 == 0 else 1
            ang = math.radians(side * rnd.uniform(25, 75))
            fronds.append((ang, height * rnd.uniform(0.7, 1.0), cx + rnd.uniform(-spread, spread) * 0.6))
        fronds.sort(key=lambda f: -abs(f[0]))          # lá ngả nhiều vẽ trước, lá đứng vẽ sau (nằm trên)
        for ang, hgt, x0 in fronds:
            n = int(hgt * 1.3)
            for i in range(n):
                t = i / max(1, n)
                bend = ang * (0.6 + 0.8 * t)            # lá cong dần ra ngoài
                x = x0 + math.sin(bend) * i * 0.85
                y = base - math.cos(bend) * i * 0.85
                s = 0.38 + 0.5 * t + (0.12 if ang < 0 else -0.04)
                self.put(round(x), round(y), mat, s)
                if 0.15 < t < 0.85 and i % 2 == 0:      # lá con hai bên gân
                    nx, ny = math.cos(bend), math.sin(bend)
                    self.put(round(x + nx), round(y + ny), mat, s - 0.1)
                    self.put(round(x - nx), round(y - ny), mat, s + 0.06)

    def moss(self, cx, cy, rx, ry, seed):
        """Cụm rêu lổn nhổn bám trên mặt vật."""
        rnd = random.Random(seed)
        bumps = [(cx + rnd.uniform(-rx, rx) * 0.7, cy + rnd.uniform(-ry, ry) * 0.5, rnd.uniform(0.45, 0.75)) for _ in range(5)]
        for y in range(int(cy - ry - 2), int(cy + ry + 3)):
            for x in range(int(cx - rx - 2), int(cx + rx + 3)):
                for bx, by, k in bumps:
                    u, v = (x + 0.5 - bx) / (rx * k), (y + 0.5 - by) / (ry * k)
                    if u * u + v * v <= 1:
                        self.put(x, y, "moss", 0.6 - 0.3 * u - 0.35 * v + 0.12 * (hash01(x, y, seed) - 0.5))
                        break

    def chamfer(self, x0, y0, x1, y1, r=1):
        """Bo/vạt 4 góc của hình chữ nhật đã vẽ (x1, y1 tính cả biên)."""
        for k in range(r):
            for j in range(r - k):
                for (x, y) in ((x0 + j, y0 + k), (x1 - j, y0 + k), (x0 + j, y1 - k), (x1 - j, y1 - k)):
                    if 0 <= x < self.w and 0 <= y < self.h:
                        self.mat[y][x] = None

    # ---- xuất ảnh ---------------------------------------------------------
    def color(self, mat, s, x, y):
        ramp = RAMPS[mat]
        s = max(0.0, min(1.0, s + (_vnoise(x + self.seed * 7, y) - 0.5) * 0.10))
        f = s * (len(ramp) - 1)
        i = min(len(ramp) - 2, int(f))
        t = f - i
        c = [ramp[i][k] + (ramp[i + 1][k] - ramp[i][k]) * t for k in range(3)]
        j = _vnoise(x * 1.3 + 17, y * 1.3 + self.seed, 3.5) - 0.5
        return tuple(max(0, min(255, round(v + j * d))) for v, d in zip(c, (8, 6, 9)))

    def render(self, outline=True, wrap_x=False):
        """wrap_x: ô lặp ngang (hàng rào) — mép trái/phải nối với chính nó nên không viền ở đó."""
        img = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))
        px = img.load()
        pts = [(x, y) for y in range(self.h) for x in range(self.w) if self.mat[y][x] is not None]
        if pts:   # lớp sáng trên-trái phủ cả vật (như ánh trăng chung của bộ AI cũ)
            x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts)
            y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
            for x, y in pts:
                self.sh[y][x] += self.light * (0.5 - (x - x0) / max(1, x1 - x0) + 0.5 - (y - y0) / max(1, y1 - y0)) / 2

        def solid(x, y):
            if wrap_x:
                x %= self.w
            return 0 <= x < self.w and 0 <= y < self.h and self.mat[y][x] is not None
        for y in range(self.h):
            for x in range(self.w):
                m = self.mat[y][x]
                if m is None:
                    continue
                c = self.color(m, self.sh[y][x], x, y)
                if outline and m not in self.no_outline:
                    right_low = not solid(x + 1, y) or not solid(x, y + 1)
                    left_up = not solid(x - 1, y) or not solid(x, y - 1)
                    if right_low or left_up:
                        k = 0.78 if right_low else 0.6
                        c = tuple(round(a * (1 - k) + b * k) for a, b in zip(c, OUTLINE))
                px[x, y] = c + (self.alpha[y][x],)
        return img
