"""Màn 9 – nội thất đồn cảnh sát (Docs/_specs/level09-houses.md, mục "Nội thất đồn").

Vẽ theo đúng art style Eastward của các nhà Màn 9 (Docs/Phân tích art style dựng city – Eastward.md, draw_slum_houses):
- bề mặt lấy pixel tile AI (gỗ, bê tông, tường kho) nhuộm màu theo độ sáng, KHÔNG tô phẳng / nhiễu tay;
- bảng màu desaturated ngả ấm (gỗ nâu, kem, xanh rêu, navy xỉn), ánh sáng có hue shift (`lit`: tối ngả tím-xanh,
  sáng ngả vàng); mặt trên sáng hơn mặt trước, tối dần sát chân (AO), rìa trên-trái bắt sáng;
- viền 2 lớp như prop AI (đen ngoài + màu tối cùng tông bên trong), khoá ~40 màu/sprite (House.save);
- "lived-in": cốc cà phê, giấy dán, sổ mở, bìa thò ra, báo bỏ quên, vết mòn — mỗi món kể ai dùng nó.

Đồ đứng sàn: pivot đáy-giữa (chân 4 px trên đáy). Đồ treo tường: canvas 64×96 chân ở hàng 92 như cầu dao trạm điện.
Thêm tile sàn gạch văn phòng (tương phản thấp nhất cảnh) và mặt tường sơn hai màu.

python3 Tools/kitbash_station_interior.py            # ghi PNG + props.json + ảnh duyệt
python3 Tools/kitbash_station_interior.py --preview  # chỉ ảnh duyệt Docs/_specs/art-style/station_interior_preview.png
"""
import json
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import draw_slum_houses as S  # noqa: E402
from draw_slum_houses import CONC, OUT, STAIN, WOOD, House, glow, lit, mul  # noqa: E402

PROPS, TILES = S.PROPS, S.TILES
PREVIEW = Path("Docs/_specs/art-style/station_interior_preview.png")

# Bảng màu (desaturated, ngả ấm; navy cảnh sát xỉn để hoà với nhà phố)
NAVY = (62, 68, 88)
STEEL = (106, 110, 104)
TEAL = (72, 94, 90)
CREAM = (178, 166, 138)
PAPER = (208, 198, 170)
KRAFT = (150, 116, 78)
BRASS = (196, 160, 86)
RED = (150, 62, 50)
WOODC = (124, 88, 62)
PLASTIC = (176, 170, 150)


def tex(t, color, contrast=0.6):
    return lambda x, y: t.tinted(x, y, color, contrast)


def flat(color):
    return lambda x, y: color


# ------------------------------------------------------------------ hình khối (silhouette → value → chi tiết)
# Theo Docs/Phân tích art style dựng city – Eastward.md: khối lớn trước, hơi méo/không thẳng tắp (bo góc, móp 1 px),
# chi tiết theo cụm (ô lõm có viền bóng, tay nắm nhô có bóng đổ), AO ở chân + dưới phần nhô.

def rbox(x0, y0, x1, y1, r=2, top=True, bottom=True):
    """Ô chữ nhật bo góc r px (góc trên / dưới tuỳ chọn)."""
    cells = {(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}
    for cx, cy, sx, sy, on in ((x0, y0, 1, 1, top), (x1, y0, -1, 1, top), (x0, y1, 1, -1, bottom), (x1, y1, -1, -1, bottom)):
        if on:
            for dx in range(r):
                for dy in range(r - dx):
                    cells.discard((cx + sx * dx, cy + sy * dy))
    return cells


def dents(cells, y, xs):
    """Móp/mẻ 1 px ở mép (phá sự hoàn hảo)."""
    for x in xs:
        cells.discard((x, y))
    return cells


def slab(h, x0, x1, yt, depth, thick, color, r=2, k=1.16, nicks=()):
    """Tấm phẳng dày (mặt bàn, mặt quầy, nóc tủ): mặt trên bo 2 góc sau, sáng dần về mép trước; cạnh dày phía trước
    tối hơn 1 bậc, bo góc dưới; mép trên-trước bắt sáng."""
    top = dents(rbox(x0, yt, x1, yt + depth - 1, r, True, False), yt, nicks)
    h.part(top, color, lambda x, y: k + 0.08 * (y - yt) / max(1, depth))
    edge = rbox(x0, yt + depth, x1, yt + depth + thick - 1, 1, False, True)
    h.part(edge, color, lambda x, y: 0.78 - 0.08 * (y - yt - depth))
    for x in range(x0 + 2, x1 - 1):
        h.put(x, yt + depth - 1, lit(color(x, yt + depth - 1), k * 1.28))
    return yt + depth + thick


def body(h, x0, x1, y0, y1, color, side=0, k=(0.9, 0.6), r=1):
    """Thân đứng: mặt trước tối dần về chân (AO); hông phải `side` px khuất sáng."""
    sx = x1 - side
    grad = lambda x, y: k[0] + (k[1] - k[0]) * (y - y0) / max(1, y1 - y0)
    h.part(rbox(x0, y0, sx, y1, r, False, True), color, grad)
    if side:
        h.part(rbox(sx + 1, y0, x1, y1, r, False, True), color, lambda x, y: grad(x, y) * 0.52)


def plinth(h, x0, x1, y0, y1, color):
    """Chân đế thụt vào 2 px, tối (toe-kick)."""
    h.part(h.rect(x0 + 2, y0, x1 - 2, y1), color, lambda x, y: 0.42)


def inset(h, x0, y0, x1, y1, color, k=0.96):
    """Ô lõm (cửa tủ, ngăn kéo, ô vách): mặt ô hơi tối; viền trong trên/trái là bóng, dưới/phải bắt sáng."""
    h.part(h.rect(x0, y0, x1, y1), color, lambda x, y: k, outline=False, rim=False)
    for x in range(x0, x1 + 1):
        h.put(x, y0, lit(color(x, y0), 0.55)); h.put(x, y1, lit(color(x, y1), 1.3))
    for y in range(y0, y1 + 1):
        h.put(x0, y, lit(color(x0, y), 0.6)); h.put(x1, y, lit(color(x1, y), 1.22))


def handle(h, x0, x1, y, color=(150, 150, 140)):
    """Tay nắm nhô: hàng sáng + bóng đổ ngay dưới."""
    for x in range(x0, x1 + 1):
        h.put(x, y, lit(color, 1.25)); h.put(x, y + 1, lit(color, 0.55))
    h.put(x0 - 1, y, lit(color, 0.7)); h.put(x1 + 1, y, lit(color, 0.7))


def ellipse(cx, cy, rx, ry):
    return {(x, y) for y in range(int(cy - ry), int(cy + ry) + 1) for x in range(int(cx - rx), int(cx + rx) + 1)
            if ((x - cx) / max(rx, 0.5)) ** 2 + ((y - cy) / max(ry, 0.5)) ** 2 <= 1.0}


def paper(h, x0, y0, x1, y1, color=PAPER, lines=True):
    h.part(h.rect(x0, y0, x1, y1), flat(color), rim=False)
    if lines:
        for y in range(y0 + 2, y1 - 1, 2):
            for x in range(x0 + 2, x1 - 1):
                if (x * 7 + y) % 5:
                    h.put(x, y, lit(color, 0.72))


def mug(h, x, y):
    h.part(ellipse(x + 2, y + 1, 2.5, 1.2) | h.rect(x, y + 1, x + 4, y + 5), flat((170, 160, 140)),
           lambda xx, yy: 1.2 if xx < x + 2 else 0.85)
    h.put(x + 5, y + 2, (120, 112, 98)); h.put(x + 5, y + 3, (120, 112, 98))
    h.put(x + 2, y + 1, (70, 46, 34)); h.put(x + 1, y + 1, (70, 46, 34))      # cà phê


def drop(h, cells, k=0.62):
    """Bóng đổ của đồ bày lên mặt dưới (lệch phải-dưới 1 px)."""
    for x, y in list(cells):
        if (x + 1, y + 1) not in cells:
            p = h.get(x + 1, y + 1)
            if p[3]:
                h.put(x + 1, y + 1, lit(p, k))


def prop_canvas(w, h):
    return House(w, h), h - S.FOOT


# ------------------------------------------------------------------ đồ đứng sàn

def station_counter():
    """Quầy tiếp dân 128×96: tấm mặt quầy gỗ dày nhô hai đầu + phía trước (bóng đổ xuống vách), vách navy 3 ô lõm
    khung nổi, huy hiệu sao đồng, chân đế thụt; đầu quầy bên phải là cánh lật (khe). Trên quầy: chuông, sổ tiếp dân
    mở, khay giấy đầy, cốc cà phê, đèn bàn — mỗi thứ có bóng nhỏ."""
    h, base = prop_canvas(128, 96)
    wood, navy = tex(WOOD, WOODC), tex(STAIN, NAVY, 0.5)
    body(h, 7, 120, base - 34, base - 4, navy, side=5)
    plinth(h, 7, 120, base - 3, base, navy)
    h.darken(h.rect(8, base - 34, 119, base - 31), 0.62)           # bóng mặt quầy
    for x0, x1 in ((12, 40), (45, 73), (78, 106)):
        inset(h, x0, base - 28, x1, base - 7, navy)
    cx, cy = 59, base - 18
    star = h.poly([(cx, cy - 6), (cx + 2, cy - 2), (cx + 6, cy - 2), (cx + 3, cy + 1), (cx + 4, cy + 5), (cx, cy + 3),
                   (cx - 4, cy + 5), (cx - 3, cy + 1), (cx - 6, cy - 2), (cx - 2, cy - 2)])
    h.part(star, flat(BRASS), lambda x, y: 1.25 if x < cx else 0.88)
    for y in range(base - 33, base - 4):                            # khe cánh lật
        h.put(110, y, lit(NAVY, 0.45))
    handle(h, 112, 114, base - 20)
    slab(h, 3, 124, base - 52, 15, 4, wood, nicks=(30, 31, 88))
    t = base - 44                                                   # đồ bày nằm trên mặt quầy (giữa chiều sâu)
    bell = h.part(ellipse(22, t + 4, 5, 1.6), flat(mul(BRASS, 0.7)))
    bell |= h.part({(x, y) for (x, y) in ellipse(22, t + 3, 4, 4) if y <= t + 3}, flat(BRASS), lambda x, y: 1.35 if x < 21 else 0.85)
    h.put(22, t - 2, lit(BRASS, 1.2)); h.put(22, t - 1, lit(BRASS, 0.8))
    drop(h, bell)
    book = h.part(h.rect(34, t - 1, 52, t + 5), flat(PAPER), rim=False)
    for x in range(36, 51):
        if x != 43:
            h.put(x, t + 1, lit(PAPER, 0.7)); h.put(x, t + 3, lit(PAPER, 0.7))
    for y in range(t - 1, t + 6):
        h.put(43, y, lit(PAPER, 0.6))
    drop(h, book)
    tray = h.part(h.rect(84, t - 2, 101, t + 5), flat(STEEL))
    h.part(h.rect(86, t - 5, 99, t), flat(PAPER), rim=False)
    h.part(h.rect(87, t - 7, 98, t - 4), flat((196, 186, 156)), rim=False)
    drop(h, tray)
    mug(h, 62, t - 1)
    lamp = h.part(ellipse(112, t + 5, 5, 1.8), flat(TEAL))
    for i in range(12):                                             # cần đèn gập
        h.put(112 + (i // 3 if i < 6 else 2 - (i - 6) // 3), t + 3 - i, lit(STEEL, 1.1))
    h.part(h.poly([(103, t - 8), (107, t - 15), (116, t - 15), (119, t - 8)]), flat(TEAL), lambda x, y: 1.25 if y < t - 12 else 0.85)
    for x in range(105, 118):
        h.put(x, t - 8, lit((255, 220, 160), 1.0))
    drop(h, lamp)
    glow(h, 111, t - 3, 13, (255, 200, 130), 0.4)
    return h


def station_bench():
    """Ghế chờ 96×64: 2 thanh tựa + 3 thanh mặt ghế gỗ có khe hở, bo đầu thanh, khung thép rêu uốn (tay vịn cong)
    với chân đế bằng; một thanh tựa sứt mẻ; tờ báo bỏ quên."""
    h, base = prop_canvas(96, 64)
    wood = tex(S.WOOD, WOODC)
    for x in (11, 81):                                              # khung: chân + trụ tựa + tay vịn
        h.part(h.rect(x, base - 40, x + 3, base - 1), flat(TEAL), lambda xx, y: 1.2 if xx == x else 0.85)
        h.part(h.rect(x - 2, base - 1, x + 5, base), flat(TEAL), lambda xx, y: 0.8)
        h.part(rbox(x - 1, base - 26, x + 6 if x < 50 else x + 4, base - 23, 1), flat(TEAL), lambda xx, y: 1.1)
    for i, y in enumerate((base - 40, base - 33)):                  # thanh tựa
        cells = dents(rbox(7, y, 88, y + 4, 1), y, (40, 41) if i == 0 else ())
        h.part(cells, wood, lambda x, yy: 1.0 - 0.06 * i)
    seat = rbox(6, base - 22, 89, base - 13, 1, True, False)          # mặt ghế nhìn từ trên (sâu 10 px), 3 thanh có khe
    h.part(seat, wood, lambda x, yy: 1.2 - 0.05 * ((yy - base + 22) // 4))
    for y in (base - 19, base - 16):
        for x in range(8, 88):
            h.put(x, y, lit(WOODC, 0.42))
    h.part(rbox(6, base - 12, 89, base - 10, 1, False, True), wood, lambda x, y: 0.7)   # cạnh trước mặt ghế
    news = h.part(h.poly([(48, base - 20), (66, base - 21), (67, base - 16), (49, base - 15)]), flat((186, 180, 160)), rim=False)
    for x in range(51, 58):
        h.put(x, base - 19, lit((186, 180, 160), 0.5))
    drop(h, news)
    return h


def water_cooler():
    """Cây nước 64×96: thân nhựa kem ố bo tròn, chân đế tối, hốc vòi lõm; bình nước tròn lật ngược (vai bo, mực
    nước + bọt khí, ánh sáng cong), ống cốc giấy cắm bên hông, vũng nước loang."""
    h, base = prop_canvas(64, 96)
    pl = tex(CONC, PLASTIC, 0.35)
    body(h, 21, 44, base - 42, base - 3, pl, side=4, r=2)
    plinth(h, 21, 44, base - 2, base, pl)
    slab(h, 20, 45, base - 48, 5, 2, pl, r=2)
    inset(h, 25, base - 34, 37, base - 24, flat(lit(PLASTIC, 0.5)), k=1.0)
    h.put(28, base - 31, RED); h.put(28, base - 30, mul(RED, 0.7)); h.put(34, base - 31, (70, 110, 150)); h.put(34, base - 30, (50, 80, 110))
    h.part(h.rect(27, base - 26, 35, base - 25), flat(STEEL), outline=False)
    bottle = ellipse(32, base - 62, 11, 12) | h.rect(29, base - 52, 35, base - 47)
    h.part(bottle, flat((92, 132, 146)), lambda x, y: (1.32 if x < 28 else 0.86 if x > 38 else 1.0) * (1.12 if y < base - 64 else 0.95))
    for x in range(23, 42):
        if (x, base - 64) in bottle:
            h.put(x, base - 64, lit((92, 132, 146), 1.4))
    for x, y in ((26, base - 70), (27, base - 69), (27, base - 71)):
        h.put(x, y, (200, 226, 230))
    h.put(31, base - 58, (186, 214, 222)); h.put(35, base - 55, (186, 214, 222))
    h.part(rbox(46, base - 40, 50, base - 26, 1), flat(PAPER))     # ống cốc giấy
    h.part(h.rect(47, base - 43, 49, base - 41), flat((200, 196, 180)), outline=False)
    for x in range(12, 30):
        if (x * 5) % 7 < 5:
            h.put(x, base + 1 - (x % 3 == 0), lit((70, 90, 100), 1.0))
    return h


def filing_cabinet():
    """Tủ hồ sơ 64×96: thép xám bo góc, nóc có gờ; 4 ngăn kéo lõm có khung nhãn + tay nắm nhô; ngăn thứ hai kéo hé
    ra (thấy mặt trên của ngăn + mép bìa hồ sơ); chân đế; vết móp ở hông; chồng bìa lệch trên nóc."""
    h, base = prop_canvas(64, 96)
    st = tex(CONC, STEEL, 0.35)
    body(h, 15, 48, base - 64, base - 4, st, side=8, r=1)
    plinth(h, 15, 48, base - 3, base, st)
    slab(h, 14, 49, base - 72, 7, 2, st, r=2, nicks=(40,))
    rows = [(base - 61, base - 48), (base - 46, base - 33), (base - 31, base - 18), (base - 16, base - 5)]
    for i, (a, b) in enumerate(rows):
        if i == 1:                                                  # ngăn hé: dịch xuống 2 px, thấy lòng ngăn phía trên
            h.part(h.rect(18, a, 38, a + 3), flat((60, 54, 46)), outline=False)
            for x in range(19, 38, 3):
                h.part(h.rect(x, a, x + 1, a + 2), flat(KRAFT if x % 2 else PAPER), outline=False)
            a += 4
            h.part(h.rect(16, a, 40, b + 1), st, lambda x, y: 1.0)
        else:
            inset(h, 17, a, 39, b, st)
        h.part(h.rect(24, a + 3, 32, a + 6), flat(lit(STEEL, 0.6)), outline=False)
        h.part(h.rect(25, a + 4, 31, a + 5), flat(PAPER), outline=False)
        handle(h, 25, 31, b - 4)
    for y in (base - 40, base - 39, base - 38):                     # móp hông
        h.put(44, y, lit(STEEL, 0.35))
    folders = h.part(h.poly([(19, base - 75), (36, base - 77), (37, base - 72), (20, base - 70)]), flat(KRAFT))
    h.part(h.poly([(21, base - 79), (34, base - 80), (35, base - 76), (22, base - 75)]), flat((112, 120, 92)))
    drop(h, folders)
    return h


def staff_locker():
    """Tủ đồ cá nhân 64×96: 2 cánh thép rêu lõm, khe gió dập nổi, chốt + tay nắm, nhãn tên, giấy dán ố; nóc có gờ,
    chân đế, cánh phải hơi vênh (khe sáng); hộp các-tông méo trên nóc."""
    h, base = prop_canvas(64, 96)
    tl = tex(STAIN, TEAL, 0.45)
    body(h, 10, 56, base - 66, base - 4, tl, side=9, r=1)
    plinth(h, 10, 56, base - 3, base, tl)
    slab(h, 9, 57, base - 74, 6, 2, tex(CONC, TEAL, 0.35), r=2, nicks=(20, 21))
    for i, x0 in enumerate((12, 29)):
        inset(h, x0, base - 63, x0 + 14, base - 6, tl)
        for y in range(base - 58, base - 49, 2):                    # khe gió
            for x in range(x0 + 3, x0 + 12):
                h.put(x, y, lit(TEAL, 0.5)); h.put(x, y + 1, lit(TEAL, 1.25))
        h.part(h.rect(x0 + 3, base - 45, x0 + 10, base - 42), flat(PAPER), outline=False)
        h.part(h.rect(x0 + 11, base - 36, x0 + 12, base - 29), flat((150, 150, 140)), lambda x, y: 1.3 if x == x0 + 11 else 0.7, outline=False)
        if i == 1:
            for y in range(base - 62, base - 8):
                h.put(x0 + 15, y, lit(TEAL, 1.4))                   # cánh vênh: khe sáng
    paper(h, 33, base - 27, 40, base - 19, (200, 180, 120), lines=False)
    box = h.poly([(14, base - 80), (35, base - 82), (37, base - 70), (15, base - 69)])
    h.part(box, tex(S.WOOD, KRAFT, 0.3), lambda x, y: 1.18 if y < base - 76 else 0.85)
    h.part(h.rect(24, base - 81, 26, base - 70), flat(lit(KRAFT, 1.2)), outline=False)
    drop(h, box)
    return h


def pc_desk():
    """Bàn làm việc 96×96: tấm mặt gỗ dày nhô (bóng đổ xuống thân), 2 hộc ngăn kéo navy lõm có tay nắm nhô + chân đế,
    gầm bàn tối sâu; trên bàn: CRT kem bo tròn (thấy phần lưng phình phía trên), màn hình lõm bo góc chữ xanh phát
    sáng, bàn phím có hàng phím, chuột, cốc cà phê, giấy note, chồng hồ sơ."""
    h, base = prop_canvas(96, 96)
    wood, navy = tex(WOOD, WOODC), tex(STAIN, NAVY, 0.5)
    h.part(h.rect(33, base - 28, 62, base - 14), flat(lit(NAVY, 0.32)), outline=False)   # gầm bàn
    for x0, x1 in ((7, 32), (63, 88)):
        body(h, x0, x1, base - 28, base - 4, navy, side=4)
        plinth(h, x0, x1, base - 3, base, navy)
        for a, b in ((base - 25, base - 16), (base - 14, base - 6)):
            inset(h, x0 + 3, a, x1 - 7, b, navy)
            handle(h, (x0 + x1) // 2 - 4, (x0 + x1) // 2 + 1, (a + b) // 2)
    h.darken(h.rect(8, base - 28, 87, base - 26), 0.6)
    slab(h, 3, 92, base - 48, 16, 4, wood, nicks=(20, 70, 71))
    t = base - 40
    crt_back = h.part(rbox(57, t - 18, 79, t - 12, 3, True, False), tex(CONC, mul(PLASTIC, 0.9), 0.3), lambda x, y: 1.1)
    crt = h.part(rbox(54, t - 14, 82, t + 6, 2), tex(CONC, PLASTIC, 0.3), lambda x, y: 1.0 if x < 78 else 0.7)
    scr = rbox(57, t - 11, 76, t + 2, 2)
    h.part(scr, flat((38, 58, 54)), lambda x, y: 1.2 if (x - 57) + (y - t + 11) < 6 else 1.0, outline=False)
    for y, w in ((t - 8, 9), (t - 5, 13), (t - 2, 7)):
        for x in range(60, 60 + w):
            h.put(x, y, (126, 196, 150))
    glow(h, 66, t - 4, 10, (140, 230, 170), 0.25)
    drop(h, crt)
    h.part(h.rect(76, t - 15, 80, t - 11), flat((206, 186, 110)), outline=False)          # giấy note
    kb = h.part(rbox(28, t + 2, 50, t + 7, 1), tex(CONC, mul(PLASTIC, 0.85), 0.3))
    for y in (t + 3, t + 5):
        for x in range(30, 49, 2):
            h.put(x, y, lit(PLASTIC, 0.6))
    drop(h, kb)
    ms = h.part(ellipse(55, t + 6, 2, 1.5), flat(PLASTIC))
    drop(h, ms)
    mug(h, 17, t - 1)
    files = h.part(h.poly([(6, t - 1), (15, t - 2), (16, t + 4), (7, t + 5)]), flat(KRAFT))
    h.part(h.rect(8, t - 4, 14, t - 1), flat(PAPER), rim=False)
    drop(h, files)
    return h


def office_chair():
    """Ghế xoay 64×64: tựa lưng bo tròn nệm rêu sờn, mặt ngồi tròn (thấy từ trên), trụ khí, chân sao 5 cánh có bánh xe."""
    h, base = prop_canvas(64, 64)
    st = flat(STEEL)
    for dx, dy in ((-12, -1), (-6, 1), (6, 1), (12, -1), (0, -3)):  # chân sao + bánh xe
        h.part({(x, base - 4 + dy + abs(x - 32) * 0 // 9) for x in range(min(32, 32 + dx), max(32, 32 + dx) + 1)}, st, outline=False)
        h.part(ellipse(32 + dx, base - 2 + dy, 1.5, 1.2), flat(lit(STEEL, 0.4)))
    h.part(h.rect(31, base - 12, 33, base - 4), st, lambda x, y: 1.3 if x == 31 else 0.75, outline=False)
    seat = ellipse(32, base - 15, 12, 5)
    h.part(seat, tex(STAIN, TEAL, 0.45), lambda x, y: 1.2 if y < base - 15 else 0.85)
    back = rbox(22, base - 36, 42, base - 20, 4)
    h.part(back, tex(STAIN, TEAL, 0.45), lambda x, y: (1.12 if x < 32 else 0.92) - 0.15 * (y - base + 36) / 16)
    for x, y in ((27, base - 30), (28, base - 31), (29, base - 30)):
        h.put(x, y, lit(TEAL, 1.45))                                # vết sờn
    return h


def holding_cell_bars():
    """Song sắt buồng tạm giam 96×96: dầm trên dày có bu lông, ray chân, 9 song tròn có đầu bịt, 2 thanh ngang;
    cánh cửa (khung dày hơn) với bản lề + ổ khoá đồng; một song hơi cong."""
    h, base = prop_canvas(96, 96)
    st = tex(CONC, STEEL, 0.45)
    top, bot = base - 72, base
    for i, x in enumerate(range(6, 92, 10)):
        bend = 1 if i == 3 else 0
        cells = {(xx + (bend if top + 30 < y < top + 50 else 0), y) for y in range(top + 6, bot - 5) for xx in range(x, x + 4)}
        h.part(cells, flat(STEEL), lambda xx, y, x=x: (1.35, 1.08, 0.85, 0.58)[min(3, max(0, xx - x - (bend if top + 30 < y < top + 50 else 0)))])
    for y in (top + 26, top + 48):
        h.part(rbox(3, y, 93, y + 2, 1), st, lambda x, yy: 1.05)
    h.part(h.rect(54, top + 6, 56, bot - 5), flat(mul(STEEL, 0.8)))      # khung cửa
    h.part(h.rect(88, top + 6, 90, bot - 5), flat(mul(STEEL, 0.8)))
    for y in (top + 12, bot - 14):
        h.part(h.rect(86, y, 91, y + 3), flat(mul(STEEL, 0.6)))         # bản lề
    slab(h, 1, 95, top - 7, 6, 4, st, r=1)
    for x in range(6, 92, 14):
        h.put(x, top + 1, lit(STEEL, 1.4))                             # bu lông dầm
    slab(h, 1, 95, bot - 6, 3, 3, flat(mul(STEEL, 0.9)), r=1)
    lock = h.part(rbox(58, top + 33, 66, top + 43, 1), flat(BRASS), lambda x, y: 1.25 if x < 61 else 0.85)
    h.put(62, top + 37, OUT); h.put(62, top + 38, OUT); h.put(62, top + 39, OUT)
    drop(h, lock)
    return h


def holding_cell_side():
    """Vách song sắt cạnh tây buồng tạm giam, nhìn nghiêng 32×160: chạy sâu 67 px (2.1 ô) từ góc trước lên tường bắc.
    Mỗi song đặt lùi 7 px nên chồng thành một cột; đầu bịt từng song sáng lên thành nhịp, dầm trên + ray chân + 2 thanh
    ngang chạy dọc theo chiều sâu; khớp chiều cao `holding_cell_bars` (song 72 px, dầm 7 px)."""
    h, base = prop_canvas(32, 160)
    depth = 67
    st = tex(CONC, STEEL, 0.45)
    for k in range(depth, -1, -7):                                  # sau ra trước: song gần đè song xa
        foot = base - k
        h.part(h.rect(13, foot - 66, 16, foot - 5), flat(STEEL), lambda x, y: (1.35, 1.08, 0.85, 0.58)[x - 13])
        for x in range(13, 17):
            h.put(x, foot - 66, lit(STEEL, 1.5))                    # đầu bịt
            h.put(x, foot - 5, lit(STEEL, 0.45))                    # chân song chạm ray
    for off in (46, 24):                                            # thanh ngang chạy theo chiều sâu
        h.part(rbox(11, base - depth - off - 1, 18, base - off + 1, 1), st, lambda x, y: 1.05 if x < 15 else 0.75)
    h.part(rbox(11, base - depth - 6, 18, base, 1), flat(mul(STEEL, 0.9)), lambda x, y: 1.0 if x < 15 else 0.7)   # ray chân
    h.part(rbox(10, base - depth - 79, 19, base - 69, 1), st, lambda x, y: 1.15 if x < 15 else 0.72)            # dầm trên
    for y in range(base - depth - 76, base - 70, 14):
        h.put(12, y, lit(STEEL, 1.4))                               # bu lông dầm
    return h


def cell_cot():
    """Giường sắt 64×96 (đặt dọc): khung ống thép có trụ 4 góc, nệm mỏng bo tròn, chăn xám nhàu (nếp gợn), gối lõm."""
    h, base = prop_canvas(64, 96)
    st = flat(STEEL)
    for x in (13, 49):
        h.part(h.rect(x, base - 72, x + 2, base), st, lambda xx, y: 1.25 if xx == x else 0.7)
    h.part(rbox(13, base - 74, 51, base - 71, 1), st, lambda x, y: 1.15)
    h.part(rbox(15, base - 70, 49, base - 10, 3), tex(STAIN, (110, 106, 96), 0.5), lambda x, y: 1.08)
    h.part(rbox(15, base - 9, 49, base - 6, 1, False, True), flat(mul(STEEL, 0.75)))
    pil = h.part(rbox(19, base - 67, 45, base - 57, 3), flat(PAPER), lambda x, y: 1.15 if y < base - 63 else 0.95)
    for x in range(27, 37):
        h.put(x, base - 62, lit(PAPER, 0.8))
    drop(h, pil)
    blanket = rbox(16, base - 50, 48, base - 12, 2)
    h.part(blanket, tex(S.WOOD, (96, 100, 96), 0.35), lambda x, y: 1.05 - 0.12 * (((y + (x // 6)) // 5) % 2))
    return h


def archive_shelf():
    """Kệ lưu trữ 64×96: 4 trụ thép góc (nhô lên trên nóc + chân đế), 5 tầng tấm mỏng có mép trước, tầng giữa hơi
    võng; hộp hồ sơ kraft có nhãn (vài hộp lệch), bìa còng đứng cao thấp + một bìa nằm nghiêng; hông kệ tối."""
    h, base = prop_canvas(64, 96)
    st = tex(CONC, STEEL, 0.35)
    x0, x1, top, side = 5, 58, base - 82, 8
    fx1 = x1 - side
    h.part(h.rect(x0 + 2, top + 8, fx1 - 1, base - 3), flat(lit(STEEL, 0.28)), outline=False)   # lòng kệ tối
    h.part(h.rect(fx1 + 1, top + 4, x1, base - 3), flat(mul(STEEL, 0.5)), lambda x, y: 0.85)   # hông
    import random
    rnd = random.Random(11)
    levels = [top + 6 + i * 19 for i in range(5)]
    for li, b in enumerate(levels[1:], 1):
        sag = 1 if li == 2 else 0
        x = x0 + 4
        while x < fx1 - 3:
            if rnd.random() < 0.38 and x + 11 < fx1 - 1:
                w = 11
                lean = rnd.choice((0, 0, 1))
                box = h.poly([(x, b - 12 + lean), (x + w - 1, b - 12), (x + w - 1, b - 3), (x, b - 3)])
                h.part(box, tex(S.WOOD, KRAFT, 0.3), lambda xx, y: 1.12 if y < b - 9 else 0.9)
                h.part(h.rect(x + 3, b - 9, x + 7, b - 7), flat(PAPER), outline=False)
            elif rnd.random() < 0.12 and x + 14 < fx1:
                w = 14                                              # bìa nằm nghiêng
                h.part(h.poly([(x, b - 3), (x + 13, b - 9), (x + 14, b - 6), (x + 2, b - 3)]), flat(RED))
            elif x + 5 < fx1:
                w = 5
                c = rnd.choice((RED, TEAL, NAVY, (176, 150, 80), (98, 104, 74)))
                hh = 11 + rnd.randrange(5)
                h.part(rbox(x, b - 3 - hh, x + w - 1, b - 3, 1, True, False), flat(c), lambda xx, y, x=x: 1.25 if xx == x + 1 else 0.92)
                h.put(x + 2, b - 8, PAPER)
            else:
                break
            x += w + 1
        shelf = {(xx, b - 2 + (sag if x0 + 12 < xx < fx1 - 12 else 0)) for xx in range(x0 + 1, fx1)} | \
                {(xx, b - 1 + (sag if x0 + 12 < xx < fx1 - 12 else 0)) for xx in range(x0 + 1, fx1)}
        h.part(shelf, st, lambda xx, y: 1.15)
    slab(h, x0, x1, top, 6, 2, st, r=1)
    for x in (x0, fx1 - 1, x1 - 2):                                 # trụ góc nhô lên + chân
        h.part(h.rect(x, top - 3, x + 2, base), flat(STEEL), lambda xx, y, x=x: 1.3 if xx == x else 0.7)
        h.part(h.rect(x - 1, base - 1, x + 3, base), flat(mul(STEEL, 0.7)))
    return h


def evidence_cage():
    """Lồng tang vật 96×96: 4 trụ thép có chân đế, khung nóc dày, lưới mắt cáo (thấy xuyên đồ bên trong: thùng gỗ,
    túi niêm phong, hộp), hông lồng tối hơn; cửa lưới có bản lề + ổ khoá đồng, biển kem đính dây thép."""
    h, base = prop_canvas(96, 96)
    st = tex(CONC, STEEL, 0.4)
    x0, x1, top, side = 6, 90, base - 64, 10
    fx1 = x1 - side
    h.part(h.rect(x0 + 2, top, x1 - 2, base - 2), flat((38, 38, 42)), outline=False)
    h.paste("crate_stack", 10, base - 3)
    bag = h.part(rbox(52, base - 22, 68, base - 4, 2), flat((170, 160, 128)))
    h.part(h.rect(56, base - 18, 64, base - 15), flat(RED), outline=False)
    box = h.part(rbox(70, base - 14, 84, base - 4, 1), tex(S.WOOD, KRAFT, 0.3))
    for y in range(top, base - 1):
        for x in range(x0 + 2, x1 - 1):
            if (x + y) % 5 == 0 or (x - y) % 5 == 0:
                h.put(x, y, lit(STEEL, (1.25 if y < top + 28 else 1.0) * (0.6 if x > fx1 else 1.0)))
    for x in (x0, (x0 + fx1) // 2, fx1, x1 - 2):
        h.part(h.rect(x, top - 2, x + 2, base), flat(STEEL), lambda xx, y, x=x: (1.3 if xx == x else 0.72) * (0.7 if x > fx1 else 1.0))
        h.part(h.rect(x - 1, base - 1, x + 3, base), flat(mul(STEEL, 0.65)))
    h.part(h.rect(x0, base - 3, x1, base - 2), flat(mul(STEEL, 0.8)))
    slab(h, x0 - 1, x1 + 1, top - 18, 13, 4, st, r=2)
    for y in (top + 8, base - 14):
        h.part(h.rect((x0 + fx1) // 2 + 3, y, (x0 + fx1) // 2 + 6, y + 3), flat(mul(STEEL, 0.6)))   # bản lề cửa
    sign = h.part(rbox(26, top + 4, 42, top + 11, 1), flat(CREAM))
    drop(h, sign)
    lock = h.part(rbox(fx1 - 8, top + 26, fx1 - 3, top + 33, 1), flat(BRASS), lambda x, y: 1.2 if x < fx1 - 6 else 0.85)
    drop(h, lock)
    return h


def potted_plant():
    """Chậu cây cảnh văn phòng 64×96: chậu đất nung thon có vành dày, đất tối; vài cành mảnh; tán lá bầu dục xếp chồng
    thành bụi tròn — lá trên-trái sáng, lòng tán tối, vài lá rủ qua vành chậu và một lá úa vàng."""
    import math
    import random
    h, base = prop_canvas(64, 96)
    clay = (150, 92, 64)
    pot = {(x, y) for y in range(base - 18, base + 1) for x in range(22 + (y - base + 18) // 5, 42 - (y - base + 18) // 5)}
    h.part(pot, tex(CONC, clay, 0.35), lambda x, y: (1.22 if x < 27 else 0.7 if x > 36 else 1.0) * (1 - 0.22 * (y - base + 18) / 18))
    h.part(rbox(20, base - 23, 43, base - 18, 2), tex(CONC, mul(clay, 1.08), 0.35),
           lambda x, y: (1.25 if y < base - 21 else 0.85) * (0.8 if x > 39 else 1.0))       # vành chậu
    h.part(ellipse(32, base - 23, 10, 2), flat((50, 38, 30)), outline=False)               # đất
    for x0, x1 in ((31, 27), (33, 38), (32, 32)):                                           # cành
        for k in range(14):
            h.put(round(x0 + (x1 - x0) * k / 13), base - 24 - k, (84, 64, 48))
    rnd = random.Random(5)
    greens = [(52, 74, 50), (66, 92, 60), (82, 110, 70), (104, 132, 82)]
    crown = ellipse(32, base - 45, 14, 12) | ellipse(24, base - 38, 8, 7) | ellipse(40, base - 39, 8, 7)
    h.part(crown, flat((40, 58, 42)), lambda x, y: 1.0, rim=False)   # lòng tán tối (không lỗ hổng)
    leaves = []
    for _ in range(64):                                             # tán tròn, đáy tán xoè qua vành chậu
        a = rnd.uniform(0, 2 * math.pi)
        r = rnd.uniform(0, 1) ** 0.6
        cx, cy = 32 + math.cos(a) * 13 * r, base - 45 + math.sin(a) * 11 * r
        leaves.append((cy, cx, rnd.uniform(0, math.pi), rnd.random()))
    for cy, cx, ang, roll in sorted(leaves):                        # vẽ từ sau ra trước (lá thấp đè lá cao)
        lx, ly = math.cos(ang) * 4, math.sin(ang) * 2.2
        cells = {(x, y) for y in range(int(cy) - 4, int(cy) + 5) for x in range(int(cx) - 5, int(cx) + 6)
                 if ((x - cx) * math.cos(ang) + (y - cy) * math.sin(ang)) ** 2 / 20 +
                    ((y - cy) * math.cos(ang) - (x - cx) * math.sin(ang)) ** 2 / 5 <= 1}
        light = (cx - 32) / 15 * -0.5 + (cy - base + 46) / 14 * -0.5     # trên-trái sáng
        idx = max(0, min(3, int(1.6 + light * 1.6 + (roll - 0.5))))
        col = (150, 136, 70) if roll > 0.975 else greens[idx]
        h.part(cells, flat(col), lambda x, y, cx=cx, cy=cy: 1.2 if (x - cx) + (y - cy) < -1 else 0.92, outline=False, rim=False)
        for x, y in cells:                                          # tách lá: mép dưới-phải tối 1 bậc
            if (x + 1, y + 1) not in cells and (x, y + 1) not in cells:
                h.put(x, y, lit(col, 0.62))
    for cx, cy in ((19, base - 25), (45, base - 26), (24, base - 22)):   # lá rủ qua vành
        cells = {(x, y) for y in range(cy - 2, cy + 4) for x in range(cx - 4, cx + 5) if (x - cx) ** 2 / 16 + (y - cy - 1) ** 2 / 5 <= 1}
        h.part(cells, flat(greens[1]), lambda x, y: 1.05, outline=False)
        for x, y in cells:
            if (x, y + 1) not in cells:
                h.put(x, y, lit(greens[1], 0.6))
    return h


def waste_bin():
    """Thùng rác 64×64: thùng lưới thép thon (miệng elip có vành, lòng tối), giấy vo tràn miệng + một viên rơi cạnh."""
    h, base = prop_canvas(64, 64)
    can = {(x, y) for y in range(base - 15, base + 1) for x in range(23 + (y - base + 15) // 6, 41 - (y - base + 15) // 6)}
    h.part(can, flat(STEEL), lambda x, y: (1.2 if x < 27 else 0.65 if x > 36 else 0.9) * (1 - 0.25 * (y - base + 15) / 15))
    for y in range(base - 13, base - 1, 3):
        for x in range(24, 40):
            if (x, y) in can and x % 2:
                h.put(x, y, lit(STEEL, 0.5))
    h.part(ellipse(32, base - 16, 9, 2.5), flat(STEEL), lambda x, y: 1.25)
    h.part(ellipse(32, base - 16, 7, 1.5), flat((36, 36, 40)), outline=False)
    for x, y in ((27, base - 19), (31, base - 20), (35, base - 18), (44, base - 1)):
        ball = h.part(ellipse(x, y, 2, 1.8), flat(PAPER), lambda xx, yy, x=x: 1.15 if xx < x else 0.85)
        drop(h, ball)
    return h


# ------------------------------------------------------------------ đồ treo tường (chân ở hàng 92 của canvas 64×96)

WALL_FOOT, LIFT = 92, 14


def notice_board():
    """Bảng tin bần khung gỗ: 2 lệnh truy nã (chân dung tối, dải đỏ), thông báo, giấy note, ghim màu."""
    h = House(64, 96)
    y1 = WALL_FOOT - LIFT - 2
    y0 = y1 - 34
    h.part(h.rect(5, y0, 58, y1), tex(S.WOOD, WOODC))
    h.part(h.rect(8, y0 + 3, 55, y1 - 3), tex(CONC, (150, 112, 74), 0.7), rim=False)
    for x in (11, 25):
        paper(h, x, y0 + 6, x + 11, y0 + 22, lines=False)
        h.part(h.rect(x + 2, y0 + 8, x + 9, y0 + 15), flat((72, 66, 60)), outline=False)
        h.part(h.rect(x + 4, y0 + 9, x + 7, y0 + 12), flat((138, 116, 96)), outline=False)
        for xx in range(x + 2, x + 10):
            h.put(xx, y0 + 18, RED)
        h.put(x + 5, y0 + 5, RED)
    paper(h, 40, y0 + 6, 51, y0 + 15)
    paper(h, 39, y0 + 18, 52, y0 + 27)
    h.part(h.rect(14, y0 + 25, 21, y0 + 30), flat((206, 186, 110)), outline=False)
    h.put(45, y0 + 5, (70, 110, 150)); h.put(46, y0 + 17, (90, 130, 80))
    return h


def wall_clock():
    """Đồng hồ tròn treo tường: viền navy xỉn, mặt kem ố, kim tối."""
    h = House(64, 96)
    cy = WALL_FOOT - LIFT - 20
    disc = h.poly([(31 + 10 * c, cy + 10 * s) for c, s in ((1, 0), (0.7, 0.7), (0, 1), (-0.7, 0.7), (-1, 0), (-0.7, -0.7), (0, -1), (0.7, -0.7))])
    h.part(disc, flat(NAVY))
    face = h.poly([(31 + 8 * c, cy + 8 * s) for c, s in ((1, 0), (0.7, 0.7), (0, 1), (-0.7, 0.7), (-1, 0), (-0.7, -0.7), (0, -1), (0.7, -0.7))])
    h.part(face, flat((214, 206, 180)), lambda x, y: 1.1 if y < cy else 0.95, outline=False)
    for y in range(cy - 5, cy + 1):
        h.put(31, y, OUT)
    for x in range(31, 35):
        h.put(x, cy + (x - 31) // 2, OUT)
    return h


# ------------------------------------------------------------------ sàn + tường

def floor_tiles():
    """Sàn gạch văn phòng 32×32 (tương phản thấp nhất cảnh): ô 16 px hai sắc nâu xám ấm chênh nhẹ, ron mảnh,
    vân bê tông nhuộm; biến thể vết mòn lối đi."""
    for name, worn in (("station_floor", False), ("station_floor_worn", True)):
        im = Image.new("RGBA", (32, 32))
        p = im.load()
        for y in range(32):
            for x in range(32):
                base = (112, 108, 98) if ((x // 16) + (y // 16)) % 2 == 0 else (100, 98, 92)
                c = CONC.tinted(x, y, base, 0.08)                   # vân rất nhẹ: nền ít tương phản nhất
                k = 0.82 if (x % 16 == 0 or y % 16 == 0) else 1.06 if (x % 16 == 1 or y % 16 == 1) else 1.0
                if worn and (x * 3 + y * 5) % 11 < 3 and 4 < x < 28 and 10 < y < 24:    # vệt mòn lối đi (cụm thưa)
                    k *= 0.95
                p[x, y] = tuple(int(v) for v in lit(c, k)) + (255,)
        im.save(TILES / "Sewer" / f"{name}.png")


def paint_faces():
    """Mặt tường sơn hai màu: trên kem ố, chân tường xanh rêu (sơn cơ quan) có nẹp gỗ; bóng gờ trên, AO chân."""
    for part in ("upper", "lower"):
        base = Image.new("RGBA", (32, 32))
        p = base.load()
        for y in range(32):
            for x in range(32):
                color = CREAM if part == "upper" or y < 12 else TEAL
                c = STAIN.tinted(x, y, mul(color, 0.82), 0.45)
                k = 1.0
                if part == "upper" and y < 5:
                    k = (0.4, 0.55, 0.7, 0.82, 0.92)[y]
                if part == "lower" and y >= 26:
                    k = 0.9 - 0.06 * (y - 26)
                p[x, y] = tuple(int(v) for v in lit(c, k)) + (255,)
        if part == "lower":
            for x in range(32):
                p[x, 11] = OUT + (255,)
                p[x, 12] = tuple(int(v) for v in lit(WOODC, 1.25)) + (255,)
                p[x, 13] = tuple(int(v) for v in lit(WOODC, 0.85)) + (255,)
                p[x, 14] = tuple(int(v) for v in lit(TEAL, 0.5)) + (255,)
                p[x, 31] = OUT + (255,)
        for edge in range(4):
            t = base.copy()
            tp = t.load()
            for y in range(32):
                if edge & 1:
                    tp[0, y] = (18, 24, 30, 255); tp[1, y] = tuple(int(v) for v in lit(tp[1, y], 1.25)) + (255,)
                if edge & 2:
                    tp[31, y] = (18, 24, 30, 255); tp[30, y] = tuple(int(v) for v in lit(tp[30, y], 0.7)) + (255,)
            t.save(TILES / "Sewer" / f"face_paint_{part}_{edge}.png")


FLOOR_PROPS = [station_counter, station_bench, water_cooler, filing_cabinet, staff_locker, pc_desk, office_chair,
               holding_cell_bars, holding_cell_side, cell_cot, archive_shelf, evidence_cage, potted_plant, waste_bin]
WALL_PROPS = [notice_board, wall_clock]


def preview(images):
    """Ảnh duyệt: một góc đồn dựng thử (tường sơn + sàn gạch) bày toàn bộ đồ, có Rook để so tỉ lệ, phóng ×3."""
    W, Hh = 544, 288
    bg = Image.new("RGBA", (W, Hh))
    floor = [Image.open(TILES / "Sewer" / f"station_floor{s}.png") for s in ("", "_worn")]
    up, lo = (Image.open(TILES / "Sewer" / f"face_paint_{p}_0.png") for p in ("upper", "lower"))
    top = Image.open(TILES / "Sewer" / "walltop_brick_05.png")
    for x in range(0, W, 32):
        bg.paste(top, (x, 0)); bg.paste(up, (x, 32)); bg.paste(lo, (x, 64))
        for y in range(96, Hh, 32):
            bg.paste(floor[(x // 32 * 3 + y // 32) % 5 == 0], (x, y))

    blob = Image.open(PROPS / "shadow_blob.png").convert("RGBA")

    def put(name, cx, foot):
        im = images[name]
        wall = name in ("notice_board", "wall_clock")
        pivot = 4 if not wall else 96 - WALL_FOOT
        if not wall:                                                # bóng tiếp đất như nhà (shadow_blob lệch phải-dưới)
            bb = im.getbbox()
            w = int((bb[2] - bb[0]) * 1.05)
            sh = blob.resize((w, 14), Image.BILINEAR)
            bg.alpha_composite(sh, (cx - w // 2 + 4, foot - 8))
        bg.alpha_composite(im, (cx - im.width // 2, foot - (im.height - pivot)))
    put("notice_board", 64, 99); put("wall_clock", 150, 99)
    for name, cx in (("staff_locker", 210), ("filing_cabinet", 258), ("archive_shelf", 306), ("evidence_cage", 380),
                     ("holding_cell_bars", 478)):
        put(name, cx, 160)
    put("cell_cot", 478, 150)
    put("holding_cell_side", 432, 160)
    put("holding_cell_bars", 478, 160)
    for name, cx in (("potted_plant", 22), ("water_cooler", 56), ("station_bench", 120), ("pc_desk", 214),
                     ("waste_bin", 262), ("office_chair", 300), ("station_counter", 394)):
        put(name, cx, 268)
    rook = Image.open("Assets/BreakoutIsle/Art/Characters/RookCivilian/idle/idle.png").convert("RGBA").crop((0, 0, 64, 64))
    bg.alpha_composite(rook, (505 - 32, 272 - 60))
    bg.resize((W * 3, Hh * 3), Image.NEAREST).save(PREVIEW)
    return PREVIEW


def main():
    floor_tiles()
    paint_faces()
    images = {}
    for f in FLOOR_PROPS + WALL_PROPS:
        _, images[f.__name__] = f().save(f.__name__)                # House.save: viền 2 lớp + khoá 40 màu → City/Props
    print("preview ->", preview(images))
    if "--preview" in sys.argv:
        return
    manifest = json.loads((PROPS / "props.json").read_text())
    manifest["props"] = [p for p in manifest["props"] if p["id"] not in images]
    for pid, img in images.items():
        wall = pid in {f.__name__ for f in WALL_PROPS}
        pivot = [0.5, round((img.height - WALL_FOOT) / img.height, 4)] if wall else [0.5, round(S.FOOT / img.height, 4)]
        manifest["props"].append(dict(id=pid, file=f"{pid}.png", size=list(img.size), pixelsPerUnit=32, pivot=pivot,
                                      anchor="feet", source="Tools/kitbash_station_interior.py"))
    (PROPS / "props.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
    print(len(images), "props ->", PROPS)


if __name__ == "__main__":
    main()
