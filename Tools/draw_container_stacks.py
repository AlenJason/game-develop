"""Màn 10 – container chồng làm tường bãi cảng (Docs/_specs/level10-container-walls.md).

Cùng cách vẽ với container_00..02 (Tools/kitbash_city_props.py: gân dọc chu kỳ 4 sáng|vừa|vừa|khuất, ray nóc/đáy,
cột góc + khối đúc góc có lỗ oval, sọc sơn hãng, vệt gỉ, bẩn nhiễu, viền đậm 2 px) nhưng có mặt nóc 3/4 để chồng
lên nhau đọc ra khối. Mỗi tầng cao 40 px (1.25 ô), nóc 20 px; chân ở hàng FOOT tính từ đáy (pivot như nhà).

  cstack_f20_* / cstack_f40_*  mặt dài quay về camera, 20 ft (3 ô) / 40 ft (5 ô), 1–3 tầng
  cstack_e_*                   đầu container (cửa) quay về camera, rộng 1.5 ô, nóc kéo về phía bắc 2 ô
  cbox_*                       container đơn có nóc (mê cung bãi A, container chặn / hạ / đồng bọn)

python3 Tools/draw_container_stacks.py            # chỉ preview (Docs/_specs/art-style/container_stacks_preview.png)
python3 Tools/draw_container_stacks.py --export   # xuất City/Props + props.json, in kích thước cho HouseRows.Extent
"""
import colorsys
import random
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from kitbash_city_props import finish, mix, shade  # noqa: E402
import draw_slum_houses  # noqa: E402

PROPS = Path("Assets/BreakoutIsle/Art/Environment/City/Props")
TILES = Path("Assets/BreakoutIsle/Art/Environment/City/Tiles")
PREVIEW = Path("Docs/_specs/art-style/container_stacks_preview.png")
FOOT = draw_slum_houses.FOOT          # 4 px dưới chân (pivot = FOOT / cao), giống nhà
LH, TH, ED = 40, 20, 64               # cao mỗi tầng, nóc mặt dài, nóc đầu container (sâu)
M = 3                                 # lề canvas cho lệch tầng + viền

RED, TEAL, BLUE, YELLOW, GREY, ORANGE = (150, 52, 44), (52, 100, 106), (50, 78, 128), (176, 138, 50), (108, 112, 116), (176, 92, 46)
ST = [(28, 34, 44), (44, 52, 62), (66, 76, 86), (98, 110, 120)]   # thép khung góc
STRIPE = (184, 178, 160)


def ramp(color):
    """5 bậc khuất -> sáng, giảm bão hoà như container gốc."""
    h, l, s = colorsys.rgb_to_hls(*[v / 255 for v in color])
    return [tuple(int(v * 255) for v in colorsys.hls_to_rgb(h, max(0, min(1, l * k)), s * 0.62))
            for k in (0.42, 0.62, 0.8, 0.98, 1.22)]


class Canvas:
    def __init__(self, w, h, seed):
        self.im = Image.new("RGBA", (w, h))
        self.px = self.im.load()
        self.rnd = random.Random(seed)
        self.g = [[self.rnd.random() for _ in range(w // 8 + 3)] for _ in range(h // 8 + 3)]

    def put(self, x, y, c):
        if 0 <= x < self.im.width and 0 <= y < self.im.height:
            self.px[x, y] = c[:3] + (255,)

    def get(self, x, y):
        return self.px[x, y][:3]

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x, y1, c)

    def noise(self, x, y):
        fx, fy = x / 8, y / 8
        ix, iy = int(fx), int(fy)
        tx, ty = fx - ix, fy - iy
        g = self.g
        a = g[iy][ix] * (1 - tx) + g[iy][ix + 1] * tx
        b = g[iy + 1][ix] * (1 - tx) + g[iy + 1][ix + 1] * tx
        return a * (1 - ty) + b * ty

    def dirt(self, x0, y0, x1, y1, lighten=True):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if self.px[x, y][3] == 0:
                    continue
                n = self.noise(x, y)
                if n > 0.76:
                    self.put(x, y, shade(self.get(x, y), 0.9))
                elif lighten and n < 0.1:
                    self.put(x, y, shade(self.get(x, y), 1.07))


def casting(c, x, y):
    c.rect(x, y, x + 4, y + 4, ST[2])
    c.hline(x, x + 4, y, ST[3])
    c.rect(x + 1, y + 2, x + 3, y + 3, ST[0])            # lỗ oval


def roof(c, x0, x1, yt, yb, R, ribs_vertical):
    """Nóc nhìn từ trên: sáng nhất, gân ngang hoặc dọc chu kỳ 4, mép xa sáng, mép gần tối dần."""
    for y in range(yt, yb + 1):
        for x in range(x0, x1 + 1):
            k = (x - x0) if ribs_vertical else (y - yt)
            c.put(x, y, R[4] if k % 4 == 0 else R[3])
    c.hline(x0, x1, yb, R[2])
    c.hline(x0, x1, yb - 1, mix(R[3], R[2], 0.5))
    c.hline(x0, x1, yt, shade(R[4], 1.08))
    c.dirt(x0, yt, x1, yb)
    for cx, cy in ((x0, yt), (x1 - 4, yt)):
        casting(c, cx, cy)
    # vệt nước đọng / gỉ loang trên nóc
    for _ in range(max(1, (x1 - x0) // 40)):
        rx, ry = c.rnd.randrange(x0 + 6, x1 - 10), c.rnd.randrange(yt + 3, max(yt + 4, yb - 4))
        for i in range(c.rnd.randrange(4, 9)):
            c.put(rx + i, ry + (i % 3 == 0), mix(c.get(rx + i, ry), (120, 74, 50), 0.45))


def long_side(c, x0, x1, yt, yb, R, stripe=True, doors=False):
    """Mặt dài: gân dọc, ray nóc/đáy, cột góc, sọc sơn hãng + biển số trống, gỉ chảy dưới ray."""
    rib = [R[3], R[2], R[2], R[0]]
    for x in range(x0, x1 + 1):
        for y in range(yt, yb + 1):
            col = rib[(x - x0) % 4]
            if y > yb - 7:
                col = shade(col, 0.86)                    # chân tối hơn (AO)
            c.put(x, y, col)
    c.dirt(x0, yt, x1, yb)
    if stripe and x1 - x0 > 40:
        sx = x0 + 10 + c.rnd.randrange(0, 8)
        for x in range(sx, sx + 26):
            for y in range(yt + 7, yt + 12):
                c.put(x, y, mix(STRIPE, c.get(x, y), 0.35 if (x - x0) % 4 != 3 else 0.6))
        c.hline(sx, sx + 25, yt + 12, R[0])
        c.rect(sx, yt + 15, sx + 11, yt + 19, mix(R[1], (170, 166, 150), 0.4))
        c.hline(sx, sx + 11, yt + 15, R[0]); c.hline(sx, sx + 11, yt + 19, R[0])
    c.rect(x0, yt, x1, yt + 2, R[1]); c.hline(x0, x1, yt, R[4])             # ray nóc
    c.rect(x0, yb - 3, x1, yb, R[1]); c.hline(x0, x1, yb - 3, R[3]); c.hline(x0, x1, yb, R[0])
    posts = [x0, x1 - 3]
    if doors:
        posts.append(x1 - 30)
    for px_ in posts:
        c.rect(px_, yt, px_ + 3, yb, R[2]); c.vline(px_, yt, yb, R[4]); c.vline(px_ + 3, yt, yb, R[0])
    for cx, cy in ((x0, yt), (x1 - 4, yt), (x0, yb - 4), (x1 - 4, yb - 4)):
        casting(c, cx, cy)
    if doors:
        door_bars(c, x1 - 26, x1 - 4, yt + 3, yb - 4, R)
    rust = mix(R[1], (120, 70, 46), 0.55)
    for _ in range((x1 - x0) // 10):
        x = c.rnd.randrange(x0 + 5, x1 - 5)
        for y in range(yt + 3, yt + 3 + c.rnd.randrange(3, 11)):
            c.put(x, y, mix(c.get(x, y), rust, 0.6))
    for x in range(x0, x1 + 1):
        if c.rnd.random() < 0.3:
            y = yb - 4 - c.rnd.randrange(0, 3)
            c.put(x, y, mix(c.get(x, y), rust, 0.6))


def door_bars(c, x0, x1, yt, yb, R):
    """Hai cánh cửa + 4 thanh khoá, tay gạt, chốt cam, niêm phong."""
    mid = (x0 + x1) // 2
    c.vline(mid, yt, yb, R[0])
    for bx in (x0 + 3, mid - 4, mid + 3, x1 - 5):
        c.vline(bx, yt, yb, ST[2]); c.vline(bx + 1, yt, yb, ST[0])
        for ky in (yt + 1, yb - 2):
            c.rect(bx - 1, ky, bx + 2, ky + 1, ST[1]); c.put(bx - 1, ky, ST[3])
        hy = (yt + yb) // 2 + (2 if bx > mid else 0)
        c.rect(bx - 1, hy - 1, bx + 2, hy + 1, ST[1])
        c.vline(bx + 1, hy, hy + 5, ST[3]); c.put(bx + 1, hy + 6, ST[0])
    c.put(mid - 2, (yt + yb) // 2 + 2, (176, 140, 74)); c.put(mid - 2, (yt + yb) // 2 + 3, (130, 100, 60))


def end_face(c, x0, x1, yt, yb, R):
    """Đầu container: khung dày, 2 cánh cửa có gân dọc, 4 thanh khoá."""
    rib = [R[3], R[2], R[2], R[1]]
    for x in range(x0, x1 + 1):
        for y in range(yt, yb + 1):
            col = rib[(x - x0) % 4]
            c.put(x, y, shade(col, 0.86) if y > yb - 7 else col)
    c.dirt(x0, yt, x1, yb)
    c.rect(x0, yt, x1, yt + 3, R[1]); c.hline(x0, x1, yt, R[4])
    c.rect(x0, yb - 3, x1, yb, R[1]); c.hline(x0, x1, yb - 3, R[3]); c.hline(x0, x1, yb, R[0])
    for px_ in (x0, x1 - 3):
        c.rect(px_, yt, px_ + 3, yb, R[2]); c.vline(px_, yt, yb, R[4]); c.vline(px_ + 3, yt, yb, R[0])
    for cx, cy in ((x0, yt), (x1 - 4, yt), (x0, yb - 4), (x1 - 4, yb - 4)):
        casting(c, cx, cy)
    door_bars(c, x0 + 4, x1 - 4, yt + 4, yb - 4, R)


def seam_shadow(c, x0, x1, y):
    """Bóng tầng trên đè lên ray nóc tầng dưới."""
    for x in range(x0, x1 + 1):
        for dy, k in ((0, 0.55), (1, 0.75), (2, 0.9)):
            if 0 <= y + dy < c.im.height and c.px[x, y + dy][3]:
                c.put(x, y + dy, shade(c.get(x, y + dy), k))


def front_stack(levels, seed, doors_on_top=False):
    """levels: từ dưới lên, mỗi tầng (màu, dài px, lệch x). Tầng ngắn hơn để lộ nóc tầng dưới (chồng bậc)."""
    width = max(w + abs(dx) for _, w, dx in levels) + 2 * M
    h = FOOT + LH * len(levels) + TH + M
    c = Canvas(width, h, seed)
    base = (width - levels[0][1]) // 2
    for i, (color, w, dx) in enumerate(levels):
        R = ramp(color)
        x0 = base + dx
        if i and w < levels[i - 1][1] and dx > 0:
            x0 = base + levels[i - 1][1] - w + dx - 2 * dx    # bậc lệch phải
        x1 = x0 + w - 1
        yb = h - 1 - FOOT - LH * i
        yt = yb - LH + 1
        roof(c, x0, x1, yt - TH, yt - 1, R, ribs_vertical=True)
        long_side(c, x0, x1, yt, yb, R, stripe=c.rnd.random() < 0.7,
                  doors=doors_on_top and i == len(levels) - 1)
        if i:
            seam_shadow(c, x0, x1, yb + 1)
    return finish(c.im, rim=True)


def end_stack(colors, seed):
    """Đầu container chồng, nhìn từ đầu cửa; nóc tầng trên cùng kéo về phía bắc ED px."""
    w = 48
    width = w + 2 * M
    h = FOOT + LH * len(colors) + ED + M
    c = Canvas(width, h, seed)
    for i, color in enumerate(colors):
        R = ramp(color)
        dx = (0, 1, -1)[i % 3]
        x0, x1 = M + dx, M + dx + w - 1
        yb = h - 1 - FOOT - LH * i
        yt = yb - LH + 1
        if i == len(colors) - 1:
            roof(c, x0, x1, yt - ED, yt - 1, R, ribs_vertical=False)
        else:
            roof(c, x0, x1, yt - 6, yt - 1, R, ribs_vertical=False)
        end_face(c, x0, x1, yt, yb, R)
        if i:
            seam_shadow(c, x0, x1, yb + 1)
    return finish(c.im, rim=True)


def crane_panel(frame):
    """Hộp điều khiển cần cẩu gắn trên mặt container (như tủ cầu dao Màn 9 gắn tường): vỏ thép sơn vàng, cạnh phải/đáy
    nhô 3 px, mặt điều khiển thép tối có màn hình, 2 cần lái, hàng 4 đèn; ống luồn dây chạy lên nóc container.
    frame 0 tắt; 1–3 màn hình xanh và đèn sáng dần, khung 3 hai cần đẩy lên (cần cẩu đang nhấc)."""
    c = Canvas(48, 64, 40 + frame)
    Y = ramp(YELLOW)
    x0, x1, y0, y1 = 7, 38, 26, 58
    for cx in (16, 30):                                   # ống luồn dây
        c.rect(cx - 2, 0, cx + 2, y0, ST[0])
        for y in range(0, y0):
            for i, col in enumerate((ST[3], ST[2], ST[1])):
                c.put(cx - 1 + i, y, col)
        for y in range(4, y0 - 2, 8):                     # kẹp ống
            c.rect(cx - 3, y, cx + 3, y + 1, ST[1]); c.hline(cx - 3, cx + 3, y, ST[3])
    c.rect(x1 + 1, y0 + 2, x1 + 3, y1 + 2, Y[0])          # khối nhô phải / đáy
    c.rect(x0 + 2, y1 + 1, x1 + 3, y1 + 2, shade(Y[0], 0.8))
    c.rect(x0, y0, x1, y1, Y[3])                          # vỏ vàng
    c.hline(x0, x1, y0, Y[4]); c.vline(x0, y0, y1, Y[4]); c.hline(x0, x1, y1, Y[1]); c.vline(x1, y0, y1, Y[1])
    for x, y in ((x0 + 2, y0 + 2), (x1 - 2, y0 + 2), (x0 + 2, y1 - 2), (x1 - 2, y1 - 2)):
        c.put(x, y, Y[4]); c.put(x, y + 1, Y[0])           # đinh tán
    fx0, fx1, fy0, fy1 = x0 + 4, x1 - 4, y0 + 4, y1 - 4  # mặt điều khiển
    c.rect(fx0, fy0, fx1, fy1, ST[1])
    c.hline(fx0, fx1, fy0, ST[0]); c.vline(fx0, fy0, fy1, ST[0]); c.hline(fx0, fx1, fy1, ST[3])
    on = frame > 0
    c.rect(fx0 + 3, fy0 + 3, fx1 - 3, fy0 + 9, (20, 26, 30))          # màn hình
    if on:
        c.rect(fx0 + 4, fy0 + 4, fx1 - 4, fy0 + 8, (40, 92, 70))
        for x in range(fx0 + 5, fx1 - 4, 3):
            c.put(x, fy0 + 6 - (x // 3 + frame) % 2, (120, 220, 150))
    for i in range(4):                                    # hàng đèn
        lx = fx0 + 4 + i * 5
        c.rect(lx - 1, fy0 + 12, lx + 2, fy0 + 15, (14, 16, 22))
        lit = i < frame + (1 if frame == 3 else 0)
        col = (120, 220, 120) if lit else (90, 66, 34)
        c.rect(lx, fy0 + 13, lx + 1, fy0 + 14, col)
        if lit:
            c.put(lx, fy0 + 13, (210, 255, 210))
    for jx in (fx0 + 6, fx1 - 6):                         # 2 cần lái: đế + cần + núm
        c.rect(jx - 2, fy1 - 4, jx + 2, fy1 - 2, ST[0]); c.hline(jx - 2, jx + 2, fy1 - 4, ST[2])
        top = fy1 - 11 if frame == 3 else fy1 - 9
        c.vline(jx, top + 2, fy1 - 4, ST[3])
        c.rect(jx - 1, top, jx + 1, top + 2, (30, 30, 36)); c.put(jx - 1, top, (90, 90, 100))
    return finish(c.im, rim=False)


def line(c, x0, y0, x1, y1, col):
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    for i in range(n + 1):
        c.put(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), col)


def crane_hook_cable():
    """Dây cáp cần cẩu + móc + 2 dây treo xuống 2 góc nóc container cbox_* (rộng 96 px như cbox). Chân sprite = đầu dây
    treo trên nóc; dây cáp chạy thẳng lên khỏi khung hình (200 px ~ 6 m)."""
    W, H = 96, 236
    c = Canvas(W, H, 51)
    foot = H - 1 - FOOT
    hook_y = foot - 46                                    # khối móc
    for y in range(0, hook_y - 8):                        # cáp chính 2 px, sáng trái
        c.put(47, y, ST[3]); c.put(48, y, ST[1])
    Y = ramp(YELLOW)
    c.rect(40, hook_y - 9, 55, hook_y + 1, Y[2])           # puli móc vàng
    c.hline(40, 55, hook_y - 9, Y[4]); c.hline(40, 55, hook_y + 1, Y[0]); c.vline(55, hook_y - 9, hook_y + 1, Y[1])
    c.rect(44, hook_y - 6, 51, hook_y - 3, (24, 24, 28))   # sọc đen cảnh báo
    for x in range(44, 52, 4):
        c.rect(x, hook_y - 6, x + 1, hook_y - 3, Y[3])
    c.rect(46, hook_y + 2, 49, hook_y + 8, ST[2])          # móc thép
    c.rect(44, hook_y + 8, 51, hook_y + 10, ST[2]); c.hline(44, 51, hook_y + 8, ST[3])
    for x0, x1 in ((45, 7), (50, 88)):                    # 2 dây treo xuống góc nóc
        line(c, x0, hook_y + 10, x1, foot, ST[1])
        line(c, x0 + (1 if x1 > x0 else -1), hook_y + 10, x1 + (1 if x1 > x0 else -1), foot, ST[3])
    for x in (7, 88):                                     # ma ní bám góc nóc
        c.rect(x - 2, foot - 2, x + 2, foot, ST[0]); c.put(x, foot - 1, ST[3])
    return finish(c.im, rim=False)


def lift_shadow():
    """Bóng container treo in xuống đất: elip tối mờ 96x26 px (không viền, alpha mềm)."""
    W, H = 96, 26 + FOOT
    im = Image.new("RGBA", (W, H))
    px = im.load()
    cx, cy, rx, ry = W / 2, (H - FOOT) / 2, 44, 11
    for y in range(H):
        for x in range(W):
            d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if d < 1:
                px[x, y] = (6, 8, 14, int(110 * min(1, (1 - d) * 2.2)))
    return im


def pier_gate_side(frame):
    """Cổng cầu tàu chắn hành lang chạy ngang (C7), nhìn nghiêng: trụ thép đầu sọc vàng-đen ở ô bắc (sau) và ô nam
    (trước), giữa là cánh lưới thép khung vàng + biển cấm đỏ. Chiếm 2 ô sâu (64 px) + cao 1.4 m (44 px).
    frame 0 đóng; 1–3 cánh rút dần về trụ bắc, khung 3 chỉ còn 2 trụ."""
    W, D, HT = 26, 64, 44
    H = FOOT + D + HT + M
    c = Canvas(W, H, 60 + frame)
    Y = ramp(YELLOW)
    foot = H - 1 - FOOT
    north_foot = foot - D

    def post(bottom):
        top = bottom - HT - 4
        c.rect(9, top, 16, bottom, ST[1]); c.vline(9, top, bottom, ST[3]); c.vline(16, top, bottom, ST[0])
        for y in range(top, top + 12):
            c.hline(10, 15, y, Y[3] if (y - top) // 3 % 2 == 0 else (24, 24, 28))
        c.rect(7, bottom - 2, 18, bottom, ST[0])

    post(north_foot)
    bottom = foot - 3 - [0, 21, 42, 64][frame]            # mép nam của cánh
    top = north_foot - HT + 4
    if bottom > north_foot + 2:
        c.rect(3, top, 22, bottom, Y[3])                  # khung vàng
        c.vline(3, top, bottom, Y[4]); c.vline(22, top, bottom, Y[1])
        c.hline(3, 22, top, Y[4]); c.hline(3, 22, bottom, Y[0])
        c.rect(5, top + 2, 20, bottom - 2, (30, 36, 44))    # lưới thép
        for y in range(top + 2, bottom - 1):
            for x in range(5, 21):
                if (x + y) % 5 == 0 or (x - y) % 5 == 0:
                    c.put(x, y, ST[3])
        for y in range(top + 14, bottom - 4, 18):          # thanh giằng
            c.hline(4, 21, y, Y[2])
        sy = min(bottom - 14, top + 30)                    # biển cấm
        if sy > top + 4:
            c.rect(7, sy, 18, sy + 9, (186, 40, 34)); c.hline(9, 16, sy + 4, (236, 226, 210)); c.hline(9, 16, sy + 5, (236, 226, 210))
    post(foot)
    return finish(c.im, rim=False)

def cbox_end(color, seed, w=60, depth=128):
    """Container đơn nằm dọc: đầu cửa quay về camera (rộng w px), thân chạy về phía bắc = nóc sâu depth px."""
    R = ramp(color)
    width, h = w + 2 * M, FOOT + LH + depth + M
    c = Canvas(width, h, seed)
    x0, x1 = M, M + w - 1
    yb = h - 1 - FOOT
    yt = yb - LH + 1
    roof(c, x0, x1, yt - depth, yt - 1, R, ribs_vertical=False)
    end_face(c, x0, x1, yt, yb, R)
    return finish(c.im, rim=True)


def crane_hook_cable_v():
    """Như crane_hook_cable nhưng cho container nằm dọc (cbox_*_end, nóc 60x128 px): 4 dây treo từ móc ở giữa xuống 4 góc
    nóc, nhìn từ trên thành dấu X ôm nóc. Chân sprite = mép trước của nóc."""
    W, D = 66, 128
    H = 236 + D // 2
    c = Canvas(W, H, 52)
    front = H - 1 - FOOT
    back = front - D
    cx, hy = W // 2, front - D // 2 - 10                  # móc ngay trên tâm nóc
    corners = [(5, back + 2), (W - 6, back + 2), (5, front - 1), (W - 6, front - 1)]
    for x, y in corners[:2]:                              # 2 dây sau vẽ trước
        line(c, cx, hy + 6, x, y, ST[1]); line(c, cx + (1 if x > cx else -1), hy + 6, x + (1 if x > cx else -1), y, ST[3])
    for y in range(0, hy - 6):                            # cáp chính
        c.put(cx - 1, y, ST[3]); c.put(cx, y, ST[1])
    Y = ramp(YELLOW)
    c.rect(cx - 6, hy - 6, cx + 5, hy + 3, Y[2])           # khối móc
    c.hline(cx - 6, cx + 5, hy - 6, Y[4]); c.hline(cx - 6, cx + 5, hy + 3, Y[0]); c.vline(cx + 5, hy - 6, hy + 3, Y[1])
    c.rect(cx - 3, hy - 4, cx + 2, hy - 1, (24, 24, 28))
    c.rect(cx - 1, hy - 4, cx, hy - 1, Y[3])
    c.rect(cx - 2, hy + 4, cx + 1, hy + 6, ST[2])
    for x, y in corners[2:]:                              # 2 dây trước
        line(c, cx, hy + 6, x, y, ST[1]); line(c, cx + (1 if x > cx else -1), hy + 6, x + (1 if x > cx else -1), y, ST[3])
    for x, y in corners:                                  # ma ní góc nóc
        c.rect(x - 2, y - 2, x + 2, y, ST[0]); c.put(x, y - 1, ST[3])
    return finish(c.im, rim=False)


def lift_shadow_v():
    """Bóng container nằm dọc treo trên cao: elip mờ 64x128 px."""
    W, H = 64, 128 + FOOT
    im = Image.new("RGBA", (W, H))
    px = im.load()
    cx, cy, rx, ry = W / 2, (H - FOOT) / 2, 30, 60
    for y in range(H):
        for x in range(W):
            d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if d < 1:
                px[x, y] = (6, 8, 14, int(110 * min(1, (1 - d) * 2.2)))
    return im


def pickaxe_leaning():
    """Cuốc chim dựng nghiêng vào chân container: cán gỗ nghiêng nhẹ (chân trước, đầu tựa tường), đầu thép cong 2 mũi.
    Cùng màu với icon pickaxe; cao ~1.4 m."""
    W, H = 30, 46 + FOOT + M
    c = Canvas(W, H, 70)
    foot = H - 1 - FOOT
    WOOD = [(92, 56, 30), (128, 82, 42), (164, 112, 58), (196, 146, 84)]
    STEEL = [(40, 52, 58), (70, 92, 98), (104, 130, 134), (150, 176, 176)]
    x0, y0, x1, y1 = 11, foot, 17, foot - 38            # cán: chân -> đỉnh
    n = y0 - y1
    for i in range(n + 1):
        y = y0 - i
        x = round(x0 + (x1 - x0) * i / n)
        c.put(x - 1, y, WOOD[0]); c.put(x, y, WOOD[2]); c.put(x + 1, y, WOOD[1])
        if i % 7 == 3:
            c.put(x, y, WOOD[3])
    c.rect(x0 - 1, foot - 1, x0 + 1, foot, WOOD[0])      # đầu cán mòn
    hy = y1 - 2                                          # đầu cuốc: cong, mũi trái dài hơn
    for i, dx in enumerate(range(-13, 12)):
        yy = hy + (abs(dx) * abs(dx)) // 40
        c.put(x1 + dx, yy, STEEL[2]); c.put(x1 + dx, yy + 1, STEEL[1]); c.put(x1 + dx, yy - 1, STEEL[3] if dx < 0 else STEEL[2])
    c.put(x1 - 13, hy + 5, STEEL[1]); c.put(x1 + 11, hy + 4, STEEL[1])
    c.rect(x1 - 2, hy - 2, x1 + 2, hy + 3, STEEL[1])     # khâu tra cán
    c.hline(x1 - 2, x1 + 2, hy - 2, STEEL[3])
    return finish(c.im, rim=False)


F20, F40 = 90, 154

SPRITES = {
    "cstack_f20_1a": lambda: front_stack([(TEAL, F20, 0)], 1),
    "cstack_f20_2a": lambda: front_stack([(RED, F20, 0), (BLUE, F20, 1)], 2),
    "cstack_f20_2b": lambda: front_stack([(GREY, F20, 0), (YELLOW, F20, -1)], 3),
    "cstack_f20_3a": lambda: front_stack([(BLUE, F20, 0), (RED, F20, -1), (TEAL, F20, 1)], 4),
    "cstack_f20_3b": lambda: front_stack([(YELLOW, F20, 0), (GREY, F20, 1), (ORANGE, F20, 0)], 5),
    "cstack_f40_1a": lambda: front_stack([(RED, F40, 0)], 6),
    "cstack_f40_2a": lambda: front_stack([(TEAL, F40, 0), (ORANGE, F40, 1)], 7),
    "cstack_f40_2b": lambda: front_stack([(BLUE, F40, 0), (GREY, F40, -1)], 8),
    "cstack_f40_3a": lambda: front_stack([(GREY, F40, 0), (BLUE, F40, 1), (RED, F40, -1)], 9),
    "cstack_f40_3b": lambda: front_stack([(RED, F40, 0), (TEAL, F40, -1), (YELLOW, F40, 1)], 10),
    "cstack_f40_step": lambda: front_stack([(ORANGE, F40, 0), (TEAL, F40, 1), (BLUE, F20, 0)], 11),
    "cstack_e_1a": lambda: end_stack([ORANGE], 12),
    "cstack_e_2a": lambda: end_stack([BLUE, RED], 13),
    "cstack_e_2b": lambda: end_stack([TEAL, GREY], 14),
    "cstack_e_3a": lambda: end_stack([RED, YELLOW, TEAL], 15),
    "cstack_e_3b": lambda: end_stack([GREY, BLUE, ORANGE], 16),
    "cbox_red": lambda: front_stack([(RED, F20, 0)], 17, doors_on_top=True),
    "cbox_teal": lambda: front_stack([(TEAL, F20, 0)], 18, doors_on_top=True),
    "cbox_blue": lambda: front_stack([(BLUE, F20, 0)], 19, doors_on_top=True),
    **{f"crane_panel_{i:02}": (lambda i=i: crane_panel(i)) for i in range(4)},
    "crane_hook_cable": crane_hook_cable,
    "cbox_blue_end": lambda: cbox_end(BLUE, 20),
    "crane_hook_cable_v": crane_hook_cable_v,
    "lift_shadow_v": lift_shadow_v,
    "pickaxe_leaning": pickaxe_leaning,
    "lift_shadow": lift_shadow,
    **{f"pier_gate_side_{i:02}": (lambda i=i: pier_gate_side(i)) for i in range(4)},
}


def preview(items):
    """Trên nền nhựa đường cạnh Rook + container_00 cũ để so tỉ lệ, phóng 3×."""
    tile = Image.open(TILES / "asphalt.png").convert("RGBA")
    W = sum(im.width for _, im in items) + 6 * len(items) + 120
    H = max(im.height for _, im in items) + 40
    bg = Image.new("RGBA", (W, H))
    for y in range(0, H, 32):
        for x in range(0, W, 32):
            bg.paste(tile, (x, y))
    foot, x = H - 8, 6
    for _, im in items:
        bg.alpha_composite(im, (x, foot - im.height + FOOT))
        x += im.width + 6
    rook = Image.open("Assets/BreakoutIsle/Art/Characters/RookCivilian/idle/idle.png").convert("RGBA").crop((0, 0, 64, 64))
    bg.alpha_composite(rook, (x, foot - 58))
    old = Image.open(PROPS / "container_00.png").convert("RGBA")
    bg.alpha_composite(old, (W - 100, foot - 90))
    bg = bg.resize((W * 3, H * 3), Image.NEAREST)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    bg.save(PREVIEW)


def main():
    items = [(n, f()) for n, f in SPRITES.items()]
    preview(items)
    if "--export" in sys.argv:
        for n, im in items:
            im.save(PROPS / f"{n}.png")
        draw_slum_houses.register(items)
        for n, im in items:
            # (trái, phải pivot, cao trên pivot) theo ô — chép vào HouseRows.Extent
            x0, y0, x1, _ = im.getbbox()
            print(f'["{n}"] = ({(im.width / 2 - x0) / 32:.3f}f, {(x1 - im.width / 2) / 32:.3f}f, '
                  f'{(im.height - FOOT - y0) / 32:.3f}f),')
    print(len(items), "sprites; preview ->", PREVIEW)


if __name__ == "__main__":
    main()
