"""Map 3 (Thành phố cảng) – props ghép (kitbash) từ props/tile có sẵn sinh bằng AI.

Tránh lỗi F1 (props vẽ code phẳng, lấm tấm): mọi bề mặt dùng lại pixel thật của props Prison
(cổng, cầu dao, hòm, tủ, bàn, xe giặt, nắp thông gió, đồ lặt vặt) và tile City (tôn, gỗ, gạch, bê tông).
Chỉ đổi màu theo HLS (giữ độ sáng/texture), cắt ghép, và tô mặt khối 3/4 bằng texture có sẵn.
Viền 1 px gần đen, sáng trên-trái, alpha nhị phân, gốc đáy-giữa (pivot 0.5, 0.0625) như props.json Prison.

python3 Tools/kitbash_city_props.py      # ghi PNG + cập nhật City/Props/props.json
"""
import colorsys
import json
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

ENV = Path("Assets/BreakoutIsle/Art/Environment")
PRISON, CITY = ENV / "Prison/Props", ENV / "City/Props"
TILES = ENV / "City/Tiles"
OL = (16, 18, 28, 255)


# ---------- nguồn ----------

def prop(name):
    p = PRISON / f"{name}.png"
    return Image.open(p if p.exists() else PRISON / "Dressing" / f"{name}.png").convert("RGBA")


def tile(name):
    return Image.open(TILES / f"{name}.png").convert("RGBA")


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


# ---------- màu ----------

def hls(c):
    return colorsys.rgb_to_hls(*(v / 255 for v in c[:3]))


def rgb(h, l, s, a=255):
    return tuple(int(v * 255) for v in colorsys.hls_to_rgb(h, max(0, min(1, l)), max(0, min(1, s)))) + (a,)


def recolor(img, target, hue_from=(0.45, 0.72), sat=1.0, light=1.0, box=None, min_s=0.04):
    """Đổi sắc các pixel có hue trong `hue_from` (mặc định: slate xanh của Prison) sang hue của `target`.
    Giữ nguyên độ sáng (×light) nên texture/viền/đánh sáng của bản gốc vẫn còn."""
    th, tl, ts = hls(target)
    out = img.copy()
    px = out.load()
    x0, y0, x1, y1 = box or (0, 0, img.width, img.height)
    for y in range(y0, y1):
        for x in range(x0, x1):
            c = px[x, y]
            if c[3] == 0:
                continue
            h, l, s = hls(c)
            if l < 0.09 or s < min_s or not (hue_from[0] <= h <= hue_from[1]):
                continue
            px[x, y] = rgb(th, l * light, max(s, 0.12) * sat * (ts / 0.25 if ts else 0), c[3])
    return out


def shade(c, k):
    return tuple(min(255, int(v * k)) for v in c[:3]) + (255,)


def mix(a, b, t=0.5):
    return tuple(int(x + (y - x) * t) for x, y in zip(a[:3], b[:3])) + (255,)


# ---------- ghép ----------

def paste(dst, src, xy, box=None):
    s = src.crop(box) if box else src
    dst.alpha_composite(s, xy)


def tex(img, mask_box, texture, k=1.0, off=(0, 0), poly=None):
    """Tô vùng (rect hoặc polygon) bằng texture lặp, nhân độ sáng k."""
    m = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(m)
    d.polygon(poly, fill=255) if poly else d.rectangle(mask_box, fill=255)
    t, mp, px = texture.load(), m.load(), img.load()
    tw, th = texture.size
    for y in range(img.height):
        for x in range(img.width):
            if mp[x, y]:
                px[x, y] = shade(t[(x + off[0]) % tw, (y + off[1]) % th], k)


def box3(img, x0, yb, w, top, front, texture, top_tex=None, k_top=1.18, k_front=0.92, off=(0, 0)):
    """Khối 3/4 tô texture: mặt trên sáng, mặt trước vừa, mép trên-trái bắt sáng, mép dưới-phải tối."""
    x1, yf = x0 + w - 1, yb - front
    tex(img, (x0, yf - top, x1, yf - 1), top_tex or texture, k_top, off)
    tex(img, (x0, yf, x1, yb - 1), texture, k_front, (off[0] + 7, off[1] + 5))
    px = img.load()
    for x in range(x0, x1 + 1):
        px[x, yf - top] = shade(px[x, yf - top], 1.25)
        px[x, yf] = shade(px[x, yf], 0.62)  # gãy giữa 2 mặt
        px[x, yb - 1] = shade(px[x, yb - 1], 0.6)
    for y in range(yf - top, yb):
        px[x0, y] = shade(px[x0, y], 1.18)
        px[x1, y] = shade(px[x1, y], 0.66)
    return yf


def finish(img, rim=False):
    """Alpha nhị phân + viền 1 px gần đen quanh vùng đặc.
    rim=True: thêm 1 lớp viền tối bên trong (như props AI, vd. dumpster/laundry_cart) -> viền đậm 2 px."""
    px = img.load()
    w, h = img.size
    for y in range(h):
        for x in range(w):
            px[x, y] = px[x, y][:3] + (255,) if px[x, y][3] >= 128 else (0, 0, 0, 0)
    src = img.copy().load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] == 0 and any(0 <= x + dx < w and 0 <= y + dy < h and src[x + dx, y + dy][3]
                                         for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = OL
    if rim:
        src2 = img.copy().load()
        for y in range(h):
            for x in range(w):
                c = src2[x, y]
                if c[3] and c != OL and any(not (0 <= x + dx < w and 0 <= y + dy < h) or src2[x + dx, y + dy] == OL
                                            or src2[x + dx, y + dy][3] == 0
                                            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    px[x, y] = tuple(int(v + (t - v) * 0.62) for v, t in zip(c[:3], (24, 26, 34))) + (255,)
    return img


def clear(img, box):
    ImageDraw.Draw(img).rectangle(box, fill=(0, 0, 0, 0))


# ---------- bảng màu đích (theo art-style.md) ----------
RUST = (140, 74, 50)
MOSS = (70, 96, 84)
OLIVE = (92, 98, 70)
NAVY = (46, 54, 82)
WOOD = (112, 80, 58)
HAZARD = (186, 150, 70)
TEAL = (52, 100, 106)
RED = (150, 52, 44)
GLOW = (246, 220, 140, 255)


# ======================= MÀN 7 – KHU Ổ CHUỘT =======================

def clothesline(taken):
    """Dây phơi có bộ quần áo thường (vải lấy từ ga giường + tấm bạt xe giặt)."""
    im = canvas(96, 96)
    planks = tile("wood_planks")
    for x in (8, 85):
        tex(im, (x, 26, x + 2, 88), planks, 0.9, (0, x))
    d = ImageDraw.Draw(im)
    d.line([(10, 29), (48, 34), (86, 29)], fill=(150, 140, 120, 255))
    cart, bed = prop("laundry_cart_00"), prop("bed")
    navy, cream = cart.crop((44, 24, 76, 48)), bed.crop((38, 40, 58, 64))
    civ = recolor(navy, (78, 92, 70), (0.5, 0.75), 0.9, 1.05)  # áo khoác xanh rêu dân thường
    pants = recolor(navy, (110, 92, 72), (0.5, 0.75), 0.8, 1.1)

    def shirt(x, y, t):
        tex(im, None, t, 1.0, poly=[(x, y), (x + 16, y), (x + 21, y + 6), (x + 17, y + 9), (x + 15, y + 6),
                                       (x + 15, y + 22), (x + 1, y + 22), (x + 1, y + 6), (x - 1, y + 9), (x - 5, y + 6)])

    def trousers(x, y, t):
        tex(im, None, t, 1.0, poly=[(x, y), (x + 13, y), (x + 14, y + 26), (x + 8, y + 26), (x + 6, y + 10),
                                       (x + 5, y + 26), (x - 1, y + 26)])

    shirt(16, 32, cream)  # áo không bị lấy: giữ nguyên ở cả 2 trạng thái
    if not taken:  # bộ đồ thường (áo khoác + quần) – lấy rồi thì biến mất, chỉ còn kẹp trên dây
        shirt(40, 34, civ)
        trousers(66, 31, pants)
    for x in (22, 46, 70):
        d.rectangle([x, 30, x + 1, 35], fill=(180, 140, 72, 255))  # kẹp
    return finish(im)


def pawn_counter():
    """Quầy tiệm cầm đồ: bàn cai ngục đổi gỗ ấm, bày đồ cầm cố thay đèn/giấy."""
    im = recolor(prop("desk"), WOOD, (0.45, 0.72), 1.3, 0.95, box=(0, 52, 96, 96))
    clear(im, (14, 30, 36, 50))  # bỏ đèn bàn
    clear(im, (68, 34, 88, 50))  # bỏ chồng giấy
    im = finish_soft(im)
    paste(im, small(prop("tin_mug")), (18, 38))
    paste(im, small(recolor(prop("soap"), (180, 140, 72), (0.0, 1.0), 1.4, 1.0)), (40, 40))  # thỏi "vàng"
    paste(im, small(prop("laundry_bundle")), (68, 38))
    return finish(im)


def small(img, size=18):
    """Thu đồ lặt vặt 32 px về cỡ bày trên bàn (alpha được ép nhị phân ở finish)."""
    return img.resize((size, size), Image.BOX)


def finish_soft(img):
    """Xoá viền cũ còn treo lơ lửng sau khi cắt bớt chi tiết."""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if px[x, y][3] and sum(1 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                                   if 0 <= x + dx < img.width and 0 <= y + dy < img.height and px[x + dx, y + dy][3]) <= 1:
                px[x, y] = (0, 0, 0, 0)
    return img


# Két: đo từ props kim loại Prison (tủ đồ / cầu dao / hòm)
BRASS_D, BRASS, BRASS_L = (107, 99, 70), (151, 138, 97), (196, 182, 132)   # đồng của chốt hòm
SAFE_K = 0.82  # két gang dày, tối hơn tủ đồ một bậc


def safe(opened):
    """Màn 7 – két tiệm cầm đồ (00 đóng / 01 mở lấy tờ mật mã).

    Khối 3/4 như hộp cầu dao: mặt trên sáng, mặt trước vừa, hông phải tối, đều tô bằng pixel thật
    của tủ đồ (tông slate, vệt xước chéo). Cửa thụt có rãnh, bản lề trái, núm xoay đồng có vạch,
    tay nắm đồng, đinh tán góc, chân két. Mở: cánh quay sang trái lộ mặt trong + chốt, trong két có
    tờ mật mã (gạch nét, không chữ đọc được – art-style "Never").
    """
    im = canvas(64, 64)
    d = ImageDraw.Draw(im)
    lock = prop("locker_closed")
    plain = lock.crop((40, 46, 56, 86))            # mảng thép phẳng của tủ đồ (không khe gió, không tay nắm)
    front_t = recolor(plain, (70, 96, 112), (0.4, 0.75), 1.0, SAFE_K)
    top_t = recolor(plain.transpose(Image.Transpose.ROTATE_90), (70, 96, 112), (0.4, 0.75), 1.0, SAFE_K * 1.12)
    side_t = front_t
    x0, x1, yt, yf, yb, sd = 14, 45, 17, 25, 58, 4    # thân: trái, phải mặt trước, đỉnh, mép trên mặt trước, đáy, hông
    OLc = (16, 18, 28, 255)
    # chân két
    for fx in (x0 + 2, x1 - 3):
        d.rectangle([fx, yb, fx + 3, yb + 2], fill=(28, 34, 42, 255))
    # mặt trên (lệch phải theo hông), mặt trước, hông phải
    tex(im, None, top_t, 1.12, poly=[(x0, yf - 1), (x0 + sd, yt), (x1 + sd, yt), (x1, yf - 1)])
    tex(im, (x0, yf, x1, yb - 1), front_t, 1.0)
    tex(im, None, side_t, 0.72, poly=[(x1 + 1, yf), (x1 + sd, yt + 1), (x1 + sd, yb - sd), (x1 + 1, yb - 1)])
    d.line([(x0 + sd, yt), (x1 + sd, yt)], fill=shade(top_t.getpixel((4, 2)), 1.35))   # mép trên bắt sáng
    d.line([(x0, yf - 1), (x0 + sd, yt)], fill=shade(top_t.getpixel((4, 2)), 1.25))
    d.line([(x0, yf), (x1, yf)], fill=shade(front_t.getpixel((6, 6)), 1.25))           # gờ mặt trước
    d.line([(x0, yf), (x0, yb - 1)], fill=shade(front_t.getpixel((6, 6)), 1.15))
    d.line([(x1 + 1, yf), (x1 + 1, yb - 1)], fill=OLc)                                  # cạnh gãy trước/hông
    for rx, ry in ((x0 + 2, yf + 2), (x1 - 2, yf + 2), (x0 + 2, yb - 3), (x1 - 2, yb - 3)):
        d.point((rx, ry), fill=(124, 150, 162, 255)); d.point((rx + 1, ry + 1), fill=(30, 38, 48, 255))  # đinh tán

    dx0, dx1, dy0, dy1 = x0 + 4, x1 - 4, yf + 4, yb - 4   # ô cửa thụt
    dark_px = (14, 18, 24, 255)

    def obj_shadow(x0_, y0_, x1_, y1_):
        """Bóng tiếp xúc: 1 px tối dưới đáy + 1 px lệch phải (sáng trên-trái)."""
        d.line([(x0_ + 1, y1_ + 1), (x1_ + 1, y1_ + 1)], fill=dark_px)
        d.line([(x1_ + 1, y0_ + 1), (x1_ + 1, y1_ + 1)], fill=dark_px)

    if not opened:
        d.rectangle([dx0 - 1, dy0 - 1, dx1 + 1, dy1 + 1], outline=(22, 28, 36, 255))     # rãnh cửa
        tex(im, (dx0, dy0, dx1, dy1), front_t, 1.08, (5, 9))
        d.line([(dx0, dy0), (dx1, dy0)], fill=shade(front_t.getpixel((6, 6)), 1.3))
        d.line([(dx0, dy0), (dx0, dy1)], fill=shade(front_t.getpixel((6, 6)), 1.2))
        d.line([(dx0, dy1), (dx1, dy1)], fill=shade(front_t.getpixel((6, 6)), 0.6))
        d.line([(dx1, dy0), (dx1, dy1)], fill=shade(front_t.getpixel((6, 6)), 0.7))
        for hy in (dy0 + 3, dy1 - 6):                                                    # bản lề trái
            d.rectangle([dx0 - 3, hy, dx0 - 1, hy + 3], fill=(40, 50, 60, 255), outline=OLc)
            d.point((dx0 - 2, hy + 1), fill=(110, 134, 146, 255))
        # Núm + tay cầm theo cách đánh khối của trục van valve_00: mỗi pixel tô theo hướng pháp tuyến
        # so với nguồn sáng trên-trái, lượng tử 4 bậc + cụm điểm sáng 2 px (không dùng nét cung mảnh).
        import math
        LX, LY = -0.6, -0.8
        STEEL4 = [(34, 44, 54), (58, 74, 86), (88, 110, 122), (128, 150, 160)]       # thép slate tối -> sáng
        BRASS4 = [(84, 76, 52), BRASS_D, BRASS, BRASS_L]
        SPEC = (226, 222, 196, 255)

        def dome(cx0, cy0, rad, ramp, spec=True, ring=False):
            for yy in range(cy0 - rad, cy0 + rad + 1):
                for xx in range(cx0 - rad, cx0 + rad + 1):
                    nx, ny = (xx - cx0) / (rad + 0.5), (yy - cy0) / (rad + 0.5)
                    rr = nx * nx + ny * ny
                    if rr > 1:
                        continue
                    lit = ((nx * LX + ny * LY) * 0.55 + 0.4 if ring              # vòng phẳng: chỉ theo hướng sáng
                           else (nx * LX + ny * LY) * 0.75 + (1 - rr) * 0.45)   # vòm: giữa sáng + lệch trên-trái
                    idx = 0 if lit < 0.05 else 1 if lit < 0.3 else 2 if lit < 0.6 else 3
                    px_[xx, yy] = ramp[idx] + (255,)
            if spec:
                sx, sy = cx0 - max(1, rad // 2), cy0 - max(1, rad // 2)
                px_[sx, sy] = SPEC
                if rad >= 3:
                    px_[sx + 1, sy] = SPEC

        px_ = im.load()
        kx, ky = dx0 + 7, (dy0 + dy1) // 2 - 1                                          # núm mật mã (cỡ ngoài r6)
        d.ellipse([kx - 5, ky - 4, kx + 7, ky + 7], fill=(28, 36, 46, 255))              # bóng đổ dưới-phải
        d.ellipse([kx - 6, ky - 6, kx + 6, ky + 6], fill=OLc)                             # viền ngoài
        dome(kx, ky, 5, STEEL4, spec=False, ring=True)                                    # vành thép
        d.ellipse([kx - 4, ky - 4, kx + 4, ky + 4], fill=OLc)                             # rãnh giữa vành và núm
        dome(kx, ky, 3, BRASS4)                                                           # mặt núm đồng (~ nửa núm)
        px_[kx, ky - 5] = BRASS_L + (255,)                                                # dấu chỉ trên vành
        # Tay nắm (theo tay gạt cầu dao breaker_00): trục tròn có điểm sáng, vòng cổ sáng,
        # thân thép 2 px (cột sáng | cột khuất), đầu cầm đồng có khía + đầu bo tròn, bóng đổ xuống cửa.
        hx, hy = dx1 - 3, ky - 1
        SH = (28, 36, 46, 255)
        d.ellipse([hx - 1, hy - 1, hx + 3, hy + 3], fill=SH)                             # bóng trục
        d.ellipse([hx - 2, hy - 2, hx + 2, hy + 2], fill=OLc)                             # trục
        dome(hx, hy, 1, STEEL4, spec=False)
        px_[hx - 1, hy - 1] = SPEC                                                        # điểm sáng trục
        bx, by0, by1 = hx, hy + 2, hy + 8                                                 # thân cần (x = bx..bx+1)
        d.rectangle([bx - 1, by0, bx + 2, by1 + 3], fill=OLc)
        px_[bx, by0], px_[bx + 1, by0] = STEEL4[3] + (255,), STEEL4[2] + (255,)           # vòng cổ sáng
        for yy in range(by0 + 1, by1):
            px_[bx, yy], px_[bx + 1, yy] = STEEL4[2] + (255,), STEEL4[1] + (255,)
        px_[bx, by0 + 2] = STEEL4[3] + (255,)                                             # vệt bóng dọc thân
        for yy, (cl, cr) in zip(range(by1, by1 + 3), ((BRASS_L, BRASS), (BRASS_D, (84, 76, 52)), (BRASS, BRASS_D))):
            px_[bx, yy], px_[bx + 1, yy] = cl + (255,), cr + (255,)                     # đầu cầm đồng + 1 khía tối
        px_[bx - 1, by1 + 3] = (0, 0, 0, 0)                                               # bo tròn 2 góc đầu cầm
        px_[bx + 2, by1 + 3] = (0, 0, 0, 0)
        d.line([(bx + 3, by0 + 1), (bx + 3, by1 + 2)], fill=SH)                          # bóng cần trên mặt cửa
        d.line([(bx, by1 + 4), (bx + 2, by1 + 4)], fill=SH)
    else:
        # ---- lòng két 3/4: vách trái khuất, vách phải đón sáng, sàn/kệ sáng hơn vách sau ----
        BACK, LWALL, RWALL, FLOOR = (24, 30, 38, 255), (17, 21, 28, 255), (36, 44, 54, 255), (46, 56, 66, 255)
        d.rectangle([dx0 - 1, dy0 - 1, dx1 + 1, dy1 + 1], fill=(12, 15, 20, 255))
        sh = (dy0 + dy1) // 2 + 1                     # mép trước kệ
        depth = 3                                     # chiều sâu nhìn thấy của sàn/kệ
        for top, bot in ((dy0, sh - 1), (sh + 2, dy1)):
            d.polygon([(dx0, top), (dx0 + depth, top + 1), (dx0 + depth, bot - depth), (dx0, bot)], fill=LWALL)
            d.polygon([(dx1, top), (dx1 - depth, top + 1), (dx1 - depth, bot - depth), (dx1, bot)], fill=RWALL)
            d.rectangle([dx0 + depth, top + 1, dx1 - depth, bot - depth], fill=BACK)
            d.polygon([(dx0, bot), (dx0 + depth, bot - depth), (dx1 - depth, bot - depth), (dx1, bot)], fill=FLOOR)
            d.line([(dx0 + depth, bot - depth), (dx1 - depth, bot - depth)], fill=(30, 36, 44, 255))   # góc sàn-vách
        d.line([(dx0, sh), (dx1, sh)], fill=(92, 114, 126, 255))                    # mặt trước kệ: mép sáng
        d.line([(dx0, sh + 1), (dx1, sh + 1)], fill=(52, 64, 74, 255))
        # ---- kệ trên: 2 xấp tiền + đồng hồ quả quýt ----
        fy = sh - 1                                   # mặt kệ (đáy đồ vật)
        for bx, by in ((dx0 + 5, fy - 2), (dx0 + 5, fy - 4)):     # xấp tiền chồng nhau
            d.rectangle([bx, by, bx + 6, by + 1], fill=(96, 112, 84, 255), outline=None)
            d.line([(bx, by), (bx + 6, by)], fill=(132, 146, 110, 255))
            d.line([(bx + 3, by), (bx + 3, by + 1)], fill=(206, 196, 164, 255))   # đai giấy
        d.rectangle([dx0 + 4, fy - 5, dx0 + 12, fy], outline=(20, 26, 22, 255))      # viền khối tiền
        obj_shadow(dx0 + 4, fy - 5, dx0 + 12, fy)
        wx, wy = dx1 - 8, fy - 2                                                    # đồng hồ quả quýt nằm nghiêng
        d.ellipse([wx - 2, wy - 2, wx + 2, wy + 1], fill=BRASS + (255,), outline=(46, 40, 28, 255))
        d.point((wx - 1, wy - 1), fill=BRASS_L + (255,)); d.point((wx, wy - 1), fill=(220, 214, 190, 255))
        d.line([(wx + 3, wy), (wx + 5, wy + 1)], fill=BRASS_D + (255,))             # dây đồng hồ
        obj_shadow(wx - 2, wy - 2, wx + 2, wy + 1)
        # ---- sàn dưới: tờ mật mã gấp nằm phẳng + hộp trang sức + mấy đồng xu ----
        gy = dy1 - 1                                  # mặt sàn két
        nx0, ny0 = dx0 + 4, gy - 4
        d.polygon([(nx0, ny0 + 1), (nx0 + 9, ny0), (nx0 + 11, ny0 + 3), (nx0 + 1, ny0 + 4)],
                  fill=(214, 204, 176, 255), outline=(70, 60, 44, 255))              # giấy nằm phẳng (dẹt theo 3/4)
        d.line([(nx0 + 5, ny0 + 1), (nx0 + 6, ny0 + 3)], fill=(174, 162, 134, 255))   # nếp gấp
        d.line([(nx0 + 6, ny0 + 1), (nx0 + 9, ny0 + 1)], fill=(232, 224, 200, 255))   # nửa giấy hơi vểnh bắt sáng
        for lx in (nx0 + 2, nx0 + 7):
            d.point((lx, ny0 + 2), fill=(120, 60, 50, 255)); d.point((lx + 1, ny0 + 2), fill=(120, 60, 50, 255))
        d.line([(nx0 + 2, ny0 + 5), (nx0 + 11, ny0 + 4)], fill=dark_px)             # bóng dưới tờ giấy
        jx, jy = dx1 - 9, gy                          # hộp trang sức nhung đỏ (khối 3/4 nhỏ)
        d.rectangle([jx, jy - 3, jx + 5, jy], fill=(98, 34, 38, 255))               # mặt trước
        d.rectangle([jx, jy - 5, jx + 5, jy - 4], fill=(140, 52, 56, 255))          # mặt trên nắp
        d.line([(jx, jy - 5), (jx + 5, jy - 5)], fill=(170, 72, 74, 255))
        d.line([(jx, jy - 3), (jx + 5, jy - 3)], fill=(60, 20, 24, 255))            # khe nắp
        d.point((jx + 2, jy - 2), fill=BRASS_L + (255,)); d.point((jx + 3, jy - 2), fill=BRASS + (255,))  # khoá đồng
        d.rectangle([jx - 1, jy - 6, jx + 6, jy + 1], outline=(30, 12, 16, 255))
        obj_shadow(jx - 1, jy - 6, jx + 6, jy + 1)
        for cxn, cyn in ((dx1 - 13, gy - 1), (dx1 - 12, gy - 3), (dx0 + 14, gy - 1)):     # đồng xu
            d.line([(cxn, cyn), (cxn + 1, cyn)], fill=BRASS + (255,))
            d.point((cxn, cyn), fill=BRASS_L + (255,)); d.point((cxn + 2, cyn), fill=dark_px)
        # ---- cánh cửa quay ~110° sang trái: mặt trong, bề dày, 3 chốt thép, hộp cơ khí có vít ----
        ex = dx0 - 2
        tex(im, None, front_t, 0.8, (3, 3), poly=[(ex, dy0 - 1), (ex - 9, dy0 + 3), (ex - 9, dy1 + 5), (ex, dy1 + 1)])
        d.line([(ex, dy0 - 1), (ex, dy1 + 1)], fill=shade(front_t.getpixel((6, 6)), 0.55))      # bề dày cánh
        d.line([(ex - 9, dy0 + 3), (ex - 9, dy1 + 5)], fill=shade(front_t.getpixel((6, 6)), 1.3))
        for by in (dy0 + 6, (dy0 + dy1) // 2 + 2, dy1 - 1):
            d.rectangle([ex - 12, by, ex - 10, by + 1], fill=(150, 160, 166, 255))              # chốt thép thò ra
            d.point((ex - 12, by), fill=(196, 204, 208, 255))
            d.line([(ex - 12, by + 2), (ex - 10, by + 2)], fill=dark_px)
        d.rectangle([ex - 7, dy0 + 7, ex - 3, dy1 - 3], fill=shade(front_t.getpixel((6, 6)), 0.65),
                    outline=(26, 32, 40, 255))                                                    # nắp hộp cơ khí
        for sy in (dy0 + 8, dy1 - 4):
            d.point((ex - 6, sy), fill=(140, 160, 170, 255)); d.point((ex - 4, sy), fill=(140, 160, 170, 255))
        d.line([(ex - 6, (dy0 + dy1) // 2), (ex - 4, (dy0 + dy1) // 2 + 1)], fill=(80, 96, 106, 255))
    return finish(im)


def dumpster():
    """Thùng rác lớn – nơi ẩn nấp: thân xe giặt đổi xanh rêu, tấm bạt thay bằng nắp kim loại."""
    cart = prop("laundry_cart_00")
    im = recolor(cart, MOSS, (0.4, 0.75), 1.2, 0.9)
    clear(im, (0, 0, 95, 57))
    lid = recolor(cart.crop((12, 60, 84, 76)), MOSS, (0.4, 0.75), 1.2, 1.15)
    paste(im, lid, (12, 42))
    d = ImageDraw.Draw(im)
    d.line([(12, 42), (83, 42)], fill=(130, 160, 140, 255))
    d.line([(48, 42), (48, 61)], fill=(24, 34, 30, 255))
    d.rectangle([20, 66, 32, 71], fill=(160, 130, 64, 255))  # dải cảnh báo
    d.line([(20, 71), (32, 66)], fill=(30, 30, 30, 255))
    return finish(im)


# Gỗ + đai sắt đo từ hòm chest_00: gỗ nâu xám bạc, đai slate có mép sáng
CHEST_WOOD = (100, 90, 84)
BAND = [(30, 43, 53), (52, 70, 80), (77, 98, 108), (112, 136, 146)]   # đai sắt tối -> sáng


def soften(img, k=0.45):
    """Kéo texture về màu trung bình (giảm nhiễu lấm tấm – art-style 'low-noise')."""
    out = img.copy()
    px = out.load()
    cs = [px[x, y] for y in range(img.height) for x in range(img.width)]
    m = [sum(c[i] for c in cs) / len(cs) for i in range(3)]
    for y in range(img.height):
        for x in range(img.width):
            c = px[x, y]
            px[x, y] = tuple(int(c[i] + (m[i] - c[i]) * k) for i in range(3)) + (255,)
    return out


def crate(im, x0, yb, w, top, front, seed):
    """Một thùng gỗ 3/4 kiểu hòm chest_00: ván gỗ nâu xám (texture đã làm dịu), khung ván viền và
    nẹp chéo là các tấm ván riêng (mép sáng / mép tối / đinh), ke góc sắt slate có đinh tán."""
    wood = soften(recolor(tile("wood_planks"), CHEST_WOOD, (0.0, 1.0), 1.5, 1.0), 0.4)
    yf = box3(im, x0, yb, w, top, front, wood, off=(seed * 7, seed * 5), k_top=1.25, k_front=0.92)
    px = im.load()
    x1 = x0 + w - 1
    wt = wood.load()

    def put(x, y, c):
        if 0 <= x < im.width and 0 <= y < im.height and px[x, y][3]:
            px[x, y] = c if len(c) == 4 else c + (255,)

    def board_px(x, y, k):
        put(x, y, shade(wt[(x + seed * 3) % 32, (y * 3) % 32], k))

    # khung ván viền mặt trước (3 px): trên/dưới rồi trái/phải, mỗi tấm: sáng | vừa | tối
    for x in range(x0 + 1, x1):
        for j, k in enumerate((1.35, 1.15, 0.7)):
            board_px(x, yf + 1 + j, k)                         # ván ngang trên
            board_px(x, yb - 4 + j, (1.25, 1.05, 0.62)[j])     # ván ngang dưới
    for y in range(yf + 1, yb - 1):
        for j, k in enumerate((1.3, 1.1, 0.68)):
            board_px(x0 + 1 + j, y, k)                         # ván đứng trái
        for j, k in enumerate((1.05, 0.9, 0.62)):
            board_px(x1 - 3 + j, y, k)                         # ván đứng phải (khuất sáng)
    # nẹp chéo 3 px từ góc dưới-trái lên góc trên-phải bên trong khung
    ix0, iy0, ix1, iy1 = x0 + 4, yf + 4, x1 - 4, yb - 5
    n = max(ix1 - ix0, 1)
    for i in range(n + 1):
        x = ix0 + i
        y = round(iy1 - (iy1 - iy0) * i / n)
        for j, k in enumerate((1.38, 1.15, 0.95)):
            board_px(x, y - 1 + j, k)
        put(x, y + 2, shade(px[x, y + 2], 0.55))               # bóng nẹp đổ xuống
    # đinh ở 2 đầu nẹp và giữa các ván khung
    for nx, ny in ((ix0, iy1), (ix1, iy0), (x0 + 2, yf + 2), (x1 - 2, yf + 2), (x0 + 2, yb - 3), (x1 - 2, yb - 3)):
        put(nx, ny, BAND[3]); put(nx + 1, ny + 1, BAND[0])
    # mặt trên: 2 khe ván, mép trước sáng
    for x in range(x0 + 1, x1):
        for yy in (yf - top + 2, yf - 3):
            put(x, yy, shade(px[x, yy], 0.62))
    # ke góc sắt chữ L ở 2 góc trên mặt trước (giống đai sắt của hòm)
    for cx_, sx in ((x0, 1), (x1, -1)):
        for k in range(4):
            put(cx_ + sx * k, yf, BAND[2]); put(cx_ + sx * k, yf + 1, BAND[1])
            put(cx_, yf + k, BAND[2] if sx > 0 else BAND[1])
        put(cx_ + sx, yf + 1, BAND[3])
    return yf


def crate_stack():
    """Chồng thùng gỗ (cản tầm nhìn): 2 thùng dưới + 1 thùng trên, tông gỗ/đai của hòm chest_00."""
    im = canvas(64, 64)
    import random
    rnd = random.Random(7)
    boxes = [(5, 60, 27, 7, 19, 1), (32, 60, 27, 7, 19, 2), (18, 34, 26, 7, 18, 3)]
    yfs = [crate(im, *b_) for b_ in boxes]
    px = im.load()
    d = ImageDraw.Draw(im)

    def put(x, y, c):
        if 0 <= x < 64 and 0 <= y < 64 and px[x, y][3]:
            px[x, y] = c if len(c) == 4 else c + (255,)

    for (x0, yb, w, top, front, _), yf in zip(boxes, yfs):
        x1 = x0 + w - 1
        for _ in range(2):                                   # mắt gỗ: lõi tối + viền sáng dưới-phải
            kx, ky = rnd.randint(x0 + 5, x1 - 6), rnd.randint(yf + 5, yb - 7)
            put(kx, ky, (44, 36, 32)); put(kx + 1, ky, (54, 44, 38)); put(kx + 1, ky + 1, (140, 126, 112))
        for x in range(x0 + 1, x1):                          # đất/rêu bám chân thùng (2 hàng, loang)
            if rnd.random() < 0.7:
                put(x, yb - 2, shade(mix(px[x, yb - 2], (52, 60, 44)), 0.85))
            if rnd.random() < 0.35:
                put(x, yb - 3, mix(px[x, yb - 3], (60, 66, 48)))
        for nx in (x0 + 2, x1 - 2):                          # vệt gỉ chảy dưới đinh
            for k in range(2, 2 + rnd.randint(2, 4)):
                put(nx, yf + 2 + k, mix(px[nx, yf + 2 + k], (110, 68, 44)))

    # ký hiệu stencil "hướng lên" (2 mũi tên trên 1 gạch) trên thùng dưới-trái, sơn phai, mòn
    paint = (176, 158, 120)
    sx, sy = 13, 46
    for ax in (sx, sx + 6):
        for k in range(3):
            for xx in (ax - k, ax + k):
                if rnd.random() > 0.15:
                    put(xx, sy + k, mix(px[xx, sy + k], paint, 0.7))
        for yy in range(sy + 2, sy + 7):
            if rnd.random() > 0.15:
                put(ax, yy, mix(px[ax, yy], paint, 0.7))
    for xx in range(sx - 2, sx + 9):
        if rnd.random() > 0.2:
            put(xx, sy + 8, mix(px[xx, sy + 8], paint, 0.7))

    # nhãn vận chuyển giấy trên thùng dưới-phải: rách 1 góc, 2 dòng gạch (không chữ), ghim
    lx, ly = 40, 46
    d.rectangle([lx, ly, lx + 8, ly + 6], fill=(196, 186, 156, 255), outline=(70, 60, 44, 255))
    d.line([(lx + 1, ly + 1), (lx + 7, ly + 1)], fill=(222, 214, 188, 255))
    for yy, ln in ((ly + 3, 5), (ly + 5, 3)):
        d.line([(lx + 2, yy), (lx + 1 + ln, yy)], fill=(96, 84, 66, 255))
    px[lx + 8, ly + 6] = (0, 0, 0, 0); px[lx + 7, ly + 6] = (70, 60, 44, 255)  # góc rách
    px[lx + 4, ly] = (150, 160, 166, 255)                                        # ghim

    # bao tải đặt trên mặt thùng dưới-phải (phần không bị thùng trên che): đồ giặt đổi màu bố
    sack = recolor(prop("laundry_bundle"), (128, 108, 78), (0.0, 1.0), 0.8, 1.0).resize((18, 18), Image.BOX)
    im.alpha_composite(sack, (42, 23))
    return finish(im, rim=True)


def oil_drum(color):
    """Thùng phuy theo cách dựng hình trụ của bucket/tin_mug.

    Thân: dải 5 bậc dựng từ màu thùng, tô theo pháp tuyến từng cột (vệt sáng ~1/4 trái, tối dần
    sang phải), texture chỉ giữ biên độ rất nhẹ. 2 đai nổi CONG theo nửa dưới elip; đáy cong.
    Nắp cùng tâm/bề rộng với thân: vành ngoài sáng, lòng lõm vừa, gờ trong tối phía trên (khuất)
    sáng phía dưới (đón sáng), nút xả + nút thông hơi.
    """
    import math
    import random
    im = canvas(64, 64)
    px = im.load()
    cx, w, yb, h, ry = 32, 24, 60, 28, 5
    x0, rx = cx - w // 2, w / 2
    h_, l_, s_ = hls(color)
    s_, l_ = s_ * 0.6, l_ - 0.06                            # trầm & bớt bão hoà theo bảng màu đêm của game
    R = [rgb(h_, l_ + dl, s_)[:3] + (255,) for dl in (-0.12, -0.06, 0.0, 0.07, 0.14)]   # tối -> sáng
    tex_ = tile("corrugated_wall").convert("L").load()
    ytop = yb - h

    def ell(x, r=rx, e=ry):
        u = (x + 0.5 - cx) / r
        return e * math.sqrt(max(0.0, 1 - u * u)) if abs(u) <= 1 else -1

    def lvl(x):
        u = (x + 0.5 - cx) / rx
        return 4 if -0.62 < u < -0.36 else 3 if u < -0.08 else 2 if u < 0.38 else 1 if u < 0.72 else 0

    import random
    grnd = random.Random(sum(color))
    gg = [[grnd.random() for _ in range(12)] for _ in range(12)]

    def grime(x, y):                                        # nhiễu giá trị nội suy 4 px -> mảng loang, không lặp hình
        gx, gy = x / 4, y / 3
        ix, iy = int(gx), int(gy)
        fx, fy = gx - ix, gy - iy
        v = lambda a, b: gg[b % 12][a % 12]
        top = v(ix, iy) * (1 - fx) + v(ix + 1, iy) * fx
        bot_ = v(ix, iy + 1) * (1 - fx) + v(ix + 1, iy + 1) * fx
        return top * (1 - fy) + bot_ * fy > 0.68

    def jit(c, x, y):                                       # nhiễu texture biên độ nhỏ
        j = (tex_[x % 32, (y * 2) % 32] - 128) // 28
        return tuple(max(0, min(255, v + j)) for v in c[:3]) + (255,)

    for x in range(x0, x0 + w):
        e = ell(x)
        bot = yb - 1 - ry + round(e)
        for y in range(ytop, bot + 1):
            px[x, y] = jit(R[max(0, lvl(x) - 1) if grime(x, y) else lvl(x)], x, y)   # mảng bẩn/gỉ loang
        for band_y in (ytop + h // 3 + 1, ytop + 2 * h // 3 + 1):   # đai cong theo elip
            yy = band_y + round(e)
            px[x, yy - 1] = R[min(4, lvl(x) + 1)]
            px[x, yy] = R[min(4, lvl(x) + 1)] if lvl(x) >= 3 else R[lvl(x)]
            px[x, yy + 1] = R[max(0, lvl(x) - 2)]
        px[x, bot] = R[0]
    # nắp
    for x in range(x0, x0 + w):
        e = ell(x)
        for y in range(ytop - round(e), ytop + round(e) + 1):
            px[x, y] = R[4]                                 # vành ngoài sáng
        ei = ell(x, rx - 2, ry - 1.4)
        if ei >= 0:
            for y in range(ytop - round(ei), ytop + round(ei) + 1):
                px[x, y] = R[1]                             # lòng lõm (tối hơn vành)
            px[x, ytop - round(ei)] = R[0]                  # gờ trong khuất sáng (phía trên)
            px[x, ytop + round(ei)] = R[3]                  # gờ trong đón sáng (phía dưới)
        px[x, ytop + round(e)] = R[1]                       # mép trước nắp gặp thân
    bx, by = cx + 4, ytop - 1                               # nút xả
    for dx, dy, c in ((0, 0, (40, 46, 52)), (1, 0, (40, 46, 52)), (2, 0, (40, 46, 52)), (0, -1, (170, 176, 180)),
                      (1, -1, (140, 146, 150)), (2, -1, (110, 116, 120))):
        px[bx + dx, by + dy] = c + (255,)
    px[cx - 6, ytop + 1] = (40, 46, 52, 255)               # nút thông hơi
    px[cx - 6, ytop] = (150, 156, 160, 255)

    rust = (112, 64, 40)
    grnd2 = random.Random(sum(color) + 1)
    for _ in range(4):                                      # vệt gỉ chảy từ vành nắp xuống thân
        x = grnd2.randint(x0 + 2, x0 + w - 3)
        y0_ = ytop + round(ell(x)) + 1
        for k in range(grnd2.randint(3, 8)):
            if y0_ + k < yb - 2:
                px[x, y0_ + k] = mix(px[x, y0_ + k], rust, 0.55 if k < 3 else 0.35)
    # vết móp phía dưới-phải: mép trên tối (khuất), mép dưới sáng (đón sáng)
    mx, my = cx + 5, yb - 12
    for k in range(3):
        px[mx + k, my] = R[0]; px[mx + k, my + 1] = R[3]
    px[mx + 3, my + 1] = R[2]

    d = ImageDraw.Draw(im)
    if color[0] > color[2]:                                 # thùng đỏ: nhãn cảnh báo hình thoi đã phai
        lx, ly = cx - 3, ytop + h // 3 + 5
        d.polygon([(lx, ly - 4), (lx + 4, ly), (lx, ly + 4), (lx - 4, ly)], fill=(176, 150, 84, 255), outline=(40, 34, 26, 255))
        px[lx - 1, ly - 2] = (206, 182, 112, 255); px[lx - 2, ly - 1] = (206, 182, 112, 255)   # mép sáng trên-trái
        for dx_, dy_ in ((0, -1), (0, 0), (-1, 1), (1, 1), (0, 1)):                            # biểu tượng ngọn lửa đơn giản
            px[lx + dx_, ly + dy_] = (52, 40, 30, 255)
        px[lx + 3, ly + 1] = mix(px[lx + 3, ly + 1], R[1])                                     # mòn góc nhãn
    else:                                                    # thùng teal: dải sơn phai cong theo thân + giẻ trên nắp
        for x in range(x0 + 1, x0 + w - 1):
            yy = ytop + h // 2 + round(ell(x))
            for j in (0, 1):
                if grnd2.random() > 0.18:
                    px[x, yy + j] = mix(px[x, yy + j], (190, 184, 160), 0.55 if lvl(x) >= 2 else 0.35)
        rag = recolor(prop("rag"), (150, 132, 100), (0.0, 1.0), 0.7, 0.95).resize((14, 14), Image.BOX)
        im.alpha_composite(rag, (x0 - 1, ytop - 7))
    return finish(im, rim=True)


# ======================= MÀN 8 – CỐNG NGẦM =======================

# Song sắt: đo từ song cổng Prison gate_00 (viền trái, sáng, giữa, khuất, viền phải; mép trên thanh ngang)
BAR_OLL, BAR_HI, BAR_MID, BAR_SH, BAR_OLR, BAR_TOP = (
    (20, 28, 32), (65, 94, 108), (60, 87, 102), (50, 75, 88), (16, 24, 36), (90, 116, 130))
BAR_DAMP = 0.80  # sắt trong cống ẩm, tối hơn cổng nhà tù hai bậc
# Rêu: lượng tử 5 màu từ pixel rêu của tile sewer_wall (sáng -> tối)
MOSS_PAL = [(106, 111, 88), (78, 86, 65), (63, 71, 52), (47, 56, 42), (41, 49, 37)]


def sewer_barrier(i):
    """Màn 8 – cửa chắn cống (4 frame: cửa nhỏ mở dần sau khi gạt đúng 3 van).

    Miệng ống tròn đủ lớn để đi bộ vào: vành đá lấy texture sewer_wall (rêu thật của tile),
    đánh sáng theo góc từ trên-trái, lượng tử 4 bậc (không gradient mượt). Lòng ống tối dần theo bậc,
    đáy có nước cống. Song sắt (đo từ gate_00) có rêu bám; cửa nhỏ bản lề trái, khoá đồng bên phải.
    """
    import math
    import random
    im = canvas(96, 96)
    px = im.load()
    stone, water = tile("sewer_wall").load(), tile("sewer_water").load()
    cx, cy, R, r = 48, 50, 40, 31          # tâm, bán kính ngoài/trong
    floor = 89                              # đáy canvas = mặt sàn cống
    water_y = cy + 22                       # mực nước trong lòng ống

    def lit(ang):  # hướng sáng trên-trái (225° trong hệ y hướng xuống)
        v = math.cos(ang - math.radians(225))
        return 1.22 if v > 0.55 else 1.0 if v > -0.1 else 0.82 if v > -0.6 else 0.66

    for y in range(96):
        for x in range(96):
            if y > floor:
                continue
            dx, dy = x - cx, y - cy
            d = math.hypot(dx, dy)
            ang = math.atan2(dy, dx)
            if r <= d <= R:  # vành đá
                k = lit(ang)
                if d > R - 1.2:
                    k *= 1.15  # mép ngoài bắt sáng
                if d < r + 4:  # mặt trong thành ống: phía dưới-phải đón sáng, trên-trái khuất
                    k = 2.0 - lit(ang) - 0.2
                seg = int((math.degrees(ang) + 360) / 30) % 12
                if abs(((math.degrees(ang) + 360) % 30) - 15) > 14 and d > r + 4:
                    k *= 0.55  # mạch giữa các khối đá vòm
                px[x, y] = shade(stone[(x + seg * 7) % 32, y % 32], k)
            elif d < r:  # lòng ống, tối dần theo bậc
                f = d / r
                c = (40, 52, 54, 255) if f > 0.82 else (28, 36, 40, 255) if f > 0.55 else (16, 22, 26, 255)
                if y >= water_y:
                    c = shade(water[x % 32, y % 32], 0.62 if f > 0.55 else 0.45)
                    if y == water_y:
                        c = shade(c, 1.5)  # vệt sáng mặt nước
                px[x, y] = c


    rnd = random.Random(8)
    # Bố cục đối xứng qua cx: song đứng tâm cx±5±10k; song cx±15 làm 2 trụ ô cửa.
    door_y = 46                                 # đỉnh ô cửa (ngay dưới thanh ngang thứ 3)
    centers = [cx + o for o in (-25, -15, -5, 5, 15, 25)]
    # rằn ri: mảng xám (value noise 5 px, nội suy) chứ không lấm tấm từng pixel
    crnd = random.Random(21)
    grid = [[crnd.random() for _ in range(16)] for _ in range(16)]

    def camo(x, y):
        gx, gy = x / 5, y / 5
        x0, y0 = int(gx), int(gy)
        fx, fy = gx - x0, gy - y0
        v = lambda a, b: grid[b % 16][a % 16]
        top = v(x0, y0) * (1 - fx) + v(x0 + 1, y0) * fx
        bot = v(x0, y0 + 1) * (1 - fx) + v(x0 + 1, y0 + 1) * fx
        return top * (1 - fy) + bot * fy > 0.58
    vbars, hbars = set(), set()  # pixel thuộc thanh đứng / thanh ngang (để đổ bóng, mọc rêu)

    def inside(x, y):
        return math.hypot(x - cx, y - cy) < r and y <= floor

    def iron(c, outline=False, x=0, y=0):
        if outline:
            return c + (255,)
        j = rnd.choice((-4, 0, 0, 0, 3)) if rnd.random() < 0.35 else 0  # nhiễu thấp như bản gốc
        c = tuple(v * BAR_DAMP for v in c)
        if camo(x, y):  # mảng xám nhạt hơn một chút, vẫn giữ bậc sáng/khuất của profile
            g = sum(c) / 3
            c = tuple((v * 0.25 + g * 0.75) * 1.28 + 6 for v in c)
        return tuple(max(0, min(255, int(v) + j)) for v in c) + (255,)

    VPROF = {3: (BAR_OLL, BAR_HI, BAR_OLR), 5: (BAR_OLL, BAR_HI, BAR_MID, BAR_SH, BAR_OLR),
             7: (BAR_OLL, BAR_HI, BAR_HI, BAR_MID, BAR_MID, BAR_SH, BAR_OLR)}
    HPROF = {4: (BAR_OLR, BAR_TOP, BAR_SH, BAR_OLR), 5: (BAR_OLR, BAR_TOP, BAR_HI, BAR_SH, BAR_OLR)}

    def vbar(xc, y0, y1, w=5):
        """Thanh đứng tâm xc (độ rộng lẻ để tâm đúng 1 pixel -> đối xứng)."""
        prof = VPROF[w]
        x = xc - w // 2
        for y in range(y0, y1 + 1):
            for j, c in enumerate(prof):
                if inside(x + j, y):
                    px[x + j, y] = iron(c, j in (0, w - 1), x + j, y)
                    vbars.add((x + j, y))

    def hbar(x0, x1, y, h=5):
        prof = HPROF[h]
        for x in range(x0, x1 + 1):
            for j, c in enumerate(prof):
                if inside(x, y + j):
                    px[x, y + j] = iron(c, j in (0, h - 1), x, y + j)
                    hbars.add((x, y + j))
        for x in range(x0, x1 + 1):  # bóng đổ xuống thanh đứng ngay dưới (sáng từ trên)
            for k in (0, 1):
                if (x, y + h + k) in vbars and (x, y + h + k) not in hbars:
                    px[x, y + h + k] = shade(px[x, y + h + k], 0.68)

    def rivets(y, xs):
        for x in xs:
            if inside(x, y + 1):
                px[x, y + 1] = (112, 138, 150, 255)
                px[x, y + 2] = shade(px[x, y + 2], 0.7)

    def moss(x0, y0, w, h, hang=False):
        """Mảng rêu bám trên sắt: đỉnh sáng, đáy tối, cột trái sáng hơn (nguồn sáng trên-trái)."""
        for x in range(x0, x0 + w):
            if hang:  # đệm rêu liền trên mép thanh ngang: giữa dày, hai đầu mỏng
                core = abs(x - (x0 + (w - 1) / 2)) < w / 3
                top, hh = (y0 - 1, h) if core else (y0, h - 1)
            else:
                top = y0 + rnd.randint(-1, 1)
                hh = max(1, h - abs(x - (x0 + w // 2)) - rnd.randint(0, 1))
            for y in range(top, top + hh):
                if not inside(x, y) or ((x, y) not in vbars and (x, y) not in hbars and not hang):
                    continue
                t = (y - top) / max(1, hh - 1)
                idx = 0 if t == 0 and y == top else 1 if t < 0.35 else 2 if t < 0.7 else 3
                if x == x0 + w - 1:
                    idx = min(4, idx + 1)
                px[x, y] = MOSS_PAL[idx] + (255,)

    def drip(x, y, n):
        for k in range(n):
            if inside(x, y + k):
                px[x, y + k] = MOSS_PAL[2 if k < n - 1 else 4] + (255,)

    # --- thanh ngang: cách đều 9 px; 3 thanh trên chạy suốt, các thanh dưới bị ô cửa cắt ---
    step = 9
    top_rows = (cy - 27, cy - 18, cy - 9)
    low_rows = tuple(range(top_rows[-1] + step, cy + r, step))
    jl, jr = cx - 15, cx + 15                   # 2 song làm trụ hai bên ô cửa (song thường, 5 px)
    # --- song đứng: 2 song giữa dừng trên đầu cửa ---
    for xc in centers:
        vbar(xc, cy - r, door_y - 1 if jl < xc < jr else floor)
    for hy in top_rows:
        hbar(cx - r, cx + r, hy)
        rivets(hy, centers)
    for hy in low_rows:
        hbar(cx - r, jl + 2, hy)                # dừng ở mép phải trụ trái ...
        hbar(jr - 2, cx + r, hy)                # ... đi tiếp từ mép trái trụ phải
        rivets(hy, [c for c in centers if not jl < c < jr])

    # --- cửa: khung chữ nhật viền mảnh 3 px + song con 3 px, cùng chất sắt ---
    # Viền cửa sát 2 trụ (chừa 1 px khe để viền tối tách khối). Bản lề trục ở viền trái,
    # mở ra thì bề ngang co theo cos góc (23 -> 15 -> 8 -> 2 px).
    gap = 1
    dx0 = jl + 3 + gap                          # mép trái viền cửa
    full_w = (jr - 3 - gap) - dx0 + 1           # 23 px
    dw = (full_w, 15, 8, 2)[i]
    dy0, dy1 = door_y, cy + 29                  # đỉnh/đáy khung cửa (đáy vẫn nằm trong lòng ống)
    leaf_k = (1.0, 0.9, 0.8, 0.74)[i]
    before = im.copy().load()
    thin_h = (BAR_OLR, BAR_TOP, BAR_OLR)
    def thin_v(x, y0, y1):  # song con dọc 3 px: viền - lõi sáng - viền
        for y in range(y0, y1 + 1):
            for j, c in enumerate((BAR_OLL, BAR_TOP, BAR_OLR)):
                if inside(x + j, y):
                    px[x + j, y] = iron(c, j != 1, x + j, y)
    def thin_hbar(x0, x1, y):
        for x in range(x0, x1 + 1):
            for j, c in enumerate(thin_h):
                if inside(x, y + j):
                    px[x, y + j] = iron(c, j != 1, x, y + j)
    if dw > 2:
        thin_v(dx0, dy0, dy1)                   # viền trái (trục bản lề)
        thin_v(dx0 + dw - 3, dy0, dy1)          # viền phải
        thin_hbar(dx0, dx0 + dw - 1, dy0)       # viền trên
        thin_hbar(dx0, dx0 + dw - 1, dy1 - 2)   # viền dưới
        for xc in (cx - 5, cx, cx + 5):         # 3 song con dọc: 2 bên thẳng hàng song giữa phía trên + 1 ở tâm
            xs_ = dx0 + round((xc - 1 - dx0) * dw / full_w)
            if dx0 + 2 < xs_ < dx0 + dw - 5:
                thin_v(xs_, dy0, dy1)
        for hy in low_rows:                     # song con ngang thẳng hàng thanh ngang cống
            if dy0 + 3 < hy + 1 < dy1 - 4:
                thin_hbar(dx0, dx0 + dw - 1, hy + 1)
    else:
        thin_v(dx0, dy0, dy1)                   # mở hẳn: chỉ còn viền trái nhìn cạnh
    for y in range(dy0, dy1 + 1):
        for x in range(dx0, dx0 + dw + 1):
            if px[x, y] != before[x, y]:
                px[x, y] = shade(px[x, y], leaf_k)

    # --- 2 khớp bản lề: tay khớp nối thanh ngang cống (qua trụ) sang viền trái cửa ---
    dark = lambda c: tuple(int(v * BAR_DAMP) for v in c) + (255,)
    hinge_rows = (low_rows[0], low_rows[2] if len(low_rows) > 2 else low_rows[-1])
    for hy in hinge_rows:
        for x in range(jl + 3, dx0 + 1):        # tay khớp: cao bằng thanh ngang (5 px)
            for j, c in enumerate((BAR_OLR, BAR_TOP, BAR_HI, BAR_SH, BAR_OLR)):
                if inside(x, hy + j):
                    px[x, hy + j] = c + (255,) if j in (0, 4) else dark(c)
        if inside(jl + 4, hy + 2):
            px[jl + 4, hy + 2] = (124, 150, 162, 255)          # đinh tán tay khớp
            px[jl + 4, hy + 3] = shade(px[jl + 4, hy + 3], 0.6)
        kx = dx0 - 1                            # cối khớp: trụ 4 px ôm viền trái cửa (trục quay)
        for y in range(hy - 2, hy + 7):
            for j, c in enumerate((BAR_TOP, BAR_HI, BAR_MID, BAR_SH)):
                if inside(kx + j, y):
                    px[kx + j, y] = BAR_OLR + (255,) if y in (hy - 2, hy + 6) else dark(c)
        for y in (hy + 1, hy + 4):              # rãnh chia đốt khớp
            for j in range(4):
                if inside(kx + j, y):
                    px[kx + j, y] = shade(px[kx + j, y], 0.62)
        if inside(kx + 1, hy - 3):
            px[kx + 1, hy - 3] = (124, 150, 162, 255)          # đầu chốt
            px[kx + 2, hy - 3] = BAR_OLR + (255,)
    door_x1 = dx0 + dw - 1                      # cho ổ khoá

    # --- rêu: chân song gần mặt nước, đệm trên mép thanh ngang, giọt treo bên dưới ---
    for xc in centers:
        if rnd.random() < 0.75:
            moss(xc - 2, water_y - rnd.randint(2, 7), 5, rnd.randint(5, 10))
        if rnd.random() < 0.25:
            moss(xc - 2, rnd.randint(cy - 12, water_y - 12), 5, rnd.randint(2, 4))
    for hy in top_rows + low_rows:
        spans = [(cx - r + 4, cx + r - 10)] if hy in top_rows else [(cx - r + 2, jl - 4), (jr + 2, cx + r - 6)]
        for a, b in spans:
            if b - a < 4:
                continue
            for _ in range(2 if hy in top_rows else int(rnd.random() < 0.5)):
                moss(rnd.randint(a, b), hy - 1, rnd.randint(4, 7), 3, hang=True)
            for _ in range(3 if hy in top_rows else 1):
                drip(rnd.randint(a, b + 4), hy + 5, rnd.randint(2, 4))

    d = ImageDraw.Draw(im)
    if i == 0:  # ổ khoá đồng nhỏ trên viền phải cửa – điểm nhấn ấm của vật tương tác
        ly = low_rows[0] + 5
        d.rectangle([door_x1 - 4, ly, door_x1, ly + 6], fill=(176, 136, 72, 255), outline=(70, 50, 30, 255))
        d.line([(door_x1 - 3, ly + 1), (door_x1 - 1, ly + 1)], fill=(214, 178, 110, 255))
        d.point((door_x1 - 2, ly + 3), fill=(30, 24, 20, 255))
        d.point((door_x1 - 2, ly + 4), fill=(30, 24, 20, 255))
    return finish(im)


def maintenance_chest(i):
    """Hòm bảo trì (chứa chìa khoá nắp cống): hòm gỗ đổi thép ô-liu."""
    return finish(recolor(prop(f"chest_{i:02}"), OLIVE, (0.02, 0.15), 0.9, 0.95))


def manhole(i):
    """Nắp cống lên chợ (4 frame mở): nắp thông gió đổi gang gỉ."""
    return finish(recolor(prop(f"vent_{i:02}"), (90, 78, 70), (0.4, 0.75), 0.8, 0.85))


# ======================= MÀN 9 – CHỢ ĐÊM & TRUNG TÂM =======================

def market_stall(variant):
    """Sạp chợ đêm: quầy = bàn gỗ, mái bạt sọc từ vải xe giặt + ga giường, đèn lồng."""
    im = recolor(prop("desk"), WOOD, (0.45, 0.72), 1.3, 0.9, box=(0, 52, 96, 96))
    clear(im, (14, 30, 36, 50)); clear(im, (68, 34, 88, 50))
    im = finish_soft(im)
    planks = tile("wood_planks")
    for x in (9, 85):
        tex(im, (x, 16, x + 2, 60), planks, 0.85, (0, x))
    cart, bed = prop("laundry_cart_00"), prop("bed")
    a = recolor(cart.crop((44, 24, 76, 48)), RED if variant == 0 else TEAL, (0.5, 0.75), 1.1, 1.05)
    b = bed.crop((38, 40, 58, 64))
    for j, x in enumerate(range(4, 92, 11)):
        tex(im, None, a if j % 2 == 0 else b, 1.0, (j * 5, 0),
            poly=[(x, 12), (x + 11, 12), (x + 11, 24), (x + 5, 27), (x, 24)])
    d = ImageDraw.Draw(im)
    d.line([(4, 12), (92, 12)], fill=(210, 204, 186, 255))
    goods = [prop("tin_mug"), prop("laundry_bundle"), prop("bucket")] if variant else \
            [recolor(prop("soap"), c, (0.0, 1.0), 1.6, 1.0) for c in ((190, 110, 50), (200, 170, 70), (110, 140, 70))]
    for k in range(5):
        paste(im, small(goods[k % 3], 16), (14 + k * 14, 38 + (k % 2) * 3))
    for x in (16, 80):  # đèn lồng treo mép mái
        d.line([(x, 25), (x, 27)], fill=OL)
        d.ellipse([x - 3, 27, x + 3, 35], fill=(176, 56, 44, 255)); d.line([(x - 1, 29), (x - 1, 33)], fill=GLOW)
    return finish(im)


def market_stall_back(variant):
    """Sạp quay lưng (dãy lề nam, mặt quầy hướng lên đường): mái + hàng như sạp thường, mặt trước ngăn kéo thay bằng vách ván sau."""
    im = market_stall(variant)
    clear(im, (8, 62, 88, 86))
    tex(im, (9, 62, 87, 84), tile("wood_planks"), 0.72, (3, 0))
    d = ImageDraw.Draw(im)
    for y in (67, 72, 77, 82):  # mép ván ngang
        d.line([(10, y), (86, y)], fill=(58, 40, 30, 255))
    for x in (30, 66):  # nẹp đứng
        d.rectangle([x, 62, x + 2, 84], fill=(84, 60, 42, 255))
    for x in (10, 82):  # chân bàn
        d.rectangle([x, 84, x + 4, 88], fill=(70, 50, 36, 255))
    return finish(im)


def market_breaker(i):
    """Cầu dao hệ thống camera khu chợ (4 frame): hộp cầu dao Prison đổi vỏ vàng cảnh báo."""
    return finish(recolor(prop(f"breaker_{i:02}"), HAZARD, (0.45, 0.72), 0.75, 1.0))


def police_desk():
    """Bàn trực đồn cảnh sát: thân bàn navy, đặt Thẻ ra vào cảng (cam) thay chồng giấy."""
    im = recolor(prop("desk"), NAVY, (0.45, 0.72), 1.4, 0.85, box=(0, 52, 96, 96))
    clear(im, (68, 34, 88, 50))
    im = finish_soft(im)
    d = ImageDraw.Draw(im)
    d.rectangle([70, 44, 80, 50], fill=(198, 96, 50, 255)); d.rectangle([71, 46, 74, 48], fill=(230, 220, 200, 255))
    d.rectangle([48, 46, 60, 51], fill=(206, 204, 192, 255))  # sổ trực
    return finish(im)


def street_lamp():
    """Màn 9 – đèn đường chợ đêm (theo art Prison: thép slate sáng trái/tối phải, điểm specular,
    viền đậm 2 px như dumpster). Đế bậc có bu-lông, cột tròn có vòng nối, tay đèn ngang,
    chao đèn vòm 3/4 với kính phát sáng ấm GLOW. Tờ rơi rách trên cột (không chữ)."""
    im = canvas(64, 96)
    d = ImageDraw.Draw(im)
    px = im.load()
    # ramp đo từ giá camera_00 / chao đèn bàn, hạ sáng một bậc cho cảnh đêm
    S = [(36, 44, 56), (52, 62, 74), (72, 84, 96), (96, 110, 122), (134, 148, 158)]
    SPEC = (182, 192, 200)

    def col(nx):  # nx -1..1 trên mặt trụ, sáng từ trên-trái
        lit = -nx * 0.55 + math.sqrt(max(0, 1 - nx * nx)) * 0.55
        return S[0 if lit < 0.05 else 1 if lit < 0.3 else 2 if lit < 0.5 else 3 if lit < 0.68 else 4]

    def cyl(x0, x1, y0, y1, k=1.0):
        w = x1 - x0 + 1
        for x in range(x0, x1 + 1):
            c = shade(col((x - x0 + 0.5) / w * 2 - 1), k)[:3]
            for y in range(y0, y1 + 1):
                px[x, y] = c + (255,)

    def ball(cx, cy, r):
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                nx, ny = (x - cx) / (r + .5), (y - cy) / (r + .5)
                rr = nx * nx + ny * ny
                if rr <= 1:
                    lit = (-nx - ny) * 0.5 + (1 - rr) * 0.5
                    px[x, y] = S[0 if lit < 0 else 1 if lit < .25 else 2 if lit < .5 else 3 if lit < .75 else 4] + (255,)
        px[cx - r // 2, cy - r // 2] = SPEC + (255,)

    # --- đế: tấm vuông 3/4 + bệ trụ + vòng cổ ---
    yb = 90
    d.rectangle([21, yb - 9, 42, yb - 5], fill=S[3] + (255,))          # mặt trên tấm đế
    d.line([(21, yb - 9), (42, yb - 9)], fill=S[4] + (255,))
    d.rectangle([21, yb - 4, 42, yb], fill=S[1] + (255,))              # mặt trước
    d.line([(21, yb - 4), (42, yb - 4)], fill=S[2] + (255,))
    d.line([(21, yb), (42, yb)], fill=S[0] + (255,))
    for bx in (23, 40):                                                 # bu-lông góc
        px[bx, yb - 8] = S[0] + (255,); px[bx, yb - 7] = S[0] + (255,)
        px[bx - 1, yb - 8] = SPEC + (255,)
    cyl(25, 38, yb - 15, yb - 8)                                        # bệ trụ
    d.line([(25, yb - 15), (38, yb - 15)], fill=S[4] + (255,))
    cyl(27, 36, yb - 19, yb - 16, 1.05)                                 # vòng cổ
    for y in (yb - 13, yb - 11):                                        # gờ bệ
        for x in range(25, 39):
            px[x, y] = shade(px[x, y], 0.8)
    px[28, yb - 12] = S[0] + (255,); px[35, yb - 12] = S[0] + (255,)   # cửa thăm điện (nắp nhỏ)
    d.rectangle([29, yb - 13, 34, yb - 10], outline=S[0] + (255,))

    # --- cột ---
    cyl(29, 34, 14, yb - 20)
    for y in (58, 36):                                                  # vòng nối cột
        cyl(28, 35, y, y + 2, 1.05)
        d.line([(28, y + 3), (35, y + 3)], fill=S[0] + (255,))
    # tờ rơi rách trên cột (giấy ngà, vạch mờ, không chữ)
    PAPER = [(150, 144, 124), (124, 118, 102), (98, 94, 84)]
    pts = [(28, 44), (35, 43), (35, 52), (33, 53), (31, 51), (28, 53)]
    d.polygon(pts, fill=PAPER[0] + (255,))
    for x in range(33, 36):
        for y in range(43, 54):
            if px[x, y][:3] == PAPER[0]:
                px[x, y] = PAPER[1] + (255,)
    d.line([(29, 46), (33, 46)], fill=PAPER[2] + (255,))
    d.line([(29, 48), (32, 48)], fill=PAPER[2] + (255,))
    px[31, 44] = (90, 70, 60, 255)                                     # đinh ghim

    # --- đỉnh cột: chóp + quả cầu ---
    cyl(28, 35, 12, 14, 1.05)
    ball(31, 9, 2)

    # --- tay đèn: thanh ngang 3 px + giằng cong ---
    for x in range(34, 50):
        px[x, 15] = S[4] + (255,); px[x, 16] = S[2] + (255,); px[x, 17] = S[1] + (255,)

    # --- chao đèn vòm 3/4 ---
    hx = 47
    ball(hx, 16, 1)                                                     # khớp treo
    for y in range(18, 26):                                             # vòm chao
        t = (y - 18) / 7
        half = int(3 + t * 6)
        for x in range(hx - half, hx + half + 1):
            nx = (x - hx) / (half + 0.5)
            lit = -nx * 0.6 + (1 - t) * 0.5 + 0.1
            px[x, y] = S[0 if lit < 0 else 1 if lit < .25 else 2 if lit < .5 else 3 if lit < .75 else 4] + (255,)
    px[hx - 3, 20] = SPEC + (255,); px[hx - 2, 20] = SPEC + (255,)
    d.line([(hx - 9, 26), (hx + 9, 26)], fill=S[0] + (255,))           # vành chao
    d.line([(hx - 9, 25), (hx - 2, 25)], fill=S[3] + (255,))
    # kính phát sáng
    GL = [(200, 160, 90), (236, 200, 120), GLOW[:3], (255, 244, 200)]
    d.ellipse([hx - 6, 26, hx + 6, 31], fill=GL[1] + (255,))
    d.ellipse([hx - 4, 27, hx + 4, 30], fill=GL[2] + (255,))
    d.line([(hx - 2, 28), (hx + 1, 28)], fill=GL[3] + (255,))
    d.line([(hx - 4, 31), (hx + 4, 31)], fill=GL[0] + (255,))
    # vết bẩn/xước nhẹ trên thép (nhiễu thưa, chỉ tối/sáng một bậc)
    rnd = random.Random(9)
    for _ in range(70):
        x, y = rnd.randrange(21, 43), rnd.randrange(14, yb)
        c = px[x, y][:3]
        if px[x, y][3] and c in S[1:4]:
            i = S.index(c)
            px[x, y] = S[i - 1 if rnd.random() < 0.7 else i + 1] + (255,)
    return finish(im, rim=True)


# ======================= MÀN 10 – BẾN CẢNG =======================

def harbor_gate(i):
    """Màn 10 – cổng khu cảng (00 đóng -> 03 mở, cần Thẻ ra vào cảng).

    Cùng khung/footprint với gate_00 (Prison) & bridge_gate (Forest): 2 trụ + dầm trên + bậu dưới,
    cánh trượt sang trái khuất sau trụ qua 4 frame. Chất liệu cảng: trụ thép chữ H, dầm sơn sọc
    cảnh báo vàng/đen, dây thép gai trên đỉnh, cánh khung thép + lưới mắt cáo + thanh giằng chéo,
    bánh xe chạy trên ray bê tông, đầu đọc thẻ trên trụ phải (LED đỏ khi đóng, xanh khi mở),
    biển mỏ neo (biểu tượng, không chữ)."""
    im = canvas(96, 96)
    d = ImageDraw.Draw(im)
    px = im.load()
    S = [(30, 38, 50), (48, 58, 70), (68, 80, 92), (92, 106, 118), (128, 142, 152)]
    SPEC = (178, 188, 196)
    HZ, HZD = (176, 142, 70), (40, 40, 46)
    rnd = random.Random(21)

    def rect(x0, y0, x1, y1, c):
        d.rectangle([x0, y0, x1, y1], fill=c + (255,))

    X0, X1, Y0, Y1 = 20, 75, 37, 76          # ô cổng (khớp gate_00)

    # --- cánh trượt (vẽ trước, bị trụ/dầm che) ---
    off = (0, 20, 38, 56)[i]
    if i < 3:
        layer = canvas(96, 96); ld = ImageDraw.Draw(layer); lp = layer.load()
        a, b = X0 - off, X1 - off
        ld.rectangle([a, Y0, b, Y1 - 2], fill=(26, 30, 40, 255))      # nền tối sau lưới (như gate_00)
        for x in range(a, b + 1, 4):                                  # lưới mắt cáo (chéo 2 chiều)
            ld.line([(x, Y0), (x + 36, Y0 + 36)], fill=S[2] + (255,))
            ld.line([(x, Y0), (x - 36, Y0 + 36)], fill=S[2] + (255,))
        for y in range(Y0, Y1 + 1):
            for x in range(96):
                if not (a <= x <= b and Y0 <= y <= Y1 - 2):
                    lp[x, y] = (0, 0, 0, 0)
        ld.rectangle([a, Y0, b, Y0 + 1], fill=S[3] + (255,))          # khung cánh: trên sáng
        ld.line([(a, Y0), (b, Y0)], fill=S[4] + (255,))
        ld.rectangle([a, Y1 - 3, b, Y1 - 2], fill=S[1] + (255,))      # dưới
        ld.rectangle([a, Y0, a + 1, Y1 - 2], fill=S[3] + (255,))      # trái sáng
        ld.rectangle([b - 1, Y0, b, Y1 - 2], fill=S[1] + (255,))      # phải khuất
        m = (a + b) // 2
        ld.rectangle([m, Y0, m + 1, Y1 - 2], fill=S[2] + (255,))      # đố giữa
        ld.line([(a + 2, Y1 - 4), (m - 1, Y0 + 2)], fill=S[3] + (255,), width=2)   # giằng chéo
        ld.line([(m + 2, Y0 + 2), (b - 2, Y1 - 4)], fill=S[2] + (255,), width=2)
        for wx in (a + 6, b - 6):                                      # bánh xe trên ray
            ld.ellipse([wx - 2, Y1 - 3, wx + 2, Y1 + 1], fill=S[0] + (255,))
            lp[wx, Y1 - 1] = S[3] + (255,)
        ld.rectangle([b - 4, Y0 + 15, b - 3, Y0 + 22], fill=S[4] + (255,))  # tay kéo
        ld.line([(b - 3, Y0 + 15), (b - 3, Y0 + 22)], fill=S[1] + (255,))
        for y in range(96):                                           # chỉ hiện trong ô cổng
            for x in range(96):
                if not (X0 <= x <= X1 and Y0 <= y <= Y1):
                    lp[x, y] = (0, 0, 0, 0)
        im.alpha_composite(layer)

    # --- bậu dưới: ray bê tông + thanh ray thép ---
    con = tile("concrete").convert("RGBA")
    for y in range(Y1 + 1, 89):
        for x in range(8, 88):
            c = con.getpixel((x % 32, y % 32))[:3]
            k = 1.1 if y < Y1 + 4 else 0.82
            px[x, y] = shade(c, 0.85 * k)
    d.line([(8, Y1 + 1), (87, Y1 + 1)], fill=S[4] + (255,))
    d.line([(X0, Y1 + 2), (X1, Y1 + 2)], fill=S[1] + (255,))         # rãnh ray
    d.line([(8, 88), (87, 88)], fill=S[0] + (255,))

    # --- trụ thép chữ H ---
    for x0 in (8, 76):
        rect(x0, 26, x0 + 11, 88, S[2])
        rect(x0, 26, x0 + 1, 88, S[4]); rect(x0 + 2, 26, x0 + 2, 88, S[3])   # cánh trái sáng
        rect(x0 + 4, 26, x0 + 7, 88, S[1])                                    # bụng H (lõm)
        rect(x0 + 4, 26, x0 + 4, 88, S[0])
        rect(x0 + 9, 26, x0 + 11, 88, S[1]); rect(x0 + 11, 26, x0 + 11, 88, S[0])  # cánh phải khuất
        for by in (40, 56, 72):                                               # bản giằng bụng
            rect(x0 + 4, by, x0 + 7, by + 1, S[3])
        rect(x0 - 1, 82, x0 + 12, 88, S[2])                                   # bản đế
        d.line([(x0 - 1, 82), (x0 + 12, 82)], fill=S[4] + (255,))
        d.line([(x0 - 1, 88), (x0 + 12, 88)], fill=S[0] + (255,))
        for bx in (x0 + 1, x0 + 10):
            px[bx, 85] = S[0] + (255,); px[bx - 1, 84] = SPEC + (255,)

    # --- dầm trên sơn sọc cảnh báo ---
    for y in range(24, 37):
        for x in range(6, 90):
            stripe = ((x + y) // 6) % 2
            c = HZ if stripe else HZD
            k = 1.18 if y < 27 else (0.72 if y > 33 else 1.0)            # mặt trên sáng / cạnh dưới tối
            px[x, y] = shade(c, k)
    d.line([(6, 24), (89, 24)], fill=shade(HZ, 1.3))
    d.line([(6, 36), (89, 36)], fill=S[0] + (255,))
    for x in range(6, 90):                                                # sơn tróc + gỉ
        if rnd.random() < 0.18:
            y = rnd.randrange(25, 36)
            px[x, y] = shade(px[x, y], 0.8 if rnd.random() < .6 else 1.15)
    for cx in (13, 82):                                                   # mũ trụ
        rect(cx - 7, 20, cx + 6, 24, S[3])
        d.line([(cx - 7, 20), (cx + 6, 20)], fill=S[4] + (255,))
        d.line([(cx - 7, 24), (cx + 6, 24)], fill=S[1] + (255,))
        px[cx - 4, 22] = S[0] + (255,); px[cx + 3, 22] = S[0] + (255,); px[cx - 5, 21] = SPEC + (255,)
    # biển mỏ neo (teal) giữa dầm
    rect(41, 25, 54, 35, (40, 82, 88)); d.rectangle([41, 25, 54, 35], outline=S[0] + (255,))
    d.line([(42, 26), (53, 26)], fill=(70, 120, 124, 255))
    A = (196, 206, 196, 255)
    d.line([(47, 27), (47, 33)], fill=A); d.line([(45, 28), (49, 28)], fill=A)
    d.arc([43, 29, 51, 34], 0, 180, fill=A); px[47, 27] = A

    # --- dây thép gai trên dầm ---
    for px_x in (22, 48, 73):
        d.line([(px_x, 23), (px_x, 16)], fill=S[2] + (255,))
    for x in range(20, 77):
        y = 18 + (1 if (x // 3) % 2 else 0)
        px[x, y] = S[3] + (255,)
        if x % 5 == 0:                                                     # ngạnh gai
            px[x, y - 1] = S[4] + (255,); px[x, y + 1] = S[1] + (255,)
    for x in range(20, 77, 6):                                             # vòng xoắn
        d.ellipse([x, 15, x + 5, 21], outline=S[2] + (255,))

    # --- đầu đọc thẻ cảng trên trụ phải ---
    rect(77, 48, 86, 62, (26, 30, 38))
    d.rectangle([77, 48, 86, 62], outline=S[0] + (255,))
    d.line([(78, 49), (85, 49)], fill=S[3] + (255,))
    rect(79, 52, 84, 53, (14, 16, 22))                                     # khe thẻ
    led = (196, 64, 52) if i == 0 else (96, 196, 110)
    rect(80, 56, 81, 57, led); px[80, 56] = shade(led, 1.25)
    rect(83, 56, 84, 57, (52, 58, 66))
    d.line([(78, 60), (85, 60)], fill=S[1] + (255,))
    return finish(im, rim=True)


def container(opened, color):
    """Màn 10 – container 3/4 (như dumpster: mặt nóc sáng, mặt trước tối dần, viền đậm 2 px).

    Thép sóng vẽ theo từng gân (sáng | vừa | vừa | khuất), khung góc + khối đúc góc có lỗ oval,
    ray nóc/ray đáy, vệt gỉ chảy dưới ray, bẩn nhiễu mờ, sọc sơn hãng (không chữ), biển số trống.
    Đầu cửa bên phải: 2 cánh, 4 thanh khoá có tay gạt + chốt cam. opened: cánh mở ép sát mép,
    lộ lòng container sâu (sàn gỗ, vách sóng tối dần) và khe sáng cuối lối đi – lối đi đã mở."""
    im = canvas(96, 96)
    d = ImageDraw.Draw(im)
    px = im.load()
    h, l, s = colorsys.rgb_to_hls(*[v / 255 for v in color[:3]])
    R = [tuple(int(v * 255) for v in colorsys.hls_to_rgb(h, max(0, min(1, l * k)), s * 0.62))
         for k in (0.42, 0.62, 0.8, 0.98, 1.22)]                      # khuất -> sáng, giảm bão hoà
    ST = [(28, 34, 44), (44, 52, 62), (66, 76, 86), (98, 110, 120)]   # thép khung góc
    rnd = random.Random(sum(color[:3]))
    X0, X1, YT, YF, YB = 4, 91, 34, 46, 89                             # nóc YT..YF-1, mặt trước YF..YB

    def put(x, y, c):
        px[x, y] = c[:3] + (255,)

    # value noise cho bẩn
    G = [[rnd.random() for _ in range(14)] for _ in range(14)]
    def noise(x, y):
        fx, fy = x / 8, y / 8; ix, iy = int(fx), int(fy); tx, ty = fx - ix, fy - iy
        a = G[iy][ix] * (1 - tx) + G[iy][ix + 1] * tx
        b = G[iy + 1][ix] * (1 - tx) + G[iy + 1][ix + 1] * tx
        return a * (1 - ty) + b * ty

    # --- nóc: tấm sóng ngang nông, sáng ---
    for y in range(YT, YF):
        for x in range(X0, X1 + 1):
            c = R[4] if (y - YT) % 4 == 0 else R[3]
            if y >= YF - 2:
                c = R[2]
            put(x, y, c)
    # --- mặt trước: gân dọc chu kỳ 4 ---
    RIB = [R[3], R[2], R[2], R[0]]
    for x in range(X0, X1 + 1):
        for y in range(YF, YB + 1):
            c = RIB[(x - X0) % 4]
            if y > YB - 8:
                c = shade(c, 0.86)                                     # chân tối hơn (AO)
            put(x, y, c)
    # bẩn mờ: đẩy một bậc tối theo noise
    for y in range(YT, YB + 1):
        for x in range(X0, X1 + 1):
            n = noise(x - X0, y - YT)
            if n > 0.68:
                put(x, y, shade(px[x, y], 0.84))
            elif n < 0.12 and y >= YF:
                put(x, y, shade(px[x, y], 1.08))
    # sọc sơn hãng phai (không chữ) + biển số trống
    STRIPE = (184, 178, 160)                                           # dải sơn hãng: liền, theo gân
    for x in range(X0 + 16, X0 + 44):
        for y in range(YF + 6, YF + 12):
            put(x, y, mix(STRIPE, px[x, y], 0.35 if (x - X0) % 4 != 3 else 0.6))
    d.line([(X0 + 16, YF + 12), (X0 + 43, YF + 12)], fill=R[0] + (255,))
    d.rectangle([X0 + 16, YF + 15, X0 + 27, YF + 19], fill=mix(R[1], (170, 166, 150), 0.4)[:3] + (255,))
    d.rectangle([X0 + 16, YF + 15, X0 + 27, YF + 19], outline=R[0] + (255,))

    # --- khung: ray nóc, ray đáy, cột góc, khối đúc góc ---
    d.rectangle([X0, YF - 1, X1, YF + 1], fill=R[1] + (255,))
    d.line([(X0, YF - 1), (X1, YF - 1)], fill=R[4] + (255,))
    d.rectangle([X0, YB - 3, X1, YB], fill=R[1] + (255,))
    d.line([(X0, YB - 3), (X1, YB - 3)], fill=R[3] + (255,))
    d.line([(X0, YB), (X1, YB)], fill=R[0] + (255,))
    DX = X1 - 30                                                        # mép trái khu cửa
    for cx in (X0, DX, X1 - 3):
        d.rectangle([cx, YF, cx + 3, YB], fill=R[2] + (255,))
        d.line([(cx, YF), (cx, YB)], fill=R[4] + (255,))
        d.line([(cx + 3, YF), (cx + 3, YB)], fill=R[0] + (255,))
    for cx, cy in ((X0, YT), (X1 - 4, YT), (X0, YF - 1), (X1 - 4, YF - 1), (X0, YB - 4), (X1 - 4, YB - 4)):
        d.rectangle([cx, cy, cx + 4, cy + 4], fill=ST[2] + (255,))
        d.line([(cx, cy), (cx + 4, cy)], fill=ST[3] + (255,))
        d.rectangle([cx + 1, cy + 2, cx + 3, cy + 3], fill=ST[0] + (255,))   # lỗ oval
    d.line([(X0, YT), (X1, YT)], fill=R[4] + (255,))

    if not opened:
        # 2 cánh cửa + 4 thanh khoá
        mid = (DX + 4 + X1 - 4) // 2
        d.line([(mid, YF + 2), (mid, YB - 4)], fill=R[0] + (255,))
        for bx in (DX + 8, mid - 4, mid + 4, X1 - 10):
            d.line([(bx, YF + 2), (bx, YB - 4)], fill=ST[2] + (255,))
            d.line([(bx + 1, YF + 2), (bx + 1, YB - 4)], fill=ST[0] + (255,))
            for ky in (YF + 3, YB - 6):                                 # chốt cam trên/dưới
                d.rectangle([bx - 1, ky, bx + 2, ky + 1], fill=ST[1] + (255,))
                put(bx - 1, ky, ST[3])
            hy = YF + 24 + (2 if bx > mid else 0)
            d.rectangle([bx - 1, hy - 1, bx + 2, hy + 1], fill=ST[1] + (255,))   # bản lề tay gạt
            d.line([(bx + 1, hy), (bx + 1, hy + 6)], fill=ST[3] + (255,))         # tay gạt hạ xuống
            put(bx + 1, hy + 7, ST[0])
        put(mid - 2, YF + 26, (176, 140, 74)); put(mid - 2, YF + 27, (130, 100, 60))  # niêm phong
    else:
        # lòng container: vách tối dần vào sâu, sàn gỗ, khe sáng cuối
        ox0, ox1, oy0, oy1 = DX + 4, X1 - 4, YF + 2, YB - 4
        d.rectangle([ox0, oy0, ox1, oy1], fill=(18, 22, 30, 255))
        for x in range(ox0, ox1 + 1):                                   # vách trong (sóng, rất tối)
            for y in range(oy0, oy1 - 9):
                put(x, y, shade(RIB[(x - ox0) % 4], 0.34))
        for y in range(oy1 - 9, oy1 + 1):                               # sàn gỗ phối cảnh
            t = (y - (oy1 - 9)) / 9
            for x in range(ox0, ox1 + 1):
                c = (92, 74, 58) if (x // 4 + (y > oy1 - 4)) % 2 else (78, 62, 50)
                put(x, y, shade(c, 0.45 + 0.5 * t))
        cx0, cx1 = ox0 + 6, ox1 - 6                                     # khe sáng phía cuối lối đi
        d.rectangle([cx0, oy0 + 6, cx1, oy1 - 10], fill=(70, 82, 96, 255))
        d.rectangle([cx0 + 1, oy0 + 7, cx1 - 1, oy1 - 11], fill=(118, 134, 146, 255))
        d.line([(cx0 + 1, oy1 - 11), (cx1 - 1, oy1 - 11)], fill=(150, 164, 170, 255))
        d.line([(ox0, oy0), (cx0, oy0 + 6)], fill=(30, 36, 46, 255))    # góc phối cảnh
        d.line([(ox1, oy0), (cx1, oy0 + 6)], fill=(30, 36, 46, 255))
        d.line([(ox0, oy1), (cx0, oy1 - 10)], fill=(40, 34, 30, 255))
        d.line([(ox1, oy1), (cx1, oy1 - 10)], fill=(40, 34, 30, 255))
        # cánh cửa mở ép mỏng sát cột phải + cột khu cửa
        for ex in (ox0, ox1 - 2):
            d.rectangle([ex, oy0, ex + 2, oy1], fill=R[2] + (255,))
            d.line([(ex, oy0), (ex, oy1)], fill=R[4] + (255,))
            d.line([(ex + 2, oy0), (ex + 2, oy1)], fill=R[0] + (255,))

    # vệt gỉ chảy dưới ray nóc & quanh chân
    RUSTC = mix(R[1], (120, 70, 46), 0.55)
    for _ in range(9):
        x = rnd.randrange(X0 + 5, DX - 2)
        for y in range(YF + 2, YF + 2 + rnd.randrange(4, 12)):
            put(x, y, mix(px[x, y], RUSTC, 0.6))
    for x in range(X0, X1 + 1):
        if rnd.random() < 0.3:
            put(x, YB - 4 - rnd.randrange(0, 3), mix(px[x, YB - 4], RUSTC, 0.6))
    return finish(im, rim=True)


def crane_console(i):
    """Bàn điều khiển cần cẩu (4 frame gạt): hộp cầu dao đổi vàng-đen máy móc cảng."""
    return finish(recolor(prop(f"breaker_{i:02}"), (196, 110, 40), (0.45, 0.72), 1.0, 1.0))


def ball_shade(px, cx, cy, rx, ry, ramp, spec=None, y_max=None):
    """Tô elip/vòm 3/4: sáng trên-trái, tối dưới-phải, lượng tử theo ramp (tối -> sáng)."""
    n = len(ramp)
    for y in range(int(cy - ry), int(cy + ry) + 1):
        if y_max is not None and y > y_max:
            continue
        for x in range(int(cx - rx), int(cx + rx) + 1):
            nx, ny = (x - cx) / (rx + .5), (y - cy) / (ry + .5)
            rr = nx * nx + ny * ny
            if rr > 1:
                continue
            lit = (-nx * 0.6 - ny * 0.5) * 0.7 + (1 - rr) * 0.55
            px[x, y] = ramp[max(0, min(n - 1, int((lit + 0.15) * n)))][:3] + (255,)
    if spec:
        sx, sy = int(cx - rx * 0.45), int(cy - ry * 0.5)
        px[sx, sy] = spec + (255,); px[sx + 1, sy] = spec + (255,)


def courier_locker(opened):
    """Màn 10 – hộp ký gửi của đồng bọn: tủ đồ đổi teal bến cảng.
    Mở: gói hàng (hộp giấy kraft quấn băng keo + dây buộc, không chữ) nằm trên sàn LÒNG tủ
    (x 36..53, sàn y~78), có bóng tiếp xúc – không chạm cánh cửa."""
    im = recolor(prop("locker_open" if opened else "locker_closed"), TEAL, (0.45, 0.72), 1.0, 0.95)
    if opened:
        d = ImageDraw.Draw(im); px = im.load()
        K = [(70, 56, 44), (98, 80, 60), (126, 104, 78), (154, 130, 98)]   # kraft khuất -> sáng
        TAPE = [(120, 116, 100), (164, 158, 136)]
        x0, x1, yt, yf, yb = 38, 51, 64, 68, 78                           # nóc yt..yf-1, mặt trước yf..yb
        d.rectangle([x0 - 1, yb - 1, x1 + 2, yb + 1], fill=(16, 22, 30, 255))   # bóng tiếp xúc
        d.rectangle([x0, yt, x1, yf - 1], fill=K[3] + (255,))             # nóc sáng
        d.rectangle([x0, yf, x1, yb], fill=K[2] + (255,))                 # mặt trước
        d.rectangle([x1 - 2, yf, x1, yb], fill=K[1] + (255,))             # cạnh phải khuất
        d.line([(x0, yb), (x1, yb)], fill=K[0] + (255,))
        d.line([(x0, yf), (x1, yf)], fill=K[1] + (255,))                  # mép nóc/trước
        mx = (x0 + x1) // 2
        d.rectangle([mx - 1, yt, mx, yb], fill=TAPE[0] + (255,))          # băng keo dọc
        d.line([(mx - 1, yt), (mx - 1, yf - 1)], fill=TAPE[1] + (255,))
        d.line([(x0, yf + 5), (x1, yf + 5)], fill=(60, 50, 42, 255))      # dây buộc ngang
        px[mx, yf + 5] = (60, 50, 42, 255)
        px[mx - 2, yt - 1] = (60, 50, 42, 255); px[mx + 1, yt - 1] = (60, 50, 42, 255)  # nút dây
        px[x0 + 2, yf + 9] = K[1] + (255,); px[x0 + 3, yf + 9] = K[1] + (255,)          # vết móp
        d.rectangle([x0, yt - 1, x1, yt - 1], fill=(20, 26, 34, 255))     # viền trên tách nền tối
        for y in range(yt - 1, yb + 2):
            for x in (x0 - 1, x1 + 1):
                if y < yb - 1:
                    px[x, y] = (20, 26, 34, 255)
    return finish(im)


def bollard():
    """Màn 10 – cọc neo gang trên cầu cảng (mushroom bollard).
    Đế gang bắt 4 bu-lông, thân trụ thắt eo, mũ loe có gờ đổ bóng xuống cổ, mặt nóc vòm đặc
    (elip 3/4, sáng trên-trái + specular) => có chiều sâu, không còn là 'xô có nắp'. Sơn đen
    tróc lộ gỉ, sọc vàng cảnh báo mòn quanh cổ. Dây thừng quấn số 8 quanh cổ, cuộn dây trên nền."""
    im = canvas(64, 64)
    d = ImageDraw.Draw(im); px = im.load()
    I = [(24, 28, 36), (38, 44, 54), (56, 64, 74), (80, 90, 100), (112, 122, 130)]
    SPEC = (168, 178, 186)
    RUSTC = (112, 70, 50)
    cx = 26
    # đế: elip phẳng 3/4
    ball_shade(px, cx, 54, 15, 5, [I[0], I[1], I[2], I[3]])
    d.arc([cx - 15, 49, cx + 15, 59], 20, 160, fill=I[0] + (255,))
    for bx, by in ((cx - 11, 53), (cx + 10, 53), (cx - 6, 57), (cx + 5, 57)):
        px[bx, by] = I[0] + (255,); px[bx, by - 1] = I[4] + (255,)
    # thân trụ thắt eo
    for y in range(30, 54):
        t = (y - 30) / 23
        half = int(8 - 2.5 * math.sin(t * math.pi) + (1 if y > 50 else 0))
        for x in range(cx - half, cx + half + 1):
            nx = (x - cx) / (half + .5)
            lit = -nx * 0.55 + math.sqrt(max(0, 1 - nx * nx)) * 0.55
            px[x, y] = I[0 if lit < .05 else 1 if lit < .3 else 2 if lit < .52 else 3 if lit < .7 else 4] + (255,)
    for y in range(36, 40):                                             # sọc vàng mòn ở cổ
        for x in range(cx - 8, cx + 9):
            if px[x, y][3] and (x * 7 + y * 3) % 11:
                px[x, y] = mix(px[x, y], (176, 142, 70), 0.55)
    # gờ mũ đổ bóng xuống cổ
    d.ellipse([cx - 10, 29, cx + 10, 34], fill=I[0] + (255,))
    # mũ loe: thành mũ + mặt nóc vòm
    for y in range(24, 31):
        for x in range(cx - 11, cx + 12):
            nx = (x - cx) / 11.5
            if abs(nx) <= 1:
                lit = -nx * 0.55 + math.sqrt(1 - nx * nx) * 0.45
                px[x, y] = I[0 if lit < .05 else 1 if lit < .3 else 2 if lit < .55 else 3] + (255,)
    d.arc([cx - 11, 27, cx + 11, 34], 0, 180, fill=I[0] + (255,))      # đáy thành mũ cong
    ball_shade(px, cx, 22, 11, 5, [I[1], I[2], I[3], I[4]], spec=SPEC)  # mặt nóc vòm
    d.arc([cx - 11, 17, cx + 11, 27], 200, 340, fill=I[4] + (255,))    # gờ sáng mép trên
    # sơn tróc / gỉ
    rnd = random.Random(5)
    for _ in range(26):
        x, y = rnd.randrange(cx - 10, cx + 11), rnd.randrange(20, 56)
        if px[x, y][3]:
            px[x, y] = mix(px[x, y], RUSTC, 0.55)
    for x in (cx - 3, cx + 4):                                          # vệt gỉ chảy dưới mũ
        for y in range(34, 34 + rnd.randrange(4, 8)):
            px[x, y] = mix(px[x, y], RUSTC, 0.45)
    # dây thừng: vòng số 8 quanh cổ + đoạn chạy xuống cuộn dây
    ROPE = [(96, 80, 56), (138, 116, 82), (176, 152, 110)]
    def rope_pt(x, y, k):
        px[x, y] = ROPE[2 if k % 3 == 0 else 1] + (255,)
    for x in range(cx - 8, cx + 9):                                     # vòng trước cổ (cong xuống)
        y = 41 + int(((x - cx) / 8) ** 2 * -2 + 2)
        rope_pt(x, y, x); rope_pt(x, y + 1, x + 1)
        px[x, y + 2] = ROPE[0] + (255,)
    for i in range(18):                                                 # đoạn dây chạy sang phải xuống
        x, y = cx + 8 + i, 42 + int(i * 0.75)
        rope_pt(x, y, i); px[x, y + 1] = ROPE[0] + (255,)
    for r, (ex, ey) in enumerate(((50, 55), (50, 55), (50, 55))):       # cuộn dây (3 vòng elip)
        rx, ry = 11 - r * 3, 5 - r
        d.ellipse([ex - rx, ey - ry, ex + rx, ey + ry], outline=ROPE[1] + (255,), width=2)
        d.arc([ex - rx, ey - ry, ex + rx, ey + ry], 200, 300, fill=ROPE[2] + (255,))
        d.arc([ex - rx, ey - ry, ex + rx, ey + ry], 20, 120, fill=ROPE[0] + (255,))
    px[50, 55] = ROPE[0] + (255,)
    return finish(im, rim=True)


def alarm_light(on):
    """Màn 10 – đèn quay báo động khu cảng (00 tắt / 01 bật – chạy khi lấy chìa ca nô, 60 s).
    Giá thép gắn tường (theo khớp giá camera_00), hộp đế thép 3/4, vòm kính đỏ có gương phản
    xạ bên trong và vạch kính; loa còi hình phễu bên cạnh. Bật: kính sáng, lõi GLOW, tia sáng
    ngắn quanh vòm (alpha nhị phân)."""
    im = canvas(64, 64)
    d = ImageDraw.Draw(im); px = im.load()
    S = [(30, 38, 50), (52, 62, 74), (76, 88, 100), (104, 118, 128), (140, 152, 160)]
    SPEC = (186, 196, 202)
    # giá gắn tường (bản + tay đỡ chữ L)
    d.rectangle([24, 44, 39, 54], fill=S[2] + (255,))
    d.line([(24, 44), (39, 44)], fill=S[4] + (255,)); d.line([(39, 44), (39, 54)], fill=S[0] + (255,))
    d.line([(24, 54), (39, 54)], fill=S[0] + (255,))
    for bx in (26, 37):
        px[bx, 47] = S[0] + (255,); px[bx, 51] = S[0] + (255,); px[bx - 1, 46] = SPEC + (255,)
    d.rectangle([30, 38, 33, 44], fill=S[2] + (255,)); d.line([(30, 38), (30, 44)], fill=S[4] + (255,))
    d.line([(33, 38), (33, 44)], fill=S[0] + (255,))
    # hộp đế đèn (khối 3/4)
    d.rectangle([20, 31, 43, 33], fill=S[3] + (255,))                    # nóc đế
    d.rectangle([20, 34, 43, 38], fill=S[1] + (255,))                    # mặt trước
    d.line([(20, 34), (43, 34)], fill=S[2] + (255,)); d.line([(20, 38), (43, 38)], fill=S[0] + (255,))
    for x in range(22, 42, 3):
        px[x, 36] = S[0] + (255,)                                        # khe tản nhiệt
    # vòm kính đỏ
    RD = ([(70, 26, 28), (100, 36, 34), (130, 46, 40), (160, 62, 50), (188, 96, 80)] if not on else
          [(150, 40, 34), (196, 58, 44), (226, 86, 58), (246, 132, 88), (255, 196, 150)])
    ball_shade(px, 31.5, 26, 10, 9, RD, spec=None, y_max=32)
    d.line([(21, 32), (42, 32)], fill=RD[0] + (255,))                    # chân vòm
    for x in (26, 31, 37):                                               # vạch kính dọc
        for y in range(19, 32):
            if px[x, y][3] and px[x, y][:3] in RD:
                px[x, y] = RD[max(0, RD.index(px[x, y][:3]) - 1)] + (255,)
    # gương phản xạ / lõi
    if on:
        d.rectangle([29, 23, 34, 29], fill=RD[3] + (255,))
        d.rectangle([30, 24, 33, 28], fill=GLOW[:3] + (255,))
        d.line([(31, 25), (32, 25)], fill=(255, 248, 220, 255))
        for (x0, y0, x1, y1) in ((16, 22, 13, 21), (18, 15, 15, 12), (31, 13, 31, 10), (45, 15, 48, 12), (47, 22, 50, 21)):
            d.line([(x0, y0), (x1, y1)], fill=(236, 120, 80, 255))      # tia sáng ngắn
    else:
        d.rectangle([29, 24, 34, 29], fill=RD[1] + (255,))              # gương phản xạ sau kính tối
        d.line([(29, 24), (29, 29)], fill=RD[3] + (255,))
    px[25, 21] = (255, 230, 210, 255); px[26, 20] = (255, 230, 210, 255)  # ánh kính
    # loa còi phễu bên phải
    d.polygon([(44, 30), (52, 26), (52, 38), (44, 35)], fill=S[2] + (255,))
    d.line([(44, 30), (52, 26)], fill=S[4] + (255,))
    d.line([(52, 26), (52, 38)], fill=S[1] + (255,))
    d.ellipse([50, 26, 54, 38], fill=S[0] + (255,))
    d.line([(51, 28), (51, 36)], fill=S[1] + (255,))
    return finish(im, rim=True)


# ======================= DANH SÁCH =======================

def build():
    """(nhóm, [(id, ảnh, ghi chú)]) theo màn trong GameDesignOriginal.txt / CampaignObjectives.md."""
    return [
        ("Màn 7 – Khu ổ chuột", [
            ("clothesline_00", clothesline(False), "dây phơi – lấy đồ thường"), ("clothesline_01", clothesline(True), "đã lấy đồ"),
            ("pawn_counter", pawn_counter(), "quầy cầm đồ"),
            ("pawn_safe_00", safe(False), "két (cần chìa)"), ("pawn_safe_01", safe(True), "két mở – mật mã"),
            ("dumpster", dumpster(), "ẩn nấp"), ("crate_stack", crate_stack(), "cản tầm nhìn"),
            ("oil_drum_00", oil_drum(RUST), "thùng phuy"), ("oil_drum_01", oil_drum(TEAL), "thùng phuy")]),
        ("Màn 8 – Cống ngầm", [(f"sewer_barrier_{i:02}", sewer_barrier(i), "cửa chắn") for i in range(4)] +
                              [(f"maintenance_chest_{i:02}", maintenance_chest(i), "hòm bảo trì") for i in range(4)] +
                              [(f"manhole_{i:02}", manhole(i), "nắp cống lên chợ") for i in range(4)]),
        ("Màn 9 – Chợ đêm & đồn cảnh sát", [
            ("market_stall_00", market_stall(0), "sạp chợ"), ("market_stall_01", market_stall(1), "sạp chợ"),
            ("market_stall_back_00", market_stall_back(0), "sạp quay lưng"), ("market_stall_back_01", market_stall_back(1), "sạp quay lưng"),
            ("police_desk", police_desk(), "thẻ ra vào cảng"), ("street_lamp", street_lamp(), "đèn đường")] +
            [(f"market_breaker_{i:02}", market_breaker(i), "cầu dao camera") for i in range(4)]),
        ("Màn 10 – Bến cảng", [(f"harbor_gate_{i:02}", harbor_gate(i), "cổng cảng") for i in range(4)] + [
            ("container_00", container(False, RED), "container"), ("container_01", container(True, RED), "lối đi mở"),
            ("container_02", container(False, TEAL), "container")] +
            [(f"crane_console_{i:02}", crane_console(i), "điều khiển cẩu") for i in range(4)] + [
            ("courier_locker_00", courier_locker(False), "hộp ký gửi"), ("courier_locker_01", courier_locker(True), "có gói hàng"),
            ("bollard", bollard(), "cọc neo"),
            ("alarm_light_00", alarm_light(False), "báo động"), ("alarm_light_01", alarm_light(True), "báo động 60s")]),
    ]


ANIM = {"sewer_barrier": 4, "maintenance_chest": 4, "manhole": 4, "market_breaker": 4,
        "harbor_gate": 4, "crane_console": 4, "alarm_light": 2}


def main():
    groups = build()
    manifest = json.loads((CITY / "props.json").read_text())
    ours = {pid for _, items in groups for pid, _, _ in items}
    manifest["props"] = [p for p in manifest["props"] if p["id"] not in ours]
    for _, items in groups:
        for pid, img, _ in items:
            img.save(CITY / f"{pid}.png")
            manifest["props"].append(dict(id=pid, file=f"{pid}.png", size=list(img.size), pixelsPerUnit=32,
                                          pivot=[0.5, 0.0625], anchor="feet", source="Tools/kitbash_city_props.py"))
    for kind, n in ANIM.items():
        manifest.setdefault("animations", {})[kind] = dict(frames=[f"{kind}_{i:02}" for i in range(n)],
                                                            fps=8, loop=kind == "alarm_light")
    (CITY / "props.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
    print(len(ours), "props ->", CITY)


if __name__ == "__main__":
    main()
