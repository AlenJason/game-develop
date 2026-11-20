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


# ------------------------------------------------------------------ P1/P2 đường ống, V1 van trên ống dọc
# Mặt cắt ống = mặt cắt cuống ống trên thân van gốc (valve_00, cột 27..36, hàng 16..18): ống và van cùng chất kim loại.
VALVE = load(PROPS / "valve_00.png")
PROFILE = VALVE[16:19, 27:37].mean(axis=0)  # 10 px, trái → phải (sáng ở giữa-trái)
C0 = 11  # ống chiếm px 11..20 của ô (giữa ô)
OUTLINE = np.array([18.0, 24.0, 30.0, 255.0])


def pipe_tile(mask, flange=False, base=False):
    """mask bit: 1 = nối lên, 2 = phải, 4 = xuống, 8 = trái. Một hướng duy nhất = miệng ống xả (lòng tối)."""
    t = np.zeros((32, 32, 4))
    span = lambda lo_side, hi_side: (0 if lo_side else C0, 32 if hi_side else C0 + 10)
    if mask & 1 or mask & 4:
        y0, y1 = span(mask & 1, mask & 4)
        t[y0:y1, C0:C0 + 10] = PROFILE[None, :, :]
    if mask & 2 or mask & 8:
        x0, x1 = span(mask & 8, mask & 2)
        t[C0:C0 + 10, x0:x1] = PROFILE[:, None, :]  # nằm ngang: phía trên sáng
    single = mask in (1, 2, 4, 8)
    if bin(mask).count("1") >= 2 and mask not in (5, 10) or flange or single:
        # khớp nối / mặt bích: vòng dày 3 px rộng hơn ống 1 px mỗi bên, che đường nối ở góc
        vertical = mask in (1, 4, 5)
        ring = np.clip(PROFILE * np.array([1.12, 1.12, 1.12, 1.0]), 0, 255)
        lo, hi = (C0 + 3, C0 + 6) if not single else ((C0 + 7, C0 + 10) if mask in (1, 8) else (C0, C0 + 3))
        if vertical or (single and mask in (1, 4)):
            t[lo:hi, C0 - 1:C0 + 11] = np.vstack([ring[:1], ring, ring[-1:]])[None, :, :]
            t[lo:hi, C0 - 1] = t[lo:hi, C0 + 10] = OUTLINE
        else:
            t[C0 - 1:C0 + 11, lo:hi] = np.vstack([ring[:1], ring, ring[-1:]])[:, None, :]
            t[C0 - 1, lo:hi] = t[C0 + 10, lo:hi] = OUTLINE
        if single:  # lòng ống tối ở đầu hở
            if mask in (1, 4):
                t[hi - 1:hi, C0 + 1:C0 + 9, :3] = (10, 12, 14)
            else:
                t[C0 + 1:C0 + 9, hi - 1:hi, :3] = (10, 12, 14)
    if base:  # chân ống bắt xuống sàn: đế rộng 16 px ở đáy ô
        foot = np.concatenate([PROFILE[:1], PROFILE[:1], PROFILE[:1], PROFILE, PROFILE[-1:], PROFILE[-1:], PROFILE[-1:]])
        t[27:31, C0 - 3:C0 + 13] = foot[None, :, :]
        t[31, C0 - 3:C0 + 13] = OUTLINE
        t[27, C0 - 3:C0 + 13] = np.clip(foot * 1.15, 0, 255)
        t[27:32, C0 - 3] = t[27:32, C0 + 12] = OUTLINE
    t[..., 3] = np.where(t[..., 3] > 0, 255, 0)
    return t


PIPES = {  # tên → (mask, flange, base)
    "h": (10, False, False), "h_flange": (10, True, False), "v": (5, False, False), "v_flange": (5, True, False),
    "v_base": (5, False, True), "corner_rd": (6, False, False), "corner_ld": (12, False, False),
    "corner_ur": (3, False, False), "corner_ul": (9, False, False), "tee_down": (14, False, False),
    "end_up": (1, False, False), "end_down": (4, False, False), "end_left": (8, False, False), "end_right": (2, False, False),
}


def pipes():
    for name, (mask, flange, base) in PIPES.items():
        save(pipe_tile(mask, flange, base), OUT_TILES / f"pipe_{name}.png")


def valve_on_pipe():
    """valve_00..03 + cuống ống phía dưới (lật từ cuống trên) để ống dọc xuyên qua thân van."""
    for i in range(4):
        a = load(PROPS / f"valve_{i:02d}.png")
        stub = a[12:20, 27:37][::-1].copy()  # hàng 12..19, lật dọc: miệng ống xuống dưới
        stub[:, :, :3] *= 0.85  # phía dưới thân van khuất sáng
        a[50:58, 27:37] = stub
        a[50:58][a[50:58, :, 3] == 0] = 0
        save(a, PROPS / f"valve_pipe_{i:02d}.png")


# ------------------------------------------------------------------ E1 ống xả lồi ra khỏi tường (96×96 = 3×3 ô)
def outfall():
    conc = load(TILES / "Blend" / "ground_concrete.png")[..., :3]
    water = load(TILES / "sewer_water.png")[..., :3]
    px = VALVE[VALVE[..., 3] > 0][:, :3]
    rust = px[np.argmax(px[:, 0] - px[:, 2])]  # cam gỉ đậm nhất của bánh xe van
    W, R, FX, FY, BACK = 96, 39, 48, 56, 17  # mặt trước tâm (48,56); vỏ ống lùi vào tường 17 px
    yy, xx = np.mgrid[0:W, 0:W]
    tex = lambda: conc[yy % 32, xx % 32]

    def disk(cy, r):
        return (xx - FX) ** 2 + (yy - cy) ** 2 <= r * r

    img = np.zeros((W, W, 4))
    shell = np.zeros((W, W), bool)
    for cy in range(FY - BACK, FY):  # thân trụ: chồng đĩa từ sau ra trước
        shell |= disk(cy, R)
    side = np.abs(xx - FX) / R  # hai bên hông tối dần, đỉnh sáng (ánh sáng trên-trái)
    k_shell = 0.95 - 0.45 * side ** 2 - 0.12 * (xx > FX)
    img[shell, :3] = (tex() * k_shell[..., None])[shell]
    img[shell, 3] = 255
    front, hole = disk(FY, R), disk(FY, R - 8)
    ring = front & ~hole
    k_ring = 1.1 - 0.25 * ((xx - FX) + (yy - FY)) / (2 * R)  # vành trước: sáng trên-trái
    img[ring, :3] = (tex() * k_ring[..., None])[ring]
    img[ring, 3] = 255
    inner = disk(FY, R - 9)
    rim = hole & ~inner  # bóng mép trong
    img[rim, :3] = (34, 40, 44)
    img[rim, 3] = 255
    depth = np.clip((FY - yy + R) / (2 * R), 0, 1)  # lòng ống: tối dần vào sâu
    img[inner, :3] = (np.array([12.0, 15.0, 18.0]) + 26 * (1 - depth[..., None]))[inner]
    img[inner, 3] = 255
    puddle = inner & (yy > FY + 18)  # nước đọng đáy ống
    img[puddle, :3] = water[yy % 32, xx % 32][puddle] * 0.8
    for cx, cy, r in ((30, 30, 3), (64, 24, 2), (70, 70, 2)):  # vết nứt nhỏ trên vỏ/vành
        m = ((xx - cx) ** 2 + (yy - cy) ** 2 <= r * r) & (shell | ring)
        img[m, :3] *= 0.6
    # viền tối 1 px quanh hình
    solid = img[..., 3] > 0
    edge = solid & ~(np.roll(solid, 1, 0) & np.roll(solid, -1, 0) & np.roll(solid, 1, 1) & np.roll(solid, -1, 1))
    img[edge, :3] = OUTLINE[:3]
    base = img.copy()

    def bars(a, x0, x1, step):
        for x in range(x0, x1, step):  # song dọc bằng kim loại ống
            col = inner[:, x] | (hole[:, x] & False)
            a[col, x - 1:x + 2] = PROFILE[3:6]
            a[col, x - 2] = a[col, x + 2] = OUTLINE
        for y in (FY - 12, FY + 12):  # 2 thanh ngang
            row = inner[y]
            a[y - 1:y + 2, row] = PROFILE[3:6][:, None, :]
        return a

    closed = bars(base.copy(), FX - 25, FX + 26, 10)
    lock = np.s_[FY - 2:FY + 7, FX - 5:FX + 6]  # ổ khoá gỉ giữa cửa song, quai phía trên
    closed[lock][..., :3] = rust
    closed[FY - 2:FY + 1, FX - 5:FX + 6, :3] = np.minimum(rust * 1.3 + 20, 255)  # mặt trên đón sáng
    closed[FY - 6:FY - 2, FX - 3:FX + 4, :3] = PROFILE[6, :3]
    closed[FY - 5:FY - 2, FX - 1:FX + 2, :3] = (12, 15, 18)
    closed[lock][..., 3] = 255
    closed[FY - 2, FX - 5:FX + 6] = closed[FY + 6, FX - 5:FX + 6] = OUTLINE
    closed[FY - 2:FY + 7, FX - 5] = closed[FY - 2:FY + 7, FX + 5] = OUTLINE
    closed[FY + 2:FY + 4, FX, :3] = (20, 14, 12)
    save(closed, PROPS / "outfall_closed.png")

    opened = base.copy()  # cửa song mở bật ra ngoài, nằm nghiêng sát mép phải (nhìn thấy hẹp)
    for i, x in enumerate(range(FX + R - 10, FX + R - 2, 3)):
        top, bot = FY - 26 + i * 2, FY + 30 - i
        opened[top:bot, x:x + 2] = PROFILE[4:6][None, :, :]
        opened[top:bot, x + 2] = OUTLINE
    for y in (FY - 12, FY + 12):
        opened[y:y + 2, FX + R - 10:FX + R - 1] = PROFILE[4:6][:, None, :]
    save(opened, PROPS / "outfall_open.png")


def register_props():
    """Ghi các props mới vào props.json (GeneratedSpritePostprocessor đọc kích thước/pivot từ đây)."""
    import json
    path = PROPS / "props.json"
    data = json.loads(path.read_text())
    # Pivot 0.25: the valve object stands on the floor edge (so walls never hide it from the interactor) and the
    # sprite draws half a tile higher, on the wall pipe.
    entries = [(f"valve_pipe_{i:02d}", [64, 64], [0.5, 0.25], "feet", "interactable") for i in range(4)]
    entries += [(n, [96, 96], [0.5, 0.0], "feet", "interactable") for n in ("outfall_closed", "outfall_open")]
    data["props"] = [p for p in data["props"] if p["id"] not in {e[0] for e in entries}]
    known = set()
    for pid, size, pivot, anchor, role in entries:
        if pid not in known:
            data["props"].append({"id": pid, "file": pid + ".png", "size": size, "pixelsPerUnit": 32, "pivot": pivot,
                                  "anchor": anchor, "role": role, "source": "Tools/draw_sewer_walls.py"})
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n")


def check():
    """Tile 32×32, props bội số 32, alpha 0/255; mặt tường nối ngang khít (cạnh trái-phải lệch không hơn trong lòng tile)."""
    files = sorted(OUT_TILES.glob("*.png")) + sorted(PROPS.glob("valve_pipe_*.png")) + sorted(PROPS.glob("outfall_*.png"))
    for f in files:
        a = np.asarray(Image.open(f).convert("RGBA"))
        assert a.shape[0] % 32 == 0 and a.shape[1] % 32 == 0, f
        assert f.parent != OUT_TILES or a.shape[:2] == (32, 32), f
        assert set(np.unique(a[..., 3])) <= {0, 255}, f
    for f in OUT_TILES.glob("face_*_0.png"):
        a = np.asarray(Image.open(f).convert("RGB")).astype(float)
        seam = np.abs(a[:, 0] - a[:, 31]).mean()
        inner = np.abs(np.diff(a, axis=1)).mean()
        assert seam <= inner * 1.5, (f, seam, inner)
    print(f"check ok: {len(files)} files")


def main():
    OUT_TILES.mkdir(exist_ok=True)
    faces()
    walltops()
    pipes()
    valve_on_pipe()
    outfall()
    register_props()
    check()


if __name__ == "__main__":
    main()
