"""Bản vẽ đơn giản (blueprint) của 10 level, dựng thẳng từ YAML scene — không cần mở Unity.

python3 Tools/draw_level_blueprints.py [Level04 ...]   → Docs/_specs/art-style/blueprints/

- Ô tilemap tô phẳng theo loại: nền đi được (theo chất liệu), tường/vật cản, nước.
- Mọi SpriteRenderer đang bật được vẽ bằng chính sprite của nó (32 px = 1 ô), xếp theo sorting layer/order rồi y.
- Props đề xuất mới (Tools/draw_proposed_props.py) đặt theo PROPOSED bên dưới, có khung vàng + nhãn "MỚI".
"""
import glob
import math
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
SCENES = ROOT / "Assets/BreakoutIsle/Scenes"
OUT = ROOT / "Docs/_specs/art-style/blueprints"
NEW_PROPS = OUT / "props"
PPU = 32
FONT = "/System/Library/Fonts/Supplemental/Arial.ttf"

BG = (14, 24, 36)
GRID = (26, 40, 56)
GRID_MAJOR = (36, 56, 78)
BLOCK = (30, 36, 46)
BLOCK_HATCH = (44, 52, 64)
WATER = (22, 62, 74)
SHALLOW = (40, 84, 88)
GROUND = {   # chất liệu nền → màu phẳng (tông lạnh, nhạt hơn nền để đọc được đường đi)
    "Floor": (78, 92, 104), "grass": (70, 96, 84), "darkgrass": (56, 80, 70), "path": (104, 98, 82),
    "mud": (88, 78, 66), "leaf": (82, 88, 70), "moss": (66, 92, 78), "gravel": (96, 100, 100),
    "asphalt": (66, 72, 80), "concrete": (100, 106, 108), "cobble": (92, 88, 90), "dirt": (98, 86, 72),
    "wall foot": (78, 92, 104), "Curb": (110, 114, 116),
}

# Props đề xuất: level → [(tên file trong props/, x, y theo world unit — điểm chân)]. Chọn ô trống cạnh tường/góc,
# không chắn lối đi chính, không đè lên khung sprite có sẵn.
PROPOSED = {
    "Level01_Prison": [
        # phòng kỹ thuật → kho tạp vụ dọc tường dưới + tường phải, chừa 4 hàng giữa cho đường lén
        ("env:Prison/Props/Level02/linen_shelf", 12.4, 2.1),
        ("mop_bucket", 14.75, 2.0),
        ("env:Prison/Props/Level02/detergent_cabinet", 16.6, 2.05),
        ("env:Prison/Props/Level02/utility_boiler", 18.25, 4.3),
        # văn phòng cai ngục
        ("env:Prison/Props/Level01/records_cabinet", 27.2, 16.45),
        ("env:City/Props/water_cooler", 34.2, 16.4),
        ("env:City/Props/potted_plant", 34.3, 10.15),
        ("env:City/Props/wall_clock", 29.0, 16.95),
        ("env:City/Props/waste_bin", 31.75, 14.85),
        # phòng giam: khay cơm trên bàn
        ("env:Prison/Props/Dressing/mess_tray", 3.75, 8.55),
        ("reception_counter", 26.4, 13.0),
        ("steel_chair", 28.2, 15.15),
        ("guard_coat_rack", 23.7, 10.4),
    ],
    "Level02_DiningLaundry": [("mop_bucket", 42.5, 15), ("mop_bucket", 3.5, 2.05),
        ("food_trolley", 3.5, 16.05),
        ("laundry_hamper", 36.0, 3.1),
        ("drying_rack", 34.5, 5.4),
        ("food_trolley", 12.0, 26.1),  # thêm bản 2
        ("laundry_hamper", 23.0, 13.1),  # thêm bản 2
    ],
    "Level03_PrisonYard": [("weight_bench", 29.5, 17), ("weight_bench", 11.5, 17),
        ("dumbbell_rack", 3.5, 2.05),
        ("basketball_hoop", 41.5, 2.05),
        ("dumbbell_rack", 41.5, 12.1),  # thêm bản 2
    ],
    "Level04_ForestEdge": [("chopping_block", 14.5, 4), ("chopping_block", 38.5, 4),
        ("wheelbarrow", 13.0, 30.1),
        ("cooking_tripod", 16.5, 35.05),
        ("sawhorse", 49.5, 24.05),
        ("sawhorse", 37.0, 31.1),  # thêm bản 2
    ],
    "Level05_Swamp": [("hand_pump", 43.0, 30.1),
        ("fish_trap", 8.5, 8.1),
        ("mooring_post", 45.5, 12.05),
    ],
    "Level06_RangerStation": [("hand_pump", 36.5, 36), ("chopping_block", 7.5, 5),
        ("jerry_cans", 63.5, 13.05),
        ("picnic_table", 23.5, 28.05),
        ("jerry_cans", 44.5, 6.1),  # thêm bản 2
        ("picnic_table", 6.5, 35.1),  # thêm bản 2
    ],
    "Level07_ShantyTown": [("rain_barrel", 5.5, 19), ("rain_barrel", 22.5, 7),
        ("plastic_stools", 42.7, 19.3),
        ("clay_stove", 45.0, 19.1),
        ("water_jars", 4.5, 24.1),
        ("water_jars", 31.0, 33.1),  # thêm bản 2
    ],
    "Level08_Sewer": [("work_lamp", 21.5, 36), ("work_lamp", 22.5, 22),
        ("sandbag_pile", 44.5, 28.05),
        ("hazard_barrier", 32.5, 16.05),
        ("cable_drum", 5.0, 24.1),
        ("sandbag_pile", 17.0, 5.1),  # thêm bản 2
        ("hazard_barrier", 4.0, 7.1),  # thêm bản 2
    ],
    "Level09_NightMarket": [("vending_machine", 6.5, 23.1), ("vending_machine", 28.0, 23.1), # máy dãy trên bỏ: tiệm tạp hoá đã có máy; chỗ trống duy nhất là mép đường trơ trọi
        ("street_food_cart", 29.5, 20.1),
        ("ice_cooler", 31.8, 20.1),
        ("produce_baskets", 12.0, 21.1),
    ],
    "Level10_Harbor": [("fish_crates", 38.5, 34), ("fish_crates", 56.5, 34), ("fish_crates", 32.5, 7),
        ("rope_coil", 17.5, 14.05),
        ("pallet_jack", 39.5, 14.05),
        ("gas_cylinders", 29.5, 31.05),
        ("rope_coil", 47.5, 35.1),  # thêm bản 2
        ("pallet_jack", 3.0, 7.1),  # thêm bản 2
    ],
}


# Chỗ đặt chưa hợp lý (rà bằng mắt trên bản vẽ + kiểm tra tự động chân sprite/chồng lấn) → khoanh đỏ.
# ("at", x, y, bán kính ô, nhãn) · ("obj", tên GameObject, nhãn) · ("new", prop, x, y, nhãn). Nhãn None = cùng nhóm với vòng trước.
ISSUES = {
    "Level02_DiningLaundry": [
    ],
    "Level03_PrisonYard": [
        ("at", 24.0, 8.0, 1.8, "2 lính canh đứng chồng lên nhau"),
    ],
    "Level04_ForestEdge": [
        ("obj", "Camp Lantern Post", "đèn bão cắm xuyên vào lều chỉ huy"),
    ],
    "Level05_Swamp": [
        ("at", 40.4, 28.0, 1.1, "mồi thịt nằm giữa kênh nước sâu"),
        ("at", 3.9, 31.8, 1.6, "lính canh đứng lồng vào gốc cây chết"),
    ],
    "Level06_RangerStation": [
        ("at", 35.3, 10.8, 1.7, "cột cờ cắm trong vùng tán rừng"),
        ("at", 29.5, 10.4, 1.4, "biển chỉ đường nằm trong tán rừng"),
    ],
    "Level07_ShantyTown": [
        ("at", 21.7, 18.6, 1.9, "cột đèn kẹt giữa 2 sạp, chồng lên người"),
        ("at", 18.2, 21.0, 2.2, "người dân đứng lọt vào trong sạp hàng"),
    ],
    "Level08_Sewer": [
        ("at", 19.9, 3.3, 1.9, "thùng rác đường phố trong cống ngầm, lính đứng chồng"),
        ("at", 39.0, 3.2, 1.7, "thùng rác đường phố trong cống ngầm"),
    ],
    "Level09_NightMarket": [
        ("at", 20.5, 4.3, 1.7, "thùng rác chắn giữa đường"),
        ("at", 37.5, 4.3, 1.7, None),
        ("at", 42.6, 47.3, 1.2, "cột đèn mọc trong tán rừng"),
        ("at", 46.7, 51.4, 1.2, None),
    ],
    "Level10_Harbor": [
        ("at", 6.5, 36.3, 1.9, "bàn làm việc văn phòng đặt ngoài bãi container"),
        ("at", 26.6, 4.0, 1.9, None),
        ("at", 6.7, 9.9, 1.5, "cột đèn cắm vào chồng container"),
        ("obj", "Crane Console", "bàn điều khiển cẩu lấn vào chồng container"),
    ],
}
RED = (232, 64, 56)
CYAN = (90, 210, 230)

# Dời đồ có sẵn trên bản vẽ (chưa sửa scene): level → {tên GameObject: (x, y) chân mới}.
MOVES = {
    "Level01_Prison": {
        "Cell Locker": (2.7, 3.55),                        # sát tường trái (trước cách tường 1 ô)
        "Vent Cover - Rolled Bedding": (15.0, 9.36),       # hết chồng lên bó vải
        "Office Waiting Bench": (24.35, 16.5),             # từ giữa văn phòng lên góc trên-trái
        "Office Service Laundry Bundle": (13.8, 2.25),    # đồ giặt về kho tạp vụ
    },
}


def classify(name):
    n = name.lower()
    if "deep water" in n or "high water" in n:
        return "water", WATER
    if "shallow" in n:
        return "ground", SHALLOW
    if n == "ground detail" or "pipe passage" in n:
        return None, None
    if "lots" in n:   # lô đất dưới nhà: vẽ trước, nền đường đè lên
        return "lot", BLOCK
    if any(k in n for k in ("wall", "top ", "face ", "canopy", "fence", "blocker")):
        return "block", BLOCK
    for k, c in GROUND.items():
        if k.lower() in n:
            return "ground", c
    return "ground", GROUND["Floor"]


_guid_cache = None


def guid_to_png(guid):
    global _guid_cache
    if _guid_cache is None:
        _guid_cache = {}
        for meta in glob.glob(str(ROOT / "Assets/**/*.png.meta"), recursive=True):
            with open(meta) as f:
                for line in f:
                    if line.startswith("guid:"):
                        _guid_cache[line.split()[1]] = meta
                        break
    return _guid_cache.get(guid)


ALIGN = {0: (0.5, 0.5), 1: (0, 1), 2: (0.5, 1), 3: (1, 1), 4: (0, 0.5), 5: (1, 0.5), 6: (0, 0), 7: (0.5, 0), 8: (1, 0)}
_sprite_cache = {}


def load_sprite(file_id, guid):
    """→ (ảnh RGBA, pivot px tính từ trái-dưới, ppu) hoặc None."""
    key = (file_id, guid)
    if key in _sprite_cache:
        return _sprite_cache[key]
    meta = guid_to_png(guid)
    res = None
    if meta:
        text = open(meta).read()
        tex = Image.open(meta[:-5]).convert("RGBA")
        ppu = float(re.search(r"spritePixelsToUnits: ([\d.]+)", text).group(1))
        if file_id == "21300000":
            al = int(re.search(r"\n  alignment: (\d+)", text).group(1))
            pv = re.search(r"spritePivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}", text)
            px, py = (float(pv.group(1)), float(pv.group(2))) if al == 9 else ALIGN.get(al, (0.5, 0.5))
            res = (tex, (px * tex.width, py * tex.height), ppu)
        else:
            for blk in re.split(r"\n    - serializedVersion: 2\n", text):
                if re.search(r"internalID: %s\b" % re.escape(file_id), blk):
                    r = {k: float(re.search(r"\n\s+%s: ([-\d.e]+)" % k, blk).group(1)) for k in ("x", "y", "width", "height")}
                    al = int(re.search(r"alignment: (\d+)", blk).group(1))
                    pv = re.search(r"pivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}", blk)
                    px, py = (float(pv.group(1)), float(pv.group(2))) if al == 9 else ALIGN.get(al, (0.5, 0.5))
                    top = tex.height - r["y"] - r["height"]
                    crop = tex.crop((int(r["x"]), int(top), int(r["x"] + r["width"]), int(top + r["height"])))
                    res = (crop, (px * crop.width, py * crop.height), ppu)
                    break
    _sprite_cache[key] = res
    return res


def parse_scene(path):
    text = open(path).read() + "\n--- "
    gos, trs, tilemaps, renderers = {}, {}, [], []
    for m in re.finditer(r"^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- )", text, re.M | re.S):
        cls, fid, b = m.groups()
        if cls == "1" and "m_Name" in b:
            gos[fid] = (re.search(r"m_Name: (.*)", b).group(1), "m_IsActive: 1" in b)
        elif cls in ("4", "224") and "m_LocalPosition" in b:
            go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1)
            p = re.search(r"m_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)", b)
            q = re.search(r"m_LocalRotation: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+), w: ([-\d.e]+)", b)
            s = re.search(r"m_LocalScale: \{x: ([-\d.e]+), y: ([-\d.e]+)", b)
            father = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1)
            qz, qw = float(q.group(3)), float(q.group(4))
            trs[go] = dict(pos=(float(p.group(1)), float(p.group(2))), rot=2 * math.atan2(qz, qw),
                           scale=(float(s.group(1)), float(s.group(2))), father=father, ui=cls == "224", fid=fid)
        elif cls == "1839735485":
            go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1)
            cells = [(int(x), int(y)) for x, y in re.findall(r"- first: \{x: (-?\d+), y: (-?\d+), z: -?\d+\}", b)]
            tilemaps.append((go, cells))
        elif cls == "212":
            go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1)
            sp = re.search(r"m_Sprite: \{fileID: (-?\d+), guid: ([0-9a-f]+)", b)
            if not sp or "m_Enabled: 1" not in b:
                continue
            col = re.search(r"m_Color: \{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)\}", b)
            renderers.append(dict(go=go, sprite=(sp.group(1), sp.group(2)),
                                  layer=int(re.search(r"m_SortingLayer: (-?\d+)", b).group(1)),
                                  order=int(re.search(r"m_SortingOrder: (-?\d+)", b).group(1)),
                                  color=tuple(float(c) for c in col.groups()),
                                  flipx="m_FlipX: 1" in b, flipy="m_FlipY: 1" in b,
                                  draw_mode=int(re.search(r"m_DrawMode: (\d+)", b).group(1)),
                                  size=tuple(float(v) for v in re.search(r"m_Size: \{x: ([-\d.e]+), y: ([-\d.e]+)", b).groups())))
    by_fid = {t["fid"]: go for go, t in trs.items()}

    def world(go):
        """→ (x, y, góc, sx, sy, active, under_ui)."""
        x = y = ang = 0.0
        sx = sy = 1.0
        active, ui = True, False
        chain = []
        while go in trs:
            chain.append(go)
            go = by_fid.get(trs[go]["father"])
        for g in reversed(chain):   # từ gốc xuống lá
            t = trs[g]
            lx, ly = t["pos"][0] * sx, t["pos"][1] * sy
            c, s = math.cos(ang), math.sin(ang)
            x, y = x + lx * c - ly * s, y + lx * s + ly * c
            ang += t["rot"]
            sx, sy = sx * t["scale"][0], sy * t["scale"][1]
            active &= gos.get(g, ("", True))[1]
            ui |= t["ui"]
        return x, y, ang, sx, sy, active, ui
    return gos, tilemaps, renderers, world


def tint(img, color):
    r, g, b, a = color
    if (r, g, b, a) == (1, 1, 1, 1):
        return img
    bands = img.split()
    out = [bands[i].point(lambda v, k=k: int(v * k)) for i, k in enumerate((r, g, b, a))]
    return Image.merge("RGBA", out)


def render(scene_path):
    gos, tilemaps, renderers, world = parse_scene(scene_path)
    cells = []   # (kind, colour, x0, y0) theo world unit
    for go, cs in tilemaps:
        kind, colour = classify(gos[go][0])
        x, y, _, sx, sy, active, _ = world(go)
        if kind and active:
            cells += [(kind, colour, x + cx * sx, y + cy * sy) for cx, cy in cs]
    sprites = []
    moves = MOVES.get(Path(scene_path).stem, {})
    for r in renderers:
        x, y, ang, sx, sy, active, ui = world(r["go"])
        if not active or ui:
            continue
        x, y = moves.get(gos.get(r["go"], ("",))[0], (x, y))
        sp = load_sprite(*r["sprite"])
        if sp:
            sprites.append((r, sp, x, y, ang, sx, sy))
    if not cells:
        return None
    xs = [c[2] for c in cells]
    ys = [c[3] for c in cells]
    minx, maxx, miny, maxy = math.floor(min(xs)) - 2, math.ceil(max(xs)) + 3, math.floor(min(ys)) - 2, math.ceil(max(ys)) + 3
    head = 56
    W, H = int((maxx - minx) * PPU), int((maxy - miny) * PPU)
    img = Image.new("RGBA", (W, H + head), BG + (255,))
    d = ImageDraw.Draw(img)
    to_px = lambda wx, wy: ((wx - minx) * PPU, head + (maxy - wy) * PPU)

    for gx in range(minx, maxx + 1):   # giấy kẻ ô
        X = to_px(gx, 0)[0]
        d.line([(X, head), (X, H + head)], fill=GRID_MAJOR if gx % 8 == 0 else GRID)
    for gy in range(miny, maxy + 1):
        Y = to_px(0, gy)[1]
        d.line([(0, Y), (W, Y)], fill=GRID_MAJOR if gy % 8 == 0 else GRID)

    order = {"lot": -1, "ground": 0, "water": 1, "block": 2}
    for kind, colour, x0, y0 in sorted(cells, key=lambda c: order[c[0]]):
        X, Y = to_px(x0, y0 + 1)
        d.rectangle([X, Y, X + PPU - 1, Y + PPU - 1], fill=colour)
        if kind in ("block", "lot"):   # gạch chéo cho vật cản
            for k in range(0, 2 * PPU, 8):
                d.line([(X + max(0, k - PPU), Y + min(k, PPU) - 1), (X + min(k, PPU) - 1, Y + max(0, k - PPU))], fill=BLOCK_HATCH)
    for kind, colour, x0, y0 in cells:   # mép tường sáng nhẹ để đọc ranh giới
        if kind == "block":
            X, Y = to_px(x0, y0 + 1)
            d.rectangle([X, Y, X + PPU - 1, Y + PPU - 1], outline=(58, 68, 82))

    sprites.sort(key=lambda s: (s[0]["layer"], s[0]["order"], -s[3]))
    for r, (tex, (pvx, pvy), ppu), x, y, ang, sx, sy in sprites:
        im = tint(tex, r["color"])
        k = PPU / ppu
        if r["draw_mode"] != 0:   # sliced/tiled: kéo theo m_Size
            w, h = r["size"][0] * PPU, r["size"][1] * PPU
            pvx, pvy = pvx / im.width * w / k, pvy / im.height * h / k
            im = im.resize((max(1, int(w)), max(1, int(h))), Image.NEAREST)
            k = 1
        w, h = max(1, round(im.width * k * abs(sx))), max(1, round(im.height * k * abs(sy)))
        if (w, h) != im.size:
            im = im.resize((w, h), Image.NEAREST)
        px_, py_ = pvx * k * abs(sx), pvy * k * abs(sy)
        if r["flipx"] ^ (sx < 0):
            im, px_ = im.transpose(Image.FLIP_LEFT_RIGHT), w - px_
        if r["flipy"] ^ (sy < 0):
            im, py_ = im.transpose(Image.FLIP_TOP_BOTTOM), h - py_
        X, Y = to_px(x, y)
        deg = math.degrees(ang) % 360
        if abs(deg) > 1 and abs(deg - 360) > 1:
            big = Image.new("RGBA", (w * 3, h * 3))
            big.alpha_composite(im, (w, h))
            cx, cy = w + px_, h + (h - py_)
            big = big.rotate(deg, center=(cx, cy), resample=Image.NEAREST)
            img.alpha_composite(big, (int(X - cx), int(Y - cy))) if X - cx >= 0 and Y - cy >= 0 else img.paste(big, (int(X - cx), int(Y - cy)), big)
        else:
            ox, oy = int(round(X - px_)), int(round(Y - (h - py_)))
            img.paste(im, (ox, oy), im)
    return img, to_px, (W, H, head)


def place_label(d, box, text, size, fill, taken):
    """Nhãn quanh khung box (trên, dưới, trái, phải, xa dần); tránh các nhãn đã đặt trong taken."""
    f = ImageFont.truetype(FONT, size)
    tw, th = d.textlength(text, font=f), size + 4
    x0, y0, x1, y1 = box
    cands = [(x0, y0 - th - 4), (x0, y1 + 5), (x1 + 6, y0), (x0 - tw - 8, y0), (x0, y0 - 2 * th - 6),
             (x0, y1 + th + 8), (x1 + 6, y1 - th), (x0 - tw - 8, y1 - th), (x0, y0 - 3 * th - 8), (x0, y1 + 2 * th + 10)]
    for tx, ty in cands:
        rect = (tx - 3, ty - 2, tx + tw + 3, ty + th)
        if not any(rect[0] < q[2] and rect[2] > q[0] and rect[1] < q[3] and rect[3] > q[1] for q in taken):
            break
    else:
        tx, ty = cands[0]
        rect = (tx - 3, ty - 2, tx + tw + 3, ty + th)
    taken.append(rect)
    label(d, (tx, ty), text, size, fill)


def label(d, xy, text, size=14, fill=(230, 200, 120)):
    f = ImageFont.truetype(FONT, size)
    x, y = xy
    bb = d.textbbox((x, y), text, font=f)
    d.rectangle([bb[0] - 3, bb[1] - 2, bb[2] + 3, bb[3] + 2], fill=(10, 16, 24, 230))
    d.text((x, y), text, font=f, fill=fill)


def draw_level(scene_path):
    res = render(scene_path)
    if not res:
        return None
    img, to_px, (W, H, head) = res
    d = ImageDraw.Draw(img)
    name = Path(scene_path).stem
    placed = []
    for prop, x, y in PROPOSED.get(name, []):
        sp, (pvx, pvy) = proposed_sprite(prop)
        X, Y = to_px(x, y)
        ox, oy = int(X - pvx), int(Y - (sp.height - pvy))
        img.alpha_composite(sp, (ox, oy))
        bb = sp.getbbox()
        placed.append((prop.split("/")[-1], ox + bb[0], oy + bb[1], bb[2] - bb[0], bb[3] - bb[1]))
    moved_labels = []
    for mname, (ox_, oy_, nb) in moved_boxes(scene_path, to_px).items():   # đồ dời: khung xanh + mũi tên từ chỗ cũ
        (x0, y0, x1, y1), (fx, fy), (tx, ty) = nb, ox_, oy_
        d.rectangle([x0 - 3, y0 - 3, x1 + 3, y1 + 3], outline=CYAN, width=2)
        n = max(1, int(math.hypot(tx - fx, ty - fy) / 8))
        for i in range(0, n, 2):
            d.line([(fx + (tx - fx) * i / n, fy + (ty - fy) * i / n), (fx + (tx - fx) * (i + 1) / n, fy + (ty - fy) * (i + 1) / n)], fill=CYAN, width=2)
        d.ellipse([fx - 5, fy - 5, fx + 5, fy + 5], outline=CYAN, width=2)
        moved_labels.append(((x0, y0, x1, y1), "DỜI: " + mname))
    for prop, ox, oy, w, h in placed:   # khoanh tròn vàng, vẽ sau để không bị prop khác che
        cx, cy, r = ox + w / 2, oy + h / 2, max(w, h) / 2 * 1.2 + 4
        d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(20, 16, 8), width=4)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(250, 206, 70), width=2)
    taken = [(ox + w / 2 - max(w, h) * 0.6 - 4, oy + h / 2 - max(w, h) * 0.6 - 4, ox + w / 2 + max(w, h) * 0.6 + 4, oy + h / 2 + max(w, h) * 0.6 + 4) for _, ox, oy, w, h in placed] + [b for b, _ in moved_labels]   # né cả sprite
    for prop, ox, oy, w, h in placed:
        r = max(w, h) * 0.6 + 4
        place_label(d, (ox + w / 2 - r, oy + h / 2 - r, ox + w / 2 + r, oy + h / 2 + r), "MỚI: " + prop.replace("_", " "), 12, (230, 200, 120), taken)
    for box, text in moved_labels:
        place_label(d, box, text, 12, CYAN, taken)
    draw_issues(img, d, scene_path, to_px, taken)
    f = ImageFont.truetype(FONT, 26)
    d.rectangle([0, 0, W, head - 1], fill=(10, 16, 24))
    d.text((16, 12), name.replace("_", " · ", 1), font=f, fill=(225, 232, 236))
    lx = W - 16
    fs = ImageFont.truetype(FONT, 14)
    for text, col in reversed([("đi được", GROUND["Floor"]), ("nước", WATER), ("vật cản / tường", BLOCK), ("vật phẩm mới (khoanh vàng)", (250, 206, 70)), ("dời chỗ", CYAN), ("chưa hợp lý", RED)]):
        tw = d.textlength(text, font=fs)
        lx -= tw + 34
        d.rectangle([lx, 20, lx + 18, 36], fill=col, outline=(90, 104, 120))
        d.text((lx + 24, 20), text, font=fs, fill=(200, 210, 216))
    return img


def proposed_sprite(prop):
    """props/<tên>.png (vẽ mới, chân đáy-giữa) hoặc env:<đường dẫn trong Art/Environment> (pivot theo .meta)."""
    if prop.startswith("env:"):
        path = ROOT / "Assets/BreakoutIsle/Art/Environment" / (prop[4:] + ".png")
        guid = re.search(r"guid: (\w+)", open(str(path) + ".meta").read()).group(1)
        tex, (pvx, pvy), _ = load_sprite("21300000", guid)
        return tex, (pvx, pvy)
    sp = Image.open(NEW_PROPS / f"{prop}.png").convert("RGBA")
    return sp, (sp.width / 2, 2)


def moved_boxes(scene_path, to_px):
    """Tên đồ dời → (px chỗ cũ, px chỗ mới, khung sprite ở chỗ mới)."""
    moves = MOVES.get(Path(scene_path).stem, {})
    if not moves:
        return {}
    gos, _, renderers, world = parse_scene(scene_path)
    out = {}
    for r in renderers:
        name = gos.get(r["go"], ("",))[0]
        if name not in moves:
            continue
        x, y, *_ = world(r["go"])
        nx, ny = moves[name]
        tex, (pvx, pvy), ppu = load_sprite(*r["sprite"])
        bb = tex.getbbox()
        k = PPU / ppu
        X, Y = to_px(nx, ny)
        box = (X + (bb[0] - pvx) * k, Y - (tex.height - bb[1] - pvy) * k, X + (bb[2] - pvx) * k, Y - (tex.height - bb[3] - pvy) * k)
        out[name] = (to_px(x, y), (X, Y), box)
    return out


def draw_issues(img, d, scene_path, to_px, label_rects=()):
    """Khoanh đỏ các chỗ trong ISSUES, đánh số; nhãn None dùng chung số với vòng trước."""
    items = ISSUES.get(Path(scene_path).stem, [])
    if not items:
        return
    gos, _, renderers, world = parse_scene(scene_path)
    n = 0
    f = ImageFont.truetype(FONT, 15)
    taken = label_rects   # dùng chung danh sách nhãn MỚI/DỜI đã vẽ
    for it in items:
        if it[0] == "at":
            _, x, y, r, text = it
            X, Y = to_px(x, y)
            box = [X - r * PPU, Y - r * PPU, X + r * PPU, Y + r * PPU]
        elif it[0] == "new":
            _, prop, x, y, text = it
            sp = Image.open(NEW_PROPS / f"{prop}.png")
            X, Y = to_px(x, y)
            box = [X - sp.width / 2 - 10, Y - sp.height - 8, X + sp.width / 2 + 10, Y + 10]
        else:   # obj: khung các sprite mang tên đó
            _, name, text = it
            pts = []
            for r in renderers:
                if gos.get(r["go"], ("",))[0] != name:
                    continue
                sp = load_sprite(*r["sprite"])
                x, y, *_ = world(r["go"])
                if sp:
                    tex, (pvx, pvy), ppu = sp
                    bb = tex.getbbox() or (0, 0, tex.width, tex.height)
                    pts += [to_px(x + (bb[0] - pvx) / ppu, y + (tex.height - bb[1] - pvy) / ppu),
                            to_px(x + (bb[2] - pvx) / ppu, y + (tex.height - bb[3] - pvy) / ppu)]
            if not pts:
                continue
            xs, ys = [p[0] for p in pts], [p[1] for p in pts]
            box = [min(xs) - 12, min(ys) - 12, max(xs) + 12, max(ys) + 12]
        d.ellipse(box, outline=RED, width=4)
        if text is None:   # cùng nhóm với vòng trước: chỉ khoanh, không nhãn
            continue
        n += 1
        tag = f"{n}. {text}"
        tw = d.textlength(tag, font=f)
        # thử: dưới vòng, trên vòng, rồi lùi dần xuống — tránh nhãn đỏ khác và nhãn "MỚI"
        for tx, ty in [(box[0], box[3] + 6), (box[0], box[1] - 44), (box[0], box[3] + 30),
                       (box[2] + 6, (box[1] + box[3]) / 2 - 8), (box[0] - tw - 10, (box[1] + box[3]) / 2 - 8),
                       (box[0], box[3] + 54), (box[0], box[1] - 68)]:
            rect = (tx - 4, ty - 3, tx + tw + 4, ty + 20)
            if not any(rect[0] < q[2] and rect[2] > q[0] and rect[1] < q[3] and rect[3] > q[1] for q in taken):
                break
        taken.append(rect)
        d.rectangle(rect, fill=(40, 10, 12))
        d.text((tx, ty), tag, font=f, fill=(255, 196, 190))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    picks = sys.argv[1:]
    done = []
    for scene in sorted(SCENES.glob("Level*.unity")):
        if picks and not any(scene.stem.startswith(p) for p in picks):
            continue
        img = draw_level(scene)
        if img:
            img.convert("RGB").save(OUT / f"{scene.stem}.png")
            done.append((scene.stem, img))
            print(scene.stem, img.size)
    if not picks and done:   # ảnh tổng 10 level
        thumbs = []
        for name, im in done:
            k = 900 / max(im.size)
            thumbs.append(im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS))
        cols, cw, ch = 5, 920, max(t.height for t in thumbs) + 20
        sheet = Image.new("RGB", (cols * cw + 20, math.ceil(len(thumbs) / cols) * ch + 20), BG)
        for i, t in enumerate(thumbs):
            sheet.paste(t.convert("RGB"), (20 + (i % cols) * cw, 20 + (i // cols) * ch))
        sheet.save(OUT / "all_levels.png")


if __name__ == "__main__":
    main()
