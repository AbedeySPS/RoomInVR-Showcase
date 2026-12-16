using System;
using System.Collections.Generic;
using System.Linq;
using RoomInVR.Planning;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoomInVR.Generation
{
    public static class FloorPlanGeometry
    {
        public static List<Vector2> WallOutline(PlanWall wall, IReadOnlyList<PlanWall> walls)
        {
            var path = wall.path;
            var left = new List<Vector2>();
            var right = new List<Vector2>();
            for (int i = 0; i <= path.Steps; i++)
            {
                var point = path.Point((float)i / path.Steps);
                var before = path.Point(Mathf.Max(0, (i - 1f) / path.Steps));
                var after = path.Point(Mathf.Min(1, (i + 1f) / path.Steps));
                var incoming = (point - before).normalized;
                var outgoing = (after - point).normalized;
                if (i == 0) incoming = outgoing;
                if (i == path.Steps) outgoing = incoming;
                var a = Normal(incoming);
                var b = Normal(outgoing);
                var offset = (a + b).normalized;
                float denominator = Vector2.Dot(offset, b);
                if (denominator < .0001f) throw new InvalidOperationException("Eine Wandkurve ist für ihre Dicke zu eng.");
                offset *= wall.thickness / (2 * denominator);
                if (i == 0 || i == path.Steps)
                {
                    var neighbors = walls.Where(other => other.id != wall.id &&
                        (Vector2.Distance(other.path.start, point) < .001f || Vector2.Distance(other.path.end, point) < .001f)).ToArray();
                    if (neighbors.Length == 1)
                    {
                        var neighbor = neighbors[0];
                        bool atStart = Vector2.Distance(neighbor.path.start, point) < .001f;
                        var other = atStart ? neighbor.path.Point(1f / neighbor.path.Steps) - neighbor.path.start
                            : neighbor.path.Point(1 - 1f / neighbor.path.Steps) - neighbor.path.end;
                        other.Normalize();
                        var direction = i == 0 ? outgoing : -incoming;
                        double cross = Cross(direction, other);
                        if (Math.Abs(cross) > .00001)
                        {
                            var normal = Normal(direction) * wall.thickness / 2;
                            var difference = -Normal(other) * neighbor.thickness / 2 - normal;
                            var miter = normal + direction * (float)(Cross(difference, other) / cross);
                            offset = i == 0 ? miter : -miter;
                        }
                    }
                }
                left.Add(point + offset);
                right.Add(point - offset);
            }
            right.Reverse();
            left.AddRange(right);
            return CleanPolygon(left);
        }

        // Grundfläche des Wandabschnitts zwischen den Wandkoordinaten from und to (Meter entlang der Mittellinie).
        // An echten Wandenden bleiben die Gehrungen erhalten, an inneren Schnitten endet der Abschnitt rechtwinklig.
        public static List<Vector2> WallSliceOutline(PlanWall wall, float from, float to, IReadOnlyList<PlanWall> walls, float thickness)
        {
            float length = wall.path.Length;
            var piece = wall.Copy();
            piece.thickness = thickness;
            piece.path = wall.path.Slice(from <= 0 ? 0 : wall.path.ParameterAt(from), to >= length ? 1 : wall.path.ParameterAt(to));
            return WallOutline(piece, walls);
        }

        public static Mesh Combine(IReadOnlyList<Mesh> meshes, string name)
        {
            var mesh = new Mesh { name = name, indexFormat = meshes.Sum(part => part.vertexCount) > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(meshes.Select(part => new CombineInstance { mesh = part }).ToArray(), true, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static List<Vector2> CleanPolygon(IEnumerable<Vector2> source)
        {
            var points = source.ToList();
            if (points.Any(p => !FloorPlanModel.ValidPoint(p))) throw new InvalidOperationException("Die erzeugte Fläche enthält ungültige Koordinaten.");
            bool removed;
            do
            {
                removed = false;
                for (int i = 0; i < points.Count && points.Count >= 3; i++)
                {
                    var previous = points[(i + points.Count - 1) % points.Count];
                    var next = points[(i + 1) % points.Count];
                    if (Vector2.Distance(points[i], previous) < .000001f ||
                        FloorPlanModel.Distance(points[i], previous, next) < .000001f)
                    {
                        points.RemoveAt(i);
                        removed = true;
                        break;
                    }
                }
            } while (removed);
            if (points.Count < 3 || Math.Abs(SignedArea(points)) < .0000001)
                throw new InvalidOperationException("Die Fläche ist zu klein oder enthält keine geschlossene Kontur.");
            for (int i = 0; i < points.Count; i++)
                for (int j = i + 2; j < points.Count; j++)
                {
                    if (i == 0 && j == points.Count - 1) continue;
                    var a = points[i]; var b = points[(i + 1) % points.Count];
                    var c = points[j]; var d = points[(j + 1) % points.Count];
                    if (Intersects(a, b, c, d))
                        throw new InvalidOperationException("Eine erzeugte Fläche schneidet sich selbst. Wanddicke oder Kurvenverlauf anpassen.");
                }
            if (SignedArea(points) < 0) points.Reverse();
            return points;
        }

        public static List<int> Triangulate(IReadOnlyList<Vector2> points)
        {
            var remaining = Enumerable.Range(0, points.Count).ToList();
            var triangles = new List<int>();
            while (remaining.Count > 3)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(points[b] - points[a], points[c] - points[b]) <= .000000001) continue;
                    if (remaining.Any(p => p != a && p != b && p != c && InTriangle(points[p], points[a], points[b], points[c]))) continue;
                    triangles.AddRange(new[] { a, b, c });
                    remaining.RemoveAt(i);
                    found = true;
                    break;
                }
                if (!found) throw new InvalidOperationException("Die Fläche konnte nicht sicher in Dreiecke zerlegt werden.");
            }
            triangles.AddRange(remaining);
            return triangles;
        }

        public static Mesh Extrude(IReadOnlyList<Vector2> polygon, float bottom, float top, string name)
        {
            var builder = new MeshBuilder(1);
            builder.AddExtrusion(polygon, bottom, top);
            return builder.Build(name);
        }

        /// <summary>
        /// Material slots of a wall mesh, so both sides can get different finishes:
        /// the faces on the left and right of the wall's center line, and the rest (ends, top, reveals).
        /// </summary>
        public const int WallSideA = 0, WallSideB = 1, WallEdges = 2, WallSlotCount = 3;

        /// <summary>Tells for a side face (edge a-b of the outline) on which side of the wall's center line it lies.</summary>
        public static Func<Vector2, Vector2, int> WallSideSlots(PlanWall wall)
        {
            var samples = Enumerable.Range(0, wall.path.Steps + 1).Select(i => wall.path.Point((float)i / wall.path.Steps)).ToList();
            return (a, b) =>
            {
                var middle = (a + b) / 2;
                int nearest = 0;
                for (int i = 1; i < samples.Count; i++)
                    if ((samples[i] - middle).sqrMagnitude < (samples[nearest] - middle).sqrMagnitude) nearest = i;
                var tangent = (samples[Mathf.Min(nearest + 1, samples.Count - 1)] - samples[Mathf.Max(nearest - 1, 0)]).normalized;
                double side = Cross(tangent, middle - samples[nearest]);
                // Faces close to the center line run across the wall: its ends and the reveals of openings.
                if (Math.Abs(side) < wall.thickness / 4) return WallEdges;
                return side > 0 ? WallSideA : WallSideB;
            };
        }

        /// <summary>Collects vertices and triangles for a mesh with several material slots (submeshes).</summary>
        public sealed class MeshBuilder
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<int>[] slots;

            public MeshBuilder(int slotCount) => slots = Enumerable.Range(0, slotCount).Select(_ => new List<int>()).ToArray();

            /// <summary>Adds a prism: polygon (x/z) from bottom to top. Texture coordinates are in meters.</summary>
            /// <param name="sideSlot">Slot of the side face for outline edge a-b (default: slot 0).</param>
            /// <param name="capSlot">Slot of the top and bottom face.</param>
            /// <param name="topShift">Moves single top corners sideways (e.g. the inner edge of a wall with a roof slope).</param>
            public void AddExtrusion(IReadOnlyList<Vector2> polygon, float bottom, float top,
                Func<Vector2, Vector2, int> sideSlot = null, int capSlot = 0, bool withTop = true, Func<Vector2, Vector2> topShift = null)
            {
                var triangles = Triangulate(polygon);
                int count = polygon.Count, first = vertices.Count;
                Vector2 Top(Vector2 point) => topShift == null ? point : point + topShift(point);
                foreach (var point in polygon) { var moved = Top(point); vertices.Add(new Vector3(moved.x, top, moved.y)); uv.Add(moved); }
                foreach (var point in polygon) { vertices.Add(new Vector3(point.x, bottom, point.y)); uv.Add(point); }
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = first + triangles[i], b = first + triangles[i + 1], c = first + triangles[i + 2];
                    if (withTop) slots[capSlot].AddRange(new[] { a, c, b });
                    slots[capSlot].AddRange(new[] { count + a, count + b, count + c });
                }
                for (int i = 0; i < count; i++)
                {
                    var a = polygon[i]; var b = polygon[(i + 1) % count];
                    Vector2 topA = Top(a), topB = Top(b);
                    int start = vertices.Count;
                    vertices.AddRange(new[] { new Vector3(a.x, bottom, a.y), new Vector3(topA.x, top, topA.y), new Vector3(topB.x, top, topB.y), new Vector3(b.x, bottom, b.y) });
                    float length = Vector2.Distance(a, b);
                    uv.AddRange(new[] { Vector2.zero, new Vector2(0, top - bottom), new Vector2(length, top - bottom), new Vector2(length, 0) });
                    slots[sideSlot?.Invoke(a, b) ?? 0].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }
            }

            /// <summary>Adds a flat, upward facing polygon (x/z) at the given height.</summary>
            public void AddTopFace(IReadOnlyList<Vector2> polygon, float height, int slot = 0)
            {
                int first = vertices.Count;
                foreach (var point in polygon) { vertices.Add(new Vector3(point.x, height, point.y)); uv.Add(point); }
                var triangles = Triangulate(polygon);
                for (int i = 0; i < triangles.Count; i += 3)
                    slots[slot].AddRange(new[] { first + triangles[i], first + triangles[i + 2], first + triangles[i + 1] });
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = slots.Length;
                for (int i = 0; i < slots.Length; i++) mesh.SetTriangles(slots[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static double SignedArea(IReadOnlyList<Vector2> points)
        {
            double sum = 0;
            for (int i = 1; i < points.Count - 1; i++) sum += Cross(points[i] - points[0], points[i + 1] - points[0]);
            return sum / 2;
        }
        static Vector2 Normal(Vector2 direction) => new(-direction.y, direction.x);
        static double Cross(Vector2 a, Vector2 b) => (double)a.x * b.y - (double)a.y * b.x;
        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) =>
            Cross(b - a, p - a) >= -.000000001 && Cross(c - b, p - b) >= -.000000001 && Cross(a - c, p - c) >= -.000000001;
        static bool Intersects(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            if (FloorPlanModel.Distance(a, c, d) < .000001f || FloorPlanModel.Distance(b, c, d) < .000001f ||
                FloorPlanModel.Distance(c, a, b) < .000001f || FloorPlanModel.Distance(d, a, b) < .000001f) return true;
            return Cross(b - a, c - a) * Cross(b - a, d - a) < 0 && Cross(d - c, a - c) * Cross(d - c, b - c) < 0;
        }
    }
}
