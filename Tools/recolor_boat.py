"""Derive the harbor boat (City) from the Forest skiff by palette swap (art-style: "vẽ bằng code").

Wood browns become a painted hull: navy below, steel-blue sides, off-white deck and a red stripe. Outlines and shading
order are kept, so size, pivot and light direction match the skiff. Also registers the prop in City props.json.

Usage: python3 Tools/recolor_boat.py
"""
import json
from pathlib import Path

from PIL import Image

ART = Path(__file__).resolve().parents[1] / 'Assets/BreakoutIsle/Art/Environment'
SRC = ART / 'Forest/Props/skiff.png'
DST = ART / 'City/Props/boat.png'
PROPS = ART / 'City/Props/props.json'

SWAP = {
    (61, 46, 31): (30, 44, 66),      # dark hull wood -> navy
    (112, 84, 57): (70, 100, 140),   # hull side -> steel blue
    (159, 119, 82): (170, 60, 50),   # trim -> red stripe
    (176, 140, 88): (180, 186, 192), # bench -> light grey
    (184, 150, 118): (214, 216, 220),# deck -> off-white
}


def main():
    im = Image.open(SRC).convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and (r, g, b) in SWAP:
                px[x, y] = SWAP[(r, g, b)] + (a,)
    im.save(DST)

    data = json.loads(PROPS.read_text())
    data['props'] = [p for p in data['props'] if p['id'] != 'boat']
    data['props'].append({
        'id': 'boat', 'file': 'boat.png', 'size': [im.width, im.height], 'pixelsPerUnit': 32,
        'pivot': [0.5, 0.5], 'anchor': 'center', 'role': 'authored_extra', 'occlusionPolicy': 'normal',
    })
    PROPS.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n')
    print('wrote', DST)


if __name__ == '__main__':
    main()
