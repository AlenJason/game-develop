"""Màn 8 – tường cao, đường ống, van trên ống, ống xả (Docs/_specs/level08-sewer-walls.md).

Mọi màu lấy từ pixel tile/props City có sẵn (giữ bảng màu); sáng trên-trái; alpha 0/255.

python3 Tools/draw_sewer_walls.py
"""
import random
from pathlib import Path

import numpy as np
from PIL import Image

CITY = Path("Assets/BreakoutIsle/Art/Environment/City")
TILES, PROPS = CITY / "Tiles", CITY / "Props"
ICONS = Path("Assets/BreakoutIsle/Art/UI/Icons")
OUT_TILES = TILES / "Sewer"
FACES = {"sewer": "wall_sewer_wall_body", "brick": "wall_brick_wall_body"}


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float64)


def save(a, path):
    a = np.clip(a, 0, 255).astype(np.uint8)
    a[..., 3] = np.where(a[..., 3] > 127, 255, 0)
    Image.fromarray(a).save(path)


def shade(a, k):
    out = a.copy()
    out[..., :3] *= k
    return out


# ------------------------------------------------------------------ W1 mặt tường bắc (2 ô)
def faces():
    moss = load(TILES / "sewer_wall.png")[..., :3].reshape(-1, 3)
    moss = moss[(moss[:, 1] > moss[:, 2] + 8) & (moss[:, 1] > 60)]  # pixel rêu xanh của tile gốc
    for name, src in FACES.items():
        body = load(TILES / "Blend" / f"{src}.png")
        body[..., :3] *= 0.82  # mặt đứng tối hơn sàn 1 bậc để đọc ra chiều cao
        rnd = random.Random(name)
        upper = body.copy()
        for y, k in enumerate((0.35, 0.5, 0.66, 0.8, 0.9)):  # bóng đổ dưới gờ
            upper[y, :, :3] *= k
        lower = body.copy()
        lower[10:12, :, :3] = np.minimum(lower[10:12, :, :3] * 1.3 + 10, 255)  # vệt khoáng của mực nước (2 px)
        lower[12:, :, :3] *= 0.68  # phần dưới ngấn nước: ẩm, tối hẳn
        lower[12, :, :3] *= 0.8
        lower[28:, :, :3] *= 0.72  # chân tường bẩn
        lower[31, :, :3] = (18, 24, 30)  # mép chân tường
        for x in range(32):  # rêu bám chân tường, cao ngẫu nhiên theo cột (tuần hoàn 32 px → lặp ngang khít)
            h = rnd.choice((0, 1, 2, 2, 3, 4, 5)) if name == "sewer" else rnd.choice((0, 0, 1, 2))
            for y in range(31 - h, 31):
                lower[y, x, :3] = moss[rnd.randrange(len(moss))] * 0.8
        for part, img in (("upper", upper), ("lower", lower)):
            for edge in range(4):  # bit 1 = mép trái giáp lối đi, bit 2 = mép phải (chỗ hành lang cắt qua tường)
                t = img.copy()
                if edge & 1:
                    t[:, 0, :3] = (18, 24, 30)
                    t[:, 1, :3] *= 1.3
                if edge & 2:
                    t[:, 31, :3] = (18, 24, 30)
                    t[:, 30, :3] *= 0.7
                save(t, OUT_TILES / f"face_{name}_{part}_{edge}.png")


# ------------------------------------------------------------------ W2 gờ tường nhìn từ trên (16 mặt nạ)
def walltops():
    conc = load(TILES / "Blend" / "ground_concrete.png")
    for name, (k, tint) in {"sewer": (0.5, (0.95, 1.0, 1.02)), "brick": (0.5, (1.05, 0.97, 0.95))}.items():
        slab = conc.copy()
        slab[..., :3] *= k * np.array(tint)
        for mask in range(16):  # bit: 1 = N mở, 2 = E, 4 = S, 8 = W (mở = sàn / nước / mặt tường / khoảng tối)
            t = slab.copy()
            for bit, sl_out, sl_in in (
                (1, np.s_[0, :], np.s_[1, :]), (2, np.s_[:, 31], np.s_[:, 30]),
                (4, np.s_[31, :], np.s_[30, :]), (8, np.s_[:, 0], np.s_[:, 1]),
            ):
                if mask & bit:
                    lit = bit in (1, 8)  # cạnh trên/trái đón sáng, cạnh dưới/phải tối
                    t[sl_in][..., :3] = t[sl_in][..., :3] * (1.45 if lit else 0.75)
            for bit, sl in ((1, np.s_[0, :]), (2, np.s_[:, 31]), (4, np.s_[31, :]), (8, np.s_[:, 0])):
                if mask & bit:
                    t[sl][..., :3] = (18, 24, 30)  # viền tối 1 px
            save(t, OUT_TILES / f"walltop_{name}_{mask:02d}.png")


# ------------------------------------------------------------------ P1/P2 đường ống, V1 van trên ống dọc
# Mặt cắt ống = mặt cắt cuống ống trên thân van gốc (valve_00, cột 27..36, hàng 16..18): ống và van cùng chất kim loại.
VALVE = load(PROPS / "valve_00.png")
PROFILE = VALVE[16:19, 27:37].mean(axis=0)  # 10 px, trái → phải (sáng ở giữa-trái)
C0 = 11  # ống chiếm px 11..20 của ô (giữa ô)
OUTLINE = np.array([18.0, 24.0, 30.0, 255.0])


def pipe_tile(mask, flange=False, base=False):
    """mask bit: 1 = nối lên, 2 = phải, 4 = xuống, 8 = trái. Một hướng duy nhất = miệng ống xả (lòng tối)."""
    t = np.zeros((32, 32, 4))
    span = lambda lo_side, hi_side: (0 if lo_side else C0, 32 if hi_side else C0 + 10)
    if mask & 1 or mask & 4:
        y0, y1 = span(mask & 1, mask & 4)
        t[y0:y1, C0:C0 + 10] = PROFILE[None, :, :]
    if mask & 2 or mask & 8:
        x0, x1 = span(mask & 8, mask & 2)
        t[C0:C0 + 10, x0:x1] = PROFILE[:, None, :]  # nằm ngang: phía trên sáng
    single = mask in (1, 2, 4, 8)
    if bin(mask).count("1") >= 2 and mask not in (5, 10) or flange or single:
        # khớp nối / mặt bích: vòng dày 3 px rộng hơn ống 1 px mỗi bên, che đường nối ở góc
        vertical = mask in (1, 4, 5)
        ring = np.clip(PROFILE * np.array([1.12, 1.12, 1.12, 1.0]), 0, 255)
        lo, hi = (C0 + 3, C0 + 6) if not single else ((C0 + 7, C0 + 10) if mask in (1, 8) else (C0, C0 + 3))
        if vertical or (single and mask in (1, 4)):
            t[lo:hi, C0 - 1:C0 + 11] = np.vstack([ring[:1], ring, ring[-1:]])[None, :, :]
            t[lo:hi, C0 - 1] = t[lo:hi, C0 + 10] = OUTLINE
        else:
            t[C0 - 1:C0 + 11, lo:hi] = np.vstack([ring[:1], ring, ring[-1:]])[:, None, :]
            t[C0 - 1, lo:hi] = t[C0 + 10, lo:hi] = OUTLINE
        if single:  # lòng ống tối ở đầu hở
            if mask in (1, 4):
                t[hi - 1:hi, C0 + 1:C0 + 9, :3] = (10, 12, 14)
            else:
                t[C0 + 1:C0 + 9, hi - 1:hi, :3] = (10, 12, 14)
    if base:  # chân ống bắt xuống sàn: đế rộng 16 px ở đáy ô
        foot = np.concatenate([PROFILE[:1], PROFILE[:1], PROFILE[:1], PROFILE, PROFILE[-1:], PROFILE[-1:], PROFILE[-1:]])
        t[27:31, C0 - 3:C0 + 13] = foot[None, :, :]
        t[31, C0 - 3:C0 + 13] = OUTLINE
        t[27, C0 - 3:C0 + 13] = np.clip(foot * 1.15, 0, 255)
        t[27:32, C0 - 3] = t[27:32, C0 + 12] = OUTLINE
    t[..., 3] = np.where(t[..., 3] > 0, 255, 0)
    return t


PIPES = {  # tên → (mask, flange, base)
    "h": (10, False, False), "h_flange": (10, True, False), "v": (5, False, False), "v_flange": (5, True, False),
    "v_base": (5, False, True), "corner_rd": (6, False, False), "corner_ld": (12, False, False),
    "corner_ur": (3, False, False), "corner_ul": (9, False, False), "tee_down": (14, False, False),
    "end_up": (1, False, False), "end_down": (4, False, False), "end_left": (8, False, False), "end_right": (2, False, False),
}


def pipes():
    for name, (mask, flange, base) in PIPES.items():
        save(pipe_tile(mask, flange, base), OUT_TILES / f"pipe_{name}.png")


def valve_on_pipe():
    """valve_00..03 + cuống ống phía dưới (lật từ cuống trên) để ống dọc xuyên qua thân van."""
    for i in range(4):
        a = load(PROPS / f"valve_{i:02d}.png")
        stub = a[12:20, 27:37][::-1].copy()  # hàng 12..19, lật dọc: miệng ống xuống dưới
        stub[:, :, :3] *= 0.85  # phía dưới thân van khuất sáng
        a[50:58, 27:37] = stub
        a[50:58][a[50:58, :, 3] == 0] = 0
        save(a, PROPS / f"valve_pipe_{i:02d}.png")


# ------------------------------------------------------------------ rêu theo art style
# Nguồn: path_moss_edge_top hàng 0..13 (rêu teal tối của theme City). Rêu = chùm có khối, tô bằng texture gốc (không rải
# pixel ngẫu nhiên), mép trên sáng 1 bậc, mép dưới tối, bóng đổ 1 px lên mặt bên dưới.
MOSS_SRC = load(TILES / "path_moss_edge_top.png")[0:14, :, :3]


def _shift(m, dy, dx):
    out = np.zeros_like(m)
    H, W = m.shape
    out[max(dy, 0):H + min(dy, 0), max(dx, 0):W + min(dx, 0)] = m[max(-dy, 0):H + min(-dy, 0), max(-dx, 0):W + min(-dx, 0)]
    return out


def moss_fill(a, mask, shadow=True, shadow_rgb=None):
    """Tô rêu vào mask (pixel nào chưa có nền thì vẫn tô); bóng đổ 1 px dưới chùm, chỉ trên pixel đã có nền."""
    H, W = mask.shape
    yy, xx = np.mgrid[0:H, 0:W]
    if shadow:
        sh = _shift(mask, 1, 0) & ~mask
        if shadow_rgb is None:
            sh &= a[..., 3] > 0
            a[sh, :3] *= 0.6
        else:
            a[sh, :3] = shadow_rgb
            a[sh, 3] = 255
    a[mask, :3] = MOSS_SRC[yy % 14, xx % 32][mask]
    top = mask & ~_shift(mask, 1, 0)
    bottom = mask & ~_shift(mask, -1, 0)
    left = mask & ~_shift(mask, 0, 1)
    a[top, :3] = np.minimum(a[top, :3] * 1.3 + 8, 255)
    a[left & ~top, :3] = np.minimum(a[left & ~top, :3] * 1.12, 255)
    a[bottom & ~top, :3] *= 0.7
    a[mask, 3] = 255


def clump(shape, cx, cy, r, rnd):
    """Chùm rêu: hợp vài elip nhỏ quanh tâm → viền hữu cơ, khối liền."""
    H, W = shape
    yy, xx = np.mgrid[0:H, 0:W]
    m = np.zeros(shape, bool)
    for _ in range(rnd.randint(3, 5)):
        ox, oy = rnd.uniform(-r * 0.7, r * 0.7), rnd.uniform(-r * 0.4, r * 0.3)
        rr = rnd.uniform(r * 0.45, r * 0.8)
        m |= (xx - cx - ox) ** 2 + ((yy - cy - oy) * 1.35) ** 2 <= rr * rr
    return m


def drape(shape, tops, rnd, base, amp, tendril=6):
    """Rêu rủ: mỗi cột x (trong tops) rủ từ tops[x] xuống; độ dài đổi mượt + vài tua dài hơn, đầu tua mảnh."""
    import math
    m = np.zeros(shape, bool)
    ph = rnd.uniform(0, 6.28)
    xs = sorted(tops)
    next_t = rnd.randint(2, tendril)
    for i, x in enumerate(xs):
        L = base + amp * (0.5 + 0.5 * math.sin(x / 3.1 + ph)) * (0.6 + 0.4 * math.sin(x / 7.3))
        if i == next_t:
            L += rnd.randint(3, 7)
            next_t += rnd.randint(4, tendril + 3)
        L = int(max(1, L))
        m[tops[x]:min(shape[0], tops[x] + L), x] = True
    return m


# ------------------------------------------------------------------ E1 ống xả lồi ra khỏi tường, xuyên qua tường
# Miệng bán nguyệt sát sàn rộng 5 ô, thân ống dài xuyên qua gờ tường; lòng ống là đường hầm sâu có nước chảy ra.
# 4 frame mỗi trạng thái (nước trôi 8 px/frame, chu kỳ 32). Gốc sprite = giữa mép đáy (đường sàn).
OUTFALL = (160, 128)


def outfall():
    conc = load(TILES / "Blend" / "ground_concrete.png")[..., :3]
    water = load(TILES / "sewer_water.png")[..., :3]
    px = VALVE[VALVE[..., 3] > 0][:, :3]
    rust = px[np.argmax(px[:, 0] - px[:, 2])]
    W, H = OUTFALL
    R, RING, FX, B, BACK = 76, 11, 80, H - 1, 36  # vỏ lùi 36 px: thân ống vượt qua gờ tường phía sau
    yy, xx = np.mgrid[0:H, 0:W]
    tex = conc[yy % 32, xx % 32]

    def half(cy, r):
        return ((xx - FX) ** 2 + (yy - cy) ** 2 <= r * r) & (yy <= B)

    img = np.zeros((H, W, 4))
    shell = np.zeros((H, W), bool)
    for cy in range(B - BACK, B):
        shell |= half(cy, R)
    side = np.abs(xx - FX) / R
    along = np.clip((B - yy - (R - 6)) / BACK, 0, 1)  # phần thân xa (sau tường) tối dần
    k_shell = (0.95 - 0.45 * side ** 2 - 0.12 * (xx > FX)) * (1 - 0.35 * along)
    img[shell, :3] = (tex * k_shell[..., None])[shell]
    for j in (B - 14, B - 26):  # mối nối các đốt ống trên thân
        seam = half(j, R) & ~half(j, R - 1) & shell & ~half(B, R)
        img[seam, :3] *= 0.6
    front, hole = half(B, R), half(B, R - RING)
    ring = front & ~hole
    k_ring = 1.12 - 0.12 * (xx - FX) / R - 0.2 * (yy - (B - R)) / R
    img[ring, :3] = (tex * k_ring[..., None])[ring]
    inner = half(B, R - RING - 1)
    img[hole & ~inner, :3] = (34, 40, 44)
    img[shell | front, 3] = 255
    for cx, cy, r in ((40, 56, 3), (118, 48, 2), (128, 100, 3)):
        m = ((xx - cx) ** 2 + (yy - cy) ** 2 <= r * r) & (shell | ring)
        img[m, :3] *= 0.6

    # đường hầm: các vòng đốt ống lùi xa (nhỏ dần, cao dần), tối dần; cuối hầm đen
    Ri = R - RING - 1
    depths = [1.0, 0.82, 0.66, 0.53, 0.42, 0.33]
    vy = lambda s: B - (1 - s) * 34
    img[inner, :3] = (14, 17, 20)
    for k, sd in enumerate(depths[1:], 1):
        m = half(vy(sd), Ri * sd) & inner
        img[m, :3] = np.array([14.0, 17.0, 20.0]) * (1 - 0.12 * k)
        edge = m & ~half(vy(sd), Ri * sd - 1)
        img[edge, :3] = np.array([44.0, 52.0, 56.0]) * (1.05 - 0.13 * k)
    far = half(vy(depths[-1]), Ri * depths[-1] - 1) & inner
    img[far, :3] = (6, 8, 10)
    s_far = depths[-1]
    y_far = int(vy(s_far))
    channel = np.zeros((H, W), bool)  # mặt nước đáy hầm: hình thang hẹp dần vào sâu
    for y in range(y_far, B + 1):
        t = (B - y) / (B - y_far)
        hw = Ri * 0.74 * (1 - t * (1 - s_far))
        channel[y] = (np.abs(xx[y] - FX) <= hw) & inner[y]
    t_map = np.clip((B - yy) / (B - y_far), 0, 1)

    # rêu trên vỏ và vành (tĩnh)
    rnd = random.Random(8)
    tops = {x: int(np.where(shell[:, x])[0][0]) for x in range(W) if shell[:, x].any() and abs(x - FX) < R * 0.86}
    moss_fill(img, drape((H, W), tops, rnd, 2, 7) & shell)
    for cx, cy, r in ((FX - 58, B - 34, 6), (FX - 40, B - 62, 5), (FX + 30, B - 66, 5), (FX + 62, B - 20, 6),
                      (FX - 70, B - 6, 7), (FX + 70, B - 6, 6), (FX + 8, B - 72, 4)):
        moss_fill(img, clump((H, W), cx, cy, r, rnd) & (shell | ring))
    in_tops = {x: int(np.where(inner[:, x])[0][0]) for x in range(W) if inner[:, x].any() and abs(x - FX) < Ri * 0.85}
    hang = drape((H, W), in_tops, rnd, 1, 5, tendril=5) & inner
    moss_fill(img, hang, shadow=False)
    static = img
    solid = static[..., 3] > 0
    outline = solid & ~(_shift(solid, 1, 0) & _shift(solid, -1, 0) & _shift(solid, 0, 1) & _shift(solid, 0, -1))

    def bar_v(a, x, y0, y1, k=1.0):
        a[y0:y1, x - 1:x + 2, :3] = PROFILE[3:6, :3] * k
        a[y0:y1, x - 2, :3] = a[y0:y1, x + 2, :3] = OUTLINE[:3]

    def bar_h(a, y, cols, k=1.0):
        a[y - 1:y + 2, cols, :3] = PROFILE[3:6, :3][:, None, :] * k
        a[y - 2, cols, :3] = a[y + 2, cols, :3] = OUTLINE[:3]

    DL, DR, DT = FX - 15, FX + 15, B - 40

    def frame(f, door_open):
        a = static.copy()
        wtex = water[(yy - 8 * f) % 32, xx % 32] * (0.95 - 0.55 * t_map[..., None])  # nước trôi ra phía người xem
        a[channel & ~hang, :3] = wtex[channel & ~hang]
        r2 = random.Random(3)
        for _ in range(26):  # gợn sáng trôi theo dòng (tuần hoàn 32 hàng)
            x0, y0 = r2.randrange(W), r2.randrange(32)
            for y in range((y0 + 8 * f) % 32 + y_far - y_far % 32, B + 1, 32):
                if 0 <= y < H and channel[y, x0] and not hang[y, x0]:
                    a[y, x0, :3] = np.minimum(a[y, x0, :3] * 1.6 + 22 * (1 - t_map[y, x0]), 255)
        g = half(B, R - RING - 2)
        bars = np.zeros((H, W), bool)
        for x in range(FX - 55, FX + 56, 11):
            if DL - 2 <= x <= DR + 2:
                continue
            col = np.where(g[:, x])[0]
            if len(col):
                bar_v(a, x, col[0], B)
                bars[col[0]:B, x - 1:x + 2] = True
        for x in (DL + 7, FX, DR - 7):
            col = np.where(g[:, x])[0]
            bar_v(a, x, col[0], DT - 2)
        arch = g & ~half(B, R - RING - 5)
        a[arch, :3] = PROFILE[4, :3]
        for y in (B - 46, B - 66):
            bar_h(a, y, g[y])
        fr = np.zeros((H, W), bool)
        fr[DT - 3:DT + 1, DL - 3:DR + 4] = True
        fr[DT - 3:B, DL - 3:DL + 1] = fr[DT - 3:B, DR:DR + 4] = True
        a[fr, :3] = PROFILE[6, :3]
        a[DT - 3, DL - 3:DR + 4, :3] = PROFILE[2, :3] * 1.3
        a[DT - 4, DL - 4:DR + 5, :3] = a[DT - 3:B, DL - 4, :3] = a[DT - 3:B, DR + 4, :3] = OUTLINE[:3]
        if not door_open:
            for x in range(DL + 5, DR - 1, 7):
                bar_v(a, x, DT + 1, B)
            bar_h(a, B - 20, np.arange(W)[(np.arange(W) > DL) & (np.arange(W) < DR)])
            ly, lx = B - 22, DR - 2
            a[ly - 4:ly + 6, lx - 4:lx + 6, :3] = rust
            a[ly - 4:ly - 1, lx - 4:lx + 6, :3] = np.minimum(rust * 1.3 + 20, 255)
            a[ly - 8:ly - 4, lx - 2:lx + 4, :3] = PROFILE[6, :3]
            a[ly - 7:ly - 4, lx:lx + 2, :3] = (12, 15, 18)
            a[ly - 4, lx - 4:lx + 6, :3] = a[ly + 5, lx - 4:lx + 6, :3] = OUTLINE[:3]
            a[ly - 4:ly + 6, lx - 4, :3] = a[ly - 4:ly + 6, lx + 5, :3] = OUTLINE[:3]
            a[ly:ly + 3, lx + 1, :3] = (20, 14, 12)
        else:
            for i, x in enumerate(range(DL - 12, DL - 2, 3)):
                bar_v(a, x, DT + 2 + i, B - 1, 0.9)
            bar_h(a, B - 20, np.arange(DL - 13, DL - 1), 0.9)
        # rêu bám song: chùm nhỏ ở chỗ song gặp vòm và sát mặt nước (giống nhau ở mọi frame)
        r3 = random.Random(5)
        for x in range(FX - 55, FX + 56, 11):
            col = np.where(g[:, x])[0]
            if len(col) and r3.random() < 0.6:
                moss_fill(a, clump((H, W), x, col[0] + 3, r3.choice((2, 3)), r3))
            if r3.random() < 0.45 and not (DL - 4 <= x <= DR + 4):
                moss_fill(a, clump((H, W), x, B - 5, r3.choice((2, 3)), r3))
        for x in (FX - 38, FX + 27):
            moss_fill(a, clump((H, W), x, B - 46, 3, r3))
        a[outline, :3] = OUTLINE[:3]
        a[B, :, :3][solid[B]] = OUTLINE[:3]
        return a

    for f in range(4):
        save(frame(f, False), PROPS / f"outfall_closed_{f:02d}.png")
        save(frame(f, True), PROPS / f"outfall_open_{f:02d}.png")


# ------------------------------------------------------------------ E2 dòng suối từ ống xả tới tường nam R7
# 128×192, gốc = giữa mép trên (12 hàng đầu khuất dưới miệng ống), đáy chui dưới gờ tường nam. Lòng suối rộng ~2 ô,
# lượn mượt, bờ ướt + vài hòn đá ven bờ; vân nước và vệt sáng trôi xuống 8 px/frame (chu kỳ 32).
STREAM = (128, 192)
STREAM_END = 182  # hàng chạm tường nam R7; phần dưới để trống (ảnh giữ bội số 32)
PIPE_STREAM = (64, 160)
PIPE_STREAM_END = 128  # miệng cống tròn R3: từ chân ống (y 23.98) xuống mép kênh y 20


def outfall_stream(name="outfall_stream", size=STREAM, end=STREAM_END, narrow=False):
    import math
    water = load(TILES / "sewer_water.png")[..., :3]
    cobble = load(TILES / "cobblestone.png")[..., :3]
    W, H = size
    STREAM_END = end
    rnd = random.Random(21)
    ph = [rnd.uniform(0, 6.28) for _ in range(3)]
    cx = [64 + 8 * math.sin(y / 31 + ph[0]) + 4 * math.sin(y / 13 + ph[1]) for y in range(H)]
    hw = [max(26.0, 46 - y * 0.9) + 4 * math.sin(y / 17 + ph[2]) + 2 * math.sin(y / 6) for y in range(H)]
    if narrow:  # dòng hẹp từ miệng cống tròn: rộng ~1 ô, lượn nhẹ
        cx = [W / 2 + 4 * math.sin(y / 23 + ph[0]) + 2 * math.sin(y / 9 + ph[1]) for y in range(H)]
        hw = [max(11.0, 17 - y * 0.25) + 2 * math.sin(y / 11 + ph[2]) + math.sin(y / 5) for y in range(H)]
    yy, xx = np.mgrid[0:H, 0:W]
    wm = np.abs(xx - np.array(cx)[:, None]) <= np.array(hw)[:, None]
    wm[STREAM_END:] = False
    pad = np.pad(wm, 2)
    wet = np.zeros_like(wm)
    for dy in range(5):
        for dx in range(5):
            wet |= pad[dy:dy + H, dx:dx + W]
    wet &= ~wm
    wet[STREAM_END:] = False
    stones = []
    for y in range(40, STREAM_END - 20, 22 if not narrow else 999):  # đá ven bờ, nửa ngập nửa nổi
        for sd in (-1, 1):
            if rnd.random() < 0.7:
                stones.append((cx[y] + sd * (hw[y] - rnd.uniform(0, 4)), y + rnd.randrange(-6, 6), rnd.choice((3, 3, 4, 5))))
    streaks = [(rnd.randrange(W), rnd.randrange(32), rnd.choice((3, 4, 6))) for _ in range(60 * W // 128)]
    for f in range(4):
        a = np.zeros((H, W, 4))
        a[wet, :3] = (30, 40, 44)
        k = 1.05 - 0.45 * np.clip((yy - (STREAM_END - 14)) / 14, 0, 1)  # cuối dòng tối dần: chui dưới tường
        tex = water[(yy - 8 * f) % 32, (xx + 5 * (yy // 32)) % 32] * k[..., None]
        a[wm, :3] = tex[wm]
        for x, y0, L in streaks:  # vệt sáng dọc dòng chảy
            for y in range((y0 + 8 * f) % 32, H, 32):
                seg = slice(y, min(H, y + L))
                if wm[seg, x].all() and abs(x - cx[min(y, H - 1)]) < hw[min(y, H - 1)] - 3:
                    a[seg, x, :3] = np.minimum(a[seg, x, :3] * 1.35 + 14, 255)
        for sx, sy, r in stones:
            m = (xx - sx) ** 2 + ((yy - sy) * 1.3) ** 2 <= r * r
            ring_ = ((xx - sx) ** 2 + ((yy - sy) * 1.3) ** 2 <= (r + 1.5) ** 2) & ~m & wm
            a[ring_, :3] = np.minimum(a[ring_, :3] * 1.4 + 18, 255)  # bọt quanh đá
            a[m, :3] = cobble[yy % 32, xx % 32][m] * 0.85
            top = m & ~_shift(m, 1, 0)
            a[top, :3] = np.minimum(a[top, :3] * 1.3, 255)
            edge = m & ~(_shift(m, 1, 0) & _shift(m, -1, 0) & _shift(m, 0, 1) & _shift(m, 0, -1))
            a[edge & ~top, :3] = OUTLINE[:3]
            a[m | ring_, 3] = 255
        a[wm | wet, 3] = 255
        save(a, PROPS / f"{name}_{f:02d}.png")


# ------------------------------------------------------------------ rêu phủ mặt tường (tile trong suốt, 3 mức dày)
def wall_moss():
    shadow = (24, 20, 22)  # bóng rêu trên tường gạch
    for level in (1, 2, 3):
        for part in ("upper", "lower"):
            for v in range(2):
                rnd = random.Random(f"{part}{level}{v}")
                t = np.zeros((32, 32, 4))
                if part == "upper":  # rủ từ dưới gờ tường
                    xs = [x for x in range(32) if rnd.random() < 0.3 + 0.22 * level]
                    m = drape((32, 32), {x: 0 for x in xs}, rnd, 1 + level, 2 + 2 * level)
                else:  # đám rêu mọc lên từ chân tường
                    import math
                    ph = rnd.uniform(0, 6.28)
                    m = np.zeros((32, 32), bool)
                    for x in range(32):
                        h = int((1 + 2 * level) * (0.5 + 0.5 * math.sin(x / 4.0 + ph)) + level)
                        m[31 - h:31, x] = True
                for _ in range(level - 1 + v):  # chùm rêu lẻ (không chạm mép tile)
                    m |= clump((32, 32), rnd.randrange(8, 24), rnd.randrange(9, 22), rnd.choice((3, 4)), rnd)
                moss_fill(t, m, shadow_rgb=shadow)
                save(t, OUT_TILES / f"moss_{part}_{level}_{v}.png")


# ------------------------------------------------------------------ chuông báo động gắn tường
# Cắt đèn + còi từ alarm_light_00/01 (bỏ chân trụ và đế đứng sàn), thêm cổ ngắn + tấm bắt vít vào mặt tường.
def alarm_wall():
    for f in range(2):
        a = load(PROPS / f"alarm_light_{f:02d}.png").copy()
        plate = a[44:52, 23:41].copy()  # tấm đế gốc làm tấm bắt tường (giữ bảng màu)
        a[40:, :] = 0
        a[40:43, 29:35] = load(PROPS / f"alarm_light_{f:02d}.png")[40:43, 29:35]
        a[43:51, 23:41] = plate
        a[50, 24:40, :3] = OUTLINE[:3]
        a[50, 24:40, 3] = 255
        save(a, PROPS / f"alarm_wall_{f:02d}.png")


# ------------------------------------------------------------------ miệng cống tròn R3 (theo ống tròn KR Sewer Central)
# 64×64, tròn trọn trên mặt tường (2×2 ô), gốc = giữa mép đáy (chân tường). Vành bê tông sáng trên-trái, lòng ống là
# các vòng đốt ống nhỏ dần vào sâu; nước chảy ở đáy lòng ống và tràn qua mép dưới. Song sắt dọc + đai ngang, khoá gỉ
# ở mép phải; trạng thái mở = nắp song bật sang trái (vẽ nghiêng hẹp).
def round_pipe():
    conc = load(TILES / "Blend" / "ground_concrete.png")[..., :3]
    water = load(TILES / "sewer_water.png")[..., :3]
    px = VALVE[VALVE[..., 3] > 0][:, :3]
    rust = px[np.argmax(px[:, 0] - px[:, 2])]
    S, C, R, RI = 64, 31.5, 30.5, 23.5
    yy, xx = np.mgrid[0:S, 0:S]
    r = np.hypot(xx - C, yy - C)
    tex = conc[yy % 32, xx % 32]
    ring = (r <= R) & (r > RI)
    inner = r <= RI
    light = 1.12 - 0.22 * ((xx - C) + (yy - C)) / R  # sáng trên-trái
    base = np.zeros((S, S, 4))
    base[ring, :3] = (tex * light[..., None])[ring]
    lip = ring & (r > R - 2)
    base[lip, :3] *= 0.8
    in_edge = ring & (r <= RI + 2) & (yy < C)  # mép trong phía trên đổ bóng vào lòng
    base[in_edge, :3] *= 0.7
    base[inner, :3] = (12, 15, 18)
    for k, sd in enumerate((0.8, 0.62, 0.46, 0.32), 1):  # vòng đốt ống lùi xa (tâm nhích lên: nhìn hơi từ trên)
        cy = C - 3 * k
        edge = (np.abs(np.hypot(xx - C, yy - cy) - RI * sd) < 0.7) & inner
        base[edge, :3] = np.array([46.0, 54, 58]) * (1 - 0.16 * k)
    far = (np.hypot(xx - C, yy - (C - 12)) < RI * 0.3) & inner
    base[far, :3] = (5, 7, 9)
    base[ring | inner, 3] = 255
    rnd = random.Random(31)
    tops = {x: int(np.where(ring[:, x])[0][0]) for x in range(S) if ring[:, x].any() and abs(x - C) < R * 0.8}
    moss_fill(base, drape((S, S), tops, rnd, 1, 4) & ring)
    for cx_, cy_, rr in ((10, 44, 4), (54, 40, 3), (20, 8, 3)):
        moss_fill(base, clump((S, S), cx_, cy_, rr, rnd) & ring)
    channel = inner & (yy > C + 9)  # mặt nước đáy lòng ống
    spill = ring & (yy > C) & (np.abs(xx - C) < 9 - (yy - C - RI) * 0.0) & (yy > C + RI - 1)  # tràn qua mép dưới

    def bars(a, door_open):
        g = inner
        for x in range(int(C) - 18, int(C) + 19, 6):
            if door_open:
                break
            col = np.where(g[:, x])[0]
            a[col[0]:col[-1] + 1, x, :3] = PROFILE[4, :3]
            a[col[0]:col[-1] + 1, x + 1, :3] = PROFILE[6, :3]
        if not door_open:
            for y in (int(C) - 6, int(C) + 6):
                cols = g[y]
                a[y, cols, :3] = PROFILE[3, :3]
                a[y + 1, cols, :3] = PROFILE[6, :3]
            band = (np.abs(r - (RI - 0.5)) < 1.2)  # đai tròn giữ song
            a[band, :3] = PROFILE[5, :3]
            ly, lx = int(C) - 3, int(C + RI) - 4  # khoá gỉ ở mép phải
            a[ly:ly + 7, lx - 3:lx + 4, :3] = rust
            a[ly:ly + 2, lx - 3:lx + 4, :3] = np.minimum(rust * 1.3 + 20, 255)
            a[ly - 3:ly, lx - 2:lx + 3, :3] = PROFILE[6, :3]
            a[ly - 2:ly, lx - 1:lx + 2, :3] = (12, 15, 18)
            a[ly + 3:ly + 5, lx, :3] = (20, 14, 12)
            box = np.zeros((S, S), bool)
            box[ly - 3:ly + 7, lx - 3:lx + 4] = True
            out = _shift(box, 1, 0) | _shift(box, -1, 0) | _shift(box, 0, 1) | _shift(box, 0, -1)
            a[out & ~box, :3] = OUTLINE[:3]
        else:  # nắp song bật sang trái, nhìn nghiêng: dải hẹp có song ngang
            for x in range(2, 9):
                y0, y1 = int(C) - 20 + (8 - x), int(C) + 20 - (8 - x)
                a[y0:y1, x, :3] = PROFILE[4, :3] if x % 3 else PROFILE[6, :3]
                a[y0:y1, x, 3] = 255
            for y in range(int(C) - 18, int(C) + 19, 6):
                a[y, 2:9, :3] = PROFILE[2, :3]
            leaf = (xx >= 1) & (xx <= 9) & (np.abs(yy - C) <= 21)
            leaf &= a[..., 3] > 0
            edge = leaf & ~(_shift(leaf, 1, 0) & _shift(leaf, -1, 0) & _shift(leaf, 0, 1) & _shift(leaf, 0, -1))
            a[edge, :3] = OUTLINE[:3]

    def finish(a):
        solid = a[..., 3] > 0
        out = solid & ~(_shift(solid, 1, 0) & _shift(solid, -1, 0) & _shift(solid, 0, 1) & _shift(solid, 0, -1))
        keep = np.zeros_like(out)
        keep[:, :10] = True  # nắp song mở có viền riêng
        a[out & ~(keep & (r > R + 0.5)), :3] = OUTLINE[:3]
        return a

    for f in range(4):
        a = base.copy()
        w = water[(yy - 8 * f) % 32, (xx + 4 * f) % 32]
        a[channel, :3] = (w * 0.85)[channel]
        a[spill, :3] = (w * 1.05)[spill]
        r2 = random.Random(7)
        for _ in range(8):
            x0, y0 = r2.randrange(S), r2.randrange(32)
            y = (y0 + 8 * f) % 32 + 32
            if 0 <= y < S and (channel | spill)[y, x0]:
                a[y, x0, :3] = np.minimum(a[y, x0, :3] * 1.6 + 20, 255)
        bars(a, False)
        save(finish(a), PROPS / f"round_pipe_wet_{f:02d}.png")
    a = base.copy()
    damp = (tex * 0.35)
    a[channel, :3] = damp[channel]
    bars(a, False)
    save(finish(a), PROPS / "round_pipe_dry.png")
    a = base.copy()
    a[channel, :3] = damp[channel]
    bars(a, True)
    save(finish(a), PROPS / "round_pipe_open.png")


# ------------------------------------------------------------------ phòng đào đất R6: đất nứt → hố đào
# Đất lấy từ dirt_alley (City), làm khô/xám cho hợp cống; vết nứt đi ngẫu nhiên từ tâm, mép dưới vết nứt đón sáng.
def dig_spot():
    dirt = load(TILES / "dirt_alley.png")[..., :3]
    yy, xx = np.mgrid[0:64, 0:64]
    tex = dirt[yy % 32, xx % 32]
    tex = tex * 0.8 + tex.mean(axis=-1, keepdims=True) * 0.2
    cx, cy, rx, ry = 32, 36, 27, 15
    d = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
    rnd = random.Random(12)
    edge = d <= 1 + 0.12 * np.sin(np.arctan2(yy - cy, xx - cx) * 5 + 1.3)
    rim = edge & ~_shift(edge, 1, 0) | edge & ~_shift(edge, -1, 0) | edge & ~_shift(edge, 0, 1) | edge & ~_shift(edge, 0, -1)

    a = np.zeros((64, 64, 4))
    a[edge, :3] = (tex * (1.08 - 0.25 * np.clip(d, 0, 1))[..., None])[edge]
    cracks = np.zeros((64, 64), bool)
    for k in range(8):  # nứt toả từ tâm, rẽ nhánh
        ang = k * 0.8 + rnd.uniform(-0.3, 0.3)
        x, y = cx + rnd.uniform(-3, 3), cy + rnd.uniform(-2, 2)
        for step in range(rnd.randint(12, 22)):
            ang += rnd.uniform(-0.5, 0.5)
            x, y = x + np.cos(ang), y + np.sin(ang) * 0.6
            xi, yi = int(round(x)), int(round(y))
            if 0 <= xi < 64 and 0 <= yi < 64:
                cracks[yi, xi] = True
                if step > 5 and rnd.random() < 0.08:  # nhánh ngắn
                    bx, by, ba = x, y, ang + rnd.choice((-1, 1)) * 0.9
                    for _ in range(rnd.randint(3, 6)):
                        bx, by = bx + np.cos(ba), by + np.sin(ba) * 0.6
                        if 0 <= int(by) < 64 and 0 <= int(bx) < 64:
                            cracks[int(by), int(bx)] = True
    cracks &= edge & ~rim
    lit = _shift(cracks, 1, 0) & edge & ~cracks
    a[lit, :3] = np.minimum(a[lit, :3] * 1.25 + 6, 255)
    a[cracks, :3] = (34, 26, 22)
    a[rim, :3] = OUTLINE[:3]
    a[edge, 3] = 255
    save(a, PROPS / "dig_cracked.png")

    # hố đào: lòng hố tối dần vào giữa, gờ đất xới quanh miệng (sáng phía trên-trái)
    b = np.zeros((64, 64, 4))
    hole = ((xx - cx) / 19) ** 2 + ((yy - cy) / 10) ** 2 <= 1
    mound = (((xx - cx) / 28) ** 2 + ((yy - cy) / 16) ** 2 <= 1) & ~hole
    for _ in range(9):  # cục đất xới
        mx, my = rnd.randrange(8, 56), rnd.randrange(22, 52)
        mound |= (((xx - mx) ** 2 + ((yy - my) * 1.5) ** 2) <= rnd.choice((6, 9, 12))) & ~hole
    b[mound, :3] = (tex * 0.95)[mound]
    top = mound & ~_shift(mound, 1, 0)
    b[top, :3] = np.minimum(b[top, :3] * 1.3 + 8, 255)
    depth = np.clip(1 - (((xx - cx) / 19) ** 2 + ((yy - cy) / 10) ** 2), 0, 1)
    b[hole, :3] = (tex * (0.42 - 0.3 * depth)[..., None])[hole]
    inner_lip = hole & ~_shift(hole, 1, 0)  # mép hố phía trên đổ bóng xuống
    b[_shift(inner_lip, -1, 0) & hole, :3] *= 0.6
    solid = mound | hole
    out = solid & ~(_shift(solid, 1, 0) & _shift(solid, -1, 0) & _shift(solid, 0, 1) & _shift(solid, 0, -1))
    b[out, :3] = OUTLINE[:3]
    b[solid, 3] = 255
    save(b, PROPS / "dig_hole.png")


# ------------------------------------------------------------------ icon cuốc chim (32 px, alpha nhị phân)
# Cán gỗ chéo + lưỡi thép cong hai đầu nhọn; màu cán lấy từ icon xẻng, thép lấy từ kim loại ống (PROFILE).
def pickaxe_icon():
    shovel = load(ICONS / "shovel.png")
    px = shovel[shovel[..., 3] > 200][:, :3]
    wood = px[(px[:, 0] > px[:, 2] + 50) & (px[:, 0] > 120)].mean(axis=0)
    a = np.zeros((32, 32, 4))
    body = np.zeros((32, 32), bool)
    shade = np.zeros((32, 32))
    for t in np.linspace(0, 1, 60):  # cán: từ dưới-trái lên giữa lưỡi
        x, y = 5 + t * 15, 28 - t * 21
        for dx in (0, 1):
            body[int(y), int(x) + dx] = True
            shade[int(y), int(x) + dx] = 1 + dx * 0.0
    head = np.zeros((32, 32), bool)
    for t in np.linspace(-1, 1, 80):  # lưỡi: cung parabol vuông góc với cán, hai đầu nhọn
        x = 20 + t * 12
        y = 11 + t * 8 - 6 * (1 - t * t)
        w = 2.4 * (1 - abs(t) ** 1.5) + 0.3
        for dy in np.arange(-w, w + 0.01, 0.5):
            xi, yi = int(round(x + dy * 0.6)), int(round(y + dy * 0.8))
            if 0 <= xi < 32 and 0 <= yi < 32:
                head[yi, xi] = True
    steel = PROFILE[:, :3]
    yy, xx = np.mgrid[0:32, 0:32]
    a[body, :3] = wood
    a[body & (xx % 2 == 0), :3] = wood * 0.78
    a[head, :3] = steel[4]
    top = head & ~_shift(head, 1, 0)
    a[top, :3] = np.minimum(steel[2] * 1.35 + 20, 255)
    bot = head & ~_shift(head, -1, 0)
    a[bot & ~top, :3] = steel[7] * 0.8
    collar = (np.abs(xx - 20) <= 1) & (np.abs(yy - 6) <= 1)  # đai buộc lưỡi vào cán
    a[collar, :3] = steel[6]
    solid = body | head | collar
    out = _shift(solid, 1, 0) | _shift(solid, -1, 0) | _shift(solid, 0, 1) | _shift(solid, 0, -1)
    out &= ~solid
    a[out, :3] = OUTLINE[:3]
    a[solid | out, 3] = 255
    save(a, ICONS / "pickaxe.png")
    import json
    path = ICONS / "icons.json"
    data = json.loads(path.read_text())
    if not any(i["id"] == "pickaxe" for i in data["icons"]):
        data["icons"].append({"id": "pickaxe", "file": "pickaxe.png", "size": [32, 32], "pixelsPerUnit": 32})
        path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")


def register_props():
    """Ghi các props mới vào props.json (GeneratedSpritePostprocessor đọc kích thước/pivot từ đây)."""
    import json
    path = PROPS / "props.json"
    data = json.loads(path.read_text())
    # Pivot 0.25: the valve object stands on the floor edge (so walls never hide it from the interactor) and the
    # sprite draws half a tile higher, on the wall pipe.
    entries = [(f"valve_pipe_{i:02d}", [64, 64], [0.5, 0.25], "feet", "interactable") for i in range(4)]
    entries += [(f"alarm_wall_{i:02d}", [64, 64], [0.5, 0.2], "feet", "decor") for i in range(2)]
    entries += [(f"{n}_{i:02d}", list(OUTFALL), [0.5, 0.0], "feet", "interactable")
                for n in ("outfall_closed", "outfall_open") for i in range(4)]
    entries += [(f"outfall_stream_{i:02d}", list(STREAM), [0.5, 1.0], "top", "decor") for i in range(4)]
    entries += [(f"pipe_stream_{i:02d}", list(PIPE_STREAM), [0.5, 1.0], "top", "decor") for i in range(4)]
    entries += [(n, [64, 64], [0.5, 0.0], "feet", "interactable")
                for n in [f"round_pipe_wet_{i:02d}" for i in range(4)] + ["round_pipe_dry", "round_pipe_open"]]
    entries += [(n, [64, 64], [0.5, 0.5], "center", "interactable") for n in ("dig_cracked", "dig_hole")]
    drop = {e[0] for e in entries} | {"outfall_closed", "outfall_open", "outfall_closed_dry", "outfall_open_dry"}  # bản cũ
    data["props"] = [p for p in data["props"] if p["id"] not in drop]
    known = set()
    for pid, size, pivot, anchor, role in entries:
        if pid not in known:
            data["props"].append({"id": pid, "file": pid + ".png", "size": size, "pixelsPerUnit": 32, "pivot": pivot,
                                  "anchor": anchor, "role": role, "source": "Tools/draw_sewer_walls.py"})
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")


def check():
    """Tile 32×32, props bội số 32, alpha 0/255; mặt tường nối ngang khít (cạnh trái-phải lệch không hơn trong lòng tile)."""
    files = sorted(OUT_TILES.glob("*.png")) + sorted(PROPS.glob("valve_pipe_*.png")) + sorted(PROPS.glob("outfall_*.png"))
    for f in files:
        a = np.asarray(Image.open(f).convert("RGBA"))
        assert a.shape[0] % 32 == 0 and a.shape[1] % 32 == 0, f
        assert f.parent != OUT_TILES or a.shape[:2] == (32, 32), f
        assert set(np.unique(a[..., 3])) <= {0, 255}, f
    for f in OUT_TILES.glob("face_*_0.png"):
        a = np.asarray(Image.open(f).convert("RGB")).astype(float)
        seam = np.abs(a[:, 0] - a[:, 31]).mean()
        inner = np.abs(np.diff(a, axis=1)).mean()
        assert seam <= inner * 1.5, (f, seam, inner)
    print(f"check ok: {len(files)} files")


def main():
    OUT_TILES.mkdir(exist_ok=True)
    faces()
    walltops()
    pipes()
    valve_on_pipe()
    outfall()
    outfall_stream()
    outfall_stream("pipe_stream", PIPE_STREAM, PIPE_STREAM_END, narrow=True)
    round_pipe()
    dig_spot()
    pickaxe_icon()
    wall_moss()
    alarm_wall()
    register_props()
    check()


if __name__ == "__main__":
    main()
