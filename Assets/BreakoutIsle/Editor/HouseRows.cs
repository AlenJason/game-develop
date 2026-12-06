using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Eastward-style houses standing in rows as the walls of outdoor rooms (Docs/_specs/level09-houses.md). A front row
    /// stands on its foot line facing south into a room; a back row is seen from behind, its roofs reaching
    /// <c>overlap</c> tiles over the street edge. Sprites: Tools/draw_eastward_houses.py, pivot = the front foot.
    /// ponytail: Level07SceneBuilder.RowCore is the slum copy of this; fold it in the next time level 7 changes.
    /// </summary>
    internal sealed class HouseRows
    {
        /// <summary>Roof extent left / right of the pivot and height above it, in tiles (printed by the sprite script).</summary>
        private static readonly Dictionary<string, (float Left, float Right, float Height)> Extent = new Dictionary<string, (float, float, float)>
        {
            ["ew_ramen_machiya"] = (3.000f, 2.938f, 6.000f), ["ew_narrow_tenement"] = (2.000f, 2.000f, 6.781f),
            ["ew_corner_grocery"] = (2.969f, 3.000f, 3.719f), ["ew_cinema"] = (4.000f, 3.969f, 6.906f),
            ["ew_garage"] = (3.125f, 3.250f, 3.969f), ["ew_bathhouse"] = (3.469f, 3.500f, 6.688f),
            ["ew_family_house"] = (2.750f, 2.406f, 5.656f), ["ew_izakaya_bar"] = (2.500f, 2.344f, 4.844f),
            ["ew_stacked_patchwork"] = (2.469f, 2.750f, 6.469f), ["ew_clock_shop"] = (2.250f, 2.031f, 5.656f),
            ["ew_back_tile"] = (2.438f, 2.438f, 4.812f), ["ew_back_flat"] = (2.219f, 2.219f, 4.062f),
            ["ew_back_tin"] = (2.812f, 2.812f, 4.562f),
            ["ew_side_plaster_r"] = (1.375f, 1.500f, 5.625f), ["ew_side_plaster_l"] = (1.500f, 1.375f, 5.625f),
            ["ew_side_wood_r"] = (1.375f, 1.500f, 5.625f), ["ew_side_wood_l"] = (1.500f, 1.375f, 5.625f),
            ["ew_police_station"] = (4.094f, 4.500f, 6.219f), ["ew_butcher_shop"] = (2.375f, 2.750f, 6.250f),
            ["ew_power_plant"] = (2.250f, 2.250f, 5.656f),
            // Level 10 container stacks (Tools/draw_container_stacks.py)
            ["cstack_f20_1a"] = (1.438f, 1.438f, 1.906f), ["cstack_f20_2a"] = (1.453f, 1.453f, 3.156f),
            ["cstack_f20_2b"] = (1.484f, 1.422f, 3.156f), ["cstack_f20_3a"] = (1.484f, 1.453f, 4.406f),
            ["cstack_f20_3b"] = (1.453f, 1.453f, 4.406f), ["cstack_f40_1a"] = (2.438f, 2.438f, 1.906f),
            ["cstack_f40_2a"] = (2.453f, 2.453f, 3.156f), ["cstack_f40_2b"] = (2.484f, 2.422f, 3.156f),
            ["cstack_f40_3a"] = (2.484f, 2.453f, 4.406f), ["cstack_f40_3b"] = (2.484f, 2.453f, 4.406f),
            ["cstack_f40_step"] = (2.453f, 2.453f, 4.406f), ["cstack_e_1a"] = (0.781f, 0.781f, 3.281f),
            ["cstack_e_2a"] = (0.781f, 0.812f, 4.531f), ["cstack_e_2b"] = (0.781f, 0.812f, 4.531f),
            ["cstack_e_3a"] = (0.812f, 0.812f, 5.781f), ["cstack_e_3b"] = (0.812f, 0.812f, 5.781f),
        };

        /// <summary>Width a sprite takes in a row, in tiles.</summary>
        public static float Width(string sprite) => Extent[sprite].Left + Extent[sprite].Right - 0.03f;

        public static float Height(string sprite) => Extent[sprite].Height;

        /// <summary>Subtle warm / cool / neutral tints so a repeated model never matches its twin exactly.</summary>
        private static readonly Color[] Tints =
        {
            Color.white, new Color(0.9f, 0.94f, 1f), new Color(1f, 0.93f, 0.86f), new Color(0.94f, 0.94f, 0.9f),
        };

        private readonly LevelKit _kit;
        private readonly string _theme;
        private readonly Transform _root;
        /// <summary>Solid footprint of each house (a back row clipped at its street edge): blocks, and must cover no path.</summary>
        public readonly List<Rect> Rects = new List<Rect>();
        /// <summary>Whole drawn sprite of each house, for the lots under them and the fence check.</summary>
        public readonly List<(string Name, Rect Rect)> Sprites = new List<(string, Rect)>();

        public HouseRows(LevelKit kit, string theme)
        {
            _kit = kit;
            _theme = theme;
            _root = new GameObject("Houses").transform;
        }

        /// <summary>Front row: entries are house sprites left to right, or a number = gap in tiles.</summary>
        public void Row(float x, float foot, params string[] entries) => Core(x, h => foot, entries, float.MaxValue);

        /// <summary>Back row south of the street edge <paramref name="edge"/>: each roof reaches <paramref name="overlap"/> over it.</summary>
        public void BackRow(float x, float edge, float overlap, params string[] entries) => Core(x, h => edge + overlap - h, entries, edge);

        private void Core(float x, Func<float, float> footFor, string[] entries, float clipTop)
        {
            foreach (var entry in entries)
            {
                if (float.TryParse(entry, NumberStyles.Float, CultureInfo.InvariantCulture, out var gap))
                {
                    x += gap;
                    continue;
                }
                var (left, right, height) = Extent[entry];
                var foot = footFor(height);
                x += left;
                var house = _kit.Prop("House " + entry, _theme, entry, new Vector2(x, foot), false);
                house.GetComponent<SpriteRenderer>().color = Tints[Rects.Count % Tints.Length];
                house.transform.SetParent(_root, true);
                var shadow = _kit.Dressing("Shadow", _theme, "shadow_blob", new Vector2(x + 0.3f, foot + 0.05f), -5);
                shadow.transform.localScale = new Vector3((left + right) / 2f, 1.3f, 1f);
                shadow.transform.SetParent(_root, true);
                Rects.Add(Rect.MinMaxRect(x - left, foot, x + right, Mathf.Min(foot + height, clipTop)));
                Sprites.Add((entry, Rect.MinMaxRect(x - left, foot, x + right, foot + height)));
                x += right - 0.03f;
            }
        }

        /// <summary>
        /// Wall cells under a house turn invisible (still solid), then the build fails if a house covers a walkable cell
        /// or (unless <paramref name="requireTouch"/> is off, for filler behind a row) stands alone with no path beside it.
        /// </summary>
        public void Finish(ICollection<Vector2Int> walkable, bool requireTouch = true)
        {
            var invisible = LevelKit.InvisibleSolidTile();
            foreach (var pos in _kit.Walls.cellBounds.allPositionsWithin)
                if (_kit.Walls.HasTile(pos) && Rects.Any(r => r.Overlaps(new Rect(pos.x + 0.05f, pos.y + 0.05f, 0.9f, 0.9f))))
                    _kit.Walls.SetTile(pos, invisible);
            _kit.Walls.RefreshAllTiles();

            foreach (var r in Rects)
            {
                foreach (var cell in walkable)
                    if (r.Overlaps(new Rect(cell.x + 0.1f, cell.y + 0.1f, 0.8f, 0.8f)))
                        throw new InvalidOperationException("House " + r + " covers walkable cell " + cell);
                var near = new Rect(r.xMin - 0.6f, r.yMin - 0.6f, r.width + 1.2f, r.height + 1.2f);
                if (requireTouch && !walkable.Any(c => near.Overlaps(new Rect(c.x, c.y, 1f, 1f))))
                    throw new InvalidOperationException("House " + r + " touches no path");
            }
        }
    }
}
