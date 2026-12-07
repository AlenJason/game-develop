"""Vẽ lại 25 props Map 2 bằng code theo style props AI cũ — Docs/_plans/map2-art-redraw.md, Phase 2.

python3 Tools/redraw_map2_code_props.py [tên ...]   → Assets/BreakoutIsle/Art/Environment/Forest/Props/

Giữ nguyên tên file, canvas và vị trí chân của bản trước (Tools/draw_map2_props.py, giờ không còn vẽ các file này).
Frame _00 → _03 giữ ý nghĩa cũ: cổng đóng → mở, cầu dao có điện → bị cắt, van mở → đóng (đồng hồ tụt), rương đóng → mở.
"""
import math
import sys
from pathlib import Path

from forest_props_kit import Sprite, hash01

OUT = Path("Assets/BreakoutIsle/Art/Environment/Forest/Props")


def grain_v(seed, k=0.10):
    """Thớ gỗ dọc: sọc mảnh theo x, đứt quãng theo y."""
    return lambda x, y: k * (math.sin(x * 2.1 + hash01(seed, x) * 6) * 0.6 + (hash01(seed, x, y // 5) - 0.5))


def grain_h(seed, k=0.10):
    return lambda x, y: k * (math.sin(y * 2.3 + hash01(seed, y) * 6) * 0.6 + (hash01(seed, y, x // 5) - 0.5))


def save(sp, name):
    sp.render().save(OUT / f"{name}.png")


# ---------------------------------------------------------------- cổng kiểm lâm (96×96, chân y=95)
def ranger_gate():
    for f in range(4):
        sp = Sprite(96, 96, seed=11)
        open_t = f / 3
        # hai cọc gỗ to, đầu cột có rêu
        for cx in (8, 87):
            sp.cyl_v(cx, 10, 95, 6, "wood", lit=0.55, cap="wood", grain=grain_v(cx))
            sp.moss(cx - 1, 10, 6, 3, cx)
        # dây thép gai giữa hai cột (luôn có)
        for x in range(14, 82):
            y = 14 + int(2.2 * math.sin((x - 14) / 68 * math.pi))
            sp.put(x, y, "metal", 0.55 if x % 6 else 0.8)
            if x % 6 == 0:
                sp.put(x, y - 1, "metal", 0.75); sp.put(x, y + 1, "metal", 0.4)
        # hai cánh cổng: rộng dần hẹp lại khi mở (quay vào trong, nhìn nghiêng)
        leaf_w = round(34 * (1 - open_t) + 5 * open_t)
        for side in (0, 1):
            x0 = 15 if side == 0 else 81 - leaf_w
            top, bot = 22 + round(4 * open_t), 92
            plank = max(3, leaf_w // 5)
            for x in range(x0, x0 + leaf_w):
                for y in range(top, bot):
                    edge = (x - x0) % plank == 0
                    s = 0.5 - 0.14 * (y - top) / (bot - top) - (0.16 if edge else 0) + (0.06 if side == 0 else -0.04)
                    s -= 0.18 * open_t
                    sp.put(x, y, "paint", s + grain_v(7 + side)(x, y))
            if leaf_w > 10:   # ván ngang + thanh chéo chữ Z
                for yy in (top + 4, bot - 6):
                    for x in range(x0, x0 + leaf_w):
                        sp.put(x, yy, "paint", 0.66 - 0.1 * open_t); sp.put(x, yy + 1, "paint", 0.62 - 0.1 * open_t)
                        sp.put(x, yy + 2, "paint", 0.25)
                ax, bx = (x0 + 1, x0 + leaf_w - 2) if side == 0 else (x0 + leaf_w - 2, x0 + 1)
                sp.line(ax, bot - 8, bx, top + 6, "paint", 0.68 - 0.1 * open_t, 2)
            # bản lề sắt gỉ ở phía cột
            hx = x0 if side == 0 else x0 + leaf_w - 3
            for yy in (top + 4, bot - 7):
                for dx in range(3):
                    sp.put(hx + dx, yy, "rust", 0.55); sp.put(hx + dx, yy + 1, "rust", 0.35)
        if f == 0:   # huy hiệu kiểm lâm giữa cánh trái
            sp.ellipse(31, 48, 6, 6, "gold", lit=0.55)
            sp.poly([(31, 43), (35, 51), (27, 51)], "paint", lambda x, y: 0.35)
            sp.put(47, 52, "rust", 0.6); sp.put(48, 52, "rust", 0.6)   # then cài
        if f == 3:   # lối đi lộ ra: đất mòn giữa hai cột
            sp.fill(lambda x, y: 24 <= x <= 71 and 86 <= y <= 94, lambda x, y: 0.35 + 0.1 * hash01(x, y), "wood")
        for cx in (8, 87):
            sp.tuft(cx + (3 if cx < 40 else -3), 95, 10, cx, spread=5, blades=7)
        save(sp, f"ranger_gate_{f:02d}")


# ---------------------------------------------------------------- cổng cầu treo (96×96, chân y=95)
def rope_bridge_gate():
    for f in range(4):
        sp = Sprite(96, 96, seed=23)
        open_t = f / 3
        # ván cầu phía sau cổng (lộ ra khi mở)
        for y in range(24, 93):
            for x in range(24, 72):
                s = 0.4 + 0.18 * ((y // 4) % 2) - 0.2 * (y - 24) / 70 - (0.2 if y % 4 == 0 else 0)
                sp.put(x, y, "wood", s + grain_h(3)(x, y))
        for x in (22, 73):   # dây tay vịn hai bên cầu
            sp.line(x, 22, x, 92, "rope", 0.6, 1)
        # hai cọc tròn buộc dây
        for cx in (14, 81):
            sp.cyl_v(cx, 8, 95, 7, "wood", lit=0.58, cap="wood", grain=grain_v(cx, 0.12))
            for yy in (18, 26, 70):
                for k in range(3):
                    for x in range(cx - 7, cx + 8):
                        sp.put(x, yy + k * 2, "rope", 0.75 - 0.25 * k - 0.02 * abs(x - cx))
        # cổng hàng rào cọc nhọn: trượt/xoay sang trái khi mở → hẹp dần
        n = round(6 * (1 - open_t))
        for i in range(n):
            cx = 26 + i * 8 - round(6 * open_t)
            sp.cyl_v(cx, 26, 90, 3.6, "wood", lit=0.55, grain=grain_v(i + 40, 0.12))
            sp.poly([(cx - 4, 27), (cx + 4, 27), (cx, 19)], "wood", lambda x, y, cx=cx: 0.6 - 0.12 * (x - cx) / 4)
        if n:
            for yy in (38, 76):   # xà ngang buộc dây
                sp.cyl_h(23 - round(6 * open_t), 26 + n * 8 - round(6 * open_t), yy, 2.2, "wood", lit=0.55)
        for cx in (14, 81):
            sp.tuft(cx, 95, 10, cx + 3, spread=6, blades=8)
            sp.moss(cx - 2, 10, 5, 2.5, cx + 1)
        save(sp, f"rope_bridge_gate_{f:02d}")


# ---------------------------------------------------------------- cầu dao hàng rào (64×64, chân y=63)
def fence_breaker():
    lamps = ["lamp_green", "lamp_amber", "lamp_amber", "lamp_red"]
    for f in range(4):
        sp = Sprite(64, 64, seed=31)
        sp.cyl_v(32, 6, 64, 3.5, "wood", lit=0.55, grain=grain_v(5, 0.12))
        sp.box3q(19, 12, 26, 26, 4, "paint", lit=0.56)
        sp.chamfer(19, 12, 44, 41, 2)
        sp.moss(23, 13, 4, 1.6, 3)
        for y in range(19, 39):   # cửa hộp lõm + vít góc
            sp.put(21, y, "paint", 0.28); sp.put(42, y, "paint", 0.32)
        for (x, y) in ((22, 18), (41, 18), (22, 39), (41, 39)):
            sp.put(x, y, "metal", 0.8)
        # biển sét
        sp.poly([(30, 21), (35, 21), (32, 26), (36, 26), (29, 33), (31, 27), (28, 27)], "lamp_amber", lambda x, y: 0.75 - 0.03 * (y - 21))
        # khe cần gạt + cần gạt (00 trên cùng → 03 dưới cùng)
        sp.fill(lambda x, y: 37 <= x <= 39 and 21 <= y <= 36, lambda x, y: 0.05, "dark")
        ly = 22 + f * 4
        sp.box3q(35, ly, 7, 3, 1, "metal", lit=0.68)
        sp.put(41, ly + 1, "lamp_red", 0.7)
        # đèn báo
        sp.ellipse(25, 35, 2.6, 2.6, lamps[f], lit=0.75, dome=0.5)
        sp.put(24, 34, lamps[f], 1.0)
        sp.tuft(32, 63, 9, 9, spread=6, blades=8)
        save(sp, f"fence_breaker_{f:02d}")


# ---------------------------------------------------------------- van cống đập (64×64, chân y=62)
def dam_valve():
    for f in range(4):
        sp = Sprite(64, 64, seed=41)
        # bệ bê tông 3/4 với rêu trên mép
        sp.box3q(14, 36, 37, 20, 6, "concrete", lit=0.58, grain=lambda x, y: 0.08 * (hash01(x // 2, y // 2, 4) - 0.5))
        sp.chamfer(14, 36, 50, 61, 2)
        sp.moss(19, 38, 6, 2.6, 7)
        sp.moss(46, 40, 4, 2, 8)
        for (x, y) in ((16, 60), (17, 59), (49, 58), (50, 59)):
            sp.put(x, y, "moss", 0.45)
        # vệt gỉ chảy xuống
        for y in range(43, 56):
            sp.put(26, y, "rust", 0.35 + 0.1 * hash01(y))
        # trục + bánh xe gỉ (xoay 22.5° mỗi frame)
        sp.cyl_v(32, 22, 40, 2.2, "metal", lit=0.6)
        cx, cy, r = 32, 20, 12
        for y in range(cy - r - 1, cy + r + 2):
            for x in range(cx - r - 1, cx + r + 2):
                d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
                if r - 3.2 <= d <= r:
                    a = math.atan2(y + 0.5 - cy, x + 0.5 - cx)
                    sp.put(x, y, "rust", 0.62 - 0.3 * math.sin(a + 0.8) + (0.15 if d > r - 1.2 else -0.05 if d < r - 2.4 else 0))
        rot = f * math.pi / 8
        for k in range(4):
            a = rot + k * math.pi / 2
            sp.line(cx, cy, cx + math.cos(a) * (r - 2), cy + math.sin(a) * (r - 2), "rust", 0.62 - 0.2 * math.sin(a), 2)
        sp.ellipse(cx, cy, 3.2, 3.2, "metal", lit=0.72)
        # đồng hồ mực nước trên mặt trước: tụt dần
        sp.fill(lambda x, y: 41 <= x <= 46 and 44 <= y <= 56, lambda x, y: 0.08, "dark")
        level = 45 + f * 3
        sp.fill(lambda x, y: 42 <= x <= 45 and level <= y <= 55, lambda x, y: 0.55 + 0.25 * (45 - x) / 3, "gauge")
        sp.tuft(15, 62, 9, 4, spread=3, blades=7)
        sp.tuft(50, 62, 8, 5, spread=3, blades=6)
        save(sp, f"dam_valve_{f:02d}")


# ---------------------------------------------------------------- thân đập Level05 (576×96, chân y=93)
def dam_wall():
    """Thân đập bê tông chắn ngang phòng R2 (ô x 2–19): hồ chứa nằm sau (tile nước sâu), cửa xả ở ô 16–17 trên
    hành lang C4 xả nước sủi bọt xuống kênh nước nông. Sprite đặt tại (11, 34), pivot chân như bản cũ."""
    W, H = 576, 96
    sp = Sprite(W, H, seed=61)
    SX0, SX1 = 448, 511                               # cửa xả: ô thế giới 16–17
    LIP, TOP, FACE, BASE = 20, 23, 34, 86             # mép sau, mặt đỉnh, mặt đập, chân đập
    pil = [x for x in range(0, W, 96)] + [W - 10]
    in_sluice = lambda x: SX0 - 4 <= x <= SX1 + 4
    for x in range(W):
        for y in range(LIP, BASE + 1):
            if y < TOP:                                   # mép sau ướt, sát mặt nước hồ
                sp.put(x, y, "stone", 0.32 + 0.1 * (y - LIP) + 0.05 * hash01(x // 3, 1))
            elif y < FACE:                                # mặt đỉnh: sáng, khe co giãn mỗi 48 px
                s = 0.64 - 0.14 * (y - TOP) / (FACE - TOP) - 0.08 * x / W + (0.06 if y == TOP else 0)
                s -= 0.22 if x % 48 == 0 else 0
                sp.put(x, y, "concrete", s + 0.06 * (hash01(x // 2, y // 2, 2) - 0.5))
            else:                                         # mặt đập: khối bê tông xếp lớp, tối và ướt dần xuống chân
                v = (y - FACE) / (BASE - FACE)
                row = (y - FACE) // 10
                seam = (y - FACE) % 10 == 0 or (x + (16 if row % 2 else 0)) % 32 == 0
                s = 0.42 - 0.24 * v - 0.06 * x / W - (0.16 if seam else 0) + (0.08 if y == FACE else 0)
                s += 0.07 * (hash01(x // 3, y // 3, 5) - 0.5)
                mat = "concrete"
                if v > 0.72 and hash01(x // 4, y // 3, 9) < (v - 0.6) * 1.6:
                    mat, s = "moss", 0.3 + 0.35 * hash01(x, y)
                sp.put(x, y, mat, s)
    for px_ in pil:                                       # trụ đỡ nhô ra: cạnh trái sáng, cạnh phải tối
        if in_sluice(px_) or in_sluice(px_ + 10):
            continue
        for x in range(px_, px_ + 10):
            for y in range(TOP - 2, BASE + 1):
                u = (x - px_) / 9
                s = 0.56 - 0.3 * u - 0.24 * max(0, y - FACE) / (BASE - FACE) + (0.1 if y < FACE else 0)
                sp.put(x, y, "concrete", s + 0.05 * (hash01(x, y // 2, 3) - 0.5))
    for wx in range(40, W - 20, 64):                      # lỗ thoát nước + vệt ướt chảy xuống
        if in_sluice(wx) or in_sluice(wx + 4) or any(p <= wx + 4 and wx <= p + 10 for p in pil):
            continue
        sp.fill(lambda x, y: wx <= x <= wx + 3 and 52 <= y <= 54, lambda x, y: 0.05, "dark")
        for y in range(55, BASE - 2):
            for x in (wx + 1, wx + 2):
                if hash01(x, y // 4, wx) < 0.85:
                    sp.put(x, y, "stone", 0.18 + 0.08 * hash01(y))
    # lan can sắt trên mép trước mặt đỉnh
    for x in range(W):
        if not in_sluice(x):
            sp.put(x, TOP + 2, "metal", 0.62 - 0.1 * x / W)
            if x % 24 == 4:
                for y in range(TOP + 2, FACE):
                    sp.put(x, y, "metal", 0.55); sp.put(x + 1, y, "metal", 0.3)
    # cửa xả: hốc tối, cửa phai sắt nâng lửng, nước tràn sủi bọt
    sp.fill(lambda x, y: SX0 <= x <= SX1 and LIP <= y <= BASE, lambda x, y: 0.04 + 0.04 * (x - SX0) / 64, "dark")
    for side in (SX0 - 4, SX1 + 1):                       # khung bê tông hai bên cửa
        sp.fill(lambda x, y, side=side: side <= x <= side + 3 and LIP - 2 <= y <= BASE,
                lambda x, y, side=side: 0.62 - 0.1 * (x - side) - 0.2 * max(0, y - FACE) / 52, "concrete")
    GATE = 62
    for y in range(TOP, GATE):                            # cửa phai: gân dọc
        for x in range(SX0 + 1, SX1):
            rib = (x - SX0) % 8 in (0, 1)
            s = 0.5 - 0.2 * (y - TOP) / (GATE - TOP) + (0.18 if rib else 0) - 0.08 * (x - SX0) / 64
            sp.put(x, y, "metal", s)
    for x in range(SX0 + 1, SX1):                         # mép dưới cửa phai gỉ
        sp.put(x, GATE, "rust", 0.5); sp.put(x, GATE + 1, "rust", 0.3)
    for y in range(GATE + 2, H):                          # dòng nước xả: sọc bọt dọc, sáng dần khi rơi
        for x in range(SX0 + 1, SX1):
            t = (y - GATE) / (H - GATE)
            streak = hash01(x // 2, 7) * 0.5 + 0.5 * math.sin(x * 0.9 + y * 0.35)
            s = 0.38 + 0.3 * t + 0.28 * streak
            if y >= BASE - 2:
                s += 0.12 * hash01(x, y)
            sp.put(x, y, "spill", s)
    for y in range(BASE - 1, H):                          # vũng bọt dưới chân cửa xả, loang ra hai bên
        for x in range(SX0 - 12, SX1 + 13):
            u, v = (x + 0.5 - 480) / 42, (y + 0.5 - (H - 1)) / 8
            if u * u + v * v <= 1:
                sp.put(x, y, "spill", 0.55 + 0.4 * hash01(x // 2, y) - 0.2 * abs(u))
    sp.no_outline.add("spill")
    # khung nâng cửa: hai cột sắt, xà ngang, bánh răng, thanh răng xuống cửa phai
    for cx in (SX0 + 2, SX1 - 2):
        sp.cyl_v(cx, 2, LIP, 2.2, "metal", lit=0.6)
    sp.cyl_h(SX0, SX1 + 1, 4, 2.4, "metal", lit=0.62)
    sp.ellipse(480, 12, 7, 7, "rust", lit=0.62)
    sp.ellipse(480, 12, 2.5, 2.5, "metal", lit=0.8)
    for k in range(8):
        a = k * math.pi / 4
        sp.put(round(480 + math.cos(a) * 7.5), round(12 + math.sin(a) * 7.5), "rust", 0.45)
    for y in range(18, TOP):
        sp.put(480, y, "metal", 0.7); sp.put(481, y, "metal", 0.4)
    # cỏ dương xỉ ở chân đập (tránh cửa xả)
    for i, x in enumerate(range(20, W - 16, 58)):
        if not SX0 - 24 <= x <= SX1 + 24:
            sp.moss(x + int(hash01(i) * 14), BASE - 1, 9, 3, 300 + i)
            sp.tuft(x + int(hash01(i, 2) * 20), H - 2, 12, 200 + i, spread=4, blades=7)
    sp.render().save(OUT / "dam_wall.png")


# ---------------------------------------------------------------- rương rừng (64×64, chân y=63)
def forest_chest():
    """Rương gỗ góc 3/4: thân (mặt trước) + nắp (mặt trên khi đóng). Mở: nắp dựng dần ra sau, lộ lòng rương."""
    for f in range(4):
        sp = Sprite(64, 64, seed=51)
        g = grain_h(8, 0.12)
        X0, X1, FT, FB = 11, 53, 41, 62          # mặt trước thân
        for y in range(FT, FB + 1):
            for x in range(X0, X1 + 1):
                plank = (y - FT) % 7 == 0
                s = 0.5 - 0.2 * (y - FT) / (FB - FT) - (0.18 if plank else 0) + (0.07 if x == X0 else 0)
                sp.put(x, y, "wood", s + g(x, y))
        for x0 in (X0, X1 - 3):                  # nẹp góc sắt
            sp.fill(lambda x, y, x0=x0: x0 <= x <= x0 + 3 and FT <= y <= FB, lambda x, y, x0=x0: 0.58 - 0.1 * (x - x0) - 0.15 * (y - FT) / 21, "metal")
        for x0 in (20, 42):                      # dây thừng quấn dọc
            sp.fill(lambda x, y, x0=x0: x0 <= x <= x0 + 2 and FT <= y <= FB, lambda x, y, x0=x0: 0.72 - 0.14 * (x - x0) - 0.18 * ((y // 2) % 2), "rope")
        for (x, y) in ((12, 59), (13, 61), (52, 61), (15, 62), (50, 62), (14, 60)):
            sp.put(x, y, "moss", 0.55)
        if f == 0:                               # nắp đóng: mặt trên vòm, sáng
            for y in range(24, FT):
                for x in range(X0, X1 + 1):
                    v = (y - 24) / (FT - 24)
                    s = 0.78 - 0.22 * v - 0.12 * (x - X0) / (X1 - X0) + g(x, y)
                    sp.put(x, y, "wood", s if y < FT - 2 else 0.3)
            for x in range(X0, X1 + 1):
                sp.put(x, 31, "metal", 0.7); sp.put(x, 32, "metal", 0.42)
            sp.box3q(29, 37, 7, 6, 1, "rust", lit=0.62)
            sp.put(32, 40, "dark", 0.0)
        else:
            lid = [10, 5, 3][f - 1]              # nắp càng dựng thẳng càng thấy ít mặt trên, nhiều mặt dưới
            top = FT - 4 - [7, 18, 18][f - 1]
            for y in range(top, FT - 4):         # mặt dưới nắp (gỗ tối) dựng phía sau
                for x in range(X0 + 1, X1):
                    s = 0.4 + 0.12 * (1 - (y - top) / max(1, FT - 4 - top)) - 0.1 * (x - X0) / 42 + g(x, y)
                    sp.put(x, y, "wood", s)
            for x in range(X0 + 1, X1):
                for k in range(lid // 3):
                    sp.put(x, top + k, "wood", 0.72 - 0.1 * k)
                sp.put(x, top + 2, "metal", 0.6)
            sp.fill(lambda x, y: X0 + 1 <= x <= X1 - 1 and FT - 4 <= y <= FT, lambda x, y: 0.12 + 0.1 * (y - FT + 4) / 4, "dark")
            for x in range(X0, X1 + 1):          # mép trên thân (gỗ sáng)
                sp.put(x, FT, "wood", 0.7)
            if f == 3:                           # đồ quý trong rương lấp lánh
                sp.ellipse(31, FT - 2, 6, 1.8, "gold", lit=0.78, dome=0.5)
                sp.put(28, FT - 3, "gold", 1.0); sp.put(34, FT - 2, "gold", 1.0)
        sp.chamfer(X0, FT, X1, FB, 1)
        sp.moss(15, FB - 2, 4, 2, 5)
        sp.tuft(12, 63, 9, 2, spread=3, blades=6)
        sp.tuft(53, 63, 8, 3, spread=3, blades=6)
        save(sp, f"forest_chest_{f:02d}")


# ---------------------------------------------------------------- đồ nhỏ
def lily_pads():
    sp = Sprite(64, 64, seed=61)
    for (cx, cy, r, notch) in ((23, 41, 12, 0.6), (41, 28, 9, 2.4), (44, 44, 8, 4.0), (18, 23, 6, 1.2)):
        def inside(x, y, cx=cx, cy=cy, r=r, notch=notch):
            u, v = x + 0.5 - cx, (y + 0.5 - cy) * 1.35
            a = math.atan2(v, u)
            return math.hypot(u, v) <= r and abs((a - notch + math.pi) % (2 * math.pi) - math.pi) > 0.28
        sp.fill(inside, lambda x, y, cx=cx, cy=cy, r=r: 0.62 - 0.35 * (x - cx) / r * 0.5 - 0.35 * (y - cy) / r
                + 0.12 * math.sin(math.atan2(y - cy, x - cx) * 7), "lily")
    # hoa súng
    for k in range(6):
        a = k * math.pi / 3
        sp.ellipse(41 + math.cos(a) * 2.8, 26 + math.sin(a) * 1.8, 2.2, 1.7, "petal", lit=0.72)
    sp.ellipse(41, 26, 1.4, 1.1, "gold", lit=0.8)
    save(sp, "lily_pads")


def flag_pole():
    sp = Sprite(32, 96, seed=71)
    sp.box3q(9, 88, 14, 5, 3, "stone", lit=0.55)
    sp.cyl_v(15, 8, 89, 1.6, "metal", lit=0.6)
    sp.ellipse(15, 7, 2, 2, "gold", lit=0.6)
    for x in range(17, 32):   # cờ vải bay, hơi gợn
        for y in range(9, 26):
            wave = math.sin((x - 17) / 4) * 1.5
            if 9 + wave * 0.4 <= y <= 24 + wave:
                s = 0.62 - 0.22 * (x - 17) / 14 + 0.16 * math.cos((x - 17) / 4) - 0.06 * (y - 9) / 15
                sp.put(x, y, "paint", s)
    sp.poly([(23, 12), (28, 17), (23, 22), (18, 17)], "gold", lambda x, y: 0.6 - 0.02 * (y - 12))
    sp.tuft(15, 95, 9, 7, spread=5, blades=7)
    save(sp, "flag_pole")


def lantern_post():
    sp = Sprite(32, 64, seed=81)
    sp.cyl_v(15, 14, 62, 2.6, "wood", lit=0.55, cap="wood", grain=grain_v(2, 0.12))
    sp.cyl_h(15, 26, 15, 1.6, "wood", lit=0.6)
    sp.line(17, 22, 23, 16, "wood", 0.4, 1)
    sp.line(24, 16, 24, 19, "metal", 0.5)
    sp.box3q(21, 19, 7, 9, 2, "metal", lit=0.5)
    sp.fill(lambda x, y: 22 <= x <= 26 and 22 <= y <= 28, lambda x, y: 0.95 - 0.08 * abs(x - 24) - 0.04 * (y - 22), "glow")
    sp.put(24, 25, "glow", 1.0)
    sp.tuft(15, 62, 9, 3, spread=4, blades=7)
    sp.moss(14, 15, 3, 1.5, 4)
    save(sp, "lantern_post")


def wire_fence_tile():
    """Ô lặp ngang: cọc gỗ giữa + 3 sợi thép gai chạy hết bề rộng (khớp mép trái/phải)."""
    sp = Sprite(32, 32, seed=91)
    for wy in (8, 17, 26):
        for x in range(32):
            sag = round(1.2 * math.sin(x / 32 * math.pi)) if not 13 <= x <= 18 else 0
            sp.put(x, wy + sag, "metal", 0.55 + (0.25 if x % 8 == 3 else 0))
            if x % 8 == 3:
                sp.put(x, wy + sag - 1, "metal", 0.7); sp.put(x, wy + sag + 1, "metal", 0.3)
                sp.put(x - 1, wy + sag - 1, "metal", 0.45); sp.put(x + 1, wy + sag + 1, "metal", 0.3)
    sp.cyl_v(15.5, 4, 31, 3, "wood", lit=0.55, cap="wood", grain=grain_v(9, 0.12))
    sp.render(wrap_x=True).save(OUT / "wire_fence_tile.png")


def campfire():
    sp = Sprite(64, 64, seed=101)
    # vòng đá
    for k in range(9):
        a = k / 9 * 2 * math.pi
        cx, cy = 32 + math.cos(a) * 17, 49 + math.sin(a) * 8
        sp.ellipse(cx, cy, 4.2, 3.2, "stone", lit=0.58 - 0.12 * math.sin(a))
    sp.fill(lambda x, y: ((x - 32) / 13) ** 2 + ((y - 49) / 5.5) ** 2 <= 1, lambda x, y: 0.15 + 0.4 * hash01(x, y) * (y > 46), "ember")
    # củi gác chéo
    sp.line(20, 53, 43, 42, "bark", 0.5, 3)
    sp.line(44, 53, 22, 42, "bark", 0.42, 3)
    sp.line(24, 55, 40, 55, "bark", 0.38, 2)
    # lửa nhiều lớp
    for (cx, base, h, w, s0) in ((32, 50, 30, 10, 0.35), (31, 49, 24, 7, 0.55), (32, 48, 15, 4, 0.8)):
        def inside(x, y, cx=cx, base=base, h=h, w=w):
            t = (base - y) / h
            if not 0 <= t <= 1:
                return False
            half = w * (1 - t) ** 0.8 * (0.9 + 0.25 * math.sin(t * 9 + cx))
            return abs(x + 0.5 - cx - 1.5 * math.sin(t * 4)) <= half
        sp.fill(inside, lambda x, y, base=base, h=h, s0=s0: s0 + 0.35 * (base - y) / h * (1 if s0 > 0.5 else 0.6), "fire")
    for (x, y) in ((27, 16), (37, 12), (33, 8)):
        sp.put(x, y, "fire", 0.85)
    sp.no_outline.add("fire")   # lửa phát sáng: không viền
    save(sp, "campfire")


ALL = dict(dam_wall=dam_wall, ranger_gate=ranger_gate, rope_bridge_gate=rope_bridge_gate, fence_breaker=fence_breaker,
           dam_valve=dam_valve, forest_chest=forest_chest, lily_pads=lily_pads, flag_pole=flag_pole,
           lantern_post=lantern_post, wire_fence_tile=wire_fence_tile, campfire=campfire)

if __name__ == "__main__":
    for name in sys.argv[1:] or ALL:
        ALL[name]()
        print("vẽ", name)
