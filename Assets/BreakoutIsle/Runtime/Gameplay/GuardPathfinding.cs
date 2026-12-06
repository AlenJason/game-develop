using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    public static class GuardPathfinding
    {
        public const float CellSize = 0.5f;
        private const int MaxVisited = 1600;
        private static readonly Vector2Int[] Neighbours =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        public static bool FindPath(Vector2 start, Vector2 destination, LayerMask obstacles, List<Vector2> result)
        {
            return FindGridPath(start, destination,
                cell => Physics2D.OverlapCircle(ToWorld(cell), CellSize * 0.52f, obstacles) == null,
                null, null, result);
        }

        internal static bool FindPath(Vector2 start, Vector2 destination, LayerMask obstacles,
            CapsuleCollider2D capsule, List<Vector2> result)
        {
            if (capsule == null)
                return FindPath(start, destination, obstacles, result);

            result.Clear();
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(obstacles);
            var overlaps = new Collider2D[1];
            var hits = new RaycastHit2D[1];
            var scale = capsule.transform.lossyScale;
            var size = Vector2.Scale(capsule.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            var offset = (Vector2)capsule.transform.TransformVector(capsule.offset);
            var angle = capsule.transform.eulerAngles.z;

            bool IsClear(Vector2 point) =>
                Physics2D.OverlapCapsule(point + offset, size, capsule.direction, angle, filter, overlaps) == 0;

            bool CanTravel(Vector2 from, Vector2 to)
            {
                var delta = to - from;
                return delta.sqrMagnitude < 0.000001f ||
                    Physics2D.CapsuleCast(from + offset, size, capsule.direction, angle,
                        delta.normalized, filter, hits, delta.magnitude) == 0;
            }

            var exactGoal = IsClear(destination);
            if (exactGoal && CanTravel(start, destination))
            {
                result.Add(destination);
                return true;
            }

            if (!FindGridPath(start, destination, cell => IsClear(ToWorld(cell)), CanTravel,
                    exactGoal ? cell => CanTravel(ToWorld(cell), destination) : null, result))
                return false;

            if (exactGoal)
                result.Add(destination);

            // Collapse the grid steps only where the body can sweep the entire shortcut.
            var origin = start;
            for (var i = 0; i < result.Count; i++)
            {
                var next = result.Count - 1;
                while (next > i && !CanTravel(origin, result[next]))
                    next--;
                result.RemoveRange(i, next - i);
                origin = result[i];
            }
            return true;
        }

        private static bool FindGridPath(Vector2 start, Vector2 destination, Func<Vector2Int, bool> isOpen,
            Func<Vector2, Vector2, bool> canTravel, Func<Vector2Int, bool> canReachExactGoal, List<Vector2> result)
        {
            if (result == null) return false;
            result.Clear();
            var startCell = ToCell(start);
            var goalCell = FindOpenCell(ToCell(destination),
                canReachExactGoal == null ? isOpen : cell => isOpen(cell) && canReachExactGoal(cell),
                canTravel == null);
            if (goalCell == null) return false;
            if (canTravel == null && !isOpen(startCell))
            {
                var openStart = FindOpenCell(startCell, isOpen, true);
                if (openStart == null) return false;
                startCell = openStart.Value;
            }

            var open = new List<Vector2Int> { startCell };
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var cost = new Dictionary<Vector2Int, float> { [startCell] = 0f };
            var goal = goalCell.Value;
            var visited = 0;
            while (open.Count > 0 && visited++ < MaxVisited)
            {
                var bestIndex = 0;
                var bestCell = open[0];
                var bestScore = cost[bestCell] + Heuristic(bestCell, goal);
                for (var i = 1; i < open.Count; i++)
                {
                    var candidate = open[i];
                    var score = cost[candidate] + Heuristic(candidate, goal);
                    if (score >= bestScore) continue;
                    bestIndex = i;
                    bestCell = candidate;
                    bestScore = score;
                }

                open.RemoveAt(bestIndex);
                var from = bestCell == startCell ? start : ToWorld(bestCell);
                if (bestCell == goal && (canTravel == null || bestCell != startCell || canTravel(start, ToWorld(goal))))
                {
                    Reconstruct(cameFrom, bestCell, startCell, result);
                    if (result.Count == 0 && canTravel != null) result.Add(ToWorld(goal));
                    return result.Count > 0 || startCell == goal;
                }

                foreach (var offset in Neighbours)
                {
                    var next = bestCell + offset;
                    if (!isOpen(next)) continue;
                    if (offset.x != 0 && offset.y != 0 &&
                        (!isOpen(bestCell + new Vector2Int(offset.x, 0)) ||
                         !isOpen(bestCell + new Vector2Int(0, offset.y)))) continue;
                    var step = offset.x != 0 && offset.y != 0 ? 1.41421356f : 1f;
                    var nextCost = cost[bestCell] + step;
                    if (cost.TryGetValue(next, out var priorCost) && nextCost >= priorCost) continue;
                    if (canTravel != null && !canTravel(from, ToWorld(next))) continue;
                    cameFrom[next] = bestCell;
                    cost[next] = nextCost;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return false;
        }

        private static Vector2Int? FindOpenCell(Vector2Int origin, Func<Vector2Int, bool> isOpen, bool firstMatch)
        {
            if (isOpen(origin)) return origin;
            Vector2Int? best = null;
            var bestDistance = int.MaxValue;
            for (var radius = 1; radius <= 4; radius++)
            for (var x = -radius; x <= radius; x++)
            for (var y = -radius; y <= radius; y++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != radius) continue;
                var candidate = origin + new Vector2Int(x, y);
                var distance = x * x + y * y;
                if (distance >= bestDistance || !isOpen(candidate)) continue;
                if (firstMatch) return candidate;
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }

        private static Vector2Int ToCell(Vector2 position) => new Vector2Int(
            Mathf.RoundToInt(position.x / CellSize), Mathf.RoundToInt(position.y / CellSize));

        private static Vector2 ToWorld(Vector2Int cell) => new Vector2(cell.x * CellSize, cell.y * CellSize);

        private static float Heuristic(Vector2Int a, Vector2Int b)
        {
            var dx = Mathf.Abs(a.x - b.x);
            var dy = Mathf.Abs(a.y - b.y);
            return Mathf.Max(dx, dy) + 0.41421356f * Mathf.Min(dx, dy);
        }

        private static void Reconstruct(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current, Vector2Int start, List<Vector2> result)
        {
            var reverse = new List<Vector2Int>();
            while (current != start && cameFrom.TryGetValue(current, out var prior))
            {
                reverse.Add(current);
                current = prior;
            }
            reverse.Reverse();
            foreach (var cell in reverse) result.Add(ToWorld(cell));
        }
    }
}
