"""Map 2 – công trình gỗ ngoài trời và nội thất cho các khu trong nhà (lều chỉ huy, chòi canh, văn phòng trạm, nhà máy).

Cùng quy ước với Tools/draw_map2_props.py: viền 1px gần đen, ramp trầm sáng trên-trái, nhiễu pixel nhẹ.
Mặt tiền nhìn từ phía nam (top-down 3/4); pivot = chân mặt tiền, cửa ở giữa hoặc lệch như ghi chú từng hàm.

python3 Tools/draw_map2_buildings.py
"""
import json
import math
import random

from PIL import Image, ImageDraw

from draw_map2_props import (CANVAS, CLEAR, CONCRETE, FOREST, IRON, OUTLINE, RANGER_GREEN, ROPE, RUST, TILES, WOOD, WOOD_DARK,
                             WOOD_GREY, feet_pivot, log_h, log_post, moss_patch, outline, plank, px, ramp, save, shadow)


def tin_roof(img, box, base, seed):
    x0, y0, x1, y1 = box
    r = ramp(base)
    rnd = random.Random(seed)
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            i = 3 if (x // 5) % 2 else 2
            if y >= y1 - 1:
                i = 0
            elif rnd.random() < 0.06:
                i -= 1
            px(img, x, y, r[i])
    for x in range(x0, x1 + 1, 5):
        ImageDraw.Draw(img).line([(x, y0), (x, y1 - 2)], fill=r[4])


def shingle_roof(img, box, base, seed):
    """Wooden shingle roof seen from the south: overlapping rows, darker towards the eave."""
    x0, y0, x1, y1 = box
    r = ramp(base)
    rnd = random.Random(seed)
    for y in range(y0, y1 + 1):
        row = (y - y0) // 4
        for x in range(x0, x1 + 1):
            i = 3 if (y - y0) % 4 else 1
            if ((x + row * 3) % 7) == 0:
                i = 1
            if rnd.random() < 0.08:
                i = max(0, i - 1)
            if y > y1 - 3:
                i = 0
            px(img, x, y, r[i])


def log_wall_front(img, box, base, seed):
    x0, y0, x1, y1 = box
    for i, cy in enumerate(range(y0 + 3, y1 + 1, 6)):
        log_h(img, x0, x1, cy, 6, base, seed + i)
    d = ImageDraw.Draw(img)
    for cy in range(y0 + 6, y1 + 1, 6):
        d.line([(x0, cy), (x1, cy)], fill=(40, 30, 24, 255))


def window(img, x, y, w=12, h=10, lit=True):
    d = ImageDraw.Draw(img)
    d.rectangle([x - 1, y - 1, x + w, y + h], fill=ramp(WOOD_DARK)[1])
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=(255, 214, 130, 255) if lit else (40, 52, 58, 255))
    d.line([(x + w // 2, y), (x + w // 2, y + h - 1)], fill=ramp(WOOD_DARK)[0])
    d.line([(x, y + h // 2), (x + w - 1, y + h // 2)], fill=ramp(WOOD_DARK)[0])
    if lit:
        px(img, x + 1, y + 1, (255, 246, 210, 255))


def door(img, cx, bottom, w=14, h=22, base=WOOD_DARK):
    d = ImageDraw.Draw(img)
    x0 = cx - w // 2
    for i, x in enumerate(range(x0, x0 + w, 4)):
        plank(img, (x, bottom - h, min(x0 + w - 1, x + 3), bottom), base, seed=700 + i, knots=False)
    d.rectangle([x0 - 1, bottom - h - 2, x0 + w, bottom - h], fill=ramp(WOOD)[3])
    px(img, x0 + w - 3, bottom - h // 2, ramp((190, 160, 70))[3])


# ---------------------------------------------------------------- exteriors
def command_tent():
    """Large olive command tent (160x128) with a rolled-up door flap in the middle and guy ropes."""
    img = Image.new("RGBA", (160, 128), CLEAR)
    d = ImageDraw.Draw(img)
    c = ramp(CANVAS)
    rnd = random.Random(31)
    # roof: ridge along the top, two slopes towards the viewer
    for y in range(14, 70):
        t = (y - 14) / 56
        half = int(52 + 26 * t)
        for x in range(80 - half, 80 + half + 1):
            u = (x - (80 - half)) / (2 * half)
            i = 3 if u < 0.45 else 2
            if (x - 80) % 18 == 0:
                i = 1
            if rnd.random() < 0.05:
                i -= 1
            px(img, x, y, c[max(0, i)])
    d.line([(28, 14), (132, 14)], fill=c[4], width=2)
    # front wall
    for y in range(70, 122):
        for x in range(4, 156):
            i = 2 if (x // 22) % 2 else 1
            if rnd.random() < 0.05:
                i -= 1
            px(img, x, y, c[max(0, i)])
    d.line([(4, 70), (155, 70)], fill=c[0], width=2)
    # door opening and rolled flaps
    d.polygon([(66, 121), (70, 80), (90, 80), (94, 121)], fill=(26, 26, 20, 255))
    d.rectangle([62, 76, 98, 82], fill=c[3])
    for x in (63, 97):
        d.line([(x, 82), (x - (3 if x < 80 else -3), 121)], fill=c[3], width=3)
    # patches, a sign and lanterns
    d.rectangle([22, 88, 34, 98], fill=ramp((150, 140, 90))[2], outline=c[0])
    d.rectangle([118, 92, 134, 102], fill=ramp((150, 140, 90))[1], outline=c[0])
    d.rectangle([100, 86, 114, 96], fill=(214, 200, 160, 255), outline=OUTLINE)
    d.line([(102, 90), (112, 90)], fill=(60, 60, 50, 255))
    for x in (8, 152):
        d.line([(x, 72), (x + (-6 if x < 80 else 6), 124)], fill=ramp(ROPE)[2])
    for x in (40, 120):
        d.line([(x, 24), (x, 70)], fill=c[1])
    img = outline(img)
    img = shadow(img, 80, 123, 76, 4)
    save(img, FOREST / "command_tent.png")


def ranger_office():
    """Log ranger office (192x160): shingle roof, porch with posts, lit windows, centred door and a ranger sign."""
    img = Image.new("RGBA", (192, 160), CLEAR)
    d = ImageDraw.Draw(img)
    shingle_roof(img, (6, 10, 185, 62), (86, 66, 52), seed=40)
    d.line([(6, 10), (185, 10)], fill=ramp((86, 66, 52))[4])
    # chimney
    d.rectangle([150, 0, 162, 18], fill=ramp(CONCRETE)[2], outline=OUTLINE)
    log_wall_front(img, (12, 62, 179, 150), (112, 82, 56), seed=50)
    window(img, 34, 86, 18, 14)
    window(img, 140, 86, 18, 14)
    door(img, 96, 150, 18, 30)
    # porch roof and posts
    d.rectangle([62, 106, 130, 112], fill=ramp(RANGER_GREEN)[2], outline=OUTLINE)
    for x in (64, 128):
        log_post(img, x, 112, 152, 4, WOOD_DARK, seed=x, cap=False)
    # sign board above the door
    d.rectangle([70, 70, 122, 82], fill=ramp(RANGER_GREEN)[1], outline=OUTLINE)
    for i, x in enumerate(range(74, 120, 5)):
        d.line([(x, 75), (x + 2, 75)], fill=(214, 200, 150, 255))
        d.line([(x, 78), (x + 3, 78)], fill=(214, 200, 150, 255))
    # steps
    d.rectangle([84, 150, 108, 155], fill=ramp(WOOD)[2], outline=OUTLINE)
    moss_patch(img, 20, 148, 8, 3, seed=2)
    img = outline(img)
    img = shadow(img, 96, 155, 90, 4)
    save(img, FOREST / "ranger_office.png")


def woodcutter_cabin():
    """Small woodcutter's cabin (128x128) with a stone chimney and an axe stump beside the door (decor)."""
    img = Image.new("RGBA", (128, 128), CLEAR)
    d = ImageDraw.Draw(img)
    shingle_roof(img, (4, 16, 123, 58), (96, 72, 54), seed=60)
    d.rectangle([92, 2, 104, 22], fill=ramp((120, 116, 108))[2], outline=OUTLINE)
    for y in range(4, 22, 4):
        d.line([(93, y), (103, y)], fill=ramp((120, 116, 108))[0])
    log_wall_front(img, (10, 58, 117, 120), (104, 78, 54), seed=70)
    window(img, 22, 74, 14, 12)
    door(img, 76, 120, 16, 26)
    img = outline(img)
    img = shadow(img, 64, 123, 58, 4)
    save(img, FOREST / "woodcutter_cabin.png")


def fishing_hut():
    """Stilted fishing hut (128x128) with nets hung on the side (decor on the swamp bank)."""
    img = Image.new("RGBA", (128, 128), CLEAR)
    d = ImageDraw.Draw(img)
    for x in (18, 46, 82, 110):
        log_post(img, x, 70, 124, 5, WOOD_DARK, seed=x, cap=False)
    for i, x in enumerate(range(8, 120, 6)):
        plank(img, (x, 66, x + 5, 74), WOOD, seed=80 + i, knots=False)
    for i, x in enumerate(range(14, 114, 6)):
        plank(img, (x, 32, x + 5, 66), WOOD_GREY, seed=90 + i)
    thatch = ramp((150, 128, 76))
    for y in range(6, 34):
        t = (y - 6) / 28
        half = int(20 + 42 * t)
        for x in range(64 - half, 64 + half + 1):
            i = 3 if x < 64 + half * 0.4 else 1
            if (x + y * 2) % 5 == 0:
                i -= 1
            px(img, x, y, thatch[max(0, i)])
    window(img, 28, 42, 12, 10)
    d.rectangle([70, 40, 84, 66], fill=(28, 24, 20, 255))
    # nets
    for x in range(92, 112, 3):
        d.line([(x, 38), (x + 2, 62)], fill=ramp((180, 170, 140))[1])
    for y in range(40, 62, 4):
        d.line([(92, y), (112, y + 1)], fill=ramp((180, 170, 140))[1])
    img = outline(img)
    img = shadow(img, 64, 124, 56, 4)
    save(img, FOREST / "fishing_hut.png")


# ---------------------------------------------------------------- interior props
def map_table():
    img = Image.new("RGBA", (96, 64), CLEAR)
    d = ImageDraw.Draw(img)
    for i, y in enumerate(range(18, 34, 4)):
        plank(img, (8, y, 87, y + 3), WOOD, seed=120 + i, vertical=False, knots=False)
    for x in (12, 82):
        d.rectangle([x - 2, 34, x + 2, 60], fill=ramp(WOOD_DARK)[2])
    d.polygon([(18, 16), (74, 14), (78, 30), (20, 32)], fill=(214, 200, 160, 255), outline=OUTLINE)
    for pts, col in (([(26, 22), (40, 26), (52, 20), (66, 24)], (120, 90, 60, 255)), ([(30, 28), (44, 24)], (70, 110, 150, 255))):
        d.line(pts, fill=col)
    d.ellipse([56, 21, 60, 25], fill=(200, 60, 50, 255))
    d.rectangle([80, 8, 86, 16], fill=(255, 220, 130, 255), outline=OUTLINE)
    img = outline(img)
    img = shadow(img, 48, 61, 38, 3)
    save(img, FOREST / "map_table.png")


def camp_cot():
    img = Image.new("RGBA", (64, 96), CLEAR)
    d = ImageDraw.Draw(img)
    d.rectangle([14, 10, 50, 86], fill=ramp(IRON)[1], outline=OUTLINE)
    d.rectangle([17, 13, 47, 83], fill=ramp(CANVAS)[2])
    d.rectangle([19, 15, 45, 30], fill=(206, 200, 180, 255))
    d.rectangle([17, 40, 47, 80], fill=ramp(RANGER_GREEN)[2])
    for y in range(44, 80, 6):
        d.line([(18, y), (46, y)], fill=ramp(RANGER_GREEN)[1])
    img = outline(img)
    img = shadow(img, 32, 90, 22, 3)
    save(img, FOREST / "camp_cot.png")


def weapon_rack():
    img = Image.new("RGBA", (64, 80), CLEAR)
    d = ImageDraw.Draw(img)
    for i, x in enumerate(range(8, 56, 6)):
        plank(img, (x, 12, x + 5, 74), WOOD_DARK, seed=140 + i, knots=False)
    for x in (18, 30, 42):
        d.line([(x, 18), (x + 2, 64)], fill=ramp(IRON)[1], width=3)
        d.rectangle([x - 1, 50, x + 4, 66], fill=ramp(WOOD)[2])
    d.rectangle([6, 10, 57, 14], fill=ramp(WOOD)[3], outline=OUTLINE)
    img = outline(img)
    img = shadow(img, 32, 76, 24, 3)
    save(img, FOREST / "weapon_rack.png")


def wood_stove():
    img = Image.new("RGBA", (64, 80), CLEAR)
    d = ImageDraw.Draw(img)
    d.rectangle([28, 2, 36, 40], fill=ramp(IRON)[1], outline=OUTLINE)
    d.rectangle([14, 38, 50, 72], fill=ramp(IRON)[1], outline=OUTLINE)
    d.rectangle([20, 48, 44, 64], fill=(40, 30, 24, 255))
    d.rectangle([23, 52, 41, 62], fill=(236, 130, 50, 255))
    d.rectangle([26, 55, 38, 60], fill=(255, 210, 110, 255))
    img = outline(img)
    img = shadow(img, 32, 74, 22, 3)
    save(img, FOREST / "wood_stove.png")


def supply_shelf():
    img = Image.new("RGBA", (96, 96), CLEAR)
    d = ImageDraw.Draw(img)
    for i, x in enumerate(range(10, 86, 6)):
        plank(img, (x, 14, x + 5, 88), WOOD, seed=160 + i, knots=False)
    rnd = random.Random(4)
    for y in (30, 52, 74):
        d.rectangle([8, y, 87, y + 3], fill=ramp(WOOD_DARK)[2], outline=OUTLINE)
        x = 12
        while x < 80:
            w = rnd.randint(6, 12)
            h = rnd.randint(8, 14)
            col = rnd.choice([(150, 110, 70), (100, 130, 90), (170, 160, 120), (120, 90, 140), (90, 110, 140)])
            d.rectangle([x, y - h, x + w, y - 1], fill=ramp(col)[2], outline=OUTLINE)
            x += w + 2
    img = outline(img)
    img = shadow(img, 48, 90, 38, 3)
    save(img, FOREST / "supply_shelf.png")


def big_generator():
    img = Image.new("RGBA", (128, 96), CLEAR)
    d = ImageDraw.Draw(img)
    g = ramp((170, 134, 54))
    d.rectangle([10, 30, 118, 86], fill=g[2], outline=OUTLINE)
    d.line([(11, 31), (117, 31)], fill=g[4])
    for y in range(40, 78, 4):
        d.line([(20, y), (60, y)], fill=g[0])
    d.rectangle([70, 40, 108, 64], fill=(40, 44, 44, 255), outline=OUTLINE)
    for x in (78, 90, 100):
        d.ellipse([x - 3, 46, x + 3, 52], fill=(110, 220, 110, 255) if x != 100 else (230, 90, 70, 255))
    d.rectangle([84, 8, 94, 30], fill=ramp(IRON)[2], outline=OUTLINE)
    d.rectangle([10, 86, 118, 90], fill=ramp(IRON)[0])
    img = outline(img)
    img = shadow(img, 64, 90, 56, 3)
    save(img, FOREST / "big_generator.png")


# ---------------------------------------------------------------- interior tiles
def interior_tiles():
    """Tent canvas floor and the interior back-wall tiles (canvas for the tent, logs for cabins/the tower)."""
    img = Image.new("RGBA", (32, 32), CLEAR)
    rnd = random.Random(3)
    c = ramp((104, 100, 76))
    for y in range(32):
        for x in range(32):
            i = 2 if (x + y) % 8 else 1
            if rnd.random() < 0.08:
                i += rnd.choice((-1, 1))
            px(img, x, y, c[max(0, min(4, i))])
    save(img, TILES / "tent_floor.png")

    img = Image.new("RGBA", (32, 32), CLEAR)
    c = ramp(CANVAS)
    for y in range(32):
        for x in range(32):
            i = 2 if (x // 8) % 2 else 3
            if y > 26:
                i = 0
            px(img, x, y, c[i])
    save(img, TILES / "canvas_wall.png")


def write_manifest():
    files = ["command_tent.png", "ranger_office.png", "woodcutter_cabin.png", "fishing_hut.png", "map_table.png", "camp_cot.png",
             "weapon_rack.png", "wood_stove.png", "supply_shelf.png", "big_generator.png"]
    path = FOREST / "props.json"
    data = json.loads(path.read_text())
    by_file = {p["file"]: p for p in data["props"]}
    for name in files:
        img = Image.open(FOREST / name)
        pivot = feet_pivot(img.height)
        by_file[name] = {"id": name[:-4], "file": name, "size": [img.width, img.height], "pixelsPerUnit": 32, "pivot": pivot,
                         "anchor": "feet", "role": "authored_extra", "occlusionPolicy": "normal"}
    data["props"] = list(by_file.values())
    path.write_text(json.dumps(data, indent=2) + "\n")
    tpath = TILES / "tiles.json"
    tdata = json.loads(tpath.read_text())
    known = {t.get("file") for t in tdata["tiles"]}
    for name in ("tent_floor.png", "canvas_wall.png"):
        if name not in known:
            tdata["tiles"].append({"id": name[:-4], "file": name, "size": [32, 32], "pixelsPerUnit": 32})
    tpath.write_text(json.dumps(tdata, indent=2) + "\n")


if __name__ == "__main__":
    command_tent()
    ranger_office()
    woodcutter_cabin()
    fishing_hut()
    map_table()
    camp_cot()
    weapon_rack()
    wood_stove()
    supply_shelf()
    big_generator()
    interior_tiles()
    write_manifest()
