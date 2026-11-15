"""Ảnh tổng quan tile + props của mọi map -> Docs/_specs/art-style/asset_overview.png

python3 Tools/build_asset_overview.py
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).parent))
from generate_city_extra_tiles import GROUPS as CITY_NEW
from kitbash_city_props import build as city_props

ENV = Path("Assets/BreakoutIsle/Art/Environment")
OUT = Path("Docs/_specs/art-style/asset_overview.png")
NEW = {n for _, g in CITY_NEW for n in g}
F = "/System/Library/Fonts/Supplemental/Arial.ttf"
FT, FS, FH, FL = (ImageFont.truetype(F, s) for s in (32, 26, 22, 12))
CELL, GAP, LBL, COLS, M = 96, 14, 22, 10, 14
BG, BLUE, RED, INK = (244, 244, 238), (40, 70, 140), (176, 40, 40), (30, 30, 30)


def pngs(folder, only=None, skip=()):
    files = sorted(p for p in (ENV / folder).glob("*.png") if "atlas" not in p.name and p.stem not in skip)
    return [p for p in files if only is None or p.stem in only]


def sections():
    city_old = [p for p in pngs("City/Tiles") if p.stem not in NEW]
    yield "h", "TILE NỀN (32×32, phóng 3×)", None
    yield "s", "MAP 1 – NHÀ TÙ (Prison/Tiles)", pngs("Prison/Tiles")
    yield "s", "MAP 1 – SÂN TÙ (Yard)", pngs("Yard/Props", only={"fence_tile"})
    yield "s", "MAP 2 – RỪNG (Forest/Tiles)", pngs("Forest/Tiles")
    yield "s", "MAP 3 – THÀNH PHỐ CẢNG (City/Tiles) – có sẵn", city_old
    for title, names in CITY_NEW:
        yield "n", f"MAP 3 – MỚI · {title}", [ENV / "City/Tiles" / f"{n}.png" for n in names]
    yield "h", "PROPS ĐỒ VẬT (ô 96 px, thu nhỏ nếu canvas lớn hơn)", None
    yield "s", "MAP 1 – NHÀ TÙ (Prison/Props)", pngs("Prison/Props")
    yield "s", "MAP 1 – SÂN TÙ (Yard/Props)", pngs("Yard/Props", skip={"fence_tile"})
    signs = {p.stem for p in pngs("Forest/Props") if p.stem.startswith(("path_sign_", "switch0607_"))}
    yield "s", "MAP 2 – RỪNG (Forest/Props)", pngs("Forest/Props", skip=signs)
    yield "n", "MỚI · Switch Scene Map 2 → 3: biển chỉ đường, đường đá, vách hầm sập, cầu gỗ", pngs("Forest/Props", only=signs)
    new_props = [(t, [pid for pid, _, _ in items]) for t, items in city_props()]
    ids = {pid for _, g in new_props for pid in g}
    yield "s", "MAP 3 – THÀNH PHỐ CẢNG (City/Props) – có sẵn", [p for p in pngs("City/Props") if p.stem not in ids]
    for title, names in new_props:
        yield "n", f"MAP 3 – MỚI · {title}", [ENV / "City/Props" / f"{n}.png" for n in names]


def main():
    secs = [s for s in sections() if s[0] == "h" or s[2]]
    rows = lambda files: -(-len(files) // COLS)
    W = M * 2 + COLS * (CELL + GAP)
    H = 70 + sum(56 if k == "h" else 44 + rows(f) * (CELL + LBL + GAP) for k, _, f in secs)
    img = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(img)
    d.text((M, 16), "Breakout Isle – Tổng quan tile & props", font=FT, fill=(20, 20, 20))
    y = 66
    for kind, title, files in secs:
        if kind == "h":
            d.line([(M, y + 4), (W - M, y + 4)], fill=(180, 180, 170), width=2)
            d.text((M, y + 14), title, font=FS, fill=(20, 20, 20)); y += 56
            continue
        d.text((M, y), f"{title}  ·  {len(files)}", font=FH, fill=RED if kind == "n" else BLUE); y += 36
        for i, p in enumerate(files):
            x, yy = M + (i % COLS) * (CELL + GAP), y + (i // COLS) * (CELL + LBL + GAP)
            s = Image.open(p).convert("RGBA")
            k = min(3, (CELL - 2) / max(s.size))
            s = s.resize((max(1, int(s.width * k)), max(1, int(s.height * k))), Image.NEAREST)
            d.rectangle([x, yy, x + CELL - 1, yy + CELL - 1], fill=(225, 225, 218),
                        outline=RED if kind == "n" else (190, 190, 180))
            img.paste(s, (x + (CELL - s.width) // 2, yy + (CELL - s.height) // 2), s)
            name = p.stem if len(p.stem) <= 17 else p.stem[:16] + "…"
            d.text((x, yy + CELL + 4), name, font=FL, fill=INK)
        y += rows(files) * (CELL + LBL + GAP) + 8
    img.save(OUT)
    print(OUT, img.size)


if __name__ == "__main__":
    main()
