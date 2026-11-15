"""Vách đá bìa rừng + hầm sập có cột gỗ chống, và cầu gỗ qua sông — Switch Scene Map 2 → 3.

Palette lấy từ props có sẵn: đá (moss_rock, dam_wall), rêu (ranger_sign), gỗ (ranger_sign/stump), viền (13,20,24).
Sáng trên-trái, viền tối, top-down 3/4 như phần còn lại của project.

python3 Tools/draw_switch_tunnel.py
"""
import json
import math
import random
from pathlib import Path

from PIL import Image

PROPS = Path("Assets/BreakoutIsle/Art/Environment/Forest/Props")
T = 32
# Vách: world x -1..33, y 28.5..32 (gốc trái-dưới). Hầm ở giữa x = 13 (khớp Switch0607SceneBuilder: Tunnel 12..13).
CLIFF_X0, CLIFF_Y0, CLIFF_W, CLIFF_H = -1, 28.5, 34 * T, 112
TUNNEL_CX = (13 - CLIFF_X0) * T
FOOT = 104                        # hàng px chân vách (world 28.75)

OUT = (13, 20, 24)
DEEP = (25, 27, 26)
ROCK = [(40, 52, 58), (57, 76, 84), (72, 92, 101), (89, 110, 120), (100, 122, 132)]
BLOCK = [(61, 67, 65), (98, 108, 104), (120, 128, 130), (133, 144, 139), (165, 173, 170)]
MOSS = [(36, 66, 50), (52, 92, 64), (74, 120, 76), (98, 142, 88)]
WOOD = [(46, 36, 22), (99, 73, 48), (150, 118, 72), (184, 153, 108)]
DARK = [(6, 8, 10), (12, 15, 18), (20, 25, 29)]

rng = random.Random(2607)


def noise(x, y, s):
    def h(i, j):
        return random.Random(i * 92821 ^ j * 68917 ^ 2607).random()
    i, j, fx, fy = x // s, y // s, (x % s) / s, (y % s) / s
    a, b, c, d = h(i, j), h(i + 1, j), h(i, j + 1), h(i + 1, j + 1)
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


class Canvas:
    def __init__(self, w, h):
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.px, self.w, self.h = self.img.load(), w, h

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = c + (255,) if len(c) == 3 else c

    def get(self, x, y):
        return self.px[x, y] if 0 <= x < self.w and 0 <= y < self.h else (0, 0, 0, 0)

    def blob(self, cells, shades, outline=OUT, moss=0.0):
        """Tô một khối (tập pixel) với sáng trên-trái, tối dưới-phải, viền, rêu trên đỉnh."""
        s = set(cells)
        for x, y in cells:
            if (x, y + 1) not in s or (x + 1, y) not in s and (x, y - 1) not in s:
                c = outline
            elif (x, y - 1) not in s or (x - 1, y) not in s:
                c = outline
            elif (x, y - 2) not in s or (x - 1, y - 1) not in s:
                c = shades[-1]
            elif (x + 1, y) not in s or (x + 2, y) not in s or (x, y + 2) not in s:
                c = shades[0]
            else:
                c = shades[1 + int(noise(x * 2, y * 2, 3) * (len(shades) - 2.01))]
            if moss and c not in (outline,) and (x, y - 3 - int(noise(x, 0, 3) * 3)) not in s and noise(x, y, 4) < moss:
                c = MOSS[1] if (x, y - 1) in s and (x, y - 2) in s else MOSS[2]
            self.put(x, y, c)


# ----------------------------------------------------------------------------------------------------------- vách đá
def cliff():
    cv = Canvas(CLIFF_W, CLIFF_H)
    cap = [9 + int(5 * noise(x, 0, 9) + 3 * noise(x, 7, 3)) for x in range(CLIFF_W)]

    # nền khe đá
    for x in range(CLIFF_W):
        for y in range(cap[x], FOOT + int(2 * noise(x, 3, 5))):
            cv.put(x, y, DEEP)

    # tảng đá mặt vách: Voronoi (tảng méo, kẽ nứt tối), sáng trên-trái, tối dần về chân vách
    seeds = []
    for row, y in enumerate(range(cap[0] - 6, FOOT + 14, 19)):
        x = -rng.randint(0, 20)
        while x < CLIFF_W + 30:
            seeds.append((x + rng.randint(-5, 5), y + rng.randint(-6, 6), rng.randrange(1, 4), rng.random() < 0.4))
            x += rng.randint(18, 34)
    grid = {}
    for i, (sx, sy, _, _) in enumerate(seeds):
        grid.setdefault((sx // 40, sy // 40), []).append(i)

    def owner(x, y):
        best, second, bi = 1e9, 1e9, -1
        for gx in range(x // 40 - 1, x // 40 + 2):
            for gy in range(y // 40 - 1, y // 40 + 2):
                for i in grid.get((gx, gy), ()):
                    sx, sy = seeds[i][0], seeds[i][1]
                    d = ((x - sx) * 0.8) ** 2 + ((y - sy) * 1.15) ** 2   # tảng bè ngang
                    if d < best:
                        best, second, bi = d, best, i
                    elif d < second:
                        second = d
        return bi, second ** 0.5 - best ** 0.5

    own = {}
    for x in range(CLIFF_W):
        for y in range(cap[x], FOOT + 2):
            own[x, y] = owner(x + int(3 * noise(x, y, 6)), y + int(3 * noise(x + 99, y, 6)))
    for (x, y), (i, edge) in own.items():
        if edge < 1.6:
            continue                                     # kẽ nứt: giữ DEEP
        shade = seeds[i][2]
        up = own.get((x, y - 2), (i, 9))
        left = own.get((x - 2, y), (i, 9))
        down = own.get((x, y + 2), (i, 9))
        right = own.get((x + 2, y), (i, 9))
        if up[0] != i or up[1] < 1.6:
            c = ROCK[min(4, shade + 2)]
            if seeds[i][3] and noise(x, y, 4) < 0.7:
                c = MOSS[2] if noise(x * 3, y, 2) > 0.4 else MOSS[1]
        elif left[0] != i or left[1] < 1.6:
            c = ROCK[min(4, shade + 1)]
        elif down[0] != i or down[1] < 1.6 or right[0] != i or right[1] < 1.6:
            c = ROCK[max(0, shade - 1)]
        else:
            c = ROCK[shade] if noise(x * 2, y * 2, 3) > 0.25 else ROCK[max(0, shade - 1)]
            if seeds[i][3] and (x, y - 4) in own and own[x, y - 4][0] != i and noise(x, y, 3) < 0.5:
                c = MOSS[1]
        if y > FOOT - 20 and (x + y) % 2 == 0 and y > FOOT - 20 + 20 * noise(x, 5, 7):
            c = tuple(max(0, v - 10) for v in c)          # tối dần sát chân vách
        cv.put(x, y, c)

    # mép đỉnh rêu phủ, rủ giọt xuống
    for x in range(CLIFF_W):
        drip = cap[x] + (rng.randint(1, 6) if rng.random() < 0.18 else 0)
        for y in range(0, drip + 1):
            if y == drip:
                c = OUT
            elif y >= cap[x] - 1:
                c = MOSS[0]
            elif y <= 1:
                c = MOSS[3] if noise(x, 1, 4) > 0.45 else MOSS[2]
            else:
                c = MOSS[1 + int(noise(x * 2, y * 2, 3) * 1.99)]
            cv.put(x, y, c)

    # dây leo
    for _ in range(26):
        x = rng.randrange(CLIFF_W)
        if abs(x - TUNNEL_CX) < 70:
            continue
        y, L = cap[x], rng.randint(10, 42)
        for i in range(L):
            x += rng.choice((0, 0, 0, -1, 1)) if i % 3 == 0 else 0
            cv.put(x, y + i, MOSS[2] if i % 4 else MOSS[3])
            cv.put(x + 1, y + i, MOSS[0])
            if rng.random() < 0.12:
                cv.put(x - 1, y + i, MOSS[2]); cv.put(x - 2, y + i - 1, MOSS[1])

    # bóng chân vách + đá vụn dưới chân
    for x in range(CLIFF_W):
        for y in range(FOOT, FOOT + 3):
            if cv.get(x, y)[3]:
                cv.put(x, y, OUT if y == FOOT + 2 else DEEP)
    for _ in range(70):
        x, y = rng.randrange(CLIFF_W), rng.randint(FOOT - 2, CLIFF_H - 4)
        if abs(x - TUNNEL_CX) < 60:
            continue
        rock(cv, x, y, rng.randint(3, 7), rng.randint(2, 5))

    tunnel(cv)
    return cv.img


def rock(cv, cx, cy, rx, ry, shades=ROCK, moss=0.0):
    cells = [(x, y) for y in range(cy - ry, cy + ry + 1) for x in range(cx - rx, cx + rx + 1)
             if ((x - cx) / (rx + .5)) ** 2 + ((y - cy) / (ry + .5)) ** 2 <= 1]
    cv.blob(cells, shades, OUT, moss)


# ------------------------------------------------------------------------------------- kitbash từ props AI có sẵn
GATE = Image.open(PROPS / "bridge_gate_00.png").convert("RGBA")   # gỗ: dầm ngang, cột, đầu cột
MOSS_ROCK = Image.open(PROPS / "moss_rock.png").convert("RGBA")   # đá: tảng có rêu
STONE = [(22, 32, 42), (52, 69, 76), (73, 91, 97), (88, 111, 120), (103, 125, 135), (117, 138, 147), (143, 160, 168)]
WOOD_OUT = (29, 21, 13)


def tone(im, k):
    """Đổi độ sáng một mảnh kitbash (giữ alpha)."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            px[x, y] = (min(255, int(r * k)), min(255, int(g * k)), min(255, int(b * k)), a)
    return im


def plank(width, row):
    """Một tấm ván dài `width` ghép từ dầm ngang của bridge_gate (row 0: dầm trên, 1: thanh dưới)."""
    y0, x0 = (26, 16) if row == 0 else (80, 18)
    src = GATE.crop((x0, y0, 72, y0 + 8))
    out = Image.new("RGBA", (width, 8))
    x = 0
    while x < width:
        piece = src.crop((rng.randint(0, 8), 0, src.width, 8))
        out.paste(piece, (x, 0))
        x += piece.width - 2
    return out


def post(height):
    """Cột gỗ đứng (8 px) ghép từ cột trái của bridge_gate."""
    src = GATE.crop((8, 36, 16, 78))
    out = Image.new("RGBA", (8, height))
    for y in range(0, height, src.height - 2):
        out.paste(src, (0, y))
    return out


def outline(im, color):
    """Viền 1 px quanh vùng có alpha (làm sạch răng cưa sau khi xoay)."""
    px = im.load()
    solid = {(x, y) for y in range(im.height) for x in range(im.width) if px[x, y][3] > 0}
    for x, y in solid:
        if any((x + dx, y + dy) not in solid for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            px[x, y] = color + (255,)
    return im


def chunk(cv, cx, cy, r, sides=None, light=1.0):
    """Viên đá cắt mặt kiểu moss_rock: mặt trên-trái sáng, mặt dưới-phải tối, viền xám tím đậm."""
    from PIL import ImageDraw
    n = sides or rng.randint(5, 7)
    a0 = rng.random() * math.tau
    pts = [(cx + math.cos(a0 + i * math.tau / n) * r * rng.uniform(0.75, 1.15),
            cy + math.sin(a0 + i * math.tau / n) * r * rng.uniform(0.6, 0.9)) for i in range(n)]
    m = Image.new("L", (cv.w, cv.h))
    ImageDraw.Draw(m).polygon(pts, fill=255)
    mp = m.load()
    x0, x1 = max(0, int(cx - r - 2)), min(cv.w, int(cx + r + 3))
    y0, y1 = max(0, int(cy - r - 2)), min(cv.h, int(cy + r + 3))
    k = rng.uniform(-0.6, 0.6)                        # đường gãy chia 2 mặt
    for y in range(y0, y1):
        for x in range(x0, x1):
            if not mp[x, y]:
                continue
            inside = lambda xx, yy: 0 <= xx < cv.w and 0 <= yy < cv.h and mp[xx, yy]
            if not all(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c = STONE[0]
            elif not inside(x - 1, y - 1) or not inside(x, y - 2):
                c = STONE[6]
            elif (y - cy) < k * (x - cx) - 1:
                c = STONE[5] if noise(x * 3, y * 3, 2) > 0.3 else STONE[4]
            elif abs((y - cy) - k * (x - cx)) < 1:
                c = STONE[1]                          # mép gãy
            else:
                c = STONE[3] if (y - cy) < r * 0.4 else STONE[2]
            if light != 1.0:
                c = tuple(int(v * light) for v in c)
            cv.put(x, y, c)


# ------------------------------------------------------------------------------------------------------------ hầm sập
def tunnel(cv):
    cx, spring, floor = TUNNEL_CX, 74, FOOT + 1
    rx, ry, ring = 44, 42, 13

    def crush(t):
        """0 ở bên trái → 1 ở chân vòm phải: mức bẹp của vòm."""
        return max(0.0, min(1.0, (t - 0.38) / 0.62)) ** 1.1

    def arch(th, grow=0):
        """Điểm trên vòm (th: π trái → 0 phải); vòm phải bẹp xuống và lệch vào trong."""
        t = 1 - th / math.pi
        c = crush(t)
        return (cx + (rx + grow) * math.cos(th) - 12 * c, spring - (ry + grow) * math.sin(th) + 40 * c)

    def inner_top(x):
        best = spring
        for i in range(181):
            px_, py_ = arch(math.pi * (1 - i / 180))
            if abs(px_ - x) < 1:
                best = min(best, py_) if best != spring else py_
        return best

    # 1. lòng hầm tối (hình bẹp) + ánh sáng le lói ở khe trái
    from PIL import ImageDraw
    m = Image.new("L", (cv.w, cv.h))
    poly = [arch(math.pi * (1 - i / 60)) for i in range(61)] + [(cx + rx - 7, floor), (cx - rx, floor)]
    ImageDraw.Draw(m).polygon(poly, fill=255)
    mp = m.load()
    for y in range(cv.h):
        for x in range(cx - rx - 2, cx + rx + 2):
            if mp[x, y]:
                c = DARK[0] if y < spring + 2 else DARK[1]
                gx = abs(x - (cx - 22))
                if y > spring - 2 and gx < 5:
                    c = (34, 42, 46) if gx < 3 and y > spring + 8 else DARK[2]
                elif y > spring - 2 and gx < 9 and (x + y) % 2 == 0:
                    c = DARK[2]
                if y >= floor - 3:
                    c = (38, 34, 34) if noise(x, y, 2) > 0.5 else (30, 28, 29)
                cv.put(x, y, c)

    # 2. vành vòm 9 khối cắt mặt, bên phải xô lệch; khối 7 rơi mất (để lại khe tối)
    steps = 9
    for i in range(steps):
        th0, th1 = math.pi * (1 - i / steps), math.pi * (1 - (i + 1) / steps)
        if i == 7:
            continue
        jit = 0 if i < 5 else (i - 4) * 1.5
        quad = [arch(th0 - 0.03), arch(th1 + 0.03), arch(th1 + 0.03, ring), arch(th0 - 0.03, ring)]
        quad = [(x + rng.uniform(-jit, jit), y + rng.uniform(0, jit * 1.5)) for x, y in quad]
        block(cv, quad)
    for side in (-1, 1):                              # trụ: trái thẳng, phải bị đè thấp + nghiêng
        top = spring if side < 0 else int(arch(0)[1])
        x0 = cx - rx - ring if side < 0 else int(arch(0)[0])
        y = top
        while y < floor - 2:
            h = min(12, floor - y)
            sk = 0 if side < 0 else rng.uniform(-2, 2)
            block(cv, [(x0 + sk, y), (x0 + ring + sk, y), (x0 + ring, y + h), (x0, y + h)])
            y += h

    # 3. khung chống hầm: cột trái còn đứng, cột phải gãy, xà ngang rơi chéo
    lp_x, lp_top = cx - rx + 1, spring - 12
    paste(cv, post(floor - lp_top + 1), lp_x, lp_top)
    stub = post(18)
    sp = stub.load()
    for x in range(8):                                 # đầu gãy tua dăm
        cut = rng.randint(0, 6)
        for y in range(cut):
            sp[x, y] = (0, 0, 0, 0)
        sp[x, cut] = (198, 162, 129, 255) if x % 2 else WOOD_OUT + (255,)
    rp_x = cx + rx - 18
    paste(cv, stub, rp_x, floor - 17)
    # xà: dầm ngang của bridge_gate nối dài, xoay chéo từ đầu cột trái xuống chân phải
    beam = Image.new("RGBA", (112, 12))
    src = GATE.crop((14, 24, 74, 36))
    beam.paste(src, (0, 0)); beam.paste(src.crop((6, 0, 60, 12)), (58, 0))
    bp = beam.load()
    for y in range(12):                                # đầu phải gãy lởm chởm
        for x in range(112 - rng.randint(0, 5), 112):
            bp[x, y] = (0, 0, 0, 0)
    x_a, y_a = lp_x + 2, lp_top + 4                    # gác trên đầu cột trái
    x_b, y_b = rp_x + 14, floor - 12                   # tụt xuống, đè lên đống đá
    ang = math.degrees(math.atan2(y_b - y_a, x_b - x_a))
    beam = beam.resize((int(math.hypot(x_b - x_a, y_b - y_a)) + 8, 12), Image.NEAREST)
    rot = outline(beam.rotate(-ang, resample=Image.NEAREST, expand=True), WOOD_OUT)

    # 4. đá rơi: đống dưới chỗ vòm bẹp, tràn ra ngoài; vẽ từ sau ra trước
    def pile_top(x):
        return floor - 46 * max(0.0, min(1.0, 1 - (abs(x - (cx + rx - 12)) - 10) / 40)) - 2
    for x in range(cx - 30, cx + rx + 36):            # nền tối của đống đá (khe giữa các viên)
        for y in range(int(pile_top(x)) + 4, floor + 2):
            cv.put(x, y, (30, 38, 45))
    pile = []
    for _ in range(30):
        x = rng.uniform(cx - 20, cx + rx + 26)
        pile.append((rng.uniform(pile_top(x) + 5, floor + 1), x))
    for y, x in sorted(pile):                          # sau → trước, viên dưới đè viên trên
        chunk(cv, x, y, rng.uniform(5, 9.5), light=0.8 + 0.2 * (y - pile_top(x)) / 40)
    for x, y, r in ((cx + rx - 18, floor - 30, 11), (cx + rx + 2, floor - 20, 12), (cx + 12, floor - 10, 9)):
        chunk(cv, x, y, r, light=0.9)
    paste(cv, MOSS_ROCK.crop((14, 30, 50, 58)), cx + rx - 4, floor - 24)     # tảng lớn (moss_rock)
    # vết nứt trên vách từ chỗ vòm bẹp chạy lên
    x, y = arch(math.pi * 0.25, ring)
    x, y = int(x), int(y)
    while y > 14:
        cv.put(x, y, STONE[0]); cv.put(x + 1, y, (30, 38, 45))
        y -= 1
        x += rng.choice((0, 0, 1, 1, -1))
    q = arch(math.pi * (1 - 7.5 / steps))                                     # khối vòm rơi, nằm trên đống
    block(cv, [(q[0] + 2, floor - 22), (q[0] + 16, floor - 25), (q[0] + 18, floor - 13), (q[0] + 3, floor - 11)])
    paste(cv, rot, int((x_a + x_b) / 2 - rot.width / 2), int((y_a + y_b) / 2 - rot.height / 2))
    for t in (0.45, 0.62, 0.8):                         # vài viên rơi đè lên xà
        chunk(cv, x_a + (x_b - x_a) * t, y_a + (y_b - y_a) * t - 6, rng.uniform(3, 4.5))
    for _ in range(16):                                 # sỏi văng ra bờ
        chunk(cv, rng.uniform(cx - 30, cx + rx + 34), rng.uniform(floor + 1, CLIFF_H - 3), rng.uniform(1.6, 3), sides=5)


def block(cv, quad):
    """Khối đá xây vòm: tô quad, sáng cạnh trên-trái, tối cạnh dưới-phải, rêu nhẹ trên đỉnh."""
    from PIL import ImageDraw
    m = Image.new("L", (cv.w, cv.h))
    ImageDraw.Draw(m).polygon(quad, fill=255)
    mp = m.load()
    xs, ys = [p[0] for p in quad], [p[1] for p in quad]
    for y in range(max(0, int(min(ys)) - 1), min(cv.h, int(max(ys)) + 2)):
        for x in range(max(0, int(min(xs)) - 1), min(cv.w, int(max(xs)) + 2)):
            if not mp[x, y]:
                continue
            ins = lambda xx, yy: 0 <= xx < cv.w and 0 <= yy < cv.h and mp[xx, yy]
            if not all(ins(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                c = STONE[0]
            elif not ins(x, y - 2) or not ins(x - 2, y):
                c = STONE[6] if noise(x, y, 3) > 0.35 else STONE[5]
            elif not ins(x, y + 2) or not ins(x + 2, y):
                c = STONE[2]
            else:
                c = STONE[4] if noise(x * 2, y * 2, 3) > 0.4 else STONE[3]
            if not ins(x, y - 3) and noise(x, y, 4) < 0.3:
                c = MOSS[1]
            cv.put(x, y, c)


def paste(cv, im, x, y):
    cv.img.alpha_composite(im, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))


# ------------------------------------------------------------------------------------------------------------- cầu gỗ
def bridge():
    """2 ô rộng, bắc qua sông 2 ô (world x 11.75..14.25, y 25.6..28.7); ghép hoàn toàn từ gỗ của bridge_gate."""
    W, H = 80, 100
    cv = Canvas(W, H)
    deck_l, deck_r, top, bottom = 9, 71, 4, 90
    # bóng cầu đổ xuống nước
    for y in range(top + 4, bottom + 6):
        for x in range(deck_l + 3, deck_r + 5):
            cv.put(x, y, (8, 20, 24, 110))
    # ván: 8 px, khe 1 px lộ nước
    y = top
    while y < bottom:
        pl = plank(deck_r - deck_l + 2, rng.randrange(2))
        if rng.random() < 0.5:
            pl = pl.transpose(Image.FLIP_LEFT_RIGHT)
        tone(pl, rng.uniform(0.86, 1.05))
        paste(cv, pl, deck_l - 1 + rng.randint(-1, 1), y)
        y += 7                                         # ván chồng 1 px: khe tối 1 px giữa các tấm
    for x in range(deck_l - 1, deck_r + 1):            # mặt dày đầu cầu phía nam (góc nhìn 3/4)
        for yy in range(y + 1, y + 4):
            cv.put(x, yy, (62, 44, 28) if yy < y + 3 else WOOD_OUT)
    # dầm dọc hai bên (cột của bridge_gate) + đầu cọc 4 góc
    for x0 in (deck_l - 6, deck_r - 2):
        rail = post(bottom - top + 4)
        paste(cv, rail if x0 < 40 else rail.transpose(Image.FLIP_LEFT_RIGHT), x0, top - 1)
    cap = GATE.crop((7, 22, 20, 37))
    for x0, flip in ((deck_l - 8, False), (deck_r - 4, True)):
        for y0 in (0, bottom - 12):
            paste(cv, cap.transpose(Image.FLIP_LEFT_RIGHT) if flip else cap, x0, y0)
    return cv.img


def register(name, img):
    m = json.loads((PROPS / "props.json").read_text())
    m["props"] = [p for p in m["props"] if p["id"] != name]
    m["props"].append({"id": name, "file": name + ".png", "size": list(img.size), "pixelsPerUnit": T, "pivot": [0.0, 0.0],
                       "anchor": "bottom_left", "role": "blocker" if "cliff" in name else "ground_decal",
                       "occlusionPolicy": "none"})
    (PROPS / "props.json").write_text(json.dumps(m, indent=2, ensure_ascii=False) + "\n")


if __name__ == "__main__":
    for name, img in (("switch0607_cliff", cliff()), ("switch0607_bridge", bridge())):
        img.save(PROPS / f"{name}.png")
        register(name, img)
        print(PROPS / f"{name}.png", img.size)
