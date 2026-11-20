"""Tường liền mạch: tách mỗi tile tường City thành bản "đỉnh" và "thân" (Docs/_specs/art-style.md: lặp không lộ lưới).

Tile gốc có dải mặt trên sáng ở 8 hàng đầu, nên tường dày nhiều ô thành sọc. Ở đây:
- thân = hai hàng gạch (mỗi hàng 7 px nội dung + 1 px ron) lấy từ chính tile gốc, lặp dọc chu kỳ 16 px;
- đỉnh = 8 hàng mặt trên gốc + thân, ghép sao cho thân của ô dưới nối tiếp liền.
Builder đặt đỉnh ở ô tường không có tường phía trên, còn lại là thân.

python3 Tools/generate_wall_course_tiles.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

TILES = Path("Assets/BreakoutIsle/Art/Environment/City/Tiles")
OUT = TILES / "Blend"
WALLS = ("sewer_wall", "brick_wall")
CAP, COURSE = 8, 7  # hàng 0..7 là mặt trên + bóng; nội dung mỗi hàng gạch 7 px


def fit(rows, n):
    """Co/giãn một hàng gạch về n hàng pixel: giữ hàng đầu/cuối (sáng mép trên, tối mép dưới), bỏ/lặp hàng giữa."""
    idx = np.round(np.linspace(0, len(rows) - 1, n)).astype(int)
    return rows[idx]


def split(name):
    a = np.asarray(Image.open(TILES / f"{name}.png").convert("RGBA"))
    lum = a[..., :3].mean(axis=2)
    mortar = [y for y in range(CAP, 32) if (lum[y] < 45).mean() > 0.7]  # hàng ron ngang chạy gần hết bề rộng
    courses = [a[s + 1:e] for s, e in zip(mortar, mortar[1:] + [32]) if e - s > 3]
    c1, c2 = courses[0], courses[1]
    m1, m2 = a[mortar[1]:mortar[1] + 1], a[mortar[2] if len(mortar) > 2 else mortar[0]:][:1]
    period = np.concatenate([fit(c1, COURSE), m1, fit(c2, COURSE), m2])  # 16 hàng, bắt đầu bằng nội dung
    strip = np.concatenate([a[:CAP]] + [period] * 4)
    cap, body = strip[:32], strip[32:64]  # body = phần nối tiếp ngay dưới cap, tự lặp vì 32 chia hết cho 16
    assert (body[:16] == body[16:]).all()
    return cap, body


def main():
    for name in WALLS:
        cap, body = split(name)
        Image.fromarray(cap).save(OUT / f"wall_{name}_cap.png")
        Image.fromarray(body).save(OUT / f"wall_{name}_body.png")
    print(f"{2 * len(WALLS)} tile -> {OUT}")


if __name__ == "__main__":
    main()
