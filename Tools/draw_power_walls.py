"""Màn 9 – tường trong trạm điện + cầu dao gắn tường (Docs/_specs/level09-houses.md, mục Trạm điện).

Tường: tấm bê tông đúc xanh xám cùng màu tường ngoài `ew_power_plant`, ron dọc mỗi 16 px, dải sơn cảnh báo vàng-đen
ở chân. Cầu dao: hộp `market_breaker_00/01` (bật / đã ngắt) căn cùng một chỗ, bắt trên tấm đế thép, hai ống luồn dây
chạy thẳng lên gờ tường — để hộp đọc ra là gắn vào tường chứ không đứng trước tường.

python3 Tools/draw_power_walls.py
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image

CITY = Path("Assets/BreakoutIsle/Art/Environment/City")
TILES, PROPS = CITY / "Tiles", CITY / "Props"
OUT = (18, 24, 30)
HAZ, HAZ_DARK = (190, 150, 60), (40, 40, 46)
STEEL = [(26, 30, 40), (44, 50, 62), (62, 70, 82), (84, 94, 106), (106, 118, 128), (128, 142, 152)]
FOOT, H = 92, 96          # chân hộp ở hàng 92 của canvas 64×96 (pivot y 4/96, như market_breaker 4/64)
LIFT = 14                 # hộp treo trên dải sơn cảnh báo, không chạm sàn
WALL_TOP = 25             # gờ tường: chân ở y 8.9, mặt tường y 9..11 → 2.1 ô = 67 px trên chân


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float64)


def save(a, path):
    a = np.clip(a, 0, 255).astype(np.uint8)
    a[..., 3] = np.where(a[..., 3] > 127, 255, 0)
    Image.fromarray(a).save(path)


def faces():
    body = load(TILES / "Blend" / "ground_concrete.png")
    lum = body[..., :3].mean(axis=2, keepdims=True) / 150.0
    body[..., :3] = lum * np.array((104, 116, 116)) * 0.82      # cùng màu tường ngoài, tối hơn 1 bậc (mặt đứng)
    for x in (0, 16):                                            # ron tấm đúc: vạch tối + mép sáng
        body[:, x, :3] = body[:, x, :3] * 0.55
        body[:, x + 1, :3] = np.minimum(body[:, x + 1, :3] * 1.25, 255)
    for x, y in ((4, 6), (27, 6), (4, 25), (27, 25)):            # đầu bu lông
        body[y, x, :3] = (150, 160, 160); body[y + 1, x, :3] = OUT
    upper, lower = body.copy(), body.copy()
    for y, k in enumerate((0.35, 0.5, 0.66, 0.8, 0.9)):          # bóng đổ dưới gờ
        upper[y, :, :3] *= k
    lower[22, :, :3] = OUT
    for y in range(23, 29):                                      # dải cảnh báo vàng-đen chéo
        for x in range(32):
            lower[y, x, :3] = HAZ if ((x + y) // 4) % 2 else HAZ_DARK
    lower[29:, :, :3] *= 0.6
    lower[31, :, :3] = OUT
    for part, img in (("upper", upper), ("lower", lower)):
        for edge in range(4):                                    # bit 1 = mép trái giáp lối đi, bit 2 = mép phải
            t = img.copy()
            if edge & 1:
                t[:, 0, :3] = OUT; t[:, 1, :3] *= 1.3
            if edge & 2:
                t[:, 31, :3] = OUT; t[:, 30, :3] *= 0.7
            save(t, TILES / "Sewer" / f"face_plant_{part}_{edge}.png")


def rect(a, x0, y0, x1, y1, color):
    a[y0:y1 + 1, x0:x1 + 1, :3] = color
    a[y0:y1 + 1, x0:x1 + 1, 3] = 255


def breakers():
    on, off = load(PROPS / "market_breaker_00.png"), load(PROPS / "market_breaker_01.png")
    off = np.roll(off, 16, axis=1)                               # 01 vẽ lệch trái 16 px so với 00 → căn cùng chỗ
    for name, box in (("plant_breaker_on", on), ("plant_breaker_off", off)):
        box = np.roll(box, -8, axis=1)                           # hộp (x 23..58) về giữa canvas
        a = np.zeros((H, 64, 4))
        ys = FOOT - 60 - LIFT                                    # chân hộp cao hơn chân object LIFT px: nằm hẳn trên tường
        x0, y0, x1, y1 = 12, ys + 12, 53, ys + 59                # tấm đế thép, rộng hơn hộp 3 px mỗi bên
        rect(a, x0, y0, x1, y1, OUT)
        for y in range(y0 + 1, y1):
            for x in range(x0 + 1, x1):
                a[y, x, :3] = STEEL[4 if x < x0 + 3 or y < y0 + 3 else 1 if x > x1 - 3 else 2]
        for x, y in ((x0 + 2, y0 + 2), (x1 - 2, y0 + 2), (x0 + 2, y1 - 2), (x1 - 2, y1 - 2)):
            a[y, x, :3] = STEEL[5]
        for cx in (24, 38):                                      # hai ống luồn dây lên gờ tường
            rect(a, cx - 3, WALL_TOP, cx + 3, y0, OUT)
            for y in range(WALL_TOP, y0):
                a[y, cx - 2:cx + 3, :3] = [STEEL[3], STEEL[5], STEEL[4], STEEL[2], STEEL[1]]
            for y in range(WALL_TOP + 8, y0, 14):                # kẹp ống bắt vào tường
                rect(a, cx - 4, y, cx + 4, y + 2, OUT)
                a[y + 1, cx - 3:cx + 4, :3] = STEEL[4]
        rect(a, 26, y0 + 4, 36, y0 + 9, OUT)                     # nhãn cảnh báo trên tấm đế
        for x in range(27, 36):
            a[y0 + 5:y0 + 9, x, :3] = HAZ if ((x + y0) // 2) % 2 else HAZ_DARK
        mask = box[..., 3] > 127                                 # hộp đè lên tấm đế
        a[ys:ys + 64][mask] = box[mask]
        save(a, PROPS / f"{name}.png")


def register():
    path = PROPS / "props.json"
    data = json.loads(path.read_text())
    ids = ("plant_breaker_on", "plant_breaker_off")
    data["props"] = [p for p in data["props"] if p["id"] not in ids]
    for pid in ids:
        data["props"].append({"id": pid, "file": pid + ".png", "size": [64, H], "pixelsPerUnit": 32,
                              "pivot": [0.5, round((H - FOOT) / H, 4)], "anchor": "feet", "role": "interactable",
                              "source": "Tools/draw_power_walls.py"})
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")


if __name__ == "__main__":
    faces()
    breakers()
    register()
