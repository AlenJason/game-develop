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


# ------------------------------------------------------------------ E1 ống xả lồi ra khỏi tường
# Miệng bán nguyệt đặt sát sàn, rộng 5 ô (~nửa tường R7), cao 4 ô; cửa song phủ cả lòng ống; rêu bám vỏ, vành và rủ
# xuống miệng ống. Gốc sprite = giữa mép đáy (đường sàn).
OUTFALL = (160, 128)


def outfall():
    conc = load(TILES / "Blend" / "ground_concrete.png")[..., :3]
    water = load(TILES / "sewer_water.png")[..., :3]
    moss = load(TILES / "sewer_wall.png")[..., :3].reshape(-1, 3)
    moss = moss[(moss[:, 1] > moss[:, 2] + 8) & (moss[:, 1] > 60)]
    moss = np.clip(moss * np.array([0.78, 1.12, 0.7]) + np.array([0, 10, 0]), 0, 255)  # xanh rêu rõ, đọc được trong tối
    px = VALVE[VALVE[..., 3] > 0][:, :3]
    rust = px[np.argmax(px[:, 0] - px[:, 2])]  # cam gỉ đậm nhất của bánh xe van
    W, H = OUTFALL
    R, RING, FX, B, BACK = 76, 11, 80, H - 1, 22  # bán kính ngoài, dày vành, tâm x, đường sàn, vỏ lùi vào tường
    yy, xx = np.mgrid[0:H, 0:W]
    tex = conc[yy % 32, xx % 32]
    rnd = random.Random(8)

    def half(cy, r):  # nửa đĩa phía trên đường cy
        return ((xx - FX) ** 2 + (yy - cy) ** 2 <= r * r) & (yy <= B)

    def moss_px(k=1.0):
        return np.minimum(moss[rnd.randrange(len(moss))] * k, 255)

    # ---- vỏ + vành + lòng ống
    img = np.zeros((H, W, 4))
    shell = np.zeros((H, W), bool)
    for cy in range(B - BACK, B):
        shell |= half(cy, R)
    side = np.abs(xx - FX) / R
    k_shell = 0.95 - 0.45 * side ** 2 - 0.12 * (xx > FX)
    img[shell, :3] = (tex * k_shell[..., None])[shell]
    front, hole = half(B, R), half(B, R - RING)
    ring = front & ~hole
    k_ring = 1.12 - 0.12 * (xx - FX) / R - 0.2 * (yy - (B - R)) / R
    img[ring, :3] = (tex * k_ring[..., None])[ring]
    inner = half(B, R - RING - 1)
    img[hole & ~inner, :3] = (34, 40, 44)
    depth = np.clip((yy - (B - R)) / R, 0, 1)
    img[inner, :3] = (np.array([10.0, 13.0, 16.0]) + 22 * depth[..., None])[inner]
    puddle = inner & (yy > B - 9)
    img[puddle, :3] = water[yy % 32, xx % 32][puddle] * 0.85
    img[shell | front, 3] = 255
    for cx, cy, r in ((40, 60, 3), (118, 52, 2), (128, 100, 3)):
        m = ((xx - cx) ** 2 + (yy - cy) ** 2 <= r * r) & (shell | ring)
        img[m, :3] *= 0.6

    # ---- rêu trên vỏ và vành
    surface = (shell & ~front) | ring
    for x in range(W):  # mũ rêu trên đỉnh vỏ, mép dưới lởm chởm
        ys = np.where(shell[:, x])[0]
        if len(ys) == 0 or abs(x - FX) > R * 0.9:
            continue
        d = rnd.choice((2, 4, 5, 6, 8, 9, 11, 13))
        d = d if abs(x - FX) < R * 0.6 else d // 2
        for y in range(ys[0], ys[0] + d):
            img[y, x, :3] = moss_px(1.25 if y <= ys[0] + 1 else rnd.uniform(0.75, 1.05))
    for x in range(W):  # rêu mọc ở chân vành
        for y in range(B - rnd.choice((2, 4, 6, 8, 10, 13)), B):
            if ring[y, x]:
                img[y, x, :3] = moss_px(rnd.uniform(0.7, 1.05))
    for _ in range(80):  # mảng rêu lẻ, mép trên đón sáng
        x, y = rnd.randrange(W), rnd.randrange(H)
        if not surface[y, x]:
            continue
        r = rnd.choice((2, 3, 3, 4, 5, 6))
        blob = ((xx - x) ** 2 + ((yy - y) * 1.5) ** 2 <= r * r) & surface
        for by, bx in zip(*np.where(blob)):
            img[by, bx, :3] = moss_px(1.2 if by < y - r / 2 else rnd.uniform(0.75, 1.0))
    for x in range(FX - R + RING + 3, FX + R - RING - 2):  # tua rêu rủ xuống miệng ống
        if rnd.random() < 0.65:
            top = next((y for y in range(H) if inner[y, x]), None)
            if top is None:
                continue
            length = rnd.choice((2, 3, 5, 7, 9, 12, 16)) if abs(x - FX) < R * 0.7 else rnd.choice((1, 2, 4))
            for y in range(top - 1, min(top + length, B - 9)):
                img[y, x, :3] = moss_px(1.05 - 0.5 * max(y - top, 0) / length)
    solid = img[..., 3] > 0
    edge = solid & ~(np.roll(solid, 1, 0) & np.roll(solid, -1, 0) & np.roll(solid, 1, 1) & np.roll(solid, -1, 1))
    img[edge, :3] = OUTLINE[:3]
    img[B, :, :3][solid[B]] = OUTLINE[:3]
    base = img

    # ---- cửa song + cửa sắt nhỏ hình chữ nhật ở chân (khoá ở mép cửa)
    def bar_v(a, x, y0, y1, k=1.0):
        a[y0:y1, x - 1:x + 2, :3] = PROFILE[3:6, :3] * k
        a[y0:y1, x - 2, :3] = a[y0:y1, x + 2, :3] = OUTLINE[:3]

    def bar_h(a, y, cols, k=1.0):
        a[y - 1:y + 2, cols, :3] = PROFILE[3:6, :3][:, None, :] * k
        a[y - 2, cols, :3] = a[y + 2, cols, :3] = OUTLINE[:3]

    DL, DR, DT = FX - 15, FX + 15, B - 40  # cửa nhỏ: 31 × 40 px, chân chạm sàn

    def gate(door_open):
        a = base.copy()
        g = half(B, R - RING - 2)
        bars = np.zeros((H, W), bool)  # pixel thuộc song sắt (để rêu bám)
        for x in range(FX - 55, FX + 56, 11):
            if DL - 2 <= x <= DR + 2:
                continue  # khoảng của cửa nhỏ
            col = np.where(g[:, x])[0]
            if len(col):
                bar_v(a, x, col[0], B)
                bars[col[0]:B, x - 1:x + 2] = True
        for x in (DL + 7, FX, DR - 7):  # song phía trên cửa nhỏ
            col = np.where(g[:, x])[0]
            bar_v(a, x, col[0], DT - 2)
            bars[col[0]:DT - 2, x - 1:x + 2] = True
        arch = g & ~half(B, R - RING - 5)
        a[arch, :3] = PROFILE[4, :3]
        bars |= arch
        for y in (B - 46, B - 66):
            bar_h(a, y, g[y])
            bars[y - 1:y + 2] |= g[y]
        # khung cửa nhỏ (luôn có)
        frame = np.zeros((H, W), bool)
        frame[DT - 3:DT + 1, DL - 3:DR + 4] = True
        frame[DT - 3:B, DL - 3:DL + 1] = frame[DT - 3:B, DR:DR + 4] = True
        a[frame, :3] = PROFILE[6, :3]
        a[DT - 3, DL - 3:DR + 4, :3] = PROFILE[2, :3] * 1.3  # mép trên đón sáng
        a[DT - 4, DL - 4:DR + 5, :3] = a[DT - 3:B, DL - 4, :3] = a[DT - 3:B, DR + 4, :3] = OUTLINE[:3]
        bars |= frame
        if not door_open:
            panel = np.s_[DT + 1:B, DL + 1:DR]
            for x in range(DL + 5, DR - 1, 7):  # song của cửa nhỏ
                bar_v(a, x, DT + 1, B)
                bars[DT + 1:B, x - 1:x + 2] = True
            bar_h(a, B - 20, np.arange(W)[(np.arange(W) > DL) & (np.arange(W) < DR)])
            ly, lx = B - 22, DR - 2  # ổ khoá gỉ ở mép phải cửa nhỏ
            a[ly - 4:ly + 6, lx - 4:lx + 6, :3] = rust
            a[ly - 4:ly - 1, lx - 4:lx + 6, :3] = np.minimum(rust * 1.3 + 20, 255)
            a[ly - 8:ly - 4, lx - 2:lx + 4, :3] = PROFILE[6, :3]
            a[ly - 7:ly - 4, lx:lx + 2, :3] = (12, 15, 18)
            a[ly - 4, lx - 4:lx + 6, :3] = a[ly + 5, lx - 4:lx + 6, :3] = OUTLINE[:3]
            a[ly - 4:ly + 6, lx - 4, :3] = a[ly - 4:ly + 6, lx + 5, :3] = OUTLINE[:3]
            a[ly:ly + 3, lx + 1, :3] = (20, 14, 12)
        else:  # cửa nhỏ bật ra ngoài quanh bản lề trái: thấy hẹp, nghiêng
            for i, x in enumerate(range(DL - 12, DL - 2, 3)):
                bar_v(a, x, DT + 2 + i, B - 1, 0.9)
            bar_h(a, B - 20, np.arange(DL - 13, DL - 1), 0.9)
        # rêu bám song sắt: dày ở vòm và sát mặt nước, tua ngắn rủ xuống từ thanh ngang
        for y, x in zip(*np.where(bars)):
            p = 0.45 if y < B - R + RING + 10 else 0.4 if y > B - 12 else 0.1
            if rnd.random() < p:
                a[y, x, :3] = moss_px(rnd.uniform(0.85, 1.2))
        for y in (B - 46 + 2, B - 66 + 2):
            for x in np.where(g[y])[0]:
                if rnd.random() < 0.18 and not (DL - 3 <= x <= DR + 3 and y > DT - 4):
                    for d in range(rnd.choice((1, 2, 3, 5))):
                        a[y + 1 + d, x, :3] = moss_px(1.0 - 0.12 * d)
        return a

    save(gate(False), PROPS / "outfall_closed.png")
    save(gate(True), PROPS / "outfall_open.png")


# ------------------------------------------------------------------ dòng nước chảy từ miệng ống ra rãnh
# 64×160, gốc = giữa mép trên (10 hàng đầu khuất dưới miệng ống). Dòng lượn ngẫu nhiên, bề rộng thay đổi, nhánh phụ,
# vũng quanh rãnh (chừa lưới rãnh ở giữa). 4 frame: vân nước + gợn sáng trôi xuống 8 px mỗi frame → lặp khít chu kỳ 32.
STREAM = (64, 160)
POOL = (32, 131, 15)  # tâm vũng (x, hàng) và bán kính; builder đặt rãnh ở đây


def outfall_stream():
    water = load(TILES / "sewer_water.png")[..., :3]
    W, H = STREAM
    px_, py_, pr = POOL
    rnd = random.Random(21)
    import math
    ph = [rnd.uniform(0, 6.28) for _ in range(3)]
    cx = [32 + 5 * math.sin(y / 23 + ph[0]) + 3 * math.sin(y / 9 + ph[1]) + 1.5 * math.sin(y / 4 + ph[2]) for y in range(H)]
    hw = []
    for y in range(H):  # rộng ở miệng ống (nước tràn), hẹp dần, phình nhẹ ngẫu nhiên
        spill = max(0.0, 1 - y / 26) * 12
        hw.append(7 + spill + rnd.choice((0, 0, 1, 1, 2)) + 2 * math.sin(y / 7 + ph[2]))
    water_m = np.zeros((H, W), bool)
    yy, xx = np.mgrid[0:H, 0:W]
    for y in range(min(H, py_)):
        water_m[y] |= np.abs(xx[y] - cx[y]) <= hw[y]
    # nhánh phụ ngắn: tách khỏi mép dòng, chảy chéo xuống rồi đọng thành vũng nhỏ
    for start, side in ((40, 1), (62, -1), (92, 1), (104, -1)):
        x, y = cx[start] + side * hw[start], start
        for _ in range(rnd.randrange(7, 15)):
            x += side * rnd.choice((0.3, 0.6, 1.0))
            y += 1
            xi = int(max(1, min(W - 2, x)))
            water_m[y, xi - 1:xi + 1] = True
        water_m |= ((xx - x) ** 2 + ((yy - y) * 1.6) ** 2 <= rnd.choice((5, 8, 10)))
    water_m |= ((xx - px_) ** 2 + ((yy - py_) * 1.3) ** 2 <= pr * pr)  # vũng quanh rãnh
    for _ in range(3):  # vũng nhỏ lẻ hai bên dòng
        y = rnd.randrange(30, py_ - 10)
        x = int(cx[y] + rnd.choice((-1, 1)) * (hw[y] + rnd.randrange(3, 7)))
        water_m |= ((xx - x) ** 2 + ((yy - y) * 1.5) ** 2 <= rnd.choice((4, 6, 9)))
    grate = (np.abs(xx - px_) <= 9) & (np.abs(yy - py_) <= 7)  # chừa lưới rãnh lộ ra
    water_m &= ~grate
    pad = np.pad(water_m, 2)  # viền ướt 2 px, không cuộn vòng qua mép ảnh
    wet = np.zeros_like(water_m)
    for dy in range(5):
        for dx in range(5):
            wet |= pad[dy:dy + H, dx:dx + W]
    wet &= ~water_m & ~grate
    sparkle = [(rnd.randrange(W), rnd.randrange(32)) for _ in range(46)]  # mẫu gợn sáng tuần hoàn 32 hàng
    for f in range(4):
        a = np.zeros((H, W, 4))
        a[wet, :3] = (30, 40, 44)
        tex = water[(yy - 8 * f) % 32, (xx + (yy // 32) * 7) % 32] * 1.08
        a[water_m, :3] = tex[water_m]
        for x, y0 in sparkle:
            for y in range((y0 + 8 * f) % 32, H, 32):
                if water_m[y, x] and (y < py_ - pr or rnd.random() < 0.4):
                    a[y, x, :3] = np.minimum(a[y, x, :3] * 1.7 + 30, 255)
                    if y + 1 < H and water_m[y + 1, x]:
                        a[y + 1, x, :3] = np.minimum(a[y + 1, x, :3] * 1.3 + 12, 255)
        a[water_m | wet, 3] = 255
        save(a, PROPS / f"outfall_stream_{f:02d}.png")


# ------------------------------------------------------------------ rêu phủ mặt tường (tile trong suốt, 3 mức dày)
def wall_moss():
    moss = load(TILES / "sewer_wall.png")[..., :3].reshape(-1, 3)
    moss = moss[(moss[:, 1] > moss[:, 2] + 8) & (moss[:, 1] > 60)]
    moss = np.clip(moss * np.array([0.78, 1.12, 0.7]) + np.array([0, 10, 0]), 0, 255)
    for level in (1, 2, 3):
        for part in ("upper", "lower"):
            for v in range(2):
                rnd = random.Random(f"{part}{level}{v}")
                pick = lambda k=1.0: np.minimum(moss[rnd.randrange(len(moss))] * k, 255)
                t = np.zeros((32, 32, 4))
                for x in range(32):
                    if part == "upper" and rnd.random() < 0.25 * level:  # rủ xuống từ dưới gờ tường
                        for y in range(0, rnd.choice((2, 3, 5, 7, 10, 14))):
                            t[y, x, :3] = pick(1.1 - 0.04 * y)
                            t[y, x, 3] = 255
                    if part == "lower" and rnd.random() < 0.3 * level:  # mọc lên từ chân tường
                        for y in range(31 - rnd.choice((2, 3, 5, 7, 9, 12)), 31):
                            t[y, x, :3] = pick(rnd.uniform(0.75, 1.05))
                            t[y, x, 3] = 255
                for _ in range(2 * level):  # mảng rêu, mép trên đón sáng
                    bx, by, r = rnd.randrange(4, 28), rnd.randrange(5, 27), rnd.choice((2, 3, 3, 4))
                    for y in range(max(0, by - r), min(32, by + r + 1)):
                        for x in range(max(0, bx - r), min(32, bx + r + 1)):
                            if (x - bx) ** 2 + ((y - by) * 1.4) ** 2 <= r * r:
                                t[y, x, :3] = pick(1.2 if y < by - r / 2 else rnd.uniform(0.75, 1.0))
                                t[y, x, 3] = 255
                save(t, OUT_TILES / f"moss_{part}_{level}_{v}.png")


def register_props():
    """Ghi các props mới vào props.json (GeneratedSpritePostprocessor đọc kích thước/pivot từ đây)."""
    import json
    path = PROPS / "props.json"
    data = json.loads(path.read_text())
    # Pivot 0.25: the valve object stands on the floor edge (so walls never hide it from the interactor) and the
    # sprite draws half a tile higher, on the wall pipe.
    entries = [(f"valve_pipe_{i:02d}", [64, 64], [0.5, 0.25], "feet", "interactable") for i in range(4)]
    entries += [(n, list(OUTFALL), [0.5, 0.0], "feet", "interactable") for n in ("outfall_closed", "outfall_open")]
    entries += [(f"outfall_stream_{i:02d}", list(STREAM), [0.5, 1.0], "top", "decor") for i in range(4)]
    data["props"] = [p for p in data["props"] if p["id"] not in {e[0] for e in entries}]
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
    wall_moss()
    register_props()
    check()


if __name__ == "__main__":
    main()
