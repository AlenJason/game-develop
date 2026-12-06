"""Hand-authored pixel art that gives Map 2 (forest edge, swamp, ranger station) its own look.

Before this pass several Map 2 props were recolours of the prison set (bridge gate, electric fence, chest, ranger
station gate, lockers, breaker, desk). Everything here is drawn from scratch in the house style: 1px near-black
outline (13,20,24), muted ramps lit from the upper left and light per-pixel texture noise.

Run from the repository root:  python3 Tools/draw_map2_props.py
"""
import colorsys
import json
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path("Assets/BreakoutIsle/Art/Environment")
CLEAR = (0, 0, 0, 0)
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


def _bevel_rect(img, box, base, seed, highlight=True):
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


FOREST = ROOT / "Forest/Props"
TILES = ROOT / "Forest/Tiles"

WOOD = (112, 80, 52)
WOOD_DARK = (78, 56, 40)
WOOD_GREY = (104, 96, 84)
ROPE = (170, 142, 94)
MOSS = (82, 112, 62)
IRON = (84, 92, 98)
RUST = (138, 76, 44)
CONCRETE = (120, 122, 116)
RANGER_GREEN = (62, 90, 64)
CANVAS = (110, 118, 74)


# ---------------------------------------------------------------- drawing helpers
def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((int(x), int(y)), c)


def plank(img, box, base, seed, vertical=True, knots=True):
    """A wooden plank with grain, a lit edge and a dark edge."""
    r = ramp(base)
    rnd = random.Random(seed)
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            t = (x - x0) if vertical else (y - y0)
            span = max(1, (x1 - x0) if vertical else (y1 - y0))
            i = 2
            if t == 0:
                i = 3
            elif t == span:
                i = 1
            grain = (y if vertical else x) * 0.7 + rnd.random() * 0.6
            if (int(grain + t * 3) % 7 == 0) and 0 < t < span:
                i -= 1
            if rnd.random() < 0.08:
                i += rnd.choice((-1, 1))
            px(img, x, y, r[max(0, min(4, i))])
    if knots and (y1 - y0) > 8 and (x1 - x0) > 2:
        kx = rnd.randint(x0 + 1, max(x0 + 1, x1 - 1))
        ky = rnd.randint(y0 + 3, y1 - 3)
        px(img, kx, ky, r[0])
        px(img, kx, ky + 1, r[1])


def log_post(img, cx, top, bottom, w, base, seed, cap=True):
    """Round log standing upright: shaded cylinder with bark streaks and a cut top."""
    r = ramp(base)
    rnd = random.Random(seed)
    for y in range(top, bottom + 1):
        for x in range(cx - w // 2, cx + (w + 1) // 2):
            u = (x - (cx - w // 2)) / max(1, w - 1)
            i = 3 if u < 0.25 else 2 if u < 0.6 else 1 if u < 0.85 else 0
            if rnd.random() < 0.14:
                i = max(0, i - 1)
            px(img, x, y, r[i])
    if cap:
        d = ImageDraw.Draw(img)
        d.ellipse([cx - w // 2, top - 2, cx + (w + 1) // 2 - 1, top + 2], fill=ramp((176, 140, 96))[2])
        d.ellipse([cx - w // 2 + 2, top - 1, cx + (w + 1) // 2 - 3, top + 1], fill=ramp((176, 140, 96))[3])
        px(img, cx, top, ramp((176, 140, 96))[1])


def log_h(img, left, right, cy, h, base, seed):
    """Horizontal log with round end caps."""
    r = ramp(base)
    rnd = random.Random(seed)
    for x in range(left, right + 1):
        for y in range(cy - h // 2, cy + (h + 1) // 2):
            v = (y - (cy - h // 2)) / max(1, h - 1)
            i = 3 if v < 0.3 else 2 if v < 0.65 else 1 if v < 0.9 else 0
            if rnd.random() < 0.12:
                i = max(0, i - 1)
            px(img, x, y, r[i])
    ring = ramp((176, 140, 96))
    d = ImageDraw.Draw(img)
    d.ellipse([right - 2, cy - h // 2, right + 2, cy + (h + 1) // 2 - 1], fill=ring[2])
    px(img, right, cy, ring[0])


def rope_wrap(img, cx, y, w, rows=3):
    r = ramp(ROPE)
    for k in range(rows):
        yy = y + k * 2
        for x in range(cx - w // 2 - 1, cx + (w + 1) // 2 + 1):
            px(img, x, yy, r[3] if (x + k) % 3 else r[1])
            px(img, x, yy + 1, r[1])


def moss_patch(img, cx, cy, rx, ry, seed, density=0.55):
    rnd = random.Random(seed)
    m = ramp(MOSS)
    for y in range(cy - ry, cy + ry + 1):
        for x in range(cx - rx, cx + rx + 1):
            if ((x - cx) / max(1, rx)) ** 2 + ((y - cy) / max(1, ry)) ** 2 <= 1 and rnd.random() < density:
                if img.getpixel((x, y))[3] > 0:
                    px(img, x, y, m[rnd.choice((1, 2, 2, 3))])


def leaf_blob(img, cx, cy, radius, base, seed, density=1.0, light=(-0.7, -0.7)):
    """Clustered leaf mass with highlight on the upper-left and darker underside."""
    r = ramp(base, (-0.26, -0.13, 0.0, 0.11, 0.2))
    rnd = random.Random(seed)
    for y in range(cy - radius, cy + radius + 1):
        for x in range(cx - radius, cx + radius + 1):
            dx, dy = x - cx, y - cy
            dist = math.hypot(dx, dy * 1.08)
            edge = radius - rnd.random() * 2.4
            if dist > edge or rnd.random() > density:
                continue
            shade = (dx * light[0] + dy * light[1]) / max(1, radius)
            n = rnd.random() * 0.5 - 0.25
            v = shade + n
            i = 4 if v > 0.55 else 3 if v > 0.18 else 2 if v > -0.25 else 1 if v > -0.6 else 0
            px(img, x, y, r[i])


def bolt(img, x, y, c=(70, 70, 70, 255)):
    px(img, x, y, c)
    px(img, x - 1, y - 1, ramp(IRON)[4])


# ---------------------------------------------------------------- Level 4: rope bridge gate
def rope_bridge_gate():
    """Two lashed log posts with a palisade gate of sharpened logs; frames swing it open to reveal the planks."""
    for f in range(4):
        img = Image.new("RGBA", (96, 96), CLEAR)
        d = ImageDraw.Draw(img)
        # bridge planks visible behind (always drawn, mostly hidden while closed)
        for i, y in enumerate(range(20, 88, 5)):
            plank(img, (30, y, 65, y + 3), (98, 74, 50), seed=300 + i, vertical=False, knots=False)
        for x in (28, 67):
            d.line([(x, 18), (x, 88)], fill=ramp(ROPE)[1], width=1)
            d.line([(x + 1, 18), (x + 1, 88)], fill=ramp(ROPE)[3], width=1)
        # posts
        log_post(img, 15, 10, 90, 12, WOOD_DARK, seed=11)
        log_post(img, 81, 10, 90, 12, WOOD_DARK, seed=12)
        rope_wrap(img, 15, 22, 12)
        rope_wrap(img, 81, 22, 12)
        rope_wrap(img, 15, 70, 12, rows=2)
        rope_wrap(img, 81, 70, 12, rows=2)
        # lintel rope with hanging tassels
        for x in range(20, 77):
            sag = int(4 * math.sin(math.pi * (x - 20) / 56))
            px(img, x, 16 + sag, ramp(ROPE)[2])
            px(img, x, 17 + sag, ramp(ROPE)[0])
        for x in (34, 48, 62):
            sag = int(4 * math.sin(math.pi * (x - 20) / 56))
            d.line([(x, 18 + sag), (x, 23 + sag)], fill=ramp(ROPE)[1])
        # gate panel: six sharpened logs; it swings towards the left post as frames advance
        width = [52, 36, 18, 0][f]
        if width > 0:
            n = 6
            lw = width / n
            for i in range(n):
                x0 = int(21 + i * lw)
                x1 = max(x0 + 1, int(21 + (i + 1) * lw) - 1)
                top = 30 + (i % 2) * 2
                plank(img, (x0, top, x1, 84), WOOD, seed=40 + i)
                cx = (x0 + x1) / 2
                d.polygon([(x0, top), (cx, top - 5), (x1, top)], fill=ramp(WOOD)[3])
            # cross braces and a hanging padlock while still closed
            for y in (42, 70):
                for x in range(21, 21 + width):
                    px(img, x, y, ramp(WOOD_DARK)[1])
                    px(img, x, y + 1, ramp(WOOD_DARK)[0])
                    px(img, x, y - 1, ramp(WOOD_DARK)[3])
            if f == 0:
                d.rectangle([70, 50, 75, 56], fill=ramp(IRON)[2], outline=OUTLINE)
                d.arc([70, 45, 75, 52], 180, 360, fill=ramp(IRON)[3])
                px(img, 72, 53, OUTLINE)
        moss_patch(img, 13, 86, 6, 3, seed=7)
        moss_patch(img, 83, 86, 6, 3, seed=8)
        img = outline(img)
        img = shadow(img, 48, 91, 40, 3, alpha=60)
        save(img, FOREST / f"rope_bridge_gate_{f:02d}.png")


# ---------------------------------------------------------------- Level 6: ranger station gate
def ranger_gate():
    """Green-painted timber yard gate with a Z brace, a ranger badge and barbed wire on top; two leaves swing open."""
    for f in range(4):
        img = Image.new("RGBA", (96, 96), CLEAR)
        d = ImageDraw.Draw(img)
        # posts with caps
        for cx in (9, 87):
            plank(img, (cx - 5, 8, cx + 5, 90), (96, 84, 70), seed=cx)
            d.rectangle([cx - 6, 5, cx + 6, 9], fill=ramp(RANGER_GREEN)[3])
            d.line([(cx - 6, 9), (cx + 6, 9)], fill=ramp(RANGER_GREEN)[0])
        # barbed wire strung across the top
        for x in range(14, 83):
            y = 12 + (1 if (x // 4) % 2 else 0)
            px(img, x, y, ramp(IRON)[3])
            if x % 6 == 0:
                px(img, x - 1, y - 1, ramp(IRON)[4]); px(img, x + 1, y + 1, ramp(IRON)[1])
                px(img, x + 1, y - 1, ramp(IRON)[4]); px(img, x - 1, y + 1, ramp(IRON)[1])
        leaf_w = [37, 25, 13, 0][f]
        for side in (0, 1):
            if leaf_w == 0:
                continue
            x0 = 15 if side == 0 else 81 - leaf_w
            x1 = x0 + leaf_w - 1
            green = ramp(RANGER_GREEN)
            boards = max(1, leaf_w // 6)
            bw = leaf_w / boards
            for i in range(boards):
                bx0 = int(x0 + i * bw)
                plank(img, (bx0, 22, max(bx0 + 1, int(x0 + (i + 1) * bw) - 1), 86), RANGER_GREEN, seed=60 + side * 10 + i, knots=False)
            # rails and Z brace in raw timber
            for y in (26, 80):
                d.rectangle([x0, y - 2, x1, y + 2], fill=ramp(WOOD)[2])
                d.line([(x0, y - 2), (x1, y - 2)], fill=ramp(WOOD)[4])
                d.line([(x0, y + 2), (x1, y + 2)], fill=ramp(WOOD)[0])
            a, b = ((x0, 78), (x1, 28)) if side == 0 else ((x1, 78), (x0, 28))
            d.line([a, b], fill=ramp(WOOD)[2], width=4)
            d.line([(a[0], a[1] - 2), (b[0], b[1] - 2)], fill=ramp(WOOD)[4], width=1)
            for y in (26, 80):
                bolt(img, x0 + 2, y)
                bolt(img, x1 - 2, y)
            if f == 0:
                # ranger badge on the left leaf, chain and padlock in the middle
                if side == 0:
                    d.ellipse([22, 44, 40, 62], fill=ramp((190, 160, 70))[2], outline=OUTLINE)
                    d.ellipse([25, 47, 37, 59], fill=ramp(RANGER_GREEN)[1])
                    d.polygon([(31, 48), (27, 57), (35, 57)], fill=ramp((150, 190, 110))[3])
                    d.line([(31, 57), (31, 59)], fill=ramp(WOOD)[1])
                else:
                    for y in range(46, 60, 2):
                        px(img, 48, y, ramp(IRON)[3]); px(img, 49, y + 1, ramp(IRON)[1])
                    d.rectangle([45, 58, 52, 65], fill=ramp((176, 146, 64))[2], outline=OUTLINE)
                    px(img, 48, 61, OUTLINE)
        img = outline(img)
        img = shadow(img, 48, 91, 42, 3, alpha=60)
        save(img, FOREST / f"ranger_gate_{f:02d}.png")


# ---------------------------------------------------------------- Level 6: electric fence section
def electric_fence():
    """Concrete posts with ceramic insulators and five live wires; the gap frame shows the cut, sagging wires."""
    def base_img():
        img = Image.new("RGBA", (96, 96), CLEAR)
        d = ImageDraw.Draw(img)
        for cx in (10, 86):
            r = ramp(CONCRETE)
            d.rectangle([cx - 5, 14, cx + 5, 90], fill=r[2])
            d.line([(cx - 5, 14), (cx - 5, 90)], fill=r[4])
            d.line([(cx + 5, 14), (cx + 5, 90)], fill=r[0])
            d.rectangle([cx - 6, 10, cx + 6, 14], fill=r[3])
            rnd = random.Random(cx)
            for _ in range(30):
                px(img, rnd.randint(cx - 4, cx + 4), rnd.randint(16, 88), r[rnd.choice((1, 3))])
            for i, y in enumerate(range(24, 84, 13)):
                for xx in (cx - 7, cx + 7):
                    d.rectangle([xx - 1, y - 2, xx + 1, y + 2], fill=(222, 220, 204, 255))
                    px(img, xx, y + 2, (150, 146, 134, 255))
        return img, d

    for name, live in (("electric_fence_on", True), ("electric_fence_off", False), ("electric_fence_gap", None)):
        img, d = base_img()
        ys = list(range(24, 84, 13))
        for i, y in enumerate(ys):
            if live is None:
                # cut: wires dangle from each post
                for side, (sx, dirx) in enumerate(((17, 1), (79, -1))):
                    for t in range(0, 16):
                        x = sx + dirx * t
                        yy = y + int(t * t / 18) + i
                        px(img, x, yy, ramp(IRON)[2])
                continue
            for x in range(17, 80):
                yy = y + int(1.5 * math.sin(math.pi * (x - 17) / 62))
                px(img, x, yy, (250, 238, 150, 255) if live and (x + i * 3) % 9 < 3 else ramp(IRON)[3] if live else ramp(IRON)[1])
                if live:
                    px(img, x, yy + 1, (120, 140, 90, 120))
        # warning sign on the right post
        sign_y = 40
        d.polygon([(86, sign_y - 7), (79, sign_y + 6), (93, sign_y + 6)], fill=(222, 182, 52, 255), outline=OUTLINE)
        d.line([(87, sign_y - 3), (84, sign_y + 1), (88, sign_y + 1), (85, sign_y + 5)], fill=OUTLINE)
        if live is None:
            # snipped wire ends on the ground
            for x, y in ((40, 88), (52, 87), (60, 89)):
                d.line([(x, y), (x + 5, y - 1)], fill=ramp(IRON)[1])
        img = outline(img)
        img = shadow(img, 48, 91, 42, 3, alpha=50)
        save(img, FOREST / f"{name}.png")


# ---------------------------------------------------------------- shared: forest chest
def forest_chest():
    """Weathered wooden chest bound with rope and rusted iron, flecked with mud and moss; lid lifts over 4 frames."""
    for f in range(4):
        img = Image.new("RGBA", (64, 64), CLEAR)
        d = ImageDraw.Draw(img)
        # body
        for i, x in enumerate(range(12, 52, 8)):
            plank(img, (x, 34, x + 7, 58), WOOD_GREY, seed=80 + i, knots=i % 2 == 0)
        d.rectangle([12, 34, 51, 36], fill=ramp(WOOD_DARK)[1])
        for x in (12, 51):
            d.line([(x, 34), (x, 58)], fill=ramp(RUST)[1])
        for y in (44, 54):
            d.rectangle([12, y, 51, y + 1], fill=ramp(RUST)[2])
            px(img, 14, y, ramp(RUST)[4]); px(img, 49, y, ramp(RUST)[4])
        # mud splashes
        rnd = random.Random(9)
        for _ in range(22):
            px(img, rnd.randint(13, 50), rnd.randint(52, 58), ramp((86, 66, 44))[rnd.choice((0, 1))])
        moss_patch(img, 16, 56, 4, 2, seed=5)
        # inside (visible when open)
        if f > 0:
            d.rectangle([14, 30, 49, 35], fill=(30, 26, 22, 255))
            if f == 3:
                d.ellipse([28, 30, 36, 34], fill=(214, 180, 70, 255))
        # lid: hinge at the back; height shrinks then flips upward
        lid_h = [12, 8, -6, -14][f]
        if lid_h > 0:
            top = 34 - lid_h
            for i, x in enumerate(range(12, 52, 8)):
                plank(img, (x, top, x + 7, 33), WOOD_GREY, seed=90 + i, knots=False)
            d.arc([12, top - 3, 51, top + 5], 180, 360, fill=ramp(WOOD_GREY)[4])
            d.line([(12, 33), (51, 33)], fill=ramp(WOOD_DARK)[0])
            # rope across the lid and lock
            for x in range(12, 52):
                px(img, x, top + lid_h // 2, ramp(ROPE)[3] if x % 3 else ramp(ROPE)[1])
            d.rectangle([29, 31, 34, 38], fill=ramp(RUST)[2], outline=OUTLINE)
            px(img, 31, 35, OUTLINE)
            moss_patch(img, 44, top + 2, 5, 2, seed=6)
        else:
            top = 34 + lid_h
            for i, x in enumerate(range(12, 52, 8)):
                plank(img, (x, top, x + 7, 30), WOOD_GREY, seed=95 + i, knots=False)
            d.line([(12, top), (51, top)], fill=ramp(WOOD_GREY)[4])
            d.line([(12, 30), (51, 30)], fill=ramp(WOOD_DARK)[0])
        img = outline(img)
        img = shadow(img, 32, 59, 22, 3)
        save(img, FOREST / f"forest_chest_{f:02d}.png")


# ---------------------------------------------------------------- trees
def pine_tree():
    img = Image.new("RGBA", (96, 128), CLEAR)
    log_post(img, 48, 96, 124, 8, (92, 66, 50), seed=3, cap=False)
    tiers = [(48, 100, 34), (48, 84, 30), (48, 68, 25), (48, 52, 20), (48, 38, 14), (48, 26, 9)]
    base = (52, 92, 78)
    for k, (cx, by, half) in enumerate(tiers):
        r = ramp(base, (-0.24, -0.12, 0.0, 0.1, 0.18))
        rnd = random.Random(20 + k)
        height = int(half * 0.95) + 6
        for y in range(by - height, by + 1):
            t = (y - (by - height)) / height
            w = half * t
            for x in range(int(cx - w), int(cx + w) + 1):
                if rnd.random() < 0.06 and abs(x - cx) > w - 2:
                    continue
                u = (x - cx) / max(1, w)
                v = u * -0.8 + (1 - t) * 0.6 + rnd.random() * 0.4 - 0.2
                i = 4 if v > 0.75 else 3 if v > 0.3 else 2 if v > -0.2 else 1 if v > -0.6 else 0
                if y >= by - 1:
                    i = max(0, i - 2)
                px(img, x, y, r[i])
        # jagged bottom edge of each tier
        for x in range(cx - half, cx + half + 1, 3):
            px(img, x, by + 1, r[1])
            px(img, x + 1, by + 2, r[0])
    img = outline(img)
    img = shadow(img, 48, 124, 26, 4)
    save(img, FOREST / "pine_tree.png")


def dead_tree():
    img = Image.new("RGBA", (96, 112), CLEAR)
    d = ImageDraw.Draw(img)
    bark = ramp((96, 88, 80))

    def branch(x, y, angle, length, width, depth):
        if depth == 0 or length < 3:
            return
        x2 = x + math.cos(angle) * length
        y2 = y - math.sin(angle) * length
        d.line([(x, y), (x2, y2)], fill=bark[2], width=max(1, int(width)))
        if width > 2:
            d.line([(x - 1, y), (x2 - 1, y2)], fill=bark[4], width=1)
        rnd = random.Random(int(x * 13 + y * 7 + depth))
        branch(x2, y2, angle + 0.45 + rnd.random() * 0.2, length * 0.68, width * 0.62, depth - 1)
        branch(x2, y2, angle - 0.4 - rnd.random() * 0.25, length * 0.62, width * 0.6, depth - 1)

    branch(48, 106, math.pi / 2, 34, 8, 6)
    # roots
    for dx in (-10, -5, 6, 11):
        d.line([(48, 104), (48 + dx, 108)], fill=bark[1], width=3)
    # a few hanging moss strands
    m = ramp((112, 128, 92))
    rnd = random.Random(4)
    for _ in range(10):
        x = rnd.randint(26, 70)
        y = rnd.randint(20, 60)
        if img.getpixel((x, y))[3]:
            for k in range(rnd.randint(3, 8)):
                px(img, x, y + k, m[rnd.choice((2, 3))])
    img = outline(img)
    img = shadow(img, 48, 108, 20, 3)
    save(img, FOREST / "dead_tree.png")


def swamp_tree():
    """Mangrove-like tree with arching stilt roots and a drooping, dark canopy."""
    img = Image.new("RGBA", (96, 112), CLEAR)
    d = ImageDraw.Draw(img)
    bark = ramp((88, 78, 62))
    for dx in (-18, -10, -3, 5, 13, 20):
        pts = [(48 + dx * 0.25, 76), (48 + dx * 0.7, 92), (48 + dx, 106)]
        d.line(pts, fill=bark[1], width=3)
        d.line([(p[0] - 1, p[1]) for p in pts], fill=bark[3], width=1)
    d.rectangle([44, 52, 52, 80], fill=bark[2])
    d.line([(44, 52), (44, 80)], fill=bark[4])
    d.line([(52, 52), (52, 80)], fill=bark[0])
    for k, (cx, cy, rad) in enumerate(((48, 38, 26), (30, 46, 15), (66, 46, 15), (48, 24, 16))):
        leaf_blob(img, cx, cy, rad, (60, 86, 62), seed=50 + k)
    rnd = random.Random(6)
    m = ramp((104, 120, 84))
    for _ in range(16):
        x = rnd.randint(24, 72)
        y0 = rnd.randint(44, 58)
        if img.getpixel((x, y0))[3]:
            for k in range(rnd.randint(4, 12)):
                px(img, x, y0 + k, m[rnd.choice((1, 2, 3))])
    img = outline(img)
    img = shadow(img, 48, 106, 26, 4)
    save(img, FOREST / "swamp_tree.png")


# ---------------------------------------------------------------- Level 4 camp dressing
def campfire():
    img = Image.new("RGBA", (64, 64), CLEAR)
    d = ImageDraw.Draw(img)
    stone = ramp((112, 112, 106))
    for k in range(10):
        a = k / 10 * math.tau
        x, y = 32 + math.cos(a) * 15, 50 + math.sin(a) * 7
        d.ellipse([x - 4, y - 3, x + 4, y + 3], fill=stone[2 + (k % 2)])
        px(img, x - 2, y - 2, stone[4])
    d.ellipse([20, 45, 44, 55], fill=(36, 28, 24, 255))
    log_h(img, 20, 42, 48, 4, WOOD_DARK, seed=1)
    log_h(img, 22, 44, 52, 4, WOOD_DARK, seed=2)
    flame = [(255, 236, 150, 255), (255, 186, 72, 255), (226, 104, 40, 255)]
    for i, (rx, h) in enumerate(((8, 22), (6, 16), (3, 10))):
        pts = [(32 - rx, 50), (32 - rx // 2, 50 - h * 0.6), (32, 50 - h), (32 + rx // 2, 50 - h * 0.55), (32 + rx, 50)]
        d.polygon(pts, fill=flame[2 - i])
    for x, y in ((26, 22), (38, 18), (33, 14)):
        px(img, x, y, flame[1])
    img = outline(img)
    save(img, FOREST / "campfire.png")


def log_pile():
    img = Image.new("RGBA", (64, 64), CLEAR)
    rows = [(54, 6, 10, 52), (47, 5, 14, 48), (40, 3, 18, 44)]
    k = 0
    for cy, count, left, right in rows:
        for i in range(count // 2 + 1):
            pass
    for cy, left, right in ((55, 8, 54), (49, 11, 51), (43, 15, 47)):
        log_h(img, left, right, cy, 6, WOOD, seed=k)
        k += 1
    ring = ramp((178, 142, 98))
    d = ImageDraw.Draw(img)
    for cy, xs in ((55, (14, 22, 30, 38, 46)), (49, (18, 26, 34, 42)), (43, (22, 30, 38))):
        for x in xs:
            d.ellipse([x - 3, cy - 3, x + 3, cy + 2], fill=ring[2], outline=ramp(WOOD_DARK)[0])
            px(img, x, cy, ring[0])
            px(img, x - 1, cy - 1, ring[4])
    # axe in the top log
    d.line([(44, 40), (52, 26)], fill=ramp(WOOD)[3], width=2)
    d.polygon([(50, 26), (56, 24), (55, 31)], fill=ramp(IRON)[3])
    img = outline(img)
    img = shadow(img, 32, 59, 26, 3)
    save(img, FOREST / "log_pile.png")


def supply_crates():
    img = Image.new("RGBA", (64, 64), CLEAR)
    d = ImageDraw.Draw(img)

    def crate(x0, y0, w, h, seed):
        r = ramp(CANVAS)
        for i, x in enumerate(range(x0, x0 + w, 5)):
            plank(img, (x, y0, min(x0 + w - 1, x + 4), y0 + h), (92, 100, 62), seed=seed + i, knots=False)
        d.rectangle([x0, y0, x0 + w - 1, y0 + 2], fill=r[3])
        d.rectangle([x0, y0 + h - 2, x0 + w - 1, y0 + h], fill=r[1])
        d.line([(x0, y0 + h), (x0 + w - 1, y0 + 2)], fill=r[1], width=2)
        d.rectangle([x0 + w // 2 - 5, y0 + h // 2 - 3, x0 + w // 2 + 5, y0 + h // 2 + 2], fill=(206, 196, 150, 255))

    crate(8, 36, 26, 20, 1)
    crate(32, 40, 24, 16, 2)
    crate(14, 18, 22, 18, 3)
    img = outline(img)
    img = shadow(img, 32, 58, 26, 3)
    save(img, FOREST / "supply_crates.png")


def lantern_post():
    img = Image.new("RGBA", (32, 64), CLEAR)
    d = ImageDraw.Draw(img)
    log_post(img, 16, 14, 60, 4, WOOD_DARK, seed=5, cap=False)
    d.line([(16, 14), (24, 14)], fill=ramp(WOOD)[2], width=2)
    d.rectangle([21, 16, 27, 26], fill=ramp(IRON)[1])
    d.rectangle([22, 18, 26, 24], fill=(255, 220, 130, 255))
    px(img, 23, 19, (255, 250, 220, 255))
    img = outline(img)
    save(img, FOREST / "lantern_post.png")


def bridge_planks_tile():
    """32x32 floor tiles for a 3-wide rope bridge: planks run across, rope rails only on the outer edges."""
    for suffix, rails in (("l", (1,)), ("m", ()), ("r", (29,))):
        img = Image.new("RGBA", (32, 32), CLEAR)
        d = ImageDraw.Draw(img)
        d.rectangle([0, 0, 31, 31], fill=(22, 40, 50, 255))
        for i, y in enumerate(range(0, 32, 4)):
            left = 3 if suffix == "l" else 0
            right = 28 if suffix == "r" else 31
            plank(img, (left, y, right, y + 2), (104, 78, 52), seed=500 + i * 3 + len(suffix), vertical=False, knots=False)
        for x in rails:
            d.line([(x, 0), (x, 31)], fill=ramp(ROPE)[3])
            d.line([(x + 1, 0), (x + 1, 31)], fill=ramp(ROPE)[0])
            for y in range(2, 32, 8):
                d.rectangle([x - 1, y, x + 2, y + 2], fill=ramp(WOOD_DARK)[2])
        save(img, TILES / f"bridge_planks_{suffix}.png")


# ---------------------------------------------------------------- Level 5 swamp
def swamp_watchtower():
    """Stilted swamp hut with a thatched roof, ladder and lantern; distinct from the prison yard tower."""
    img = Image.new("RGBA", (96, 128), CLEAR)
    d = ImageDraw.Draw(img)
    for cx in (22, 74):
        log_post(img, cx, 64, 124, 6, WOOD_DARK, seed=cx, cap=False)
    for cx in (34, 62):
        log_post(img, cx, 64, 120, 5, WOOD_DARK, seed=cx + 1, cap=False)
    for a, b in (((22, 116), (74, 84)), ((74, 116), (22, 84))):
        d.line([a, b], fill=ramp(WOOD_DARK)[1], width=2)
    rope_wrap(img, 22, 98, 6, rows=2)
    rope_wrap(img, 74, 98, 6, rows=2)
    # ladder
    for x in (52, 60):
        d.line([(x, 66), (x + 2, 124)], fill=ramp(WOOD)[2], width=2)
    for y in range(72, 124, 7):
        d.line([(52, y), (61, y)], fill=ramp(WOOD)[3])
    # platform and hut
    for i, x in enumerate(range(12, 84, 6)):
        plank(img, (x, 58, x + 5, 66), WOOD, seed=110 + i, knots=False)
    for i, x in enumerate(range(18, 78, 6)):
        plank(img, (x, 30, x + 5, 58), WOOD_GREY, seed=120 + i)
    d.rectangle([32, 38, 48, 48], fill=(26, 30, 28, 255))
    d.rectangle([34, 40, 46, 46], fill=(255, 214, 120, 255))
    d.line([(40, 38), (40, 48)], fill=ramp(WOOD_DARK)[0])
    d.rectangle([56, 40, 66, 58], fill=(30, 26, 22, 255))
    # thatch roof
    thatch = ramp((150, 128, 76))
    rnd = random.Random(12)
    for y in range(6, 32):
        t = (y - 6) / 26
        half = int(8 + 38 * t)
        for x in range(48 - half, 48 + half + 1):
            i = 3 if (x - (48 - half)) < half * 0.7 else 1
            if (x + y * 2) % 5 == 0 or rnd.random() < 0.12:
                i -= 1
            px(img, x, y, thatch[max(0, i)])
    for x in range(4, 94, 3):
        px(img, x, 32 + (x % 2), thatch[0])
    img = outline(img)
    img = shadow(img, 48, 124, 34, 4)
    save(img, FOREST / "swamp_watchtower.png")


def dam_valve():
    """Concrete pedestal with a rusted sluice wheel; frames turn the wheel and drop the gauge."""
    for f in range(4):
        img = Image.new("RGBA", (64, 64), CLEAR)
        d = ImageDraw.Draw(img)
        c = ramp(CONCRETE)
        d.rectangle([14, 36, 50, 60], fill=c[2])
        d.line([(14, 36), (50, 36)], fill=c[4]); d.line([(14, 36), (14, 60)], fill=c[3])
        d.line([(50, 36), (50, 60)], fill=c[0]); d.line([(14, 60), (50, 60)], fill=c[0])
        rnd = random.Random(f)
        for _ in range(40):
            px(img, rnd.randint(15, 49), rnd.randint(37, 59), c[rnd.choice((1, 3))])
        moss_patch(img, 18, 58, 5, 3, seed=2)
        # stem and wheel
        d.rectangle([30, 22, 34, 38], fill=ramp(IRON)[2])
        r = ramp(RUST)
        d.ellipse([18, 8, 46, 32], outline=r[2], width=3)
        d.arc([18, 8, 46, 32], 200, 300, fill=r[4], width=1)
        ang = f * math.pi / 6
        for k in range(4):
            a = ang + k * math.pi / 2
            d.line([(32, 20), (32 + math.cos(a) * 12, 20 + math.sin(a) * 10)], fill=r[1], width=2)
        d.ellipse([29, 17, 35, 23], fill=r[3], outline=OUTLINE)
        # water gauge on the pedestal: green when high, falls as the dam lowers
        d.rectangle([40, 40, 46, 56], fill=(24, 30, 34, 255))
        level = [14, 10, 6, 2][f]
        d.rectangle([41, 56 - level, 45, 55], fill=(96, 160, 196, 255))
        img = outline(img)
        save(img, FOREST / f"dam_valve_{f:02d}.png")


def dam_wall():
    """Concrete dam with a sluice gate, rust streaks and a trickle of water spilling down."""
    img = Image.new("RGBA", (96, 64), CLEAR)
    d = ImageDraw.Draw(img)
    c = ramp(CONCRETE)
    rnd = random.Random(31)
    for y in range(8, 58):
        for x in range(4, 92):
            i = 2 + (1 if y < 14 else 0) - (1 if x > 86 else 0)
            if rnd.random() < 0.1:
                i += rnd.choice((-1, 1))
            if (y - 8) % 12 == 0 or (x - 4 + ((y - 8) // 12) * 11) % 22 == 0:
                i = 1
            px(img, x, y, c[max(0, min(4, i))])
    d.rectangle([4, 4, 91, 9], fill=c[3])
    d.line([(4, 4), (91, 4)], fill=c[4])
    # sluice gate
    d.rectangle([38, 22, 58, 52], fill=ramp(IRON)[1])
    for y in range(24, 52, 4):
        d.line([(39, y), (57, y)], fill=ramp(IRON)[3])
    d.rectangle([44, 12, 52, 22], fill=ramp(IRON)[2])
    for x, length in ((12, 18), (26, 10), (68, 14), (80, 20)):
        for y in range(10, 10 + length):
            px(img, x, y, ramp(RUST)[1] if y % 3 else ramp(RUST)[2])
    # spill
    for x in range(40, 57):
        for y in range(52, 62):
            if (x + y) % 3:
                px(img, x, y, (110, 168, 196, 255) if (x * 7 + y) % 5 else (220, 240, 248, 255))
    moss_patch(img, 10, 54, 7, 4, seed=3)
    moss_patch(img, 86, 52, 6, 5, seed=4)
    img = outline(img)
    save(img, FOREST / "dam_wall.png")


def lily_pads():
    img = Image.new("RGBA", (64, 64), CLEAR)
    d = ImageDraw.Draw(img)
    g = ramp((74, 118, 70))
    for cx, cy, rr in ((20, 40, 8), (38, 30, 6), (44, 46, 7), (26, 22, 4)):
        d.pieslice([cx - rr, cy - rr * 0.7, cx + rr, cy + rr * 0.7], 30, 360, fill=g[2])
        d.arc([cx - rr, cy - rr * 0.7, cx + rr, cy + rr * 0.7], 180, 300, fill=g[4])
        d.line([(cx, cy), (cx + rr, cy)], fill=g[0])
    d.ellipse([41, 26, 47, 31], fill=(236, 206, 220, 255))
    px(img, 44, 28, (250, 230, 120, 255))
    img = outline(img)
    save(img, FOREST / "lily_pads.png")


def swamp_log():
    img = Image.new("RGBA", (96, 48), CLEAR)
    log_h(img, 8, 84, 30, 12, (86, 74, 60), seed=17)
    moss_patch(img, 30, 26, 14, 4, seed=18, density=0.7)
    moss_patch(img, 64, 27, 10, 3, seed=19, density=0.6)
    d = ImageDraw.Draw(img)
    d.line([(26, 25), (20, 14)], fill=ramp((86, 74, 60))[2], width=3)
    for x, y in ((40, 22), (44, 21), (70, 23)):
        d.ellipse([x - 2, y - 2, x + 2, y], fill=(196, 172, 120, 255))
    img = outline(img)
    img = shadow(img, 46, 40, 40, 4)
    save(img, FOREST / "swamp_log.png")


# ---------------------------------------------------------------- Level 6 ranger station
def generator_shed():
    """Small timber shed with a tin roof and a humming diesel generator in the open bay."""
    img = Image.new("RGBA", (128, 112), CLEAR)
    d = ImageDraw.Draw(img)
    for i, x in enumerate(range(10, 118, 6)):
        plank(img, (x, 40, x + 5, 106), WOOD_GREY, seed=200 + i)
    tin = ramp((132, 136, 136))
    for y in range(14, 42):
        t = (y - 14) / 28
        for x in range(4 - int(t * 2), 124 + int(t * 2)):
            i = 3 if (x // 6) % 2 else 2
            if y > 38:
                i = 1
            px(img, x, y, tin[i])
    for x in range(4, 124, 6):
        d.line([(x, 14), (x, 41)], fill=tin[4])
    for x, length in ((20, 10), (60, 6), (96, 12)):
        for y in range(16, 16 + length):
            px(img, x, y, ramp(RUST)[2])
    # open bay
    d.rectangle([60, 56, 112, 106], fill=(28, 28, 26, 255))
    gen = ramp((170, 134, 54))
    d.rectangle([66, 74, 106, 104], fill=gen[2])
    d.line([(66, 74), (106, 74)], fill=gen[4]); d.line([(66, 74), (66, 104)], fill=gen[3])
    d.line([(106, 74), (106, 104)], fill=gen[0])
    for y in range(80, 98, 3):
        d.line([(72, y), (88, y)], fill=gen[0])
    d.rectangle([92, 80, 102, 88], fill=(40, 44, 44, 255))
    px(img, 95, 83, (110, 220, 110, 255)); px(img, 99, 83, (230, 90, 70, 255))
    d.rectangle([96, 62, 100, 74], fill=ramp(IRON)[2])
    # window and danger sign
    d.rectangle([20, 54, 42, 70], fill=(26, 32, 34, 255))
    d.rectangle([22, 56, 40, 68], fill=(255, 214, 130, 255))
    d.line([(31, 56), (31, 68)], fill=ramp(WOOD_DARK)[0]); d.line([(22, 62), (40, 62)], fill=ramp(WOOD_DARK)[0])
    d.polygon([(30, 78), (22, 92), (38, 92)], fill=(222, 182, 52, 255), outline=OUTLINE)
    d.line([(31, 82), (28, 86), (32, 86), (29, 90)], fill=OUTLINE)
    img = outline(img)
    img = shadow(img, 64, 107, 58, 4)
    save(img, FOREST / "generator_shed.png")


def fence_breaker():
    """Pole-mounted breaker box in ranger green; lever up + green lamp when powered, down + red when cut."""
    for f in range(4):
        img = Image.new("RGBA", (64, 64), CLEAR)
        d = ImageDraw.Draw(img)
        log_post(img, 32, 4, 62, 6, WOOD_DARK, seed=9, cap=False)
        g = ramp(RANGER_GREEN)
        d.rectangle([18, 14, 46, 44], fill=g[2])
        d.line([(18, 14), (46, 14)], fill=g[4]); d.line([(18, 14), (18, 44)], fill=g[3])
        d.line([(46, 14), (46, 44)], fill=g[0]); d.line([(18, 44), (46, 44)], fill=g[0])
        d.rectangle([22, 18, 42, 40], fill=g[1])
        d.polygon([(32, 20), (28, 27), (33, 27), (30, 33)], fill=(222, 182, 52, 255))
        # lever travels from up (0) to down (3)
        ly = [22, 28, 34, 38][f]
        d.rectangle([37, 22, 40, 38], fill=(26, 30, 30, 255))
        d.rectangle([35, ly - 2, 42, ly + 1], fill=(200, 70, 56, 255))
        lamp = (110, 230, 120, 255) if f == 0 else (230, 80, 64, 255) if f == 3 else (230, 200, 80, 255)
        d.ellipse([22, 36, 27, 41], fill=lamp)
        # cable down the pole
        d.line([(32, 44), (32, 60)], fill=(24, 24, 24, 255))
        img = outline(img)
        save(img, FOREST / f"fence_breaker_{f:02d}.png")


def ranger_desk():
    img = Image.new("RGBA", (96, 96), CLEAR)
    d = ImageDraw.Draw(img)
    # top
    for i, y in enumerate(range(50, 62, 3)):
        plank(img, (12, y, 84, y + 2), WOOD, seed=150 + i, vertical=False, knots=False)
    d.line([(12, 50), (84, 50)], fill=ramp(WOOD)[4])
    # front with drawers
    for i, x in enumerate(range(14, 82, 6)):
        plank(img, (x, 62, x + 5, 86), WOOD_DARK, seed=160 + i, knots=False)
    for x0 in (16, 64):
        d.rectangle([x0, 66, x0 + 14, 74], outline=ramp(WOOD_DARK)[0])
        d.rectangle([x0 + 5, 69, x0 + 9, 70], fill=ramp((176, 146, 64))[3])
    # radio with antenna, map, mug
    d.rectangle([18, 38, 36, 50], fill=ramp((64, 70, 64))[2], outline=OUTLINE)
    d.ellipse([20, 41, 27, 48], fill=ramp((64, 70, 64))[0])
    d.rectangle([29, 41, 34, 44], fill=(140, 210, 140, 255))
    d.line([(34, 38), (40, 22)], fill=ramp(IRON)[3])
    d.polygon([(46, 44), (72, 42), (74, 52), (48, 54)], fill=(214, 200, 160, 255), outline=OUTLINE)
    d.line([(52, 47), (60, 49), (66, 46)], fill=(140, 90, 60, 255))
    d.ellipse([62, 46, 65, 49], fill=(200, 60, 50, 255))
    d.rectangle([76, 44, 81, 51], fill=(190, 190, 180, 255), outline=OUTLINE)
    img = outline(img)
    img = shadow(img, 48, 89, 38, 3)
    save(img, FOREST / "ranger_desk.png")


def ranger_cabinet():
    """Tall timber gear cabinet (hiding spot) with a ranger jacket peeking out."""
    for name, open_ in (("ranger_cabinet_closed", False), ("ranger_cabinet_open", True)):
        img = Image.new("RGBA", (96, 96), CLEAR)
        d = ImageDraw.Draw(img)
        for i, x in enumerate(range(30, 66, 6)):
            plank(img, (x, 16, x + 5, 88), WOOD_DARK, seed=170 + i)
        d.rectangle([28, 12, 67, 17], fill=ramp(WOOD)[3])
        d.line([(28, 12), (67, 12)], fill=ramp(WOOD)[4])
        if open_:
            d.rectangle([33, 20, 62, 84], fill=(26, 24, 22, 255))
            d.rectangle([38, 24, 50, 54], fill=ramp(RANGER_GREEN)[2])
            d.line([(36, 22), (58, 22)], fill=ramp(IRON)[3])
            d.polygon([(62, 20), (72, 24), (72, 82), (62, 84)], fill=ramp(WOOD)[2], outline=OUTLINE)
        else:
            d.line([(48, 20), (48, 84)], fill=ramp(WOOD_DARK)[0])
            for x in (45, 51):
                d.rectangle([x, 48, x + 1, 54], fill=ramp((176, 146, 64))[3])
            for y in range(24, 36, 3):
                d.line([(36, y), (44, y)], fill=ramp(WOOD_DARK)[0])
                d.line([(52, y), (60, y)], fill=ramp(WOOD_DARK)[0])
            d.rectangle([38, 78, 44, 84], fill=ramp(RANGER_GREEN)[1])
        img = outline(img)
        img = shadow(img, 48, 89, 22, 3)
        save(img, FOREST / f"{name}.png")


def cargo_truck():
    """Canvas-covered forestry cargo truck with an open tailgate, seen from the side."""
    img = Image.new("RGBA", (128, 96), CLEAR)
    d = ImageDraw.Draw(img)
    # chassis
    d.rectangle([6, 70, 122, 76], fill=ramp(IRON)[1])
    # cargo box with canvas tilt
    cv = ramp(CANVAS)
    rnd = random.Random(14)
    for y in range(22, 70):
        for x in range(8, 84):
            t = (y - 22) / 48
            i = 3 if y < 28 else 2
            if (x - 8) % 14 == 0:
                i = 1
            if rnd.random() < 0.06:
                i -= 1
            px(img, x, y, cv[max(0, i)])
    for x in range(8, 84, 14):
        d.line([(x, 22), (x, 69)], fill=cv[1])
    d.arc([8, 14, 84, 30], 180, 360, fill=cv[4])
    d.rectangle([10, 40, 30, 68], fill=(22, 22, 20, 255))
    d.line([(10, 40), (30, 40)], fill=cv[0])
    for x in (12, 18, 24):
        d.line([(x, 40), (x - 2, 48)], fill=cv[1])
    # wooden sideboard
    for i, x in enumerate(range(32, 84, 8)):
        plank(img, (x, 58, x + 7, 69), WOOD, seed=180 + i, knots=False)
    # cab
    cab = ramp(RANGER_GREEN)
    d.polygon([(86, 70), (86, 30), (108, 30), (120, 48), (122, 70)], fill=cab[2])
    d.line([(86, 30), (108, 30)], fill=cab[4])
    d.line([(108, 30), (120, 48)], fill=cab[3])
    d.polygon([(92, 34), (106, 34), (115, 48), (92, 48)], fill=(70, 100, 118, 255))
    d.line([(94, 36), (104, 36)], fill=(170, 200, 214, 255))
    d.rectangle([118, 56, 123, 62], fill=(255, 226, 140, 255))
    d.rectangle([94, 52, 100, 54], fill=ramp(IRON)[3])
    d.rectangle([86, 64, 122, 70], fill=cab[0])
    # forestry emblem on the door
    d.ellipse([100, 54, 110, 64], fill=(210, 182, 80, 255))
    d.polygon([(105, 56), (102, 62), (108, 62)], fill=cab[1])
    # wheels
    for cx in (24, 46, 104):
        d.ellipse([cx - 10, 66, cx + 10, 86], fill=(28, 30, 32, 255))
        d.ellipse([cx - 5, 71, cx + 5, 81], fill=ramp(IRON)[2])
        d.ellipse([cx - 2, 74, cx + 2, 78], fill=ramp(IRON)[4])
    img = outline(img)
    img = shadow(img, 64, 87, 58, 4)
    save(img, FOREST / "truck.png")


def flag_pole():
    img = Image.new("RGBA", (32, 96), CLEAR)
    d = ImageDraw.Draw(img)
    d.line([(10, 8), (10, 92)], fill=ramp(IRON)[3], width=2)
    d.line([(11, 8), (11, 92)], fill=ramp(IRON)[1])
    d.polygon([(12, 10), (28, 14), (26, 19), (28, 24), (12, 26)], fill=ramp(RANGER_GREEN)[3])
    d.polygon([(16, 14), (20, 21), (12, 21)], fill=(210, 182, 80, 255))
    d.rectangle([6, 90, 15, 93], fill=ramp(CONCRETE)[2])
    img = outline(img)
    save(img, FOREST / "flag_pole.png")


def water_barrels():
    img = Image.new("RGBA", (64, 64), CLEAR)
    d = ImageDraw.Draw(img)
    for cx, cy in ((22, 52), (40, 54), (31, 42)):
        b = ramp((70, 104, 120) if cx != 31 else (128, 72, 48))
        d.rectangle([cx - 8, cy - 14, cx + 8, cy], fill=b[2])
        d.line([(cx - 8, cy - 14), (cx - 8, cy)], fill=b[4])
        d.line([(cx + 8, cy - 14), (cx + 8, cy)], fill=b[0])
        d.ellipse([cx - 8, cy - 17, cx + 8, cy - 11], fill=b[3])
        for y in (cy - 10, cy - 4):
            d.line([(cx - 8, y), (cx + 8, y)], fill=b[1])
    img = outline(img)
    img = shadow(img, 32, 57, 24, 3)
    save(img, FOREST / "water_barrels.png")


# ---------------------------------------------------------------- Level 6 tiles
def station_tiles():
    """Log wall, plank floor (clean + worn), gravel and a post-and-barbed-wire fence tile."""
    # log wall: stacked horizontal logs
    img = Image.new("RGBA", (32, 32), CLEAR)
    for i, cy in enumerate((4, 12, 20, 28)):
        log_h(img, -2, 34, cy, 8, (104, 76, 54), seed=400 + i)
    d = ImageDraw.Draw(img)
    for cy in (8, 16, 24):
        d.line([(0, cy), (31, cy)], fill=(40, 30, 24, 255))
    save(img, TILES / "log_wall.png")

    for name, worn in (("plank_floor", False), ("plank_floor_worn", True)):
        img = Image.new("RGBA", (32, 32), CLEAR)
        for i, y in enumerate(range(0, 32, 8)):
            plank(img, (0, y, 31, y + 7), (128, 96, 64) if not worn else (116, 88, 60), seed=410 + i + worn * 9, vertical=False)
            d = ImageDraw.Draw(img)
            seam = (y * 3 + 11) % 32
            d.line([(seam, y), (seam, y + 7)], fill=ramp((128, 96, 64))[0])
            px(img, (seam + 2) % 32, y + 3, ramp(IRON)[1])
        if worn:
            rnd = random.Random(3)
            for _ in range(18):
                px(img, rnd.randint(0, 31), rnd.randint(0, 31), (78, 62, 44, 255))
        save(img, TILES / f"{name}.png")

    img = Image.new("RGBA", (32, 32), CLEAR)
    rnd = random.Random(21)
    g = ramp((104, 100, 88))
    for y in range(32):
        for x in range(32):
            px(img, x, y, g[rnd.choice((1, 2, 2, 2, 3))])
    for _ in range(26):
        x, y = rnd.randint(0, 30), rnd.randint(0, 30)
        px(img, x, y, g[4]); px(img, x + 1, y + 1, g[0])
    save(img, TILES / "gravel.png")

    img = Image.new("RGBA", (32, 32), CLEAR)
    d = ImageDraw.Draw(img)
    log_post(img, 16, 4, 30, 6, WOOD_DARK, seed=33)
    for y in (10, 18, 26):
        for x in range(32):
            px(img, x, y + (1 if (x // 4) % 2 else 0), ramp(IRON)[3])
            if x % 6 == 3:
                px(img, x - 1, y - 1, ramp(IRON)[4]); px(img, x + 1, y + 1, ramp(IRON)[1])
    save(img, FOREST / "wire_fence_tile.png")


# ---------------------------------------------------------------- import manifests
def feet_pivot(h):
    return [0.5, round(2.0 / h, 4)]


CENTER = [0.5, 0.5]
PROPS = {
    **{f"rope_bridge_gate_{i:02d}.png": "gate" for i in range(4)},
    **{f"ranger_gate_{i:02d}.png": "gate" for i in range(4)},
    "electric_fence_on.png": "gate", "electric_fence_off.png": "gate", "electric_fence_gap.png": "gate",
    **{f"forest_chest_{i:02d}.png": None for i in range(4)},
    "pine_tree.png": None, "dead_tree.png": None, "swamp_tree.png": None,
    "campfire.png": None, "log_pile.png": None, "supply_crates.png": None, "lantern_post.png": None,
    "swamp_watchtower.png": None, **{f"dam_valve_{i:02d}.png": CENTER for i in range(4)}, "dam_wall.png": None,
    "lily_pads.png": CENTER, "swamp_log.png": None,
    "generator_shed.png": None, **{f"fence_breaker_{i:02d}.png": CENTER for i in range(4)},
    "ranger_desk.png": None, "ranger_cabinet_closed.png": None, "ranger_cabinet_open.png": None,
    "truck.png": None, "flag_pole.png": None, "water_barrels.png": None, "wire_fence_tile.png": CENTER,
}
TILE_FILES = ["bridge_planks_l.png", "bridge_planks_m.png", "bridge_planks_r.png", "log_wall.png", "plank_floor.png", "plank_floor_worn.png", "gravel.png"]


def write_manifests():
    gate_pivot = [0.5, 0.0625]
    path = FOREST / "props.json"
    data = json.loads(path.read_text())
    by_file = {p["file"]: p for p in data["props"]}
    for name, pivot in PROPS.items():
        img = Image.open(FOREST / name)
        if pivot == "gate":
            pivot = gate_pivot
        elif pivot is None:
            pivot = feet_pivot(img.height)
        by_file[name] = {
            "id": name[:-4], "file": name, "size": [img.width, img.height], "pixelsPerUnit": 32,
            "pivot": pivot, "anchor": "feet" if pivot[1] < 0.5 else "center", "role": "authored_extra",
            "occlusionPolicy": "normal",
        }
    data["props"] = list(by_file.values())
    path.write_text(json.dumps(data, indent=2) + "\n")
    print("manifest", path, len(data["props"]))

    tpath = TILES / "tiles.json"
    tdata = json.loads(tpath.read_text())
    key = "tiles" if "tiles" in tdata else None
    if key:
        known = {t.get("file") for t in tdata[key]}
        for name in TILE_FILES:
            if name not in known:
                tdata[key].append({"id": name[:-4], "file": name, "size": [32, 32], "pixelsPerUnit": 32})
        tpath.write_text(json.dumps(tdata, indent=2) + "\n")
        print("manifest", tpath, len(tdata[key]))


if __name__ == "__main__":
    rope_bridge_gate()
    ranger_gate()
    electric_fence()
    forest_chest()
    pine_tree()
    dead_tree()
    swamp_tree()
    campfire()
    log_pile()
    supply_crates()
    lantern_post()
    bridge_planks_tile()
    swamp_watchtower()
    dam_valve()
    dam_wall()
    lily_pads()
    swamp_log()
    generator_shed()
    fence_breaker()
    ranger_desk()
    ranger_cabinet()
    cargo_truck()
    flag_pole()
    water_barrels()
    station_tiles()
    write_manifests()
