"""Cắt atlas AI (Figma generate_image) thành sprite Map 2 — Docs/_plans/map2-art-redraw.md, Phase 3.

python3 Tools/export_map2_ai_props.py ArtSource/Environment/Forest/Map2/<nhóm>/raw.png tên1 tên2 … [--same-scale]   (thứ tự: theo hàng, trái→phải)

Mỗi vật: tách nền (trong suốt hoặc magenta), lấy khung vật, thu nhỏ BOX cho vừa khung nội dung của sprite cũ (REF 23bc22c),
đặt đáy-giữa trùng đáy-giữa cũ trong đúng canvas cũ → giữ nguyên chân/anchor, .meta không đổi.
"""
import subprocess
import sys
from io import BytesIO
from pathlib import Path

from PIL import Image, ImageEnhance

PROPS = Path("Assets/BreakoutIsle/Art/Environment/Forest/Props")
REF = "23bc22c"


def ref_image(name):
    blob = subprocess.run(["git", "cat-file", "--filters", f"{REF}:{PROPS}/{name}.png"], capture_output=True, check=True).stdout
    return Image.open(BytesIO(blob)).convert("RGBA")


def key_out(cell):
    """Alpha nhị phân; pixel gần magenta coi là nền (kể cả viền ám tím)."""
    px = cell.load()
    for y in range(cell.height):
        for x in range(cell.width):
            r, g, b, a = px[x, y]
            magenta = r > 150 and b > 150 and g < 110 and abs(r - b) < 80
            px[x, y] = (r, g, b, 0) if a < 128 or magenta else (r, g, b, 255)
    return cell


BUILDINGS = {"command_tent", "ranger_office", "woodcutter_cabin", "fishing_hut", "generator_shed", "swamp_watchtower", "big_generator"}
SATURATION = 1.4                 # ảnh AI mới xám hơn bộ props AI cũ (audit: sat 0.15–0.19 so với 0.28–0.42)
SATURATION_OF = {"pine_tree": 1.0, "dead_tree": 1.8, "supply_crates": 1.7}   # chỉnh riêng theo audit
OUTLINE = (24, 20, 34)           # charcoal xanh-tím như forest_props_kit


def fit_scale(obj, name):
    """Vừa bề ngang khung cũ; nhà được cao tới sát đỉnh canvas (để đủ rộng phủ collider), vật khác giữ khung cũ."""
    x0, y0, x1, y1 = ref_image(name).getbbox()
    return min((x1 - x0) / obj.width, ((y1 - 1) if name in BUILDINGS else (y1 - y0)) / obj.height)


def grade(img, name):
    img = ImageEnhance.Color(img).enhance(SATURATION_OF.get(name, SATURATION))
    px, (w, h) = img.load(), img.size
    solid = lambda x, y: 0 <= x < w and 0 <= y < h and px[x, y][3]
    edges = [(x, y) for y in range(h) for x in range(w)
             if px[x, y][3] and not all(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y in edges:            # viền: dưới-phải đậm hơn trên-trái
        k = 0.7 if not solid(x + 1, y) or not solid(x, y + 1) else 0.5
        px[x, y] = tuple(round(c * (1 - k) + o * k) for c, o in zip(px[x, y][:3], OUTLINE)) + (255,)
    return img


def place(obj, name, k):
    old = ref_image(name)
    x0, y0, x1, y1 = old.getbbox()
    w, h = max(1, round(obj.width * k)), max(1, round(obj.height * k))
    # BOX trên ảnh premultiplied để màu mép không ám nền, rồi alpha nhị phân như pixel art
    small = obj.convert("RGBa").resize((w, h), Image.BOX).convert("RGBA")
    small.putalpha(small.getchannel("A").point(lambda v: 255 if v >= 110 else 0))
    out = Image.new("RGBA", old.size, (0, 0, 0, 0))
    out.alpha_composite(grade(small, name), (round((x0 + x1) / 2 - w / 2), y1 - h))
    out.save(PROPS / f"{name}.png")
    return old.size, (w, h)


def blobs(src, step=4, gap=3):
    """Các cụm vật (mặt nạ thu nhỏ `step` lần, nối các mảnh cách nhau ≤ gap ô) → khung, xếp theo hàng rồi trái→phải."""
    w, h = src.width // step, src.height // step
    a = src.getchannel("A").resize((w, h), Image.BOX).load()
    solid = {(x, y) for y in range(h) for x in range(w) if a[x, y] > 60}
    seen, boxes = set(), []
    for start in solid:
        if start in seen:
            continue
        stack, comp = [start], []
        seen.add(start)
        while stack:
            x, y = stack.pop()
            comp.append((x, y))
            for dy in range(-gap, gap + 1):
                for dx in range(-gap, gap + 1):
                    n = (x + dx, y + dy)
                    if n in solid and n not in seen:
                        seen.add(n); stack.append(n)
        if len(comp) > 150:
            xs, ys = [c[0] for c in comp], [c[1] for c in comp]
            boxes.append((min(xs) * step, min(ys) * step, (max(xs) + 1) * step, (max(ys) + 1) * step))
    rows = []
    for b in sorted(boxes, key=lambda b: (b[1] + b[3]) / 2):
        cy = (b[1] + b[3]) / 2
        if rows and abs(cy - rows[-1][0]) < src.height * 0.15:
            rows[-1][1].append(b)
        else:
            rows.append([cy, [b]])
    return [b for _, r in rows for b in sorted(r)]


def main():
    args = sys.argv[1:]
    same = "--same-scale" in args            # cặp trạng thái (tủ đóng/mở): cùng một tỉ lệ để thân tủ trùng khít
    raw, *names = [a for a in args if a != "--same-scale"]
    src = key_out(Image.open(raw).convert("RGBA"))
    found = blobs(src)
    if len(found) != len(names):              # "-" = vật trong ảnh nhưng bỏ qua
        sys.exit(f"thấy {len(found)} vật nhưng có {len(names)} tên: {found}")
    found, names = zip(*[(b, n) for b, n in zip(found, names) if n != "-"])
    objs = [src.crop(b) for b in found]
    objs = [o.crop(o.getbbox()) for o in objs]
    scales = [fit_scale(o, n) for o, n in zip(objs, names)]
    for name, obj, k in zip(names, objs, scales):
        size, fit = place(obj, name, min(scales) if same else k)
        print(f"{name}: canvas {size}, vật {fit}")


if __name__ == "__main__":
    main()
