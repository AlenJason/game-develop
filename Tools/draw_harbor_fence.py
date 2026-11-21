"""Màn 9 – hàng rào thép cao + dây thép gai hai bên cổng cảng (Docs/_specs/level09-harbor-road.md).

Bảng màu, viền, khối lấy đúng từ harbor_gate_00..03 (Tools/kitbash_city_props.py): viền (16,18,28), ramp thép
xanh-xám 6 bậc, chân bê tông tối, sáng trên-trái; alpha 0/255. Lưới mắt cáo thủng (thấy nền phía sau), cột mảnh
mỗi ô, tay vươn + 3 sợi thép gai + cuộn dây dao cạo trên đỉnh như cuộn trên cổng.

python3 Tools/draw_harbor_fence.py            # chỉ ảnh preview (Docs/_specs/art-style/harbor_fence_preview.png)
python3 Tools/draw_harbor_fence.py --export   # xuất sprite vào City/Props + props.json
"""
import json
import random
import sys
from pathlib import Path

from PIL import Image

CITY = Path("Assets/BreakoutIsle/Art/Environment/City")
PROPS, TILES = CITY / "Props", CITY / "Tiles"
PREVIEW = Path("Docs/_specs/art-style/harbor_fence_preview.png")
W, H, FOOT_Y = 32, 96, 90           # như cổng: canvas 96 cao, chân ở hàng 90 (pivot 6/96)

OUT = (16, 18, 28)
STEEL = [(26, 30, 40), (30, 38, 50), (48, 58, 70), (68, 80, 92), (92, 106, 118), (128, 142, 152)]
CONC = [(28, 28, 33), (40, 40, 46), (47, 47, 54), (63, 70, 78)]
HAZ = [(126, 102, 50), (176, 142, 70), (207, 167, 82)]

TOP_RAIL, BOT_RAIL = 30, 82          # ray trên / dưới (hàng pixel)
POST_TOP = 20                        # đỉnh cột (tay vươn bắt đầu)


def px(im, x, y, c):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), c + (255,))


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px(im, x, y, c)


def footing(im, x0, x1, seed):
    """Dải bê tông chân rào, mặt trên sáng, có lấm tấm; nối liền giữa các ô."""
    r = random.Random(seed)
    rect(im, x0, FOOT_Y - 6, x1, FOOT_Y, CONC[1])
    for x in range(x0, x1 + 1):
        px(im, x, FOOT_Y - 6, CONC[3]); px(im, x, FOOT_Y - 5, CONC[2])
        px(im, x, FOOT_Y, OUT)
        if r.random() < 0.18:
            px(im, x, r.randint(FOOT_Y - 4, FOOT_Y - 1), CONC[0] if r.random() < 0.6 else CONC[2])


def mesh(im, x0, x1, seed):
    """Lưới mắt cáo kim cương chu kỳ 6 px; lỗ trong suốt. Sợi đi xuống-phải sáng hơn (sáng trên-trái)."""
    r = random.Random(seed)
    for y in range(TOP_RAIL + 2, BOT_RAIL):
        for x in range(x0, x1 + 1):
            a, b = (x + y) % 6 == 0, (x - y) % 6 == 0
            if a and b:
                px(im, x, y, STEEL[5])                      # nút mắt lưới bắt sáng
            elif b:
                px(im, x, y, STEEL[4] if r.random() > 0.08 else STEEL[3])
            elif a:
                px(im, x, y, STEEL[3] if r.random() > 0.08 else STEEL[4])
            elif (x - y) % 6 == 1 and (x + y) % 6 != 1:
                px(im, x, y, STEEL[0])                      # bóng sợi lưới (khối, không dẹt)


def rail(im, x0, x1, y):
    for x in range(x0, x1 + 1):
        px(im, x, y - 1, OUT); px(im, x, y, STEEL[4]); px(im, x, y + 1, STEEL[2]); px(im, x, y + 2, OUT)


def post(im, x, top, wide=False):
    """Cột thép: viền tối, mép trái sáng, thân giữa, mép phải tối; mũ cột + bu lông như cột cổng."""
    w = 12 if wide else 4
    rect(im, x, top, x + w, FOOT_Y - 4, OUT)
    for y in range(top + 1, FOOT_Y - 4):
        px(im, x + 1, y, STEEL[5] if wide else STEEL[4])
        for i in range(2, w - 1):
            px(im, x + i, y, STEEL[4] if wide and i == 2 else STEEL[3] if i < w * 0.6 else STEEL[2])
        px(im, x + w - 1, y, STEEL[1])
    rect(im, x - 1, top - 2, x + w + 1, top, OUT)                    # mũ cột
    for i in range(0, w + 1):
        px(im, x + i, top - 1, STEEL[4] if i < w * 0.6 else STEEL[3])
    for y in (top + 8, FOOT_Y - 12):                                 # bu lông
        px(im, x + w // 2, y, STEEL[5]); px(im, x + w // 2, y + 1, OUT)
    if wide:
        for y in range(top + 14, FOOT_Y - 16, 4):                    # dải sọc cảnh báo trên cột lớn
            for i in range(2, w - 1):
                if (i + y // 4) % 2 == 0:
                    px(im, x + i, y, HAZ[1]); px(im, x + i, y + 1, HAZ[0])


def outrigger(im, x, top):
    """Tay vươn chéo lên trên cột (nghiêng ra ngoài = lên trên trong góc 3/4), đỡ các sợi thép gai."""
    for k in range(0, 12):
        X, Y = x + 2 + k // 3, top - 1 - k
        px(im, X - 1, Y, OUT); px(im, X, Y, STEEL[4]); px(im, X + 1, Y, OUT)


def barbed(im, x0, x1, ys, seed):
    """3 sợi thép gai: dây mảnh, nút gai hình chữ X mỗi 5 px, lệch pha giữa các sợi."""
    r = random.Random(seed)
    for n, y in enumerate(ys):
        for x in range(x0, x1 + 1):
            px(im, x, y, STEEL[3] if (x + n) % 3 else STEEL[2])
        for x in range(x0 + (n * 2) % 5, x1 + 1, 5):
            for dx, dy in ((-1, -1), (1, 1), (-1, 1), (1, -1)):
                px(im, x + dx, y + dy, OUT if r.random() < 0.5 else STEEL[1])
            px(im, x, y, STEEL[5])


def razor(im, x0, x1, y):
    """Cuộn dây dao cạo dọc đỉnh như cuộn trên cổng: vòng elip lồng nhau chu kỳ 6 px, điểm sáng phía trên-trái."""
    for x in range(x0, x1 + 1):
        t = (x - x0) % 6
        for yy, c in ((y - 3, OUT), (y + 3, OUT)):
            if t in (1, 2, 3, 4):
                px(im, x, yy, c)
        if t in (0, 5):
            for yy in range(y - 2, y + 3):
                px(im, x, yy, OUT)
        if t in (2, 3):
            px(im, x, y - 2, STEEL[5]); px(im, x, y + 2, STEEL[2])
        if t == 1:
            px(im, x, y - 1, STEEL[4])


GATE_GAP = 5                         # cột cổng bắt đầu ở pixel 5 của canvas cổng: ô cạnh cổng vươn thêm 5 px


def segment(seed, left=0, right=0):
    """Một ô rào 32 px, cột mảnh ở mép trái ô; ghép ô liền ô thành hàng rào dài. left/right = số px vươn ra ngoài ô
    (ô cạnh cổng vươn vào khe cạnh cột cổng, lưới + dây thép gai bắt vào cột cổng bằng kẹp)."""
    w = W + left + right
    im = Image.new("RGBA", (w, H), (0, 0, 0, 0))
    footing(im, 0, w - 1, seed)
    mesh(im, 0, w - 1, seed)
    rail(im, 0, w - 1, TOP_RAIL); rail(im, 0, w - 1, BOT_RAIL)
    barbed(im, 0, w - 1, (POST_TOP - 2, POST_TOP - 6, POST_TOP - 10), seed)
    razor(im, 0, w - 1, POST_TOP - 6)
    post(im, left + 2, POST_TOP)
    outrigger(im, left + 2, POST_TOP)
    for edge in ([0] if left else []) + ([w - 3] if right else []):           # kẹp bắt vào cột cổng
        for y in (TOP_RAIL, BOT_RAIL, POST_TOP - 2, POST_TOP - 6, POST_TOP - 10, (TOP_RAIL + BOT_RAIL) // 2):
            rect(im, edge, y - 2, edge + 2, y + 2, OUT)
            px(im, edge + 1, y - 1, STEEL[5]); px(im, edge + 1, y, STEEL[3])
    return im


def end_post(seed):
    """Cột lớn đầu hàng rào (cạnh cổng, ở mép map): rộng như cột cổng, sọc cảnh báo, không lưới."""
    im = segment(seed)                                     # lưới + dây thép gai liền hai bên, cột lớn đè giữa
    for y in range(H):
        for x in range(2, 7):
            if y < FOOT_Y - 6 and (x, y) not in ():
                im.putpixel((x, y), (0, 0, 0, 0))             # bỏ cột mảnh của ô
    mesh(im, 2, 6, seed); rail(im, 2, 6, TOP_RAIL); rail(im, 2, 6, BOT_RAIL)
    barbed(im, 2, 6, (POST_TOP - 2, POST_TOP - 6, POST_TOP - 10), seed); razor(im, 0, 8, POST_TOP - 6)
    post(im, 9, POST_TOP - 10, wide=True)
    return im


SPRITES = {
    "harbor_fence_0": lambda: segment(11),
    "harbor_fence_1": lambda: segment(12),
    "harbor_fence_post": lambda: end_post(13),
    "harbor_fence_gate_l": lambda: segment(14, right=GATE_GAP),   # ô ngay bên trái cổng
    "harbor_fence_gate_r": lambda: segment(15, left=GATE_GAP),    # ô ngay bên phải cổng
}
# Pixel x của tâm ô 32 px trong canvas (pivot x = PIVOT_X / bề rộng).
PIVOT_X = {"harbor_fence_gate_r": GATE_GAP + W / 2}


def export(items):
    for n, im in items:
        im.save(PROPS / f"{n}.png")
    m = json.loads((PROPS / "props.json").read_text())
    ids = {n for n, _ in items}
    m["props"] = [p for p in m["props"] if p["id"] not in ids]
    for n, im in items:
        m["props"].append({"id": n, "file": f"{n}.png", "size": list(im.size), "pixelsPerUnit": 32,
                           "pivot": [round(PIVOT_X.get(n, im.width / 2) / im.width, 4), round((H - FOOT_Y) / H, 4)], "anchor": "feet",
                           "source": "Tools/draw_harbor_fence.py"})
    (PROPS / "props.json").write_text(json.dumps(m, indent=2, ensure_ascii=False) + "\n")


def preview(items):
    """Mockup: đường nhựa thẳng dài 4 ô, hai hàng cây (broadleaf_tree của switch scene), cuối đường là cổng ở
    giữa, hai bên rào thép cao. Rook đứng giữa đường để so tỉ lệ. Phóng 3×."""
    spr = dict(items)
    asphalt = Image.open(TILES / "asphalt.png").convert("RGBA")
    line = Image.open(TILES / "road_line_v.png").convert("RGBA")
    lot = Image.open(TILES / "dirt_alley.png").convert("RGBA")              # nền đất dưới rừng cây
    tree = Image.open(CITY.parent / "Forest/Props/broadleaf_tree.png").convert("RGBA")
    gate = Image.open(PROPS / "harbor_gate_00.png").convert("RGBA")
    rook = Image.open("Assets/BreakoutIsle/Art/Characters/RookCivilian/idle/idle.png").convert("RGBA").crop((0, 0, 64, 64))
    cols, rows = 17, 16
    bg = Image.new("RGBA", (cols * 32, rows * 32), (24, 22, 28, 255))
    road0, road1 = 7, 9                                      # cột ô của lòng đường (3 ô = bề ngang cổng)
    for ty in range(rows):
        for tx in range(cols):
            t = asphalt if road0 <= tx <= road1 and ty >= 3 else lot
            bg.paste(t, (tx * 32, ty * 32))
        if ty >= 4:
            bg.alpha_composite(line, (8 * 32, ty * 32))
    sprites = []                                             # (foot_y, image, x, y) để vẽ theo chiều sâu
    def put(im, cx, foot, pivot_px, px_x=None):
        sprites.append((foot, im, int(cx - (im.width / 2 if px_x is None else px_x)), int(foot - im.height + pivot_px)))
    gate_foot = 3 * 32
    put(gate, (road0 + 1) * 32 + 16, gate_foot, H - FOOT_Y)                  # cổng 3 ô đúng lòng đường
    for tx in list(range(0, road0)) + list(range(road1 + 1, cols)):
        name = ("harbor_fence_gate_l" if tx == road0 - 1 else "harbor_fence_gate_r" if tx == road1 + 1 else
                "harbor_fence_post" if tx in (0, cols - 1) or abs(tx - (road0 + 1)) % 5 == 0 else f"harbor_fence_{tx % 2}")
        put(spr[name], tx * 32 + 16, gate_foot, H - FOOT_Y, PIVOT_X.get(name, 16 if "gate_l" in name else None))
    # Rừng cây kín hai bên như switch scene (Switch0607SceneBuilder.PlaceTrees): hàng so le bước 1.5 × 1.15 ô, gốc cây
    # cách mép đường ≥ 0.55 ô, lệch nhẹ theo hash để không thành lưới.
    r = random.Random(7)
    fy, row = 4.3, 0
    while fy <= rows + 0.6:
        fx = -0.5 + (row % 2) * 0.75
        while fx <= cols + 0.5:
            if fx < road0 - 0.55 or fx > road1 + 1 + 0.55:
                put(tree, (fx + r.uniform(-0.15, 0.15)) * 32, (fy + r.uniform(-0.08, 0.08)) * 32, 6)
            fx += 1.5
        fy += 1.15; row += 1
    put(rook, (road0 + 1) * 32 + 16, 10 * 32, 4)
    for _, im, x, y in sorted(sprites, key=lambda s: s[0]):
        bg.alpha_composite(im, (x, y))
    # hàng sprite riêng bên dưới để soi chi tiết
    sheet = Image.new("RGBA", (bg.width, 120), (40, 44, 52, 255))
    x = 8
    for n, im in items + [("harbor_gate_00", gate)]:
        sheet.alpha_composite(im, (x, 12)); x += im.width + 16
    out = Image.new("RGBA", (bg.width, bg.height + sheet.height))
    out.paste(bg, (0, 0)); out.paste(sheet, (0, bg.height))
    out.resize((out.width * 3, out.height * 3), Image.NEAREST).save(PREVIEW)


if __name__ == "__main__":
    items = [(n, f()) for n, f in SPRITES.items()]
    preview(items)
    if "--export" in sys.argv:
        export(items)
    print(PREVIEW)
