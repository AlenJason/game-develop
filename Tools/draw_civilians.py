"""Kitbash slum / city civilian sheets from the RookCivilian idle+walk sheets (art-style: "vẽ bằng code").

Each frame is split into regions by colour (hair, skin, shirt, trousers, shoes, outline). Regions are re-toned to
the variant's ramp keeping their shading, the head is re-cut (buzz, slicked, grey) or covered (beanie, headscarf,
cap), and props (sack, apron, tie, tote, towel, patches, reflective stripes) are drawn from per-frame region boxes so
they follow the walk bob in all 8 directions. Frame layout, pivot and foot line stay identical to Rook's.

Usage: python3 Tools/draw_civilians.py [--preview out.png]
"""
import argparse
import colorsys
import json
import shutil
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1] / 'Assets/BreakoutIsle/Art/Characters'
BASE = 'RookCivilian'
ACTIONS = ['idle', 'walk']
CELL = 64
DIRS = ['S', 'SW', 'W', 'NW', 'N', 'NE', 'E', 'SE']
VIEW = {'S': 'front', 'SW': 'front', 'SE': 'front', 'W': 'side', 'E': 'side', 'N': 'back', 'NW': 'back', 'NE': 'back'}
FACE = {'S': 0, 'SW': -1, 'W': -1, 'NW': -1, 'N': 0, 'NE': 1, 'E': 1, 'SE': 1}
OUTLINE = (32, 29, 32)

# name: clothes / hair mid tones, head style, props, and the person underneath: skin tone, build (width = pixel
# columns added at the body's centre line, height = rows added in the shins), facial hair, glasses, long hair.
VARIANTS = {
    # Level 7 shanty town: faded, patched, earthy.
    'Slum01': dict(shirt=(178, 170, 150), pants=(104, 82, 60), shoes=(70, 58, 50), hair=(40, 34, 32),
                   skin=(150, 96, 64), width=3, height=0, beard='stubble',
                   head='buzz', props=['towel', 'knee_patch', 'grime']),
    'Slum02': dict(shirt=(84, 94, 62), pants=(80, 76, 72), shoes=(66, 54, 46), hair=(78, 66, 56),
                   skin=(214, 160, 120), width=0, height=-1, beard='full', beard_color=(118, 100, 84),
                   head='beanie', hat=(74, 72, 70), torn=True, props=['sack', 'elbow_patch']),
    'Slum03': dict(shirt=(112, 96, 70), pants=(70, 66, 70), shoes=(92, 70, 52), hair=(44, 32, 30),
                   skin=(196, 132, 92), width=-3, height=-2, long_hair='braid',
                   head='scarf', hat=(146, 70, 56), props=['apron', 'collar']),
    'Slum04': dict(shirt=(150, 92, 90), pants=(74, 74, 86), shoes=(80, 62, 50), hair=(36, 28, 28),       # woman, loose hair
                   skin=(206, 150, 110), width=-3, height=-1, long_hair='loose',
                   head='keep', props=['collar']),
    'Slum05': dict(shirt=(128, 54, 48), pants=(84, 92, 108), shoes=(58, 50, 46), hair=(34, 30, 30),      # thin youth
                   skin=(140, 88, 60), width=-3, height=1,
                   head='keep', props=['knee_patch']),
    'Slum06': dict(shirt=(160, 120, 60), pants=(90, 88, 64), shoes=(66, 54, 46), hair=(70, 58, 50),      # fisherman
                   skin=(186, 124, 86), width=1, height=0, beard='full', beard_color=(110, 96, 86),
                   head='cap', hat=(70, 104, 96), props=['elbow_patch']),
    'Slum07': dict(shirt=(110, 52, 60), pants=(64, 60, 64), shoes=(88, 66, 50), hair=(40, 30, 28),       # housewife
                   skin=(176, 118, 84), width=-2, height=-2, long_hair='braid',
                   head='scarf', hat=(170, 140, 70), props=['collar']),
    'Slum08': dict(shirt=(140, 148, 150), pants=(90, 70, 52), shoes=(60, 50, 44), hair=(52, 42, 38),     # middle-aged man
                   skin=(226, 176, 140), width=2, height=0, beard='full', beard_color=(70, 58, 52), glasses=True,
                   head='beanie', hat=(104, 80, 60), props=['knee_patch']),
    # Level 9 night market: tidy clothes, one clear accent each.
    'City01': dict(shirt=(214, 208, 192), pants=(64, 64, 70), shoes=(46, 40, 40), hair=(30, 28, 30),
                   skin=(232, 186, 150), width=-1, height=2, glasses=True,
                   head='slick', props=['tie', 'collar']),
    'City02': dict(shirt=(52, 70, 110), pants=(70, 92, 130), shoes=(200, 196, 188), hair=(36, 28, 26),
                   skin=(118, 74, 52), width=-2, height=0,
                   head='keep', props=['bomber']),
    'City03': dict(shirt=(196, 150, 56), pants=(72, 62, 58), shoes=(84, 60, 46), hair=(120, 74, 44),
                   skin=(228, 170, 128), width=-3, height=-1, long_hair='loose',
                   head='beanie', hat=(110, 62, 86), props=['turtleneck', 'tote']),
    'City04': dict(shirt=(70, 78, 64), pants=(140, 124, 90), shoes=(62, 52, 44), hair=(66, 44, 32),
                   skin=(176, 118, 80), width=2, height=1, beard='full', beard_color=(96, 66, 46),
                   head='cap', hat=(200, 104, 40), props=['reflective']),
}


def hsv(p):
    return colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255)


def classify(p):
    """Rook's hair is a pinkish brown, his skin an orange tan, his shirt teal and trousers a near-grey charcoal."""
    h, s, v = hsv(p)
    if v < 0.22:
        return 'outline'
    if 0.45 < h < 0.65 and s > 0.12:
        return 'shirt'
    if s < 0.18:
        return 'pants'
    if 0.015 <= h <= 0.14:
        return 'skin'
    return 'brown'


def tone(target, v, ref):
    """Target mid tone scaled by the pixel's value relative to the region's reference value (keeps shading)."""
    th, ts, tv = hsv(target)
    nv = max(0.0, min(1.0, tv * v / ref))
    r, g, b = colorsys.hsv_to_rgb(th, ts * (0.85 + 0.3 * min(1, v / ref)), nv)
    return int(r * 255), int(g * 255), int(b * 255)


def shade(c, k):
    return tuple(max(0, min(255, int(x * k))) for x in c)


class Frame:
    def __init__(self, img, d):
        self.im = img
        self.px = img.load()
        self.d = d
        self.view, self.face = VIEW[d], FACE[d]
        self.reg = {}
        for y in range(CELL):
            for x in range(CELL):
                p = self.px[x, y]
                if p[3] > 0:
                    self.reg[(x, y)] = classify(p)
        shirt = [k for k, r in self.reg.items() if r == 'shirt']
        self.shirt_top = min(y for _, y in shirt)
        self.shirt_box = self.box(shirt)
        bottom = max(y for (_, y) in self.reg)
        # shoes: the brown/skin blobs in the last rows; hair: brown above the collar
        for k, r in list(self.reg.items()):
            if r in ('brown', 'skin') and k[1] >= bottom - 5 and k[1] > self.shirt_box[3]:
                self.reg[k] = 'shoes'
            elif r == 'brown' and k[1] <= self.shirt_top + 1:
                self.reg[k] = 'hair'
            elif r == 'brown':
                self.reg[k] = 'pants'
        for _ in range(2):  # warm highlights inside the hair mass are hair, not skin
            for (x, y), r in list(self.reg.items()):
                if r == 'skin' and y < self.shirt_top:
                    n = sum(self.reg.get((x + dx, y + dy)) == 'hair'
                            for dx in (-1, 0, 1) for dy in (-1, 0, 1))
                    if n >= 4:
                        self.reg[(x, y)] = 'hair'
        self.pants_box = self.box([k for k, r in self.reg.items() if r == 'pants'])
        hair = [k for k, r in self.reg.items() if r == 'hair']
        hb = self.box(hair)
        rows = {}
        for x, y in hair:
            rows.setdefault(y, []).append(x)
        spans = sorted((max(xs) - min(xs), (min(xs) + max(xs)) / 2) for xs in rows.values())
        w, c = spans[len(spans) * 2 // 3]  # a typical full-width row, ignoring the spike rows
        self.hair_box = (int(c - w / 2), hb[1], int(c + w / 2), hb[3])
        self.head_box = self.box([k for k, r in self.reg.items()
                                  if r in ('hair', 'skin', 'outline') and k[1] <= self.shirt_top])
        self.orig_alpha = {k: self.px[k][3] for k in self.reg}

    @staticmethod
    def box(pts):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        return min(xs), min(ys), max(xs), max(ys)

    def ref(self, region):
        vs = sorted(hsv(self.px[k])[2] for k, r in self.reg.items() if r == region and self.px[k][3] > 0)
        return (vs[len(vs) // 2] or 1) if vs else 1

    def retone(self, region, target, where=None):
        ref = self.ref(region)
        for k, r in self.reg.items():
            if r == region and (where is None or where(*k)):
                p = self.px[k]
                self.px[k] = tone(target, hsv(p)[2], ref) + (p[3],)

    def put(self, x, y, c, a=255):
        if 0 <= x < CELL and 0 <= y < CELL:
            self.px[x, y] = tuple(c[:3]) + (a,)

    def erase(self, x, y):
        self.px[x, y] = (0, 0, 0, 0)

    def body(self, x, y):
        return 0 <= x < CELL and 0 <= y < CELL and self.px[x, y][3] > 0

    def reoutline(self, removed):
        """Removed pixels that touch what is left become outline, so a trimmed silhouette keeps its dark rim."""
        for x, y in removed:
            if any(self.body(x + dx, y + dy) and self.px[x + dx, y + dy][:3] != OUTLINE
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                self.put(x, y, OUTLINE)


def head_mask(f, cut, grow=0.5, top_trim=0):
    """Pixels of a clean head dome from the hair top (+top_trim) down to row `cut`: the hair blob's own shape with
    its tousled spikes shaved off by an ellipse fitted to the hair box."""
    x0, y0, x1, _ = f.hair_box
    cx = (x0 + x1) / 2
    rx = (x1 - x0) / 2 + grow
    top = y0 + top_trim
    cy = f.shirt_top - (f.shirt_top - top) / 2
    ry = (f.shirt_top - top) / 2 + grow
    keep = set()
    for y in range(top, cut + 1):
        for x in range(x0 - 2, x1 + 3):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1:
                keep.add((x, y))
    return keep


def cover(f, keep, color, ramp=None, rib=False, band=None, band_rows=2):
    """Replace the head above the mask's bottom by `keep`, shaded from the old hair values (keeps the painterly
    light) and rimmed with outline; spikes outside the mask are erased and re-outlined."""
    cut = max(y for _, y in keep)
    removed = []
    for k, r in list(f.reg.items()):
        if k[1] <= cut and k not in keep and r in ('hair', 'outline') and k[1] < f.shirt_top - 1:
            if r == 'outline' and f.reg.get((k[0], k[1] + 1)) not in ('hair', None):
                continue
            f.erase(*k)
            removed.append(k)
    cx = sum(x for x, _ in keep) / len(keep)
    rx = (max(x for x, _ in keep) - min(x for x, _ in keep)) / 2
    top = min(y for _, y in keep)
    for x, y in keep:
        edge = any(n not in keep for n in ((x + 1, y), (x - 1, y), (x, y - 1)))
        if edge:
            f.put(x, y, OUTLINE)
            continue
        light = 1.0
        if x - cx < -rx * 0.25 and y < top + 4:
            light = 1.2
        elif x - cx > rx * 0.4:
            light = 0.78
        if rib and (x % 2 == 0):
            light *= 0.88
        c = band if band and y > cut - band_rows else color
        f.put(x, y, shade(c, light))
    f.reoutline(removed)
    for y in range(top - 1):  # spikes poking above the hat
        for x in range(CELL):
            if f.body(x, y):
                f.erase(x, y)
    for x in range(CELL):
        if f.body(x, top - 1) and (x, top) not in keep:
            f.erase(x, top - 1)


def hair_trim(f, color, top_trim, grow):
    """Re-tone the hair and shave it to a neat dome (buzz cut, combed hair)."""
    keep = head_mask(f, f.shirt_top, grow, top_trim)
    loose = head_mask(f, f.shirt_top, grow + 1.2, top_trim)
    removed = []
    for k, r in list(f.reg.items()):
        if r in ('hair', 'outline') and k[1] < f.shirt_top - 2 and k not in loose and f.px[k][3] > 0:
            f.erase(*k)
            removed.append(k)
    f.retone('hair', color, where=lambda x, y: f.px[x, y][3] > 0)
    for k in keep:  # fill holes the trim exposed inside the dome
        if not f.body(*k):
            f.put(*k, shade(color, 0.9))
    f.reoutline(removed)
    for x, y in keep:
        if any((n not in keep) and not f.body(*n) for n in ((x + 1, y), (x - 1, y), (x, y - 1))):
            f.put(x, y, OUTLINE)


def head(f, v):
    style = v['head']
    hy = f.hair_box[1]
    span = f.shirt_top - hy
    if style == 'keep':
        f.retone('hair', v['hair'])
    elif style == 'buzz':
        hair_trim(f, v['hair'], 3, -2.0)
    elif style == 'slick':
        hair_trim(f, v['hair'], 1, 0.0)
        x0, _, x1, _ = f.hair_box  # a combed highlight streak
        for x in range(x0 + 3, x1 - 2):
            y = hy + 4 + (x - x0) // 5
            if f.reg.get((x, y)) == 'hair' and f.px[x, y][3] > 0 and f.px[x, y][:3] != OUTLINE:
                f.put(x, y, shade(v['hair'], 1.3 if v['hair'][0] < 120 else 1.08))
    elif style == 'beanie':
        f.retone('hair', v['hair'])
        cut = hy + int(span * 0.5)
        cover(f, head_mask(f, cut, 0.6, 1), v['hat'], rib=True, band=shade(v['hat'], 1.12))
        if v.get('torn'):
            f.put((f.hair_box[0] + f.hair_box[2]) // 2 + 2, hy + 4, shade(v['hair'], 0.9))
    elif style == 'cap':
        f.retone('hair', v['hair'])
        cut = hy + int(span * 0.42)
        cover(f, head_mask(f, cut, 0.5, 1), v['hat'])
        x0, _, x1, _ = f.hair_box
        if f.view == 'front':  # visor across the brow, nudged toward the facing side
            for x in range(x0 + 1 + f.face, x1 + f.face):
                f.put(x, cut + 1, shade(v['hat'], 0.6))
            for x in range(x0 + 2 + f.face, x1 - 1 + f.face):
                f.put(x, cut + 2, OUTLINE)
        elif f.view == 'side':
            edge = x1 if f.face > 0 else x0
            for i in range(0, 5):
                f.put(edge + f.face * i, cut, shade(v['hat'], 0.68))
                f.put(edge + f.face * i, cut + 1, OUTLINE)
            f.put(edge + f.face * 5, cut, OUTLINE)
        else:  # strap gap at the back
            mx = (x0 + x1) // 2
            f.put(mx, cut, shade(v['hair'], 0.9))
            f.put(mx + 1, cut, shade(v['hat'], 0.5))
    elif style == 'scarf':
        cut = f.shirt_top - 1 if f.view == 'back' else hy + int(span * 0.55)
        cover(f, head_mask(f, cut, 0.8, 1), v['hat'], band=shade(v['hat'], 1.25), band_rows=1)
        for k, r in f.reg.items():  # leftover hair at the sides/nape goes under the cloth
            if r == 'hair' and f.px[k][3] > 0 and f.px[k][:3] != OUTLINE and k[1] < f.shirt_top - 1:
                if f.view == 'back' or k[1] <= cut + 3:
                    f.put(*k, shade(v['hat'], 0.8), f.px[k][3])
        keep = head_mask(f, cut, 0.8, 1)
        for x, y in keep:  # faded print: light dots in a loose grid
            if (x * 3 + y * 5) % 9 == 0 and f.px[x, y][:3] != OUTLINE and y < cut - 1:
                f.put(x, y, shade(v['hat'], 1.45))
        if f.view != 'front':  # knot and tails at the nape, on the side away from the face
            kx = (f.hair_box[0] + f.hair_box[2]) // 2 - f.face * 3
            ky = f.shirt_top - 2
            pts = [(kx, ky), (kx + 1, ky), (kx, ky + 1), (kx + 1, ky + 1), (kx - f.face, ky + 2), (kx - f.face, ky + 3)]
            for i, (x, y) in enumerate(pts):
                f.put(x, y, shade(v['hat'], 1.05 if i < 2 else 0.8))
            for x, y in pts:
                for n in ((x + 1, y), (x - 1, y), (x, y + 1)):
                    if n not in pts and not f.body(*n):
                        f.put(*n, OUTLINE)


def rect_on_body(f, x0, y0, x1, y1, color, border=True):
    """Paint a cloth panel only where the body already is, toned from the pixels under it so the folds and the
    walk shading survive; a darker rim makes it read as a separate layer."""
    pts = [(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)
           if f.body(x, y) and f.px[x, y][:3] != OUTLINE]
    if not pts:
        return
    vs = sorted(hsv(f.px[k])[2] for k in pts)
    ref = vs[len(vs) // 2]
    for x, y in pts:
        c = tone(color, hsv(f.px[x, y])[2], ref)
        rim = border and (x in (x0, x1) or y == y1)
        f.put(x, y, shade(c, 0.72 if rim else 1.0), f.px[x, y][3])


def props(f, v):
    sx0, sy0, sx1, sy1 = f.shirt_box
    px0, py0, px1, py1 = f.pants_box
    cx = (sx0 + sx1) // 2
    for p in v['props']:
        if p == 'towel':  # off-white towel slung over the left shoulder, hanging down front or back
            col = (98, 116, 138)
            sx = sx0 + 2 if f.face <= 0 else sx1 - 4
            rows = range(sy0, sy0 + 7)
            if f.view == 'side':
                sx, rows = cx - 1, range(sy0, sy0 + 3)
            for y in rows:
                for x in (sx, sx + 1, sx + 2):
                    if f.body(x, y) and f.px[x, y][:3] != OUTLINE:
                        f.put(x, y, (206, 200, 184) if y == sy0 + 4 else shade(col, 0.8 if x == sx + 2 else 1.05))
            if f.view != 'side':
                f.put(sx + 1, sy0 + 7, shade(col, 0.75))
        elif p == 'grime':
            for x, y in ((cx - 2, sy0 + 6), (cx + 2, sy0 + 9)):
                if f.body(x, y) and f.px[x, y][:3] != OUTLINE:
                    f.put(x, y, shade(f.px[x, y], 0.75))
        elif p == 'knee_patch':
            ky = py0 + (py1 - py0) // 2
            kx = px0 + 2 if f.view != 'side' else (px0 + px1) // 2
            col = shade(v['pants'], 1.35)
            for dx in range(3):
                for dy in range(3):
                    if f.body(kx + dx, ky + dy) and f.px[kx + dx, ky + dy][:3] != OUTLINE:
                        f.put(kx + dx, ky + dy, shade(col, 0.85 if dx == 2 or dy == 2 else 1.0))
        elif p == 'elbow_patch':
            ex = sx0 + 1 if f.face >= 0 else sx1 - 2
            ey = sy0 + (sy1 - sy0) // 2
            col = (118, 96, 70)
            for dx in range(2):
                for dy in range(2):
                    if f.body(ex + dx, ey + dy) and f.px[ex + dx, ey + dy][:3] != OUTLINE:
                        f.put(ex + dx, ey + dy, col)
        elif p == 'sack':
            sack(f, sx0, sy0, sx1, sy1)
        elif p == 'apron':
            col = (196, 188, 166)
            if f.view == 'front':
                rect_on_body(f, cx - 3 + f.face, sy0 + 4, cx + 3 + f.face, sy1, col, border=False)
                rect_on_body(f, sx0 + 2, sy1 - 1, sx1 - 2, py0 + (py1 - py0) * 2 // 3, col)
                for x in range(sx0 + 2, sx1 - 1):  # waist tie
                    if f.body(x, sy1 - 1) and f.px[x, sy1 - 1][:3] != OUTLINE:
                        f.put(x, sy1 - 1, shade(col, 0.68))
                f.put(cx - 3 + f.face, sy0 + 3, shade(col, 0.6))  # neck strap
                f.put(cx + 3 + f.face, sy0 + 3, shade(col, 0.6))
            elif f.view == 'side':
                ax = sx1 - 2 if f.face > 0 else sx0
                rect_on_body(f, ax, sy0 + 4, ax + 2, py0 + (py1 - py0) * 2 // 3, col)
            else:  # tie strings across the back
                y = sy0 + (sy1 - sy0) * 2 // 3
                for x in range(sx0 + 1, sx1):
                    if f.reg.get((x, y)) == 'shirt' and f.px[x, y][3] > 0:
                        f.put(x, y, shade(col, 0.85))
                f.put(cx, y + 1, shade(col, 0.75))
                f.put(cx + 1, y + 2, shade(col, 0.75))
        elif p in ('collar', 'turtleneck'):
            # cover the open V of Rook's shirt (skin on the chest) with cloth
            for k, r in f.reg.items():
                x, y = k
                enclosed = (any(f.reg.get((x - i, y)) == 'shirt' for i in range(1, 5)) and
                            any(f.reg.get((x + i, y)) == 'shirt' for i in range(1, 5)))
                if r == 'skin' and y >= f.shirt_top + 2 and y <= sy0 + 8 and enclosed and f.px[k][3] > 0:
                    f.put(*k, shade(v['shirt'], 0.95 if p == 'collar' else 1.0), f.px[k][3])
            if p == 'turtleneck':
                for x in range(sx0 + 3, sx1 - 2):
                    if f.reg.get((x, sy0 + 1)) == 'shirt' and f.px[x, sy0 + 1][3] > 0:
                        f.put(x, sy0 + 1, shade(v['shirt'], 0.8))
        elif p == 'tie' and f.view == 'front':
            tx = cx + f.face
            for y in range(sy0 + 3, sy0 + 10):
                w = 1 if y < sy0 + 5 else 2
                for x in range(tx, tx + w):
                    f.put(x, y, (132, 34, 40) if x == tx else (98, 24, 32))
            f.put(tx, sy0 + 9, OUTLINE)
        elif p == 'bomber':  # ribbed hem and cuffs, open zip line in front
            rib = shade(v['shirt'], 0.7)
            for y in (sy1 - 1, sy1):
                for x in range(sx0, sx1 + 1):
                    if f.reg.get((x, y)) == 'shirt' and f.px[x, y][3] > 0:
                        f.put(x, y, shade(rib, 0.85 if x % 2 else 1.0))
            if f.view == 'front':
                for y in range(sy0 + 2, sy1):
                    if f.body(cx + f.face, y):
                        f.put(cx + f.face, y, (150, 150, 146))
        elif p == 'tote':
            tote(f, sx0, sy0, sx1, sy1)
        elif p == 'reflective':
            col = (222, 214, 120)
            for y in (sy0 + (sy1 - sy0) // 2, sy0 + (sy1 - sy0) // 2 + 3):
                for x in range(sx0, sx1 + 1):
                    if f.body(x, y) and f.px[x, y][:3] != OUTLINE and f.reg.get((x, y)) == 'shirt':
                        f.put(x, y, shade(col, 0.82 if x >= sx1 - 2 else 1.0))


def lumpy(cx, cy, rx, ry, seed):
    """Ellipse with a wobbly rim (a stuffed sack, not a disc)."""
    import math
    pts = []
    for y in range(int(cy - ry) - 2, int(cy + ry) + 3):
        for x in range(int(cx - rx) - 2, int(cx + rx) + 3):
            dx, dy = x - cx, y - cy
            t = math.atan2(dy, dx)
            k = 1 + 0.09 * math.sin(3 * t + seed) + 0.06 * math.sin(5 * t + seed * 2)
            if (dx / (rx * k)) ** 2 + (dy / (ry * k)) ** 2 <= 1:
                pts.append((x, y))
    return pts


def shaded_blob(f, pts, color, behind=False):
    """Prop with a dark rim, lit from the upper left, darker toward the bottom; burlap weave speckle."""
    s = set(pts)
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    cx, x0, x1, y0, y1 = sum(xs) / len(xs), min(xs), max(xs), min(ys), max(ys)
    for x, y in pts:
        if behind and f.body(x, y):
            continue
        if any(n not in s for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))):
            f.put(x, y, OUTLINE)
            continue
        light = 1.18 - 0.35 * (y - y0) / max(1, y1 - y0) - 0.22 * (x - x0) / max(1, x1 - x0)
        if (x * 7 + y * 3) % 5 == 0:
            light *= 0.9
        f.put(x, y, shade(color, light))


def sack(f, sx0, sy0, sx1, sy1):
    col = (156, 128, 84)
    w = sx1 - sx0
    if f.view == 'back':
        cx, cy = (sx0 + sx1) / 2 - f.face * 1.5, sy0 + 4
        shaded_blob(f, lumpy(cx, cy, w / 2 - 0.5, 7.5, 1.3), col)
        for y in range(int(cy) - 4, int(cy) + 5, 4):  # stitched seam
            f.put(int(cx) + 1, y, shade(col, 0.6))
        for i, (x, y) in enumerate(((int(cx), int(cy - 8)), (int(cx) + 1, int(cy - 8)), (int(cx), int(cy - 9)))):
            f.put(x, y, shade(col, 0.75 if i else 0.6))  # cinched neck
        f.put(int(cx) - 1, int(cy - 9), OUTLINE)
        f.put(int(cx) + 1, int(cy - 9), OUTLINE)
    elif f.view == 'side':
        cx = (sx1 + 1) if f.face < 0 else (sx0 - 1)
        shaded_blob(f, lumpy(cx, sy0 + 4, 4.5, 7.5, 0.4), col, behind=True)
    else:  # only the top peeks over the shoulders
        side = sx1 - 2 if f.face <= 0 else sx0 + 2
        shaded_blob(f, lumpy(side, sy0 - 1, 4.5, 5, 2.1), col, behind=True)
    if f.view == 'front':  # rope strap over the shoulder
        for i in range(8):
            x, y = (sx0 + 3 + i, sy0 + i) if f.face <= 0 else (sx1 - 3 - i, sy0 + i)
            if f.body(x, y) and f.px[x, y][:3] != OUTLINE:
                f.put(x, y, (120, 98, 62) if i % 2 else (96, 78, 50))


def tote(f, sx0, sy0, sx1, sy1):
    col = (176, 164, 134)
    hip = sx1 + 1 if f.face <= 0 else sx0 - 1  # carried on the side away from the facing
    if f.view == 'side':
        hip = (sx0 + sx1) // 2 - f.face * 2
    pts = [(x, y) for x in range(hip - 3, hip + 4) for y in range(sy1 - 3, sy1 + 6)]
    shaded_blob(f, pts, col, behind=f.view == 'side' or f.view == 'back')
    # strap from the opposite shoulder to the bag
    a, b = ((sx0 + 2, sy0) if hip > sx1 - 2 else (sx1 - 2, sy0)), (hip, sy1 - 3)
    n = max(abs(b[0] - a[0]), abs(b[1] - a[1]))
    for i in range(n + 1):
        x = round(a[0] + (b[0] - a[0]) * i / n)
        y = round(a[1] + (b[1] - a[1]) * i / n)
        if f.body(x, y) or f.view != 'back':
            f.put(x, y, (96, 82, 62))


def reshape(cell, width, height):
    """Change the build without redrawing: duplicate / drop pixel columns on the centre line (wider or narrower body
    and face) and rows in the shins (taller or shorter), keeping the feet on the same baseline and the body centred."""
    im = cell.copy()
    if width:
        # duplicate (or drop) the columns near the centre that carry the fewest outline pixels, spread apart, so no
        # contour line gets smeared into a dark block (profile views have the arm outline right on the centre)
        px = cell.load()
        def dark(x):
            return sum(1 for y in range(CELL) if px[x, y][3] > 0 and hsv(px[x, y])[2] < 0.22)
        c = CELL // 2
        picks = []
        for x in sorted(range(c - 5, c + 6), key=lambda x: (dark(x), abs(x - c))):
            if all(abs(x - p) >= 2 for p in picks):
                picks.append(x)
            if len(picks) == abs(width):
                break
        cols = []
        for x in range(CELL):
            if x in picks and width < 0:
                continue
            cols.append(x)
            if x in picks and width > 0:
                cols.append(x)
        shift = (len(cols) - CELL) // 2
        src = cell
        im = Image.new('RGBA', cell.size, (0, 0, 0, 0))
        for i, x in enumerate(cols):
            nx = i - shift
            if 0 <= nx < CELL:
                im.paste(src.crop((x, 0, x + 1, CELL)), (nx, 0))
    if height:
        bottom = im.getbbox()[3] - 1
        k = bottom - 9  # a shin row: plain trouser cloth in every direction and walk pose
        src = im.copy()
        im = Image.new('RGBA', cell.size, (0, 0, 0, 0))
        im.paste(src.crop((0, k, CELL, CELL)), (0, k))
        if height > 0:
            im.paste(src.crop((0, 0, CELL, k)), (0, -height))
            for i in range(height):
                im.paste(src.crop((0, k, CELL, k + 1)), (0, k - 1 - i))
        else:
            im.paste(src.crop((0, 0, CELL, k + height)), (0, -height))
    return im


def face_rows(f):
    """Rows and pixels of the visible face: skin under the hair, above the collar (none from behind)."""
    if f.view == 'back':
        return []
    return [k for k, r in f.reg.items() if r == 'skin' and f.px[k][3] > 0 and
            f.hair_box[1] + 4 <= k[1] <= f.shirt_top + 1 and f.hair_box[0] - 2 <= k[0] <= f.hair_box[2] + 2]


def face(f, v):
    pts = face_rows(f)
    if not pts:
        return
    fy1 = max(y for _, y in pts if y <= f.shirt_top)
    fy0 = min(y for _, y in pts)
    xs = [x for x, y in pts if y == fy1 - 1] or [x for x, _ in pts]
    fcx = (min(xs) + max(xs)) / 2
    beard = v.get('beard')
    bc = v.get('beard_color', v['hair'])
    if beard == 'stubble':
        for x, y in pts:  # a cool shadow over the jaw, not a pattern
            if y >= fy1 - 1 and abs(x - fcx) >= 1:
                r, g, b, a = f.px[x, y]
                f.put(x, y, (int(r * 0.74), int(g * 0.72), int(b * 0.8)), a)
    elif beard == 'full':
        # mustache over the mouth + sideburns down the jaw. The face is ~5 rows tall, so
        # anything bigger reads as a mask.
        cx = int(round(fcx)) + (f.face if f.view == 'front' else 0)
        def paint(x, y, k=1.0):
            if (x, y) in set_pts:
                f.put(x, y, shade(bc, k * (1.12 if x < cx else 0.92)), f.px[x, y][3])
        set_pts = set(pts)
        if f.view == 'front':
            for x in (cx - 2, cx - 1, cx + 1, cx + 2):
                paint(x, fy1 - 1)
            for x, y in pts:  # sideburns down the jaw to the chin
                if y >= fy1 - 3 and abs(x - cx) >= 4 and abs(x - cx) <= 5:
                    paint(x, y, 0.85)
            for x in range(cx - 1, cx + 2):
                paint(x, fy1, 0.9)
        else:
            lip = max(x for x, y in pts if y == fy1 - 2) if f.face > 0 else min(x for x, y in pts if y == fy1 - 2)
            for i in range(2):
                paint(lip - f.face * i, fy1 - 1)
            paint(lip - f.face, fy1, 0.9)
            for i in range(3, 6):
                for y in (fy1 - 2, fy1 - 1, fy1):
                    paint(lip - f.face * i, y, 0.85)
    if v.get('glasses'):
        ey = fy0 + 1
        rim, glass = (40, 36, 40), (88, 104, 118)
        if f.view == 'front':
            cx = int(round(fcx)) + f.face
            for lens in (range(cx - 4, cx - 1), range(cx + 1, cx + 4)):
                for x in lens:
                    f.put(x, ey - 1, rim)
                    f.put(x, ey, glass if x != lens[0] else (150, 170, 180))
            f.put(cx - 1, ey - 1, rim)
            f.put(cx, ey - 1, rim)
        else:
            front = max(x for x, y in pts if y == ey) if f.face > 0 else min(x for x, y in pts if y == ey)
            for i in range(3):
                f.put(front - f.face * i, ey - 1, rim)
                f.put(front - f.face * i, ey, glass if i else (150, 170, 180))
            for i in range(3, 7):  # temple arm back to the ear
                f.put(front - f.face * i, ey - 1, rim)


def long_hair(f, v):
    """Hair falling past the shoulders (loose) or a single braid down the back, drawn behind the head."""
    style = v.get('long_hair')
    if not style:
        return
    col = v['hair']
    x0, _, x1, _ = f.hair_box
    top = f.shirt_top - 4
    pts = []
    if style == 'loose':
        if f.view == 'back':
            for y in range(top, f.shirt_top + 7):
                inset = max(0, y - (f.shirt_top + 4))
                pts += [(x, y) for x in range(x0 - 1 + inset, x1 + 2 - inset)]
        elif f.view == 'front':
            for y in range(top, f.shirt_top + 6):
                pts += [(x0 - 2, y), (x0 - 1, y), (x0, y), (x1, y), (x1 + 1, y), (x1 + 2, y)]
        else:
            bx = x0 if f.face > 0 else x1
            for y in range(top, f.shirt_top + 6):
                pts += [(bx - f.face * i, y) for i in range(-1, 3)]
    else:  # braid
        if f.view == 'front':
            return
        bx = (x0 + x1) // 2 if f.view == 'back' else (x0 + 1 if f.face > 0 else x1 - 1)
        for y in range(f.shirt_top - 2, f.shirt_top + 10):
            pts += [(bx, y), (bx + 1, y)]
    s = set(pts)
    cx = (x0 + x1) / 2
    for x, y in pts:
        on_face = f.reg.get((x, y)) == 'skin' and f.view == 'front' and y < f.shirt_top
        if on_face:
            continue
        if any(n not in s for n in ((x + 1, y), (x - 1, y), (x, y + 1))) and not f.body(x, y):
            f.put(x, y, OUTLINE)
            continue
        light = 1.15 if x < cx - 2 else (0.8 if x > cx + 2 else 1.0)
        if style == 'braid':
            light *= 1.15 if (y + (x - bx)) % 3 == 0 else 0.9
        elif (x + y) % 4 == 0:
            light *= 0.88
        f.put(x, y, shade(col, light))
    for x, y in pts:  # dark rim around the hair outside the body
        for n in ((x + 1, y), (x - 1, y), (x, y + 1)):
            if n not in s and not f.body(*n):
                f.put(*n, OUTLINE)


def draw_frame(cell, d, v):
    f = Frame(reshape(cell, v.get('width', 0), v.get('height', 0)), d)
    f.retone('shirt', v['shirt'])
    f.retone('pants', v['pants'])
    f.retone('shoes', v['shoes'])
    if 'skin' in v:
        f.retone('skin', v['skin'])
    head(f, v)
    despeckle(f)
    face(f, v)
    long_hair(f, v)
    props(f, v)
    return f.im


def despeckle(f):
    """Drop stray pixels the head trims leave floating: anything not connected to the main body, then lone pixels."""
    seed = next((x, y) for y in range(f.shirt_box[1] + 3, CELL) for x in range(CELL) if f.body(x, y))
    seen, stack = {seed}, [seed]
    while stack:
        x, y = stack.pop()
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if n not in seen and f.body(*n):
                seen.add(n)
                stack.append(n)
    for y in range(CELL):
        for x in range(CELL):
            if f.body(x, y) and (x, y) not in seen:
                f.erase(x, y)
    for _ in range(3):
        for y in range(f.shirt_top):
            for x in range(CELL):
                if f.body(x, y) and sum(f.body(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)) <= 2:
                    f.erase(x, y)


def build(name, v):
    out = {}
    for action in ACTIONS:
        src_dir = ROOT / BASE / action
        sheet = Image.open(src_dir / f'{action}.png').convert('RGBA')
        dst = Image.new('RGBA', sheet.size, (0, 0, 0, 0))
        cols = sheet.width // CELL
        for r, d in enumerate(DIRS):
            for c in range(cols):
                box = (c * CELL, r * CELL, (c + 1) * CELL, (r + 1) * CELL)
                dst.paste(draw_frame(sheet.crop(box), d, v), box[:2])
        dst_dir = ROOT / name / action
        dst_dir.mkdir(parents=True, exist_ok=True)
        dst.save(dst_dir / f'{action}.png')
        manifest = json.loads((src_dir / 'action.json').read_text(encoding='utf-8'))
        manifest['source'] = {'generator': 'Tools/draw_civilians.py', 'base': f'{BASE}/{action}'}
        (dst_dir / 'action.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
        shutil.copyfile(src_dir / 'unity-import-settings.json', dst_dir / 'unity-import-settings.json')
        out[action] = dst
    return out


def preview(sheets, path):
    """Idle frame 0 of every direction per character, plus a walk strip, on a night-ground swatch, 4x."""
    names = list(sheets)
    w, h = CELL * 8, CELL * 2
    img = Image.new('RGBA', (w, h * len(names)), (46, 52, 64, 255))
    for i, n in enumerate(names):
        idle, walk = sheets[n]['idle'], sheets[n]['walk']
        for r in range(8):
            img.alpha_composite(idle.crop((0, r * CELL, CELL, (r + 1) * CELL)), (r * CELL, i * h))
        for c in range(6):
            img.alpha_composite(walk.crop((c * CELL, 0, (c + 1) * CELL, CELL)), (c * CELL, i * h + CELL))
        for c in range(2):
            img.alpha_composite(walk.crop((c * 2 * CELL, 6 * CELL, (c * 2 + 1) * CELL, 7 * CELL)),
                                ((6 + c) * CELL, i * h + CELL))
    img.resize((img.width * 3, img.height * 3), Image.NEAREST).save(path)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--preview')
    ap.add_argument('--only', nargs='*')
    args = ap.parse_args()
    sheets = {n: build(n, v) for n, v in VARIANTS.items() if not args.only or n in args.only}
    if args.preview:
        preview(sheets, args.preview)
    print('built', ', '.join(sheets))


if __name__ == '__main__':
    main()
