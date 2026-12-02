"""Bake prison wall tops, south-facing brickwork, fence mounts, and floor edges."""

import argparse
from pathlib import Path

from PIL import Image, ImageStat

from build_ground_tiles import COLUMNS as FLOOR_COLUMNS, SHADED_STONE, SOURCES

SIZE = 32
COLUMNS = 8
SOURCE = Path("ArtSource/Environment/Prison/wall-coping.png")
FRONT = Path("ArtSource/Environment/Prison/wall-front.png")
FLOOR = Path("Assets/BreakoutIsle/Art/Environment/Yard/GroundTerrain/ground_terrain.png")
FENCE = Path("Assets/BreakoutIsle/Art/Environment/Yard/Props/fence_tile.png")
NORTH, EAST, SOUTH, WEST = 1, 2, 4, 8
LEFT, RIGHT, NEAR, FAR = 9, 23, 11, 21
FACE_HEIGHT = 20


def tint(rgb, strength):
    return tuple(max(0, min(255, round(value * strength))) for value in rgb)


def materials():
    sheet = Image.open(SOURCE).convert("RGB")
    split = sheet.width // 2
    panels = [(0, 0, split, sheet.height), (split, 0, sheet.width, sheet.height)]
    values = []
    for panel in panels:
        tile = sheet.crop(panel).resize((SIZE, SIZE), Image.Resampling.NEAREST)
        mean = ImageStat.Stat(tile).mean
        tile.putdata([
            tuple(round(max(0, min(255, center + (value - average) * .88)))
                  for center, value, average in zip((70, 82, 95), pixel, mean))
            for pixel in tile.get_flattened_data()
        ])
        for y in range(SIZE):
            a, b = tile.getpixel((0, y)), tile.getpixel((SIZE - 1, y))
            edge = tuple((x + z) // 2 for x, z in zip(a, b))
            tile.putpixel((0, y), edge)
            tile.putpixel((SIZE - 1, y), edge)
        for x in range(SIZE):
            a, b = tile.getpixel((x, 0)), tile.getpixel((x, SIZE - 1))
            edge = tuple((y + z) // 2 for y, z in zip(a, b))
            tile.putpixel((x, 0), edge)
            tile.putpixel((x, SIZE - 1), edge)
        values.append(tile)
    return values


def in_wall(mask, x, y):
    if LEFT <= x < RIGHT:
        if NEAR <= y < FAR:
            return True
        return bool(mask & (SOUTH if y < NEAR else NORTH))
    if NEAR <= y < FAR:
        return bool(mask & (WEST if x < LEFT else EAST))
    return False


def cap_tile(across, along, mask):
    sprite = Image.new("RGBA", (SIZE, SIZE))
    for y in range(SIZE):
        for x in range(SIZE):
            if not in_wall(mask, x, y):
                continue
            vertical = y < NEAR or y >= FAR or not mask & (EAST | WEST)
            source = along if vertical else across
            strength = 1
            if not in_wall(mask, x, y + 1) or not in_wall(mask, x - 1, y):
                strength = 1.28
            if not in_wall(mask, x, y - 1) or not in_wall(mask, x + 1, y):
                strength = .72
            sprite.putpixel((x, SIZE - 1 - y), (*tint(source.getpixel((x, SIZE - 1 - y)), strength), 255))
    return sprite


def wall_faces():
    brickwork = Image.open(FRONT).convert("RGB").resize((SIZE, FACE_HEIGHT), Image.Resampling.NEAREST)
    for y in range(FACE_HEIGHT):
        left, right = brickwork.getpixel((0, y)), brickwork.getpixel((SIZE - 1, y))
        seam = tuple((a + b) // 2 for a, b in zip(left, right))
        brickwork.putpixel((0, y), seam)
        brickwork.putpixel((SIZE - 1, y), seam)

    for mask in range(16):
        if not mask & (EAST | WEST):
            continue
        sprite = Image.new("RGBA", (SIZE, SIZE))
        for x in range(SIZE):
            if not in_wall(mask, x, NEAR) or in_wall(mask, x, NEAR - 1):
                continue
            # Shade the last course and the ends where the face meets a side wall.
            end = not in_wall(mask, x - 1, NEAR) or not in_wall(mask, x + 1, NEAR)
            for y in range(FACE_HEIGHT):
                strength = .57 if y == FACE_HEIGHT - 1 else .75 if end or y == 0 else .94
                sprite.putpixel((x, y), (*tint(brickwork.getpixel((x, y)), strength), 255))
        yield f"front_{mask:x}", sprite


def fence_mounts():
    fence = Image.open(FENCE).convert("RGBA")
    post = fence.crop((14, 1, 18, SIZE))
    bracket = fence.crop((13, 14, 19, 18))
    for mask in range(1, 16):
        sprite = Image.new("RGBA", (SIZE, SIZE))
        if mask & WEST:
            sprite.alpha_composite(post, (0, 1))
        if mask & EAST:
            sprite.alpha_composite(post, (SIZE - post.width, 1))
        if mask & NORTH:
            sprite.alpha_composite(bracket, (13, 0))
        if mask & SOUTH:
            sprite.alpha_composite(bracket, (13, SIZE - bracket.height))
        yield f"tie_{mask:x}", sprite


def ground_edges():
    floor = Image.open(FLOOR).convert("RGBA")
    for idx, material in enumerate((*SOURCES, *SHADED_STONE)):
        for q in range(4):
            x = (idx % FLOOR_COLUMNS) * SIZE + (q % 2) * 16
            y = (idx // FLOOR_COLUMNS) * SIZE + (1 - q // 2) * 16
            yield f"skirt_{material}_{q}", floor.crop((x, y, x + 16, y + 16))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sheet", type=Path, required=True)
    parser.add_argument("--names", type=Path, required=True)
    args = parser.parse_args()
    across, along = materials()
    caps = {f"cap_{mask:x}": cap_tile(across, along, mask) for mask in range(16)}
    fronts = dict(wall_faces())
    tiles = {**caps, **dict(fence_mounts()), **dict(ground_edges()), **fronts}

    # Compatible arms must meet at exactly the same pixels in both directions.
    assert sum(caps["cap_5"].getpixel((x, 0))[3] > 0 for x in range(SIZE)) == 14
    assert sum(caps["cap_a"].getpixel((0, y))[3] > 0 for y in range(SIZE)) == 10
    for mask in range(16):
        a = caps[f"cap_{mask:x}"]
        for neighbour in range(16):
            b = caps[f"cap_{neighbour:x}"]
            if mask & NORTH and neighbour & SOUTH:
                assert all(a.getpixel((x, 0)) == b.getpixel((x, SIZE - 1)) for x in range(SIZE))
            if mask & EAST and neighbour & WEST:
                assert all(a.getpixel((SIZE - 1, y)) == b.getpixel((0, y)) for y in range(SIZE))
                front_a, front_b = fronts[f"front_{mask:x}"], fronts[f"front_{neighbour:x}"]
                assert all(front_a.getpixel((SIZE - 1, y)) == front_b.getpixel((0, y)) for y in range(SIZE))

    sheet = Image.new("RGBA", (SIZE * COLUMNS, ((len(tiles) + COLUMNS - 1) // COLUMNS) * SIZE))
    for index, sprite in enumerate(tiles.values()):
        sheet.paste(sprite, (index % COLUMNS * SIZE, index // COLUMNS * SIZE))
    args.sheet.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(args.sheet, optimize=True)
    args.names.write_text("".join(f"{name},{sprite.width},{sprite.height}\n" for name, sprite in tiles.items()), encoding="utf-8")
    print("16 wall tops, 12 south faces, 15 fence attachments, and 28 ground edges")


if __name__ == "__main__":
    main()
