using System.Collections.Generic;
using UnityEngine;

namespace RoomInVR.Planning
{
    /// <summary>
    /// Einrasten beim Zeichnen im Grundriss: aufs Raster, an Ecken und an Wände (Magnet).
    /// Reine Geometrie ohne UI; <see cref="FloorPlanEditor"/> entscheidet, was wann gilt.
    /// </summary>
    public static class PlanSnapping
    {
        /// <summary>Woran der Cursor hängt (Start = ein Klick schließt die Außenkontur).</summary>
        public enum Magnet { None, Start, Corner, Wall }

        public static Vector2 ToGrid(Vector2 point, float step) =>
            new(Mathf.Round(point.x / step) * step, Mathf.Round(point.y / step) * step);

        /// <summary>Die nächste Ecke innerhalb der Reichweite.</summary>
        public static bool TryCorner(Vector2 point, float reach, IEnumerable<Vector2> corners, out Vector2 corner)
        {
            corner = default;
            float best = reach;
            bool found = false;
            foreach (var candidate in corners)
            {
                float distance = Vector2.Distance(point, candidate);
                if (distance > best) continue;
                best = distance; corner = candidate; found = true;
            }
            return found;
        }

        /// <summary>
        /// Der nächste Punkt auf einer Wand innerhalb der Reichweite. Er rastet dort ein, wo die Wand eine Rasterlinie
        /// kreuzt (so passt er zum Raster des Plans), auch auf gebogenen Wänden.
        /// Der Punkt liegt genau auf der Wand (nicht gerundet), sonst fiele er bei schrägen Außenwänden aus der Kontur.
        /// </summary>
        public static bool TryWall(Vector2 point, float reach, IEnumerable<WallPath> walls, float step, out Vector2 onWall)
        {
            onWall = default;
            WallPath nearest = null;
            float best = reach;
            foreach (var path in walls)
            {
                var candidate = ClosestOnPath(path, point);
                float distance = Vector2.Distance(point, candidate);
                if (distance > best) continue;
                best = distance; onWall = candidate; nearest = path;
            }
            if (nearest == null) return false;
            onWall = GridCrossing(nearest, onWall, step);
            return true;
        }

        /// <summary>
        /// Der Kreuzungspunkt der Wand mit einer Rasterlinie, der am nächsten liegt. Gebogene Wände werden wie überall
        /// im Grundriss als kurze gerade Stücke behandelt (eine gerade Wand ist ein einziges Stück).
        /// </summary>
        static Vector2 GridCrossing(WallPath path, Vector2 onPath, float step)
        {
            Vector2 best = onPath;
            float bestDistance = float.MaxValue;
            var previous = path.Point(0);
            for (int i = 1; i <= path.Steps; i++)
            {
                var next = path.Point((float)i / path.Steps);
                var delta = next - previous;
                // Senkrechte (x = k·step) und waagrechte (z = k·step) Rasterlinien, die dieses Stück kreuzt.
                for (int axis = 0; axis < 2; axis++)
                {
                    if (Mathf.Abs(delta[axis]) < 1e-6f) continue; // parallel zu diesen Linien
                    float from = Mathf.Min(previous[axis], next[axis]), to = Mathf.Max(previous[axis], next[axis]);
                    for (int k = Mathf.CeilToInt(from / step - 1e-4f); k * step <= to + 1e-5f; k++)
                    {
                        float t = Mathf.Clamp01((k * step - previous[axis]) / delta[axis]);
                        var crossing = previous + delta * t;
                        float distance = Vector2.Distance(crossing, onPath);
                        if (distance < bestDistance) { bestDistance = distance; best = crossing; }
                    }
                }
                previous = next;
            }
            return best;
        }

        static Vector2 ClosestOnPath(WallPath path, Vector2 point)
        {
            Vector2 best = path.start;
            float bestDistance = float.MaxValue;
            var previous = path.Point(0);
            for (int i = 1; i <= path.Steps; i++)
            {
                var next = path.Point((float)i / path.Steps);
                var segment = next - previous;
                float t = segment.sqrMagnitude < 1e-8f ? 0 : Mathf.Clamp01(Vector2.Dot(point - previous, segment) / segment.sqrMagnitude);
                var candidate = previous + segment * t;
                float distance = (candidate - point).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = candidate; }
                previous = next;
            }
            return best;
        }
    }
}
