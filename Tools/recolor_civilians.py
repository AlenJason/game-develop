"""Derive civilian / pawnshop-owner sprite sheets from the Guard sheets by palette swap (art-style: "vẽ bằng code").

Navy uniform pixels are re-hued per body band (cap / shirt / pants) keeping their shading; gold badges are painted
over with the shirt colour so nothing reads as police. Outline, skin, belt and boots are untouched, so scale,
pivot, foot line and light direction match the Guard; alpha is thresholded to binary.

Usage: python3 Tools/recolor_civilians.py
"""
import colorsys
import json
import shutil
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1] / 'Assets/BreakoutIsle/Art/Characters'
ACTIONS = ['idle', 'walk']
CELL = 64
CAP_BOTTOM = 20   # rows above this (inside a 64px cell) are the cap
BELT_ROW = 40     # rows at/below this are trousers
FACE_BOTTOM = 23  # badges on the body start below the face

# name: (cap, shirt, trousers) as RGB of the mid tone
VARIANTS = {
    'Civilian01': ((92, 64, 40), (196, 176, 132), (98, 72, 50)),
    'Civilian02': ((88, 92, 56), (150, 52, 46), (70, 74, 82)),
    'Civilian03': ((112, 110, 104), (70, 120, 78), (150, 128, 88)),
    'PawnOwner': ((52, 48, 46), (110, 40, 70), (40, 38, 40)),
    # Level 9 night-market crowd: two more looks so a cluster does not repeat colours.
    'Civilian04': ((140, 60, 40), (210, 150, 60), (60, 70, 96)),
    'Civilian05': ((96, 84, 60), (120, 150, 170), (88, 60, 44)),
}
UNIFORM_V = 0.36  # value of the Guard navy mid tone


def is_navy(r, g, b):
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    return 0.55 <= h <= 0.72 and s >= 0.15 and v >= 0.08


def hsv(rgb):
    return colorsys.rgb_to_hsv(*(c / 255 for c in rgb[:3]))


def is_warm(rgb):
    h, sat, v = hsv(rgb)
    return 0.04 <= h <= 0.17 and sat >= 0.35 and v >= 0.35


def is_trim(rgb):
    return rgb[3] > 0 and not is_navy(*rgb[:3]) and hsv(rgb)[2] >= 0.3


def badge_pixels(src):
    """Small islands of non-navy light pixels (badges, shoulder patches and their rims) enclosed by navy cloth or
    dark outline. Only islands on the cap or below the face count, so the face itself is never touched."""
    w, h = src.size
    px = src.load()
    seen, found = set(), set()
    for y0 in range(h):
        if not (CAP_BOTTOM - 10 <= y0 % CELL < BELT_ROW - 4):
            continue
        for x0 in range(w):
            if (x0, y0) in seen or not is_trim(px[x0, y0]):
                continue
            comp, stack, enclosed = [], [(x0, y0)], True
            seen.add((x0, y0))
            while stack:
                x, y = stack.pop()
                comp.append((x, y))
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if not (0 <= nx < w and 0 <= ny < h) or nx // CELL != x0 // CELL or ny // CELL != y0 // CELL:
                        continue
                    q = px[nx, ny]
                    if is_trim(q):
                        if (nx, ny) not in seen:
                            seen.add((nx, ny))
                            stack.append((nx, ny))
                    elif q[3] == 0 or not (is_navy(*q[:3]) or hsv(q)[2] < 0.3):
                        enclosed = False
            rows = [y % CELL for _, y in comp]
            on_body = min(rows) >= FACE_BOTTOM and len(comp) <= 45
            on_cap = max(rows) < 18 and len(comp) <= 24
            if enclosed and (on_body or on_cap) and any(is_warm(px[c]) for c in comp):
                found.update(comp)
    return found


def tone(target, v):
    th, ts, tv = colorsys.rgb_to_hsv(*(c / 255 for c in target))
    nv = min(1.0, v * tv / UNIFORM_V)
    return tuple(round(c * 255) for c in colorsys.hsv_to_rgb(th, ts, nv))


def recolor(src: Image.Image, cap, shirt, pants) -> Image.Image:
    src = src.convert('RGBA')
    badges = badge_pixels(src)
    im = src.copy()
    sp, px = src.load(), im.load()
    for y in range(im.height):
        row = y % CELL
        band = cap if row < CAP_BOTTOM else shirt if row < BELT_ROW else pants
        for x in range(im.width):
            r, g, b, a = sp[x, y]
            if a == 0:
                continue
            if is_navy(r, g, b):
                px[x, y] = (*tone(band, hsv((r, g, b))[2]), a)
            elif (x, y) in badges:
                px[x, y] = (*tone(band, UNIFORM_V), a)
    # art-style QC 3: new assets use binary alpha (the Guard source has a soft fringe).
    im.putalpha(im.getchannel('A').point(lambda v: 255 if v >= 128 else 0))
    return im


def main():
    for name, (cap, shirt, pants) in VARIANTS.items():
        for action in ACTIONS:
            src_dir, dst_dir = ROOT / 'Guard' / action, ROOT / name / action
            dst_dir.mkdir(parents=True, exist_ok=True)
            manifest = json.loads((src_dir / 'action.json').read_text(encoding='utf-8'))
            recolor(Image.open(src_dir / manifest['sheet']), cap, shirt, pants).save(dst_dir / manifest['sheet'])
            for f in ('action.json', 'unity-import-settings.json'):
                shutil.copyfile(src_dir / f, dst_dir / f)
        print('wrote', name)


if __name__ == '__main__':
    main()
