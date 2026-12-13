"""Builds Rook's 'trapped' loop (8 directions x 4 frames) from the crouched frames of the prison 'pry' sheet.

Frames pry 2,3,4,3 with a 0,-1,+1,0 px sideways shake read as Rook tugging at a bear trap's jaws.
Writes trapped.png plus the action.json / unity-import-settings.json manifests the importer slices from.
Usage: python3 Tools/draw_trapped_struggle.py
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "Assets/BreakoutIsle/Art/Characters/RookPrison"
CELL = 64
STRUGGLE = [(2, 0), (3, -1), (4, 1), (3, 0)]  # (pry column, x shake)


def main():
    pry = Image.open(ART / "pry/pry.png").convert("RGBA")
    rows = pry.height // CELL
    sheet = Image.new("RGBA", (CELL * len(STRUGGLE), CELL * rows), (0, 0, 0, 0))
    for row in range(rows):
        for i, (col, shake) in enumerate(STRUGGLE):
            frame = pry.crop((col * CELL, row * CELL, col * CELL + CELL, row * CELL + CELL))
            sheet.alpha_composite(frame, (i * CELL + shake, row * CELL))
    out = ART / "trapped"
    out.mkdir(exist_ok=True)
    sheet.save(out / "trapped.png")

    manifest = json.loads((ART / "pry/unity-import-settings.json").read_text())
    count = len(STRUGGLE)
    manifest.update(action="trapped", sheet="trapped.png", frameCount=count, fps=8, loop=True)
    manifest["frames"] = {d: list(range(r * count, r * count + count)) for r, d in enumerate(manifest["directionOrder"])}
    for key in ("source", "qc", "sourceEdgeTouchOverride"):
        manifest.pop(key, None)
    manifest["source"] = {"derivedFrom": "pry/pry.png columns 2,3,4,3", "generator": "Tools/draw_trapped_struggle.py"}
    text = json.dumps(manifest, indent=2) + "\n"
    (out / "unity-import-settings.json").write_text(text)
    (out / "action.json").write_text(text)
    print("wrote", out / "trapped.png", sheet.size)


if __name__ == "__main__":
    main()
