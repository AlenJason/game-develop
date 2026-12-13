"""Shed guard listening to a walkie-talkie (Level 3): 4-frame south-facing loop built from the guard's head-down
'search' frame, with a blinking radio held at the chest and static crackle drifting up beside his head.
Writes Art/Characters/Guard/radio/radio.png and the unity-import-settings.json the importer slices from.
Usage: python3 Tools/draw_radio_guard.py
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw
ROOT = Path(__file__).resolve().parent.parent
G = str(ROOT) + '/Assets/BreakoutIsle/Art/Characters/Guard/'
base = Image.open(G + 'search/search.png').convert('RGBA').crop((128, 0, 192, 64))   # S row, head-down frame
INK, BODY, FACE, GRILLE = (16, 16, 20, 255), (58, 62, 70, 255), (84, 90, 100, 255), (34, 36, 42, 255)
LED_ON, LED_OFF = (120, 255, 120, 255), (40, 70, 40, 255)
STATIC = [(214, 222, 230, 230), (150, 160, 172, 200)]

def frame(i):
    im = base.copy(); d = ImageDraw.Draw(im)
    x0, y0 = 28, 29                                  # walkie-talkie held at the chest, guard looking down at it
    d.rectangle((x0, y0, x0 + 5, y0 + 9), fill=INK)
    d.rectangle((x0 + 1, y0 + 1, x0 + 4, y0 + 8), fill=BODY)
    d.rectangle((x0 + 1, y0 + 4, x0 + 4, y0 + 8), fill=FACE)
    for gy in (y0 + 5, y0 + 7): d.line((x0 + 1, gy, x0 + 4, gy), fill=GRILLE)
    d.line((x0 + 1, y0 - 4, x0 + 1, y0 - 1), fill=(150, 156, 166, 255))   # antenna
    d.point((x0 + 1, y0 - 5), fill=(200, 60, 50, 255))
    d.point((x0 + 3, y0 + 2), fill=LED_ON if i % 2 == 0 else LED_OFF)
    for x in range(32, 36):                                 # fingers wrap the right edge again
        for y in range(34, 39):
            p = base.getpixel((x, y))
            if p[3] > 0 and p[0] > 180 and p[1] > 120: im.putpixel((x, y), p)
    # crackle: little zigzags drifting up from the speaker
    for k in range(2):
        t = (i + k * 2) % 4
        sx, sy = 12 + k * 3, 24 - t * 3
        col = STATIC[k]
        if t < 3:
            for j, dy in enumerate((0, -1, 0, 1, 0)):
                im.putpixel((sx + j, sy + dy), col)
    return im


def main():
    out = ROOT / "Assets/BreakoutIsle/Art/Characters/Guard/radio"
    out.mkdir(exist_ok=True)
    sheet = Image.new("RGBA", (64 * 4, 64), (0, 0, 0, 0))
    for i in range(4): sheet.alpha_composite(frame(i), (i * 64, 0))
    sheet.save(out / "radio.png")
    manifest = json.loads((ROOT / "Assets/BreakoutIsle/Art/Characters/Guard/idle/unity-import-settings.json").read_text())
    manifest.update(action="radio", sheet="radio.png", directionOrder=["S"], frameCount=4, fps=6, loop=True,
                    frames={"S": [0, 1, 2, 3]}, source={"generator": "Tools/draw_radio_guard.py"})
    for key in ("qc", "sourceEdgeTouchOverride"): manifest.pop(key, None)
    (out / "unity-import-settings.json").write_text(json.dumps(manifest, indent=2) + "\n")
    print("wrote", out / "radio.png")


if __name__ == "__main__":
    main()
