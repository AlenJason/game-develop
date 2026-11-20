"""Màn 8 – tường cao, đường ống, van trên ống, ống xả (Docs/_specs/level08-sewer-walls.md).

Mọi màu lấy từ pixel tile/props City có sẵn (giữ bảng màu); sáng trên-trái; alpha 0/255.

python3 Tools/draw_sewer_walls.py
"""
import random
from pathlib import Path

import numpy as np
from PIL import Image

CITY = Path("Assets/BreakoutIsle/Art/Environment/City")
TILES, PROPS = CITY / "Tiles", CITY / "Props"
OUT_TILES = TILES / "Sewer"
FACES = {"sewer": "wall_sewer_wall_body", "brick": "wall_brick_wall_body"}


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float64)


def save(a, path):
    a = np.clip(a, 0, 255).astype(np.uint8)
    a[..., 3] = np.where(a[..., 3] > 127, 255, 0)
    Image.fromarray(a).save(path)


def shade(a, k):
    out = a.copy()
    out[..., :3] *= k
    return out


# ------------------------------------------------------------------ W1 mặt tường bắc (2 ô)
def faces():
    moss = load(TILES / "sewer_wall.png")[..., :3].reshape(-1, 3)
    moss = moss[(moss[:, 1] > moss[:, 2] + 8) & (moss[:, 1] > 60)]  # pixel rêu xanh của tile gốc
    for name, src in FACES.items():
        body = load(TILES / "Blend" / f"{src}.png")
        body[..., :3] *= 0.82  # mặt đứng tối hơn sàn 1 bậc để đọc ra chiều cao
        rnd = random.Random(name)
        upper = body.copy()
        for y, k in enumerate((0.35, 0.5, 0.66, 0.8, 0.9)):  # bóng đổ dưới gờ
            upper[y, :, :3] *= k
        lower = body.copy()
        lower[10:12, :, :3] = np.minimum(lower[10:12, :, :3] * 1.3 + 10, 255)  # vệt khoáng của mực nước (2 px)
        lower[12:, :, :3] *= 0.68  # phần dưới ngấn nước: ẩm, tối hẳn
        lower[12, :, :3] *= 0.8
        lower[28:, :, :3] *= 0.72  # chân tường bẩn
        lower[31, :, :3] = (18, 24, 30)  # mép chân tường
        for x in range(32):  # rêu bám chân tường, cao ngẫu nhiên theo cột (tuần hoàn 32 px → lặp ngang khít)
            h = rnd.choice((0, 1, 2, 2, 3, 4, 5)) if name == "sewer" else rnd.choice((0, 0, 1, 2))
            for y in range(31 - h, 31):
                lower[y, x, :3] = moss[rnd.randrange(len(moss))] * 0.8
        for part, img in (("upper", upper), ("lower", lower)):
            for edge in range(4):  # bit 1 = mép trái giáp lối đi, bit 2 = mép phải (chỗ hành lang cắt qua tường)
                t = img.copy()
                if edge & 1:
                    t[:, 0, :3] = (18, 24, 30)
                    t[:, 1, :3] *= 1.3
                if edge & 2:
                    t[:, 31, :3] = (18, 24, 30)
                    t[:, 30, :3] *= 0.7
                save(t, OUT_TILES / f"face_{name}_{part}_{edge}.png")


# ------------------------------------------------------------------ W2 gờ tường nhìn từ trên (16 mặt nạ)
def walltops():
    conc = load(TILES / "Blend" / "ground_concrete.png")
    for name, (k, tint) in {"sewer": (0.5, (0.95, 1.0, 1.02)), "brick": (0.5, (1.05, 0.97, 0.95))}.items():
        slab = conc.copy()
        slab[..., :3] *= k * np.array(tint)
        for mask in range(16):  # bit: 1 = N mở, 2 = E, 4 = S, 8 = W (mở = sàn / nước / mặt tường / khoảng tối)
            t = slab.copy()
            for bit, sl_out, sl_in in (
                (1, np.s_[0, :], np.s_[1, :]), (2, np.s_[:, 31], np.s_[:, 30]),
                (4, np.s_[31, :], np.s_[30, :]), (8, np.s_[:, 0], np.s_[:, 1]),
            ):
                if mask & bit:
                    lit = bit in (1, 8)  # cạnh trên/trái đón sáng, cạnh dưới/phải tối
                    t[sl_in][..., :3] = t[sl_in][..., :3] * (1.45 if lit else 0.75)
            for bit, sl in ((1, np.s_[0, :]), (2, np.s_[:, 31]), (4, np.s_[31, :]), (8, np.s_[:, 0])):
                if mask & bit:
                    t[sl][..., :3] = (18, 24, 30)  # viền tối 1 px
            save(t, OUT_TILES / f"walltop_{name}_{mask:02d}.png")


def main():
    OUT_TILES.mkdir(exist_ok=True)
    faces()
    walltops()


if __name__ == "__main__":
    main()
