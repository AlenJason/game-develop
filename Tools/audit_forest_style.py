"""Đo style sprite rừng Map 2 so với bộ chuẩn (props AI cũ) — Docs/_specs/map2-art-redraw.md.

python3 Tools/audit_forest_style.py                 # 47 props + 60 canopy, so với chuẩn
python3 Tools/audit_forest_style.py --group canopy   # chỉ một nhóm: reference | props | canopy
python3 Tools/audit_forest_style.py --compare out.png  # thêm ảnh cũ (ref git) / hiện tại cạnh nhau

Exit 1 nếu có sprite hoặc nhóm ngoài ngưỡng.
"""
import argparse, colorsys, io, statistics as st, subprocess, sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

FOREST = Path("Assets/BreakoutIsle/Art/Environment/Forest")
REF = "23bc22c"  # main trước khi vẽ lại: canvas và anchor gốc lấy từ đây
REFERENCE = ["broadleaf_tree", "hiding_bush", "fern", "moss_rock", "stump", "fallen_branch", "mushrooms",
             "reeds", "woodland_flowers", "pebbles", "tent", "bear_trap_00"]
PROPS = """big_generator camp_cot campfire command_tent dam_valve_00 dam_valve_01 dam_valve_02 dam_valve_03 dead_tree
fence_breaker_00 fence_breaker_01 fence_breaker_02 fence_breaker_03 fishing_hut flag_pole forest_chest_00 forest_chest_01
forest_chest_02 forest_chest_03 generator_shed lantern_post lily_pads log_pile map_table pine_tree ranger_cabinet_closed
ranger_cabinet_open ranger_desk ranger_gate_00 ranger_gate_01 ranger_gate_02 ranger_gate_03 ranger_office
rope_bridge_gate_00 rope_bridge_gate_01 rope_bridge_gate_02 rope_bridge_gate_03 supply_crates supply_shelf swamp_log
swamp_tree swamp_watchtower water_barrels weapon_rack wire_fence_tile wood_stove woodcutter_cabin""".split()
LEAF = ["#587b6c", "#23373e", "#344b4f", "#49675f", "#385c5b", "#264348", "#1b2b34", "#789a80"]

# Ngưỡng cứng cho từng sprite và ngưỡng trung vị cho cả nhóm (đã hiệu chỉnh để 12 sprite chuẩn đều pass).
HARD = {"props": dict(colors=(150, None), outline=(15, 70), sat=(0.2, 0.48), val=(50, 115)),
        "canopy": dict(colors=(40, None), outline=(15, 70), sat=(0.15, 0.48), leaf=(None, 22)),
        "reference": dict(colors=(150, None), outline=(15, 70), sat=(0.2, 0.48), val=(50, 115))}
GROUP = {"props": dict(outline=(30, 60), val=(65, 95), sat=(0.28, 0.42), light=(12, None)),
         "canopy": dict(val=(55, 95), sat=(0.22, 0.40), leaf=(None, 18), noise=(12, None)),
         "reference": dict(outline=(30, 60), val=(65, 95), sat=(0.28, 0.42), light=(12, None))}


def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


LEAF_RGB = [tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in LEAF]


def measure(im, tile=False):
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()
    # tile: bỏ bóng đổ bán trong suốt (là bóng xuống nền, không phải màu tán) và coi ngoài khung là liền (tile kề bên)
    op = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] > (254 if tile else 0)]
    if not op:
        return None
    solid = lambda x, y: (tile if not (0 <= x < w and 0 <= y < h) else px[x, y][3] > (254 if tile else 0))
    edge = [lum(px[x, y]) for x, y in op
            if not all(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    xs, ys = [x for x, _ in op], [y for _, y in op]
    cx, cy = st.mean(xs), st.mean(ys)
    tl = [lum(px[x, y]) for x, y in op if x < cx and y < cy]
    br = [lum(px[x, y]) for x, y in op if x >= cx and y >= cy]
    steps = [abs(lum(px[x, y]) - lum(px[(x + 1) % w, y])) for x, y in op
             if (tile or x + 1 < w) and px[(x + 1) % w, y][3] > 0]
    leaf = st.mean(min(sum((a - b) ** 2 for a, b in zip(px[x, y][:3], c)) ** 0.5 for c in LEAF_RGB) for x, y in op)
    bbox = im.getbbox()
    return dict(size=im.size, bottom=bbox[3], colors=len({px[x, y][:3] for x, y in op}),
                outline=round(st.median(edge)) if edge else None,
                val=round(st.mean(lum(px[x, y]) for x, y in op)),
                sat=round(st.mean(colorsys.rgb_to_hsv(*[v / 255 for v in px[x, y][:3]])[1] for x, y in op), 2),
                light=round(st.mean(tl) - st.mean(br)) if tl and br else 0,
                noise=round(st.mean(steps), 1) if steps else 0, leaf=round(leaf, 1))


def git_image(path):
    out = subprocess.run(["git", "cat-file", "--filters", f"{REF}:{path}"], capture_output=True)
    return Image.open(io.BytesIO(out.stdout)) if out.returncode == 0 else None


def sprites(group):
    if group == "canopy":
        return sorted((FOREST / "Tiles/Canopy").glob("canopy_*.png"))
    names = REFERENCE if group == "reference" else PROPS
    return [FOREST / "Props" / f"{n}.png" for n in names]


def out_of(value, lo, hi):
    return (lo is not None and value < lo) or (hi is not None and value > hi)


def audit(group):
    tile = group == "canopy"
    rows, problems = [], []
    for path in sprites(group):
        m = measure(Image.open(path), tile)
        if m is None:
            problems.append(f"{path.stem}: rỗng"); continue
        rows.append((path, m))
        bad = [f"{k}={m[k]}" for k, (lo, hi) in HARD[group].items() if m[k] is not None and out_of(m[k], lo, hi)]
        if group != "reference":
            old = git_image(str(path))
            if old is not None:
                if old.size != m["size"]:
                    bad.append(f"canvas {m['size']} ≠ gốc {old.size}")
                elif not tile and abs(old.getbbox()[3] - m["bottom"]) > 2:
                    bad.append(f"chân y={m['bottom']} lệch gốc y={old.getbbox()[3]}")
        if bad:
            problems.append(f"{path.stem}: " + ", ".join(bad))
    # frame cùng bộ phải cùng chân
    sets = {}
    for path, m in rows:
        if path.stem[-3:-2] == "_" and path.stem[-2:].isdigit() and not tile:
            sets.setdefault(path.stem[:-3], set()).add(m["bottom"])
    problems += [f"{k}_00–03: chân không đồng nhất {sorted(v)}" for k, v in sets.items() if len(v) > 1]
    med = {k: st.median(m[k] for _, m in rows if m[k] is not None) for k in GROUP[group]}
    group_bad = [f"trung vị {k}={med[k]} ngoài {lo}..{hi}" for k, (lo, hi) in GROUP[group].items()
                 if out_of(med[k], lo, hi)]
    print(f"== {group}: {len(rows)} sprite · " + " · ".join(f"{k}={v}" for k, v in med.items()))
    for p in problems + group_bad:
        print("   ✗", p)
    if not problems and not group_bad:
        print("   ✓ đạt")
    return rows, not problems and not group_bad


def compare(rows, out):
    font = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 11)
    cell, cols = 136, 8
    pairs = [(p, git_image(str(p)), Image.open(p).convert("RGBA")) for p, _ in rows]
    H = ((len(pairs) + cols - 1) // cols) * (cell * 2 + 30) + 10
    sheet = Image.new("RGB", (cols * cell + 10, H), (28, 40, 44))
    d = ImageDraw.Draw(sheet)
    for i, (p, old, new) in enumerate(pairs):
        x, y = 5 + (i % cols) * cell, 5 + (i // cols) * (cell * 2 + 30)
        for j, im in enumerate((old, new)):
            if im is None:
                continue
            im = im.convert("RGBA")
            k = max(1, min((cell - 8) // im.width, (cell - 8) // im.height)) if im.width <= cell else (cell - 8) / im.width
            im = im.resize((int(im.width * k), int(im.height * k)), Image.NEAREST)
            sheet.paste(im, (x + (cell - im.width) // 2, y + j * cell + (cell - im.height)), im)
        d.text((x, y + 2 * cell + 4), p.stem[:22], font=font, fill=(230, 230, 220))
    sheet.save(out)
    print("so sánh (trên: gốc", REF, "· dưới: hiện tại) →", out)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--group", choices=["reference", "props", "canopy"])
    ap.add_argument("--compare")
    a = ap.parse_args()
    ok, all_rows = True, []
    for g in [a.group] if a.group else ["reference", "props", "canopy"]:
        rows, good = audit(g)
        ok &= good
        if g != "reference":
            all_rows += rows
    if a.compare and all_rows:
        compare(all_rows, a.compare)
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
