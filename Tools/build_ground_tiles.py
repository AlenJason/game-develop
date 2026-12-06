"""Prepare reusable 32px ground sprites from the authored material sheet."""

import argparse
import math
from pathlib import Path

from PIL import Image, ImageStat

SIZE = 32
COLUMNS = 8
ART = Path("Assets/BreakoutIsle/Art/Environment")
OUTDOOR_SHEET = Path("ArtSource/Environment/Yard/ground-materials.png")
PAVER_SHEET = Path("ArtSource/Environment/Prison/ground-pavers.png")
SOURCES = {
    "dirt": "Forest/Tiles/earth_path.png",
    "grass": "Forest/Tiles/grass_worn.png",
    "concrete": "City/Tiles/concrete.png",
    "utility": "Prison/Tiles/floor_utility.png",
    "stone": "Prison/Tiles/floor_clean.png",
}
# The first material occupies every corner whose bit is zero.
SHADED_STONE = {"dark": (.66, .73, .81), "damp": (.79, .88, .94)}
PAIRS = (("dirt", "grass"), ("dirt", "concrete"), ("dirt", "utility"), ("dirt", "stone"),
         ("concrete", "stone"), ("stone", "dark"), ("stone", "damp"))


def mix(a, b, amount):
    return tuple(round(x + (y - x) * amount) for x, y in zip(a, b))


def smooth(low, high, value):
    t = min(1, max(0, (value - low) / (high - low)))
    return t * t * (3 - 2 * t)


def source_texture(path):
    source = Image.open(ART / path).convert("RGB")
    if source.size != (SIZE, SIZE):
        raise ValueError(f"{path} must be {SIZE}x{SIZE}")
    return repeatable(source)


def repeatable(source, edge_width=4):
    # Share a thin strip at repeated edges while preserving the original centers.
    for horizontal in (True, False):
        result = source.copy()
        for y in range(SIZE):
            for x in range(SIZE):
                axis = x if horizontal else y
                weight = 0.5 * (1 - smooth(0, edge_width, min(axis, SIZE - 1 - axis)))
                opposite = (SIZE - 1 - x, y) if horizontal else (x, SIZE - 1 - y)
                result.putpixel((x, y), mix(source.getpixel((x, y)), source.getpixel(opposite), weight))
        source = result
    return source


def terrain_tile(a, b, mask):
    tile = Image.new("RGB", (SIZE, SIZE))
    tl, tr, bl, br = ((mask >> i) & 1 for i in range(4))
    for y in range(SIZE):
        for x in range(SIZE):
            u, v = x / (SIZE - 1), y / (SIZE - 1)
            top = tl + (tr - tl) * u
            bottom = bl + (br - bl) * u
            cover = top + (bottom - top) * v
            # Dither against the existing grain. The perturbation fades to zero on shared edges.
            inset = math.sin(math.pi * u) * math.sin(math.pi * v)
            grain = (sum(a.getpixel((x, y))) - 168) / 345
            amount = smooth(0.16, 0.84, cover + inset * (grain + .09 * math.sin(x * 1.37 + y * 1.13)))
            tile.putpixel((x, y), mix(a.getpixel((x, y)), b.getpixel((x, y)), amount))
    return tile


def make_tiles():
    bases = {name: source_texture(path) for name, path in SOURCES.items()}
    examples = {}
    sheet = Image.open(OUTDOOR_SHEET).convert("RGB")
    for name, column, strength, shift_y in (("dirt", 0, 4.2, 0), ("grass", 1, 4.2, 0), ("concrete", 0, 2.7, .06)):
        palette = ImageStat.Stat(bases[name]).mean
        examples[name] = list(material_samples(sheet, column, palette, strength, shift_y))
        bases[name] = repeatable(examples[name][0])

    pavers = Image.open(PAVER_SHEET).convert("RGB")
    for name, column in (("stone", 0), ("utility", 1)):
        reference = Image.open(ART / SOURCES[name]).convert("RGB")
        examples[name] = paver_samples(pavers, column, reference)
        bases[name] = repeatable(examples[name][0], edge_width=2)
    for name, factors in SHADED_STONE.items():
        bases[name] = shade(bases["stone"], factors)
        examples[name] = [shade(sprite, factors) for sprite in examples["stone"]]
    tiles = dict(bases)
    for name, sprites in examples.items():
        base = bases[name]
        for suffix, source in zip(("variant", "variant_2", "variant_3"), sprites[1:]):
            sprite = base.copy()
            for y in range(SIZE):
                for x in range(SIZE):
                    inset = min(x, y, SIZE - 1 - x, SIZE - 1 - y)
                    weight = smooth(1, 6, inset)
                    sprite.putpixel((x, y), mix(base.getpixel((x, y)), source.getpixel((x, y)), weight))
            tiles[f"{name}_{suffix}"] = sprite
    for a, b in PAIRS:
        for mask in range(1, 15):
            tiles[f"{a}_{b}_{mask:02}"] = terrain_tile(bases[a], bases[b], mask)
    return tiles


def shade(sprite, factors):
    result = sprite.copy()
    result.putdata([tuple(round(value * factor) for value, factor in zip(pixel, factors))
                    for pixel in sprite.get_flattened_data()])
    return result


def paver_samples(sheet, column, reference):
    # Keep the whole authored pattern so courses and partial pavers line up at the sprite edges.
    half = sheet.width // 2
    panel = sheet.crop((column * half, 0, (column + 1) * half, sheet.height))
    surface = panel.resize((SIZE, SIZE), Image.Resampling.NEAREST)
    gray = surface.convert("L")
    stats = ImageStat.Stat(gray)
    target = ImageStat.Stat(reference.convert("L"))
    strength = min(1.8, target.stddev[0] / max(stats.stddev[0], 1))
    palette = reference.quantize(colors=18).convert("RGB").getcolors()

    def luminance(rgb):
        r, g, b = rgb
        return .299 * r + .587 * g + .114 * b

    tones = [(luminance(rgb), rgb) for _, rgb in palette]
    lookup = []
    for value in range(256):
        wanted = target.mean[0] + (value - stats.mean[0]) * strength
        lookup.append(min(tones, key=lambda tone: abs(tone[0] - wanted))[1])
    surface.putdata([lookup[value] for value in gray.get_flattened_data()])
    samples = [surface]
    for phase in (1, 3, 5):
        variant = surface.copy()
        for y in range(SIZE):
            for x in range(SIZE):
                # Vary the tone of the stone while preserving its authored joints.
                bias = round(2 * math.sin((x + 5 * phase) * .27) * math.cos((y - 7 * phase) * .31))
                variant.putpixel((x, y), tuple(max(0, min(255, channel + bias))
                                                for channel in surface.getpixel((x, y))))
        samples.append(variant)
    return samples


def material_samples(sheet, column, palette, contrast, shift_y):
    half = sheet.width // 2
    radius = round(min(half, sheet.height) * .12)
    for index, height in enumerate((.20, .40, .60, .80)):
        cx = round(half * (column + (.34 if index % 2 == 0 else .64)))
        cy = round(sheet.height * (height + shift_y))
        crop = sheet.crop((cx - radius, cy - radius, cx + radius, cy + radius))
        sprite = crop.resize((SIZE, SIZE), Image.Resampling.BOX)
        stats = ImageStat.Stat(sprite)
        strength = min(1, contrast / max(max(stats.stddev), 1))
        for y in range(SIZE):
            for x in range(SIZE):
                source = sprite.getpixel((x, y))
                sprite.putpixel((x, y), tuple(round(max(0, min(255, target + (value - mean) * strength)))
                                               for target, value, mean in zip(palette, source, stats.mean)))
        yield sprite


def verify_edges(tiles):
    edges = {}

    def check(name, corners):
        tl, tr, bl, br = corners
        sprite = tiles[name]
        samples = (
            (("row", tl, tr), tuple(sprite.getpixel((i, 0)) for i in range(SIZE))),
            (("row", bl, br), tuple(sprite.getpixel((i, SIZE - 1)) for i in range(SIZE))),
            (("col", tl, bl), tuple(sprite.getpixel((0, i)) for i in range(SIZE))),
            (("col", tr, br), tuple(sprite.getpixel((SIZE - 1, i)) for i in range(SIZE))),
        )
        for signature, pixels in samples:
            if edges.setdefault(signature, pixels) != pixels:
                raise ValueError(f"{name} does not match edge {signature}")

    for name in (*SOURCES, *SHADED_STONE):
        check(name, [name] * 4)
        for variant in tiles:
            if variant.startswith(f"{name}_variant"):
                check(variant, [name] * 4)
    for a, b in PAIRS:
        for mask in range(1, 15):
            check(f"{a}_{b}_{mask:02}", [b if mask & (1 << i) else a for i in range(4)])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sheet", type=Path, required=True, help="Destination PNG")
    parser.add_argument("--names", type=Path, required=True, help="Sprite names in row-major order")
    args = parser.parse_args()
    tiles = make_tiles()
    verify_edges(tiles)
    rows = math.ceil(len(tiles) / COLUMNS)
    sheet = Image.new("RGBA", (SIZE * COLUMNS, SIZE * rows))
    for index, sprite in enumerate(tiles.values()):
        sheet.paste(sprite, (index % COLUMNS * SIZE, index // COLUMNS * SIZE))
    args.sheet.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(args.sheet, optimize=True)
    args.names.write_text("\n".join(tiles) + "\n", encoding="utf-8")
    print(f"{len(tiles)} sprites. All matching edges are pixel-identical.")


if __name__ == "__main__":
    main()
