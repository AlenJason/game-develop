"""Map 2 – tile chuyển tiếp dual-grid cho nền rừng (cùng kỹ thuật với Map 3, Docs/_specs/level07-ground-blend.md).

Dùng lại hàm `make` của Tools/generate_ground_blend_tiles.py: mỗi tile hiển thị có 4 góc = tâm 4 ô logic, trạng thái góc
với lớp T: 0 = nền thấp hơn (lộ ra), 1 = T, 2 = nền cao hơn (T vẽ kín bên dưới). Mép lượn theo nhiễu tuần hoàn chung,
khúc nối là mảnh vụn của chính chất liệu T. Nền thấp → cao: nước nông < cỏ < cỏ tối < lá mục < rêu đá < sỏi < bùn < đường mòn.

python3 Tools/generate_forest_blend_tiles.py  →  Art/Environment/Forest/Tiles/Blend/
"""
from pathlib import Path

import numpy as np
from PIL import Image

from generate_ground_blend_tiles import lattice, low_pass, make

TILES = Path("Assets/BreakoutIsle/Art/Environment/Forest/Tiles")
OUT = TILES / "Blend"

# Thứ tự = độ ưu tiên (thấp → cao). tên lớp → (tile gốc, kiểu mảnh vụn ở mép)
TERRAINS = [
    ("shallow", "water_shallow", "chips"),
    ("grass", "grass_worn", "chips"),
    ("darkgrass", "grass_dark", "chips"),
    ("leaf", "leaf_earth", "clods"),
    ("moss", "moss_paving", "chunks"),
    ("gravel", "gravel", "stones"),
    ("mud", "mud", "clods"),
    ("path", "earth_path", "chunks"),
]


def flatten(name):
    """Bỏ vệt sáng/tối tầm thấp theo ô của tile gốc để lặp liền không lộ lưới 32 px (giữ chi tiết pixel)."""
    a = np.asarray(Image.open(TILES / f"{name}.png").convert("RGB"), dtype=np.float64)
    low = low_pass(a)
    drift = low - low.mean(axis=(0, 1))
    flat = a - drift
    drift += flat.mean(axis=1, keepdims=True) - flat.mean(axis=(0, 1))
    flat = a - drift
    drift += flat.mean(axis=0, keepdims=True) - flat.mean(axis=(0, 1))
    out = Image.fromarray(np.clip(a - drift, 0, 255).astype(np.uint8))
    out.save(OUT / f"ground_{name}.png")
    return out


def main():
    OUT.mkdir(exist_ok=True)
    count = 0
    for index, (layer, tile, kind) in enumerate(TERRAINS):
        src = flatten(tile)
        has_higher = index < len(TERRAINS) - 1
        values = (0, 1, 2) if has_higher else (0, 1)
        seed_base = sum(map(ord, layer))
        spill = lattice(32, seed_base)
        for code in range(3 ** 4):
            states = [(code // 3 ** i) % 3 for i in range(4)]
            if any(s not in values for s in states) or 0 not in states or 1 not in states:
                continue
            key = "".join(map(str, states))
            for vx in (0, 1):
                for vy in (0, 1):
                    img = make(src, states, kind, seed_base * 131 + code * 4 + vx * 2 + vy, spill, 32 * vx, 32 * vy)
                    img.save(OUT / f"blend_{layer}_{key}_{vx}{vy}.png")
                    count += 1
    print(f"{count} tile -> {OUT}")


if __name__ == "__main__":
    main()
