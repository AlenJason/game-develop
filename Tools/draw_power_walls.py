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


# Thép tủ điện: cùng sắc xanh xám với tấm tường (104,116,116), sáng hơn 1-2 bậc để hộp nổi khỏi tường.
PANEL = [(30, 36, 38), (52, 60, 62), (70, 80, 80), (88, 100, 100), (110, 124, 122), (140, 152, 148)]
RED, RED_DARK, GREEN, LED_OFF = (170, 54, 44), (96, 34, 32), (120, 220, 120), (70, 30, 30)


def breakers():
    """Tủ cầu dao vẽ mới cùng chất liệu tường: vỏ thép xanh xám, cạnh phải/đáy dày 3 px (nhô khỏi tường), cửa tủ
    viền ron, 4 đinh tán, nhãn sọc cảnh báo trên đỉnh, khe cần gạt tối, cần đỏ (bật: lên + đèn xanh; ngắt: xuống +
    đèn tắt). Hai ống luồn dây cùng thép chạy lên gờ tường."""
    x0, x1 = 17, 46                                              # mặt tủ
    y1 = FOOT - LIFT - 3                                         # đáy mặt tủ (trên dải sơn cảnh báo)
    y0 = y1 - 38
    for name, on in (("plant_breaker_on", True), ("plant_breaker_off", False)):
        a = np.zeros((H, 64, 4))
        for cx in (25, 38):                                      # ống luồn dây
            rect(a, cx - 3, WALL_TOP, cx + 3, y0, OUT)
            for y in range(WALL_TOP, y0):
                a[y, cx - 2:cx + 3, :3] = [PANEL[3], PANEL[5], PANEL[4], PANEL[2], PANEL[1]]
            for y in range(WALL_TOP + 5, y0 - 2, 9):             # kẹp ống
                rect(a, cx - 4, y, cx + 4, y + 1, OUT)
                a[y, cx - 3:cx + 4, :3] = PANEL[4]
        rect(a, x0 - 1, y0 - 1, x1 + 4, y1 + 3, OUT)             # viền + khối nhô (phải 3 px, đáy 2 px)
        rect(a, x1 + 1, y0 + 1, x1 + 3, y1 + 2, PANEL[1])
        rect(a, x0 + 1, y1 + 1, x1 + 3, y1 + 2, PANEL[0])
        rect(a, x0, y0, x1, y1, PANEL[3])
        a[y0, x0:x1 + 1, :3] = PANEL[5]; a[y0:y1 + 1, x0, :3] = PANEL[5]     # mép sáng trên-trái
        a[y0 + 1, x0 + 1:x1, :3] = PANEL[4]; a[y0 + 1:y1, x0 + 1, :3] = PANEL[4]
        a[y1, x0 + 1:x1 + 1, :3] = PANEL[2]; a[y0 + 1:y1 + 1, x1, :3] = PANEL[2]
        a[y0 + 3, x0 + 3:x1 - 2, :3] = PANEL[1]; a[y1 - 3, x0 + 3:x1 - 2, :3] = PANEL[5]   # ron cửa tủ
        a[y0 + 3:y1 - 2, x0 + 3, :3] = PANEL[1]; a[y0 + 3:y1 - 2, x1 - 3, :3] = PANEL[5]
        for x, y in ((x0 + 2, y0 + 2), (x1 - 2, y0 + 2), (x0 + 2, y1 - 2), (x1 - 2, y1 - 2)):
            a[y, x, :3] = PANEL[5]; a[y + 1, x, :3] = PANEL[0]
        for x in range(x0 + 5, x1 - 4):                          # nhãn sọc cảnh báo
            a[y0 + 5:y0 + 9, x, :3] = HAZ if ((x + y0) // 2) % 2 else HAZ_DARK
        a[y0 + 4, x0 + 5:x1 - 4, :3] = OUT; a[y0 + 9, x0 + 5:x1 - 4, :3] = OUT
        sx0, sx1, sy0, sy1 = 28, 35, y0 + 13, y1 - 10            # khe cần gạt
        rect(a, sx0, sy0, sx1, sy1, OUT)
        rect(a, sx0 + 1, sy0 + 1, sx1 - 1, sy1 - 1, PANEL[0])
        a[sy1, sx0:sx1 + 1, :3] = PANEL[5]
        mid = (sy0 + sy1) // 2
        rect(a, 30, mid - 1, 33, mid + 1, PANEL[2])              # trục cần
        hy = sy0 - 2 if on else sy1 - 3                          # tay cần đỏ: lên khi bật, xuống khi ngắt
        stem = range(hy + 4, mid) if on else range(mid + 1, hy)
        for y in stem:
            a[y, 31:33, :3] = PANEL[4]
        rect(a, 28, hy, 35, hy + 4, OUT)
        rect(a, 29, hy + 1, 34, hy + 3, RED)
        a[hy + 1, 29:33, :3] = (210, 96, 80); a[hy + 3, 29:35, :3] = RED_DARK
        ly = y1 - 6                                              # đèn báo
        rect(a, 30, ly - 1, 33, ly + 2, OUT)
        rect(a, 31, ly, 32, ly + 1, GREEN if on else LED_OFF)
        if on:
            a[ly, 31, :3] = (200, 255, 200)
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
