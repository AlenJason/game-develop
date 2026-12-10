"""Props đề xuất mới theo art style hiện tại (Docs/_specs/art-style.md) — chưa đưa vào scene.

python3 Tools/draw_proposed_props.py   (chạy từ gốc repo)
→ Docs/_specs/art-style/blueprints/props/*.png + props_sheet.png

Làm theo cách của props City (Tools/kitbash_city_props.py) để khớp bộ AI, không vẽ gradient tay:
- Bề mặt lấy pixel thật từ tile/props AI (ván gỗ, tôn, bê tông, tủ sắt), đổi màu HLS, làm dịu nhiễu.
- Hình trụ tô 5 bậc theo pháp tuyến (như oil_drum): vệt sáng ~1/4 trái, nắp elip thấy rõ mặt trên.
- Bão hoà thấp (×0.6), vết bẩn/gỉ/đinh; không nét 1 px lơ lửng (cán, chân tối thiểu 2 px + viền).
- finish(rim=True): alpha nhị phân + viền 1 px gần đen + viền tối bên trong.
- Tái dùng props AI có sẵn khi hợp: gốc cây (stump), xô (bucket), thùng gỗ (crate), cốc thiếc (tin_mug).
"""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kitbash_city_props import (BAND, ENV, OL, box3, canvas, crate, finish, hls, mix, prop, recolor, rgb,  # noqa: E402
                                shade, soften, tile)

OUT = Path("Docs/_specs/art-style/blueprints/props")
IRON = [(30, 36, 40), (44, 52, 56), (60, 70, 74), (82, 94, 98), (112, 124, 126)]   # gang/sắt sơn đen, tối → sáng
STEEL = [(36, 48, 58), (54, 70, 80), (74, 92, 102), (98, 118, 126), (130, 148, 154)]   # thép slate như locker/đai hòm
HAZARD = (170, 146, 86)   # vàng sơn công nghiệp đã phai (nhãn thùng phuy)


def ramp(color, sat=0.6, dl=(-0.12, -0.06, 0.0, 0.07, 0.14), dark=0.06):
    h, l, s = hls(color)
    return [rgb(h, l - dark + d, s * sat)[:3] for d in dl]


def put(im, x, y, c, k=None):
    px = im.load()
    x, y = int(x), int(y)
    if 0 <= x < im.width and 0 <= y < im.height:
        px[x, y] = (c if k is None else mix(px[x, y], c, k))[:3] + (255,)


def rod(im, x0, y0, x1, y1, R, width=2):
    """Thanh/cán ≥2 px: mép trên-trái sáng, mép dưới-phải tối (finish thêm viền ngoài)."""
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for i in range(n + 1):
        t = i / n
        x, y = round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t)
        for j in range(width):
            c = R[3] if j == 0 else R[1] if j == width - 1 else R[2]
            if abs(x1 - x0) >= abs(y1 - y0):
                put(im, x, y + j, c)
            else:
                put(im, x + j, y, c)


def cyl(im, cx, ytop, yb, w, ry, R, bands=(), seed=1, tex_name="corrugated_wall", lid=True, grime_k=0.68):
    """Trụ đứng 3/4 kiểu oil_drum: thân 5 bậc theo cột, đai cong theo elip, nắp vành sáng + lòng tối."""
    rnd = random.Random(seed)
    gg = [[rnd.random() for _ in range(12)] for _ in range(12)]
    tx = tile(tex_name).convert("L").load()
    rx, x0 = w / 2, cx - w // 2

    def ell(x, r=rx, e=ry):
        u = (x + 0.5 - cx) / r
        return e * math.sqrt(max(0.0, 1 - u * u)) if abs(u) <= 1 else -1

    def lvl(x):
        u = (x + 0.5 - cx) / rx
        return 4 if -0.62 < u < -0.36 else 3 if u < -0.08 else 2 if u < 0.38 else 1 if u < 0.72 else 0

    def grime(x, y):
        gx, gy = x / 4, y / 3
        ix, iy = int(gx), int(gy)
        fx, fy = gx - ix, gy - iy
        v = lambda a, b: gg[b % 12][a % 12]
        top = v(ix, iy) * (1 - fx) + v(ix + 1, iy) * fx
        bot = v(ix, iy + 1) * (1 - fx) + v(ix + 1, iy + 1) * fx
        return top * (1 - fy) + bot * fy > grime_k

    def jit(c, x, y):
        j = (tx[x % 32, (y * 2) % 32] - 128) // 28
        return tuple(max(0, min(255, v + j)) for v in c[:3])

    for x in range(x0, x0 + w):
        e = ell(x)
        bot = yb - 1 - ry + round(e)
        for y in range(ytop, bot + 1):
            put(im, x, y, jit(R[max(0, lvl(x) - 1) if grime(x, y) else lvl(x)], x, y))
        for by in bands:
            yy = ytop + by + round(e)
            put(im, x, yy - 1, R[min(4, lvl(x) + 1)])
            put(im, x, yy, R[min(4, lvl(x) + 1)] if lvl(x) >= 3 else R[lvl(x)])
            put(im, x, yy + 1, R[max(0, lvl(x) - 2)])
        put(im, x, bot, R[0])
    if lid:
        for x in range(x0, x0 + w):
            e = ell(x)
            for y in range(ytop - round(e), ytop + round(e) + 1):
                put(im, x, y, R[4])
            ei = ell(x, rx - 2, ry - 1.4)
            if ei >= 0:
                for y in range(ytop - round(ei), ytop + round(ei) + 1):
                    put(im, x, y, R[1])
                put(im, x, ytop - round(ei), R[0])
                put(im, x, ytop + round(ei), R[3])
            put(im, x, ytop + round(e), R[1])
    return ell


def rust_streaks(im, xs, y0, n=(3, 7), seed=3, color=(112, 64, 40)):
    rnd = random.Random(seed)
    for x in xs:
        for k in range(rnd.randint(*n)):
            put(im, x, y0 + k, color, 0.55 if k < 3 else 0.3)


# ------------------------------------------------------------ Map 1: xô lau nhà có bánh xe (64×64)
def mop_bucket():
    im = canvas(64, 64)
    metal = soften(recolor(prop("locker_closed").crop((36, 56, 62, 82)), (92, 104, 110), (0.0, 1.0), 0.5), 0.45)
    yf = box3(im, 17, 56, 28, 7, 15, metal, k_top=1.2, k_front=0.95)
    # lòng xô: nước bẩn teal tối, mép trong khuất sáng phía trên, đón sáng phía dưới
    for x in range(19, 43):
        for y in range(yf - 6, yf - 1):
            put(im, x, y, (38, 58, 60) if (x + y) % 9 else (66, 92, 92))
        put(im, x, yf - 6, (28, 36, 42)); put(im, x, yf - 1, (118, 132, 136))
    for x in range(17, 45):   # gân dập ngang thân
        put(im, x, yf + 6, STEEL[4]); put(im, x, yf + 7, STEEL[0])
    # bộ vắt (hộp nhỏ sơn vàng phai) gác trên vành phải
    yel = soften(recolor(tile("corrugated_wall"), HAZARD, (0.0, 1.0), 0.7), 0.5)
    box3(im, 34, yf - 1, 12, 3, 7, yel, k_top=1.2, k_front=0.9)
    rod(im, 44, yf - 9, 48, yf - 15, ramp(HAZARD))
    # cán lau gỗ cắm chéo vào xô + đầu sợi lau (giẻ thật đổi màu) vắt trên vành trái
    rod(im, 26, yf - 3, 22, 10, ramp((150, 120, 84)))
    mop = recolor(prop("rag"), (176, 166, 140), (0.0, 1.0), 0.5, 1.0).resize((16, 16), Image.BOX)
    im.alpha_composite(mop, (15, yf - 12))
    rust_streaks(im, (20, 31, 41), yf + 1, seed=5)
    for cx in (20, 42):   # bánh xe sắt nhỏ
        for dx, dy, c in ((0, 0, IRON[1]), (1, 0, IRON[0]), (0, 1, IRON[0]), (1, 1, IRON[0]), (0, -1, IRON[3])):
            put(im, cx + dx, 57 + dy, c)
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 1: ghế tập tạ ở sân tù (96×64)
def weight_bench():
    im = canvas(96, 64)
    # 2 trụ giá sau (thép 3 px) + chân đế
    for cx in (28, 66):
        for y in range(18, 52):
            put(im, cx, y, STEEL[3]); put(im, cx + 1, y, STEEL[2]); put(im, cx + 2, y, STEEL[0])
        for x in range(cx - 3, cx + 6):
            put(im, x, 52, STEEL[2]); put(im, x, 53, STEEL[0])
        put(im, cx - 1, 19, STEEL[4]); put(im, cx + 3, 19, STEEL[4])   # móc đỡ đòn
    # đòn tạ + 2 bánh tạ gang (đĩa nhìn 3/4: elip cao, mặt trước sáng trên-trái)
    for x in range(14, 82):
        put(im, x, 17, STEEL[4] if x % 9 else STEEL[3]); put(im, x, 18, STEEL[1])
    for cx in (19, 76):
        for y in range(8, 29):
            for x in range(cx - 3, cx + 4):
                nx, ny = (x - cx) / 3.5, (y - 18) / 10.5
                if nx * nx + ny * ny <= 1:
                    lit = -nx * 0.5 - ny * 0.6 + 0.4
                    put(im, x, y, IRON[max(0, min(4, int(lit * 3 + 1.5)))])
        put(im, cx, 18, IRON[0]); put(im, cx - 1, 12, IRON[4])
    # đệm ghế: bê tông đổi màu da đỏ sẫm, dịu nhiễu; đường may chia 3 múi
    pad = soften(recolor(tile("concrete"), (112, 58, 52), (0.0, 1.0), 0.8, 0.95), 0.5)
    yf = box3(im, 30, 41, 38, 8, 5, pad, k_top=1.2, k_front=0.85)
    for sx in (42, 55):
        for y in range(yf - 8, yf):
            put(im, sx, y, (60, 30, 30), 0.6)
    # chân ghế thép + thanh giằng
    for cx in (33, 63):
        for y in range(41, 54):
            put(im, cx, y, STEEL[3]); put(im, cx + 1, y, STEEL[1])
    for x in range(33, 65):
        put(im, x, 51, STEEL[2]); put(im, x, 52, STEEL[0])
    rust_streaks(im, (29, 67), 30, (2, 5), seed=9)
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 2: thớt bổ củi có rìu (64×64)
def chopping_block():
    im = canvas(64, 64)
    stump = Image.open(ENV / "Forest/Props/stump.png").convert("RGBA")   # gốc cây AI có sẵn (35×24 trong 64×64)
    im.alpha_composite(stump, (0, 0))
    bb = stump.getbbox()
    top_y = bb[1] + 3
    cx = (bb[0] + bb[2]) // 2
    # rìu bổ chéo vào mặt thớt: lưỡi thép (sáng mép cắt), cán gỗ 2 px ngả phải-lên
    rod(im, cx + 1, top_y + 1, cx + 13, top_y - 15, ramp((140, 108, 74)))
    head = [(cx - 5, top_y - 2), (cx + 3, top_y - 4), (cx + 4, top_y + 2), (cx - 3, top_y + 3)]
    m = Image.new("L", im.size)
    ImageDraw.Draw(m).polygon(head, fill=255)
    for y in range(im.height):
        for x in range(im.width):
            if m.getpixel((x, y)):
                put(im, x, y, IRON[3] if y < top_y - 1 else IRON[2] if y < top_y + 1 else IRON[1])
    for k in range(6):
        put(im, cx - 5 + k // 3, top_y - 2 + k, (176, 186, 186))   # mép cắt mài sáng
    put(im, cx + 3, top_y - 3, IRON[1])
    wood = ramp((150, 124, 96), 0.8)   # dăm gỗ vương quanh chân thớt
    rnd = random.Random(4)
    for _ in range(8):
        x, y = rnd.choice((rnd.randint(bb[0] - 6, bb[0]), rnd.randint(bb[2], bb[2] + 6))), rnd.randint(bb[3] - 4, bb[3] - 1)
        put(im, x, y, wood[4]); put(im, x + 1, y, wood[2])
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 2: bơm tay giếng nước (64×64)
def hand_pump():
    im = canvas(64, 64)
    stone = soften(recolor(tile("cobblestone"), (88, 104, 106), (0.0, 1.0), 0.6), 0.25)
    yf = box3(im, 12, 60, 40, 9, 7, stone, k_top=1.15, k_front=0.85)
    # nước đọng trên bệ dưới vòi
    for x in range(16, 28):
        for y in range(yf - 7, yf - 2):
            if ((x - 22) / 6) ** 2 + ((y - (yf - 4.5)) / 2.5) ** 2 <= 1:
                put(im, x, y, (40, 66, 70) if (x + y) % 5 else (96, 128, 128))
    # thân bơm gang (trụ 5 bậc) + nắp vòm
    cyl(im, 37, 22, yf - 2, 8, 2, IRON, bands=(3, 15), seed=13, tex_name="concrete")
    for x in range(34, 41):   # nắp vòm
        for y in range(17, 22):
            nx, ny = (x - 37) / 3.5, (y - 21.5) / 4.5
            if nx * nx + ny * ny <= 1:
                put(im, x, y, IRON[3] if nx < -0.2 and ny < -0.2 else IRON[2] if nx < 0.3 else IRON[1])
    # vòi 3 px ra trái rồi chúc xuống
    for x in range(26, 34):
        put(im, x, 27, IRON[3]); put(im, x, 28, IRON[2]); put(im, x, 29, IRON[0])
    for y in range(28, 33):
        put(im, 25, y, IRON[3]); put(im, 26, y, IRON[1])
    # cần bơm gang 2 px lên phải, chuôi gỗ dày
    rod(im, 39, 20, 50, 13, IRON)
    rod(im, 50, 12, 55, 10, ramp((140, 108, 74)), 3)
    put(im, 39, 20, IRON[4])
    rust_streaks(im, (36, 39), 25, (3, 8), seed=6)
    for x, y in ((14, yf + 5), (15, yf + 4), (49, yf - 7), (50, yf - 7), (51, yf - 6)):   # rêu bám bệ
        put(im, x, y, (64, 92, 70))
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 3: thùng hứng nước mưa (64×64)
def rain_barrel():
    im = canvas(64, 64)
    R = ramp((72, 104, 128), 0.55)
    ell = cyl(im, 30, 30, 61, 24, 5, R, bands=(9, 20), seed=29, lid=False)
    # bạt phủ miệng thùng (texture tôn đổi màu bạt rêu), buộc dây quanh vành
    tarp = soften(recolor(tile("corrugated_wall"), (104, 108, 78), (0.0, 1.0), 0.6), 0.4).load()
    for x in range(17, 44):
        e = ell(x, 13, 6)
        if e < 0:
            continue
        for y in range(30 - round(e) - 1, 30 + round(e) + 1):
            u, v = (x - 30) / 13, (y - 30) / 6
            k = 1.15 - 0.35 * (u + v) / 2 - 0.2 * (u * u + v * v)
            put(im, x, y, shade(tarp[x % 32, y % 32], k))
        put(im, x, 30 + round(e) + 1, (150, 136, 100) if x % 3 else (90, 80, 60))   # dây buộc
        put(im, x, 30 + round(e) + 2, R[0])
    for x, y in ((23, 27), (24, 28), (33, 26), (34, 27), (35, 27)):   # nếp bạt
        put(im, x, y, (70, 72, 52))
    # gáo múc nước (trụ nhỏ + cán 2 px) gác trên bạt + chậu cây gỉ bên chân
    cyl(im, 34, 27, 31, 6, 2, ramp((150, 156, 150), 0.4), seed=33)
    rod(im, 37, 26, 42, 23, STEEL)
    cyl(im, 49, 53, 62, 9, 2, ramp((120, 76, 56), 0.7), seed=31, lid=True)
    leaf = [(46, 70, 54), (62, 92, 70), (84, 116, 84), (110, 140, 100)]
    for cx_, cy_, r in ((47, 49, 3.2), (51, 48, 3.0), (49, 46, 2.6)):   # bụi lá tròn 3/4
        for y in range(int(cy_ - r), int(cy_ + r) + 1):
            for x in range(int(cx_ - r), int(cx_ + r) + 1):
                nx, ny = (x - cx_) / r, (y - cy_) / r
                if nx * nx + ny * ny <= 1:
                    put(im, x, y, leaf[max(0, min(3, int((-nx * 0.5 - ny * 0.6 + 0.6) * 2.4)))])
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 3: đèn công trường chân ba (64×64)
def work_lamp():
    im = canvas(64, 64)
    yel = ramp(HAZARD)
    for fx in (19, 44):   # 2 chân trước (sơn vàng, sọc đen cảnh báo) + 1 chân sau tối
        rod(im, 31, 24, fx, 58, yel)
    rod(im, 32, 24, 34, 52, [shade(c + (255,), 0.6)[:3] for c in yel])
    for x in range(29, 36):   # khớp nối
        put(im, x, 23, IRON[2]); put(im, x, 24, IRON[0])
    for y in range(17, 24):
        put(im, 31, y, IRON[3]); put(im, 32, y, IRON[1])
    # chụp đèn hộp kim loại, mặt kính sáng ấm có lưới bảo vệ
    housing = soften(recolor(prop("locker_closed").crop((30, 30, 62, 62)), (70, 76, 80), (0.0, 1.0), 0.4), 0.5)
    yf = box3(im, 20, 18, 24, 4, 10, housing, k_top=1.2, k_front=0.8)
    glow = [(156, 132, 84), (196, 170, 108), (226, 204, 140), (244, 228, 176)]
    for x in range(22, 42):
        for y in range(yf + 2, 17):
            u = abs(x - 31.5) / 10 + abs(y - (yf + 5)) / 6
            put(im, x, y, glow[3 if u < 0.35 else 2 if u < 0.7 else 1 if u < 1.05 else 0])
    for x in range(22, 42, 4):
        for y in range(yf + 2, 17):
            put(im, x, y, IRON[1])
    # cuộn dây điện đen dày trên sàn
    for t in range(90):
        a = t / 90 * math.pi * 2
        x, y = 47 + 7 * math.cos(a), 58 + 2.5 * math.sin(a)
        put(im, x, y, IRON[2] if math.sin(a) < 0 else IRON[0]); put(im, x, y + 1, IRON[0])
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 3: máy bán nước tự động (64×96)
def vending_machine():
    im = canvas(64, 96)
    body = soften(recolor(prop("locker_closed").crop((30, 20, 62, 52)), (118, 62, 54), (0.0, 1.0), 0.65), 0.45)
    yf = box3(im, 15, 92, 34, 6, 64, body, k_top=1.2, k_front=0.92)
    px = im.load()
    # ô kính: khung tối, nền đèn ấm đã dịu, 4 kệ lon màu trầm
    gx0, gy0, gx1, gy1 = 18, yf + 5, 38, yf + 40
    back = [(84, 84, 70), (104, 102, 82), (124, 120, 94)]
    cans = [(84, 110, 130), (150, 80, 66), (96, 128, 96), (176, 156, 104), (130, 136, 140)]
    for x in range(gx0, gx1 + 1):
        for y in range(gy0, gy1 + 1):
            put(im, x, y, back[2 if y < gy0 + 10 else 1 if y < gy0 + 24 else 0])
        put(im, x, gy0 - 1, (28, 26, 30)); put(im, x, gy1 + 1, (150, 96, 84))
    for y in range(gy0 - 1, gy1 + 2):
        put(im, gx0 - 1, y, (28, 26, 30)); put(im, gx1 + 1, y, (150, 96, 84))
    for row in range(4):
        sy = gy0 + 2 + row * 9
        for i, x in enumerate(range(gx0 + 1, gx1 - 1, 4)):
            c = cans[(i + row * 2) % len(cans)]
            for yy in range(sy, sy + 5):
                put(im, x, yy, shade(c + (255,), 1.15)[:3]); put(im, x + 1, yy, c); put(im, x + 2, yy, shade(c + (255,), 0.7)[:3])
            put(im, x, sy, (200, 200, 190))
        for x in range(gx0, gx1 + 1):
            put(im, x, sy + 6, (60, 58, 56)); put(im, x, sy + 7, (140, 136, 120))
    for k in range(10):   # vệt phản chiếu chéo trên kính
        put(im, gx0 + 3 + k, gy0 + 14 - k, (176, 172, 150), 0.5)
    # cột nút bấm + khe xu + khay lấy hàng
    for y in range(gy0, gy0 + 26):
        for x in range(41, 46):
            put(im, x, y, (36, 30, 34))
    for y in range(gy0 + 3, gy0 + 22, 4):
        put(im, 42, y, (214, 176, 96)); put(im, 43, y, (150, 120, 70))
    for x in range(42, 45):
        put(im, x, gy0 + 30, (150, 156, 160)); put(im, x, gy0 + 31, (40, 46, 52))
    for x in range(20, 38):
        for y in range(yf + 48, yf + 55):
            put(im, x, y, (24, 22, 26) if y > yf + 48 else (130, 80, 70))
    rust_streaks(im, (17, 46), yf + 2, (3, 9), seed=17)
    for x in range(15, 49):   # bẩn/rêu chân máy
        if hash((x, 1)) % 3:
            put(im, x, 90, (60, 64, 50), 0.5)
    return finish(im, rim=True)


# ------------------------------------------------------------ Map 3: thùng cá ướp đá ở cảng (64×64)
def fish_crates():
    im = canvas(64, 64)
    # thùng nhựa trầm (tôn đổi màu) có khe thoát nước, phủ đá + cá
    plastic = soften(recolor(tile("corrugated_wall"), (70, 98, 116), (0.0, 1.0), 0.6), 0.45)
    yf = box3(im, 5, 60, 30, 8, 14, plastic, k_top=1.1, k_front=0.9)
    for x in range(8, 33, 5):
        for y in range(yf + 4, yf + 10):
            put(im, x, y, (26, 36, 44)); put(im, x + 1, y, (26, 36, 44))
        put(im, x, yf + 10, (110, 136, 150)); put(im, x + 1, yf + 10, (110, 136, 150))
    # thùng gỗ kiểu hòm (crate có sẵn của City) bên phải, xếp sau
    crate(im, 31, 50, 28, 7, 18, 5)
    ice = [(118, 146, 152), (150, 176, 180), (186, 206, 206), (214, 228, 226)]
    fish = [(66, 80, 88), (104, 118, 124), (146, 158, 160), (190, 198, 196)]
    rnd = random.Random(19)

    def ice_bed(x0, x1, y0, y1):
        for x in range(x0, x1):
            for y in range(y0, y1):
                put(im, x, y, ice[min(3, int(rnd.random() * 2 + (y1 - y) / (y1 - y0) * 2))])

    def fish_at(x, y, flip=False):
        L = 9
        for i in range(L):
            xx = x + (L - i if flip else i)
            hgt = 1 if i in (0, L - 1) else 2
            for j in range(hgt + 1):
                put(im, xx, y - hgt // 2 + j, fish[3 if j == 0 else 2 if j == 1 else 1])
            put(im, xx, y + hgt // 2 + 1, fish[0])
        tx = x - 1 if not flip else x + L + 1
        for j in (-1, 0, 1):
            put(im, tx, y + j, fish[1])
        put(im, x + (L - 2 if not flip else 2), y, (20, 24, 30))   # mắt
    ice_bed(6, 34, yf - 7, yf - 1)
    for fx, fy, fl in ((8, yf - 5, False), (20, yf - 4, True), (12, yf - 2, True)):
        fish_at(fx, fy, fl)
    ice_bed(32, 58, 26, 31)
    fish_at(36, 28, False); fish_at(46, 29, True)
    for x in range(10, 40):   # nước đá tan loang dưới chân
        if rnd.random() < 0.6:
            put(im, x, 61, (52, 84, 94))
    return finish(im, rim=True)


PROPS = [
    ("mop_bucket", mop_bucket, "Map 1 · nhà tù"),
    ("weight_bench", weight_bench, "Map 1 · sân tù"),
    ("chopping_block", chopping_block, "Map 2 · rừng"),
    ("hand_pump", hand_pump, "Map 2 · đầm / trạm"),
    ("rain_barrel", rain_barrel, "Map 3 · xóm trọ"),
    ("work_lamp", work_lamp, "Map 3 · cống"),
    ("vending_machine", vending_machine, "Map 3 · chợ đêm"),
    ("fish_crates", fish_crates, "Map 3 · cảng"),
]
# Props gốc cùng nhóm đặt cạnh để so (bảng xem)
REFS = ["Prison/Props/Dressing/bucket.png", "Yard/Props/workbench.png", "Forest/Props/log_pile.png",
        "Forest/Props/water_barrels.png", "City/Props/oil_drum_00.png", "City/Props/valve_00.png",
        "City/Props/water_cooler.png", "City/Props/crate_stack.png"]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rows = []
    for (name, fn, where), ref in zip(PROPS, REFS):
        im = fn()
        im.save(OUT / f"{name}.png")
        rows.append((name, where, im, Image.open(ENV / ref).convert("RGBA"), Path(ref).stem))
    k, pad = 3, 24   # sprite mới và props gốc cùng tỉ lệ 3× để so trực tiếp
    cell_w = 2 * 96 * k + pad + 20
    cell_h = 96 * k + 80
    cols = 4
    sheet = Image.new("RGB", (cell_w * cols + pad, cell_h * 2 + pad), (24, 32, 40))
    d = ImageDraw.Draw(sheet)
    f = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 22)
    fs = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 15)
    for n, (name, where, im, ref, ref_name) in enumerate(rows):
        cx, cy = pad + (n % cols) * cell_w, pad + (n // cols) * cell_h
        floor = cy + cell_h - 80
        d.rectangle([cx, cy, cx + cell_w - pad, floor + 6], fill=(36, 46, 56))
        big = im.resize((im.width * k, im.height * k), Image.NEAREST)
        small_ref = ref.resize((ref.width * k, ref.height * k), Image.NEAREST)
        sheet.paste(big, (cx + 8, floor - big.height), big)
        sheet.paste(small_ref, (cx + cell_w - pad - small_ref.width - 6, floor - small_ref.height), small_ref)
        d.text((cx + 6, floor + 14), name.replace("_", " "), font=f, fill=(230, 200, 120))
        d.text((cx + 6, floor + 42), f"{where} · {im.width}×{im.height} · bên phải: {ref_name} (props gốc)",
               font=fs, fill=(170, 184, 190))
    sheet.save(OUT.parent / "props_sheet.png")


if __name__ == "__main__":
    main()
