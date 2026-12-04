"""Curb overlays for Docs/_specs/level09-houses.md: transparent 32x32 tiles drawn on a sidewalk cell along the side that
meets the road — dark joint, light curb stone lit from the top-left, then a thin shadow on the sidewalk."""
from pathlib import Path
from PIL import Image

OUT = Path("Assets/BreakoutIsle/Art/Environment/City/Tiles")
JOINT, STONE, LIT, SHADE = (28, 30, 36, 255), (150, 152, 150, 255), (196, 198, 192, 255), (0, 0, 0, 70)
BANDS = [JOINT, STONE, STONE, LIT, SHADE]          # from the road edge inwards


def edge(side):
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    lit = side in "nw"                              # faces turned from the top-left light get no highlight
    for d, c in enumerate(BANDS):
        c = STONE if c == LIT and not lit else c
        for i in range(32):
            im.putpixel({"n": (i, d), "s": (i, 31 - d), "w": (d, i), "e": (31 - d, i)}[side], c)
    return im


if __name__ == "__main__":
    for side in "nsew":
        edge(side).save(OUT / f"curb_edge_{side}.png")
        print(OUT / f"curb_edge_{side}.png")
