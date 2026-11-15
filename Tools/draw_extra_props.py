"""Hand-authored pixel art for Level 3 (prison yard) and Map 2 (forest, swamp, ranger station).

Everything is drawn deterministically with Pillow in the existing house style: a 1px near-black outline
(13,20,24), muted desaturated ramps, a light source from the upper left and light per-pixel texture noise.
Some props are recolours of existing generated art (gate -> wooden bridge gate / electric fence) so they stay
consistent with the prison set.

Run from the repository root:  python3 Tools/draw_extra_props.py
"""
import colorsys
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path("Assets/BreakoutIsle/Art/Environment")
PRISON = ROOT / "Prison/Props"
OUTLINE = (13, 20, 24, 255)
CLEAR = (0, 0, 0, 0)


def ramp(base, steps=(-0.30, -0.15, 0.0, 0.14, 0.26)):
    """Returns a dark->light ramp around an RGB base colour."""
    h, l, s = colorsys.rgb_to_hls(*(c / 255 for c in base))
    out = []
    for d in steps:
        r, g, b = colorsys.hls_to_rgb(h, max(0.0, min(1.0, l + d)), s)
        out.append((int(r * 255), int(g * 255), int(b * 255), 255))
    return out


def noise_fill(img, box, ramp_colors, seed, idx=2, spread=1):
    rnd = random.Random(seed)
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if 0 <= x < img.width and 0 <= y < img.height:
                i = max(0, min(len(ramp_colors) - 1, idx + rnd.randint(-spread, spread) * (rnd.random() < 0.16)))
                img.putpixel((x, y), ramp_colors[i])


def outline(img):
    """Adds the house 1px dark outline around every opaque region."""
    src = img.copy()
    px = src.load()
    w, h = src.size
    for y in range(h):
        for x in range(w):
            if px[x, y][3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] > 0 and px[nx, ny] != OUTLINE:
                    img.putpixel((x, y), OUTLINE)
                    break
    return img


def bevel_rect(img, box, base, seed, highlight=True):
    r = ramp(base)
    noise_fill(img, box, r, seed)
    x0, y0, x1, y1 = box
    d = ImageDraw.Draw(img)
    if highlight:
        d.line([(x0, y0), (x1, y0)], fill=r[4])
        d.line([(x0, y0), (x0, y1)], fill=r[3])
    d.line([(x0, y1), (x1, y1)], fill=r[0])
    d.line([(x1, y0), (x1, y1)], fill=r[1])


def shadow(img, cx, cy, rx, ry, alpha=70):
    layer = Image.new("RGBA", img.size, CLEAR)
    ImageDraw.Draw(layer).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=(8, 12, 14, alpha))
    return Image.alpha_composite(layer, img)


def save(img, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)
    print("wrote", path)


# ---------------------------------------------------------------- recolours of existing art
def recolor(src, hue_shift=None, target=None, sat=None, light=0.0):
    out = src.copy()
    px = out.load()
    th = colorsys.rgb_to_hls(*(c / 255 for c in target))[0] if target else None
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r, g, b) == OUTLINE[:3]:
                continue
            h, l, s = colorsys.rgb_to_hls(r / 255, g / 255, b / 255)
            if th is not None:
                h = th
            if sat is not None:
                s = sat
            l = max(0, min(1, l + light))
            nr, ng, nb = colorsys.hls_to_rgb(h, l, s)
            px[x, y] = (int(nr * 255), int(ng * 255), int(nb * 255), a)
    return out


def wooden_bridge_gate():
    for i in range(4):
        src = Image.open(PRISON / f"gate_{i:02d}.png").convert("RGBA")
        save(recolor(src, target=(120, 82, 48), sat=0.38, light=0.02), ROOT / f"Forest/Props/bridge_gate_{i:02d}.png")


def electric_fence():
    src = Image.open(PRISON / "gate_00.png").convert("RGBA")
    powered = recolor(src, target=(70, 78, 60), sat=0.12, light=-0.02)
    d = ImageDraw.Draw(powered)
    # hazard stripe along the lintel and insulators on the posts
    for x in range(14, 82, 6):
        d.polygon([(x, 22), (x + 3, 22), (x + 6, 27), (x + 3, 27)], fill=(214, 176, 54, 255))
    for y in (36, 52, 68):
        for x in (12, 83):
            d.rectangle([x - 1, y - 1, x + 1, y + 1], fill=(222, 222, 200, 255))
    # sign
    d.rectangle([40, 46, 55, 57], fill=(214, 176, 54, 255), outline=OUTLINE)
    d.line([(48, 48), (45, 52), (50, 52), (47, 56)], fill=OUTLINE)
    save(powered, ROOT / "Forest/Props/electric_fence_on.png")
    off = recolor(powered, sat=0.05, light=-0.06)
    save(off, ROOT / "Forest/Props/electric_fence_off.png")
    # a wide-open "cut power" version shows the gap you can slip through
    gap = Image.open(PRISON / "gate_03.png").convert("RGBA")
    save(recolor(gap, target=(70, 78, 60), sat=0.08, light=-0.06), ROOT / "Forest/Props/electric_fence_gap.png")


def spark():
    img = Image.new("RGBA", (16, 16), CLEAR)
    d = ImageDraw.Draw(img)
    pts = [(8, 1), (6, 6), (10, 7), (5, 15), (12, 8), (8, 7), (11, 1)]
    d.polygon(pts, fill=(255, 238, 120, 255), outline=(255, 255, 230, 255))
    save(img, ROOT / "Forest/Props/spark.png")


# ---------------------------------------------------------------- yard (Level 3)
def chain_fence_frames():
    """Three-tile fence section (96x32) matching fence_tile, in four cut frames: intact -> hole cut through."""
    for frame in range(4):
        img = Image.new("RGBA", (96, 32), CLEAR)
        for x0 in (0, 32, 64):
            bevel_rect(img, (x0, 4, x0 + 31, 5), (110, 118, 122), seed=3 + x0)
            bevel_rect(img, (x0, 28, x0 + 31, 29), (90, 98, 104), seed=4 + x0)
            bevel_rect(img, (x0 + 14, 2, x0 + 17, 31), (96, 106, 112), seed=5 + x0)
        hole = [0, 6, 10, 13][frame]
        cx, cy = 40, 17
        for y in range(6, 28):
            for x in range(0, 96):
                if (x % 32) in (14, 15, 16, 17):
                    continue
                if not ((x + y) % 6 == 0 or (x - y) % 6 == 0):
                    continue
                if hole and (x - cx) ** 2 + ((y - cy) * 1.4) ** 2 < hole ** 2:
                    continue
                img.putpixel((x, y), (120, 128, 132, 255))
        if hole:
            for a in range(0, 360, 24):
                rx = cx + int(math.cos(math.radians(a)) * (hole + 1))
                ry = cy + int(math.sin(math.radians(a)) * (hole + 1) / 1.4)
                if 0 <= rx < 96 and 0 <= ry < 32:
                    img.putpixel((rx, ry), (196, 202, 204, 255))
        for x in range(0, 96, 3):
            img.putpixel((x, 1 + (x // 3) % 2), (170, 176, 178, 255))
        save(img, ROOT / f"Yard/Props/fence_cut_{frame:02d}.png")


def fence_tile():
    img = Image.new("RGBA", (32, 32), CLEAR)
    bevel_rect(img, (0, 4, 31, 5), (110, 118, 122), seed=3)
    bevel_rect(img, (0, 28, 31, 29), (90, 98, 104), seed=4)
    bevel_rect(img, (14, 2, 17, 31), (96, 106, 112), seed=5)
    for y in range(6, 28):
        for x in range(0, 32):
            if 14 <= x <= 17:
                continue
            if (x + y) % 6 == 0 or (x - y) % 6 == 0:
                img.putpixel((x, y), (120, 128, 132, 255))
    for x in range(0, 32, 3):
        img.putpixel((x, 1 + (x // 3) % 2), (170, 176, 178, 255))
    save(img, ROOT / "Yard/Props/fence_tile.png")


def watchtower():
    """Wooden watchtower (96x128) with a lamp housing."""
    img = Image.new("RGBA", (96, 128), CLEAR)
    d = ImageDraw.Draw(img)
    wood = (104, 76, 52)
    # legs and cross braces
    for x0, x1 in ((18, 30), (74, 66)):
        d.line([(x0, 124), (x1, 52)], fill=ramp(wood)[1], width=4)
    for x0, x1 in ((22, 74), (74, 22)):
        d.line([(x0, 118), (x1, 70)], fill=ramp(wood)[0], width=2)
    d.line([(26, 96), (70, 96)], fill=ramp(wood)[2], width=2)
    # platform
    bevel_rect(img, (12, 46, 84, 54), (122, 90, 60), seed=11)
    # cabin walls
    bevel_rect(img, (18, 22, 78, 46), (96, 70, 48), seed=12)
    for x in range(22, 76, 6):
        d.line([(x, 24), (x, 45)], fill=ramp((96, 70, 48))[1])
    # window and lamp
    d.rectangle([34, 28, 62, 40], fill=(26, 34, 40, 255))
    bevel_rect(img, (42, 30, 54, 38), (130, 136, 140), seed=13)
    d.ellipse([45, 31, 51, 37], fill=(255, 236, 160, 255))
    # roof
    d.polygon([(10, 22), (48, 4), (86, 22)], fill=ramp((70, 82, 74))[2])
    d.line([(10, 22), (48, 4)], fill=ramp((70, 82, 74))[4])
    d.line([(48, 4), (86, 22)], fill=ramp((70, 82, 74))[1])
    d.line([(10, 22), (86, 22)], fill=ramp((70, 82, 74))[0])
    img = outline(img)
    img = shadow(img, 48, 124, 30, 4)
    save(img, ROOT / "Yard/Props/watchtower.png")


def spotlight_pool():
    size = 96
    img = Image.new("RGBA", (size, size), CLEAR)
    c = size / 2
    for y in range(size):
        for x in range(size):
            dist = math.hypot(x + 0.5 - c, y + 0.5 - c) / c
            if dist > 1:
                continue
            a = int(150 * (1 - dist ** 2.2))
            band = 1 if dist < 0.82 else 0
            img.putpixel((x, y), (255, 244, 190 + 30 * band, a))
    save(img, ROOT / "Yard/Props/spotlight_pool.png")


def crates():
    img = Image.new("RGBA", (64, 64), CLEAR)
    d = ImageDraw.Draw(img)
    wood = (132, 98, 62)
    def crate(x0, y0, x1, y1, seed):
        bevel_rect(img, (x0, y0, x1, y1), wood, seed)
        r = ramp(wood)
        d.line([(x0 + 2, y0 + 2), (x1 - 2, y1 - 2)], fill=r[1], width=2)
        d.line([(x0 + 2, y1 - 2), (x1 - 2, y0 + 2)], fill=r[1], width=2)
        d.rectangle([x0, y0, x1, y1], outline=r[0])
    crate(8, 34, 34, 58, 21)
    crate(32, 38, 56, 60, 22)
    crate(18, 12, 44, 36, 23)
    # rope hanging over the wall
    for y in range(4, 34):
        img.putpixel((48 + (y // 5) % 2, y), (196, 170, 112, 255))
    img = outline(img)
    img = shadow(img, 32, 60, 26, 3)
    save(img, ROOT / "Yard/Props/climb_crates.png")


def workbench():
    img = Image.new("RGBA", (96, 96), CLEAR)
    d = ImageDraw.Draw(img)
    bevel_rect(img, (12, 44, 84, 54), (138, 104, 66), seed=31)
    for x in (16, 78):
        bevel_rect(img, (x, 54, x + 4, 76), (100, 74, 48), seed=x)
    # tools on the bench
    bevel_rect(img, (22, 38, 40, 43), (120, 126, 130), seed=32)   # vice
    d.line([(50, 42), (64, 36)], fill=(160, 120, 70, 255), width=2)  # saw handle
    d.line([(64, 36), (78, 41)], fill=(176, 182, 186, 255), width=3)  # saw blade
    d.rectangle([26, 60, 70, 62], fill=(84, 62, 40, 255))  # shelf
    img = outline(img)
    img = shadow(img, 48, 76, 36, 3)
    save(img, ROOT / "Yard/Props/workbench.png")


# ---------------------------------------------------------------- forest / swamp / station (Map 2)
def dig_spot():
    for name, marked in (("dig_mound", False), ("dig_marked", True)):
        img = Image.new("RGBA", (64, 64), CLEAR)
        d = ImageDraw.Draw(img)
        earth = ramp((104, 78, 56))
        d.ellipse([12, 34, 52, 54], fill=earth[1])
        d.ellipse([16, 33, 48, 48], fill=earth[2])
        d.ellipse([22, 34, 40, 42], fill=earth[3])
        rnd = random.Random(7)
        for _ in range(26):
            x, y = rnd.randint(16, 48), rnd.randint(36, 50)
            if img.getpixel((x, y))[3]:
                img.putpixel((x, y), earth[rnd.choice((0, 4))])
        if marked:
            red = (196, 56, 44, 255)
            d.line([(24, 30), (40, 46)], fill=red, width=3)
            d.line([(40, 30), (24, 46)], fill=red, width=3)
        img = outline(img)
        save(img, ROOT / f"Forest/Props/{name}.png")


def skiff():
    img = Image.new("RGBA", (96, 64), CLEAR)
    d = ImageDraw.Draw(img)
    hull = ramp((112, 84, 58))
    d.polygon([(6, 30), (90, 30), (78, 50), (18, 50)], fill=hull[2])
    d.polygon([(10, 33), (86, 33), (76, 46), (20, 46)], fill=hull[1])
    for x in range(14, 84, 10):
        d.line([(x, 34), (x + 4, 45)], fill=hull[0])
    d.line([(6, 30), (90, 30)], fill=hull[4], width=2)
    # bench and oar
    d.rectangle([40, 33, 56, 36], fill=hull[3])
    d.line([(30, 24), (70, 52)], fill=(176, 140, 88, 255), width=2)
    d.ellipse([66, 48, 76, 56], fill=(176, 140, 88, 255))
    img = outline(img)
    save(img, ROOT / "Forest/Props/skiff.png")


def dam_wall():
    img = Image.new("RGBA", (96, 64), CLEAR)
    stone = (98, 108, 104)
    for row, y in enumerate(range(8, 56, 8)):
        off = 0 if row % 2 == 0 else 8
        for x in range(4 - off, 92, 16):
            bevel_rect(img, (max(4, x), y, min(91, x + 15), y + 7), stone, seed=x * 7 + y)
    d = ImageDraw.Draw(img)
    d.rectangle([40, 24, 56, 55], fill=(40, 52, 58, 255))  # sluice opening
    for y in range(26, 55, 4):
        d.line([(41, y), (55, y)], fill=(120, 128, 130, 255))
    img = outline(img)
    save(img, ROOT / "Forest/Props/dam_wall.png")


def truck():
    img = Image.new("RGBA", (128, 96), CLEAR)
    d = ImageDraw.Draw(img)
    body = (78, 96, 82)
    # cargo box with canvas
    bevel_rect(img, (8, 18, 86, 70), (110, 104, 78), seed=41)
    for x in range(14, 86, 12):
        d.line([(x, 20), (x, 69)], fill=ramp((110, 104, 78))[1])
    d.rectangle([28, 50, 66, 70], fill=(30, 36, 34, 255))  # open tailgate gap
    # cab
    bevel_rect(img, (86, 34, 120, 70), body, seed=42)
    d.rectangle([92, 38, 114, 50], fill=(70, 100, 116, 255))
    d.line([(93, 39), (100, 39)], fill=(150, 186, 200, 255))
    # chassis + wheels
    bevel_rect(img, (6, 70, 122, 74), (48, 52, 54), seed=43)
    for cx in (24, 66, 104):
        d.ellipse([cx - 9, 66, cx + 9, 84], fill=(30, 32, 34, 255))
        d.ellipse([cx - 4, 71, cx + 4, 79], fill=(110, 114, 116, 255))
    img = outline(img)
    img = shadow(img, 64, 86, 58, 4)
    save(img, ROOT / "Forest/Props/truck.png")


def tripwire():
    img = Image.new("RGBA", (96, 16), CLEAR)
    d = ImageDraw.Draw(img)
    for x in (2, 90):
        bevel_rect(img, (x, 2, x + 3, 14), (110, 84, 58), seed=x)
    d.line([(5, 8), (90, 8)], fill=(214, 210, 196, 255))
    d.ellipse([44, 7, 50, 13], fill=(206, 170, 64, 255), outline=OUTLINE)  # bell
    save(img, ROOT / "Forest/Props/tripwire.png")


def station_desk_and_sign():
    img = Image.new("RGBA", (64, 64), CLEAR)
    d = ImageDraw.Draw(img)
    bevel_rect(img, (30, 12, 34, 58), (100, 74, 48), seed=51)
    bevel_rect(img, (10, 14, 54, 32), (150, 118, 72), seed=52)
    pine = (52, 92, 64, 255)
    d.polygon([(32, 16), (24, 24), (28, 24), (22, 30), (42, 30), (36, 24), (40, 24)], fill=pine)
    d.rectangle([31, 30, 33, 31], fill=(84, 60, 40, 255))
    img = outline(img)
    save(img, ROOT / "Forest/Props/ranger_sign.png")


def path_signs():
    """Biển gỗ chỉ đường (Switch Scene rừng → phố): cùng cột/ván với ranger_sign, mũi tên kem sáng để đọc được
    trong đêm. Hướng là hướng trên màn hình (top-down): up = đi thẳng lên, left/right = rẽ."""
    cream, burnt = (229, 204, 156, 255), (84, 60, 40, 255)
    shaft_head = {
        "right": ([(17, 21), (35, 25)], [(35, 16), (45, 23), (35, 30)]),
        "left": ([(29, 21), (47, 25)], [(29, 16), (19, 23), (29, 30)]),
        "up": ([(29, 23), (35, 30)], [(32, 15), (24, 23), (40, 23)]),
    }
    for name, (shaft, head) in shaft_head.items():
        img = Image.new("RGBA", (64, 64), CLEAR)
        d = ImageDraw.Draw(img)
        bevel_rect(img, (30, 12, 34, 58), (100, 74, 48), seed=51)
        bevel_rect(img, (10, 14, 54, 32), (150, 118, 72), seed=52)
        d.rectangle(shaft, fill=cream)
        d.polygon(head, fill=cream)
        # bóng khắc dưới-phải để mũi tên nổi khỏi ván (sáng trên-trái)
        px = img.load()
        for y in range(31, 14, -1):
            for x in range(53, 10, -1):
                if px[x, y] != cream and px[x - 1, y - 1] == cream:
                    px[x, y] = burnt
        img = outline(img)
        save(img, ROOT / f"Forest/Props/path_sign_{name}.png")


if __name__ == "__main__":
    wooden_bridge_gate()
    electric_fence()
    spark()
    chain_fence_frames()
    fence_tile()
    watchtower()
    spotlight_pool()
    crates()
    workbench()
    dig_spot()
    skiff()
    dam_wall()
    truck()
    tripwire()
    station_desk_and_sign()
    path_signs()


# ---------------------------------------------------------------- import manifests
def feet_pivot(h):
    return [0.5, round(2.0 / h, 4)]


MANIFEST = {
    "Yard/Props": {
        "fence_cut_00.png": [0.5, 0.5], "fence_cut_01.png": [0.5, 0.5], "fence_cut_02.png": [0.5, 0.5], "fence_cut_03.png": [0.5, 0.5],
        "fence_tile.png": [0.5, 0.5], "watchtower.png": None, "spotlight_pool.png": [0.5, 0.5],
        "climb_crates.png": None, "workbench.png": None,
    },
    "Forest/Props": {
        "bridge_gate_00.png": None, "bridge_gate_01.png": None, "bridge_gate_02.png": None, "bridge_gate_03.png": None,
        "electric_fence_on.png": None, "electric_fence_off.png": None, "electric_fence_gap.png": None,
        "spark.png": [0.5, 0.5], "dig_mound.png": [0.5, 0.5], "dig_marked.png": [0.5, 0.5], "skiff.png": [0.5, 0.5],
        "dam_wall.png": None, "truck.png": None, "tripwire.png": [0.5, 0.5], "ranger_sign.png": None,
        "path_sign_up.png": None, "path_sign_left.png": None, "path_sign_right.png": None,
    },
}


def write_manifests():
    import json
    gate_pivot = None
    prison = json.loads((PRISON / "props.json").read_text())
    for p in prison["props"]:
        if p["file"] == "gate_00.png":
            gate_pivot = p["pivot"]
    for folder, files in MANIFEST.items():
        path = ROOT / folder / "props.json"
        data = json.loads(path.read_text()) if path.exists() else {"version": 1, "props": []}
        by_file = {p["file"]: p for p in data["props"]}
        for name, pivot in files.items():
            img = Image.open(ROOT / folder / name)
            if pivot is None:
                pivot = gate_pivot if ("gate" in name or "electric_fence" in name or "fence_cut" in name) else feet_pivot(img.height)
            by_file[name] = {
                "id": name[:-4], "file": name, "size": [img.width, img.height], "pixelsPerUnit": 32,
                "pivot": pivot, "anchor": "feet" if pivot[1] < 0.5 else "center", "role": "authored_extra",
                "occlusionPolicy": "normal",
            }
        data["props"] = list(by_file.values())
        path.write_text(json.dumps(data, indent=2) + "\n")
        print("manifest", path, len(data["props"]))


write_manifests()
