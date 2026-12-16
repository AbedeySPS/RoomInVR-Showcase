using System.Collections.Generic;
using System.Linq;
using RoomInVR.Planning;
using UnityEngine;

namespace RoomInVR.Generation
{
    /// <summary>
    /// The roof slope (Dachschräge) of an outer wall: up to <see cref="Knee"/> the wall stays upright (Kniestock),
    /// above it its inner face leans into the room until the top edge lies <see cref="Inset"/> meters further in.
    /// </summary>
    public readonly struct WallSlope
    {
        public const float MinInset = .005f;

        /// <summary>Height (meters, like the plan) where the inner face starts to lean in.</summary>
        public readonly float Knee;
        /// <summary>How far the inner top edge is pulled into the room (meters, horizontal).</summary>
        public readonly float Inset;

        public WallSlope(float knee, float inset)
        {
            Knee = knee;
            Inset = inset;
        }

        public bool IsSloped => Inset > MinInset;
        public bool SameAs(WallSlope other) => Mathf.Abs(Knee - other.Knee) < .0001f && Mathf.Abs(Inset - other.Inset) < .0001f;
    }

    /// <summary>
    /// Builds wall meshes with roof slopes. Above the knee only the inner top vertices of the wall move into the room,
    /// the outer face stays where it is: the wall becomes a wedge that gets thicker towards the top.
    /// <list type="bullet">
    /// <item>Openings reaching above the knee stay upright up to the top (dormer, Gaube); the cut ends of the
    /// wedge next to them close the dormer at the sides.</item>
    /// <item>Corners stay closed: the wall ends keep their miters, neighboring wedges overlap and form hips and valleys.</item>
    /// </list>
    /// Without a slope the wall is built exactly as before.
    /// </summary>
    public static class RoofSlopeGeometry
    {
        /// <summary>Dormers closer than this (meters) share one, so no thin slope strip stays between them.</summary>
        const float MinSlopeWidth = .05f;
        /// <summary>Upright wall kept around an opening (meters) before the slope starts, beside and above it.</summary>
        public const float OpeningMargin = .04f;

        /// <summary>A straight wall of the outer contour in its own frame: u along the wall, n into the room, y up.</summary>
        public sealed class OuterWall
        {
            public PlanWall Wall { get; }
            /// <summary>Start of the wall's center line.</summary>
            public Vector2 Origin { get; }
            public Vector2 Tangent { get; }
            /// <summary>Horizontal direction into the room.</summary>
            public Vector2 Inward { get; }
            public float Length { get; }

            public float HalfThickness => Wall.thickness / 2;
            public float Bottom => Wall.bottom;
            public float Top => Wall.bottom + Wall.height;
            public Vector3 Tangent3 => new(Tangent.x, 0, Tangent.y);
            public Vector3 Inward3 => new(Inward.x, 0, Inward.y);

            internal OuterWall(PlanWall wall, Vector2 inward)
            {
                Wall = wall;
                Origin = wall.path.start;
                Length = Vector2.Distance(wall.path.start, wall.path.end);
                Tangent = (wall.path.end - wall.path.start) / Length;
                Inward = inward;
            }

            /// <summary>World point at u meters along the wall, n meters from its center line into the room, at height y.</summary>
            public Vector3 Point(float u, float n, float y)
            {
                var point = Origin + Tangent * u + Inward * n;
                return new Vector3(point.x, y, point.y);
            }

            public float U(Vector3 point) => Vector2.Dot(new Vector2(point.x, point.z) - Origin, Tangent);
            public float N(Vector3 point) => Vector2.Dot(new Vector2(point.x, point.z) - Origin, Inward);
            public float N(Vector2 point) => Vector2.Dot(point - Origin, Inward);
            public float U(Vector2 point) => Vector2.Dot(point - Origin, Tangent);
        }

        /// <summary>
        /// Whether the wall is a straight wall of the outer contour (it lies flush against a contour edge).
        /// Only those can get a roof slope.
        /// </summary>
        public static bool TryGetOuterWall(PlanWall wall, FloorPlanState plan, out OuterWall outer)
        {
            outer = null;
            if (wall?.path == null || plan?.boundary == null || wall.path.curved) return false;
            Vector2 start = wall.path.start, end = wall.path.end;
            float length = Vector2.Distance(start, end);
            if (length < .01f) return false;
            Vector2 direction = (end - start) / length, middle = (start + end) / 2;
            foreach (var edge in plan.boundary)
            {
                if (edge == null || edge.curved) continue;
                Vector2 edgeVector = edge.end - edge.start;
                float edgeLength = edgeVector.magnitude;
                if (edgeLength < .01f) continue;
                Vector2 edgeDirection = edgeVector / edgeLength;
                if (Mathf.Abs(Cross(edgeDirection, direction)) > .001f) continue; // not parallel
                float side = Cross(edgeDirection, middle - edge.start);
                if (Mathf.Abs(Mathf.Abs(side) - wall.thickness / 2) > .02f) continue; // not flush against this edge
                float along = Vector2.Dot(middle - edge.start, edgeDirection);
                if (along < 0 || along > edgeLength) continue;
                outer = new OuterWall(wall, new Vector2(-edgeDirection.y, edgeDirection.x) * Mathf.Sign(side));
                return true;
            }
            return false;
        }

        /// <summary>
        /// Stretches of the wall (x = from, y = to, meters along it) that stay upright up to the top:
        /// openings that reach above the knee (or closer to it than <see cref="OpeningMargin"/>), widened by that margin
        /// on both sides. Close openings share one dormer.
        /// </summary>
        public static List<Vector2> UprightColumns(PlanWall wall, FloorPlanState plan, float knee)
        {
            float length = wall.path.Length;
            var columns = new List<Vector2>();
            var openings = (plan.openings ?? new List<PlanOpening>())
                .Where(opening => opening.wallId == wall.id && opening.Top + OpeningMargin > knee + .001f)
                .OrderBy(opening => opening.start);
            foreach (var opening in openings)
            {
                float from = Mathf.Clamp(opening.start - OpeningMargin, 0, length), to = Mathf.Clamp(opening.End + OpeningMargin, 0, length);
                int last = columns.Count - 1;
                if (last >= 0 && from - columns[last].y < MinSlopeWidth)
                    columns[last] = new Vector2(columns[last].x, Mathf.Max(columns[last].y, to));
                else columns.Add(new Vector2(from, to));
            }
            // A thin slope strip at a wall end would only be a sliver: the dormer goes to the end instead.
            if (columns.Count > 0 && columns[0].x < MinSlopeWidth) columns[0] = new Vector2(0, columns[0].y);
            if (columns.Count > 0 && length - columns[columns.Count - 1].y < MinSlopeWidth)
                columns[columns.Count - 1] = new Vector2(columns[columns.Count - 1].x, length);
            return columns;
        }

        /// <summary>The mesh of a wall (one slot per side plus edges, like <see cref="FloorPlanGenerator"/>), leaning if it has a slope.</summary>
        public static Mesh BuildWallMesh(PlanWall wall, FloorPlanState plan, WallSlope slope = default)
        {
            var builder = new FloorPlanGeometry.MeshBuilder(FloorPlanGeometry.WallSlotCount);
            var sideSlots = FloorPlanGeometry.WallSideSlots(wall);

            if (!slope.IsSloped || !TryGetOuterWall(wall, plan, out var outer) || outer.Top - slope.Knee < .01f)
            {
                foreach (var body in FloorPlanGenerator.WallBodies(wall, plan))
                    builder.AddExtrusion(body.outline, body.bottom, body.top, sideSlots, FloorPlanGeometry.WallEdges);
                return builder.Build("Wand · " + wall.id);
            }

            float knee = Mathf.Max(slope.Knee, wall.bottom);
            var columns = UprightColumns(wall, plan, knee);
            foreach (var body in KneeBodies(wall, plan, knee, columns))
                builder.AddExtrusion(body.outline, body.bottom, body.top, sideSlots, FloorPlanGeometry.WallEdges);

            // Above the knee: the same wall slices, but their inner top corners move into the room.
            // The two inner corners at the wall's ends slide along the neighbor's inner face instead,
            // so the slope always stays against the neighbor wall, whatever the corner angle.
            Vector2 lean = outer.Inward * slope.Inset;
            var full = FloorPlanGeometry.WallOutline(wall, plan.walls).Where(point => outer.N(point) > 0).ToList();
            Vector2 innerStart = full.OrderBy(point => outer.U(point)).First(), innerEnd = full.OrderBy(point => outer.U(point)).Last();
            Vector2 startShift = CornerShift(outer, plan, atStart: true, slope.Inset), endShift = CornerShift(outer, plan, atStart: false, slope.Inset);
            Vector2 TopShift(Vector2 point)
            {
                if (outer.N(point) <= 0) return Vector2.zero;
                if ((point - innerStart).sqrMagnitude < 1e-8f) return startShift;
                if ((point - innerEnd).sqrMagnitude < 1e-8f) return endShift;
                return lean;
            }
            foreach (var stretch in Between(columns, outer.Length))
            {
                var outline = FloorPlanGeometry.WallSliceOutline(wall, stretch.x, stretch.y, plan.walls, wall.thickness);
                builder.AddExtrusion(outline, knee, outer.Top, sideSlots, FloorPlanGeometry.WallEdges, topShift: TopShift);
            }
            return builder.Build("Wand · " + wall.id);
        }

        /// <summary>
        /// How far the inner top corner at one end moves: along the neighbor wall's inner face, until it lies
        /// <paramref name="inset"/> meters in front of this wall. Without a single neighbor (or almost in line with it)
        /// it moves straight into the room.
        /// </summary>
        static Vector2 CornerShift(OuterWall wall, FloorPlanState plan, bool atStart, float inset)
        {
            Vector2 straight = wall.Inward * inset;
            Vector2 corner = atStart ? wall.Wall.path.start : wall.Wall.path.end;
            var neighbors = plan.walls.Where(other => other.id != wall.Wall.id &&
                (Vector2.Distance(other.path.start, corner) < .001f || Vector2.Distance(other.path.end, corner) < .001f)).ToList();
            if (neighbors.Count != 1) return straight;
            var neighbor = neighbors[0];
            Vector2 along = Vector2.Distance(neighbor.path.start, corner) < .001f ? neighbor.path.Tangent(0) : -neighbor.path.Tangent(1);
            float towardsRoom = Vector2.Dot(along, wall.Inward);
            if (Mathf.Abs(towardsRoom) < .2f) return straight;
            if (towardsRoom < 0) along = -along;
            return along * (inset / Mathf.Abs(towardsRoom));
        }

        /// <summary>The upright part: up to the knee, and up to the top where a dormer stands.</summary>
        static List<FloorPlanGenerator.WallBody> KneeBodies(PlanWall wall, FloorPlanState plan, float knee, List<Vector2> columns)
        {
            float bottom = wall.bottom, top = wall.bottom + wall.height, length = wall.path.Length;
            var openings = (plan.openings ?? new List<PlanOpening>()).Where(opening => opening.wallId == wall.id).ToList();
            var cuts = new List<float> { 0, length };
            foreach (var opening in openings) { cuts.Add(opening.start); cuts.Add(opening.End); }
            foreach (var column in columns) { cuts.Add(column.x); cuts.Add(column.y); }
            cuts = cuts.Select(value => Mathf.Clamp(value, 0, length)).Distinct().OrderBy(value => value).ToList();

            var bodies = new List<FloorPlanGenerator.WallBody>();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float from = cuts[i], to = cuts[i + 1];
                if (to - from < .001f) continue;
                float middle = (from + to) / 2;
                float sliceTop = columns.Any(column => middle > column.x && middle < column.y) ? top : knee;
                var opening = openings.FirstOrDefault(value => middle > value.start && middle < value.End);
                var outline = FloorPlanGeometry.WallSliceOutline(wall, from, to, plan.walls, wall.thickness);
                if (opening == null)
                {
                    if (sliceTop - bottom > .0001f) bodies.Add(new FloorPlanGenerator.WallBody(outline, bottom, sliceTop));
                    continue;
                }
                // Brüstung unter und Sturz über der Öffnung.
                if (opening.sill - bottom > .0001f) bodies.Add(new FloorPlanGenerator.WallBody(outline, bottom, Mathf.Min(opening.sill, sliceTop)));
                if (sliceTop - opening.Top > .0001f) bodies.Add(new FloorPlanGenerator.WallBody(outline, opening.Top, sliceTop));
            }
            return bodies;
        }

        /// <summary>The stretches of the wall between the dormers (x = from, y = to).</summary>
        static IEnumerable<Vector2> Between(List<Vector2> columns, float length)
        {
            float from = 0;
            foreach (var column in columns)
            {
                if (column.x - from > .001f) yield return new Vector2(from, column.x);
                from = Mathf.Max(from, column.y);
            }
            if (length - from > .001f) yield return new Vector2(from, length);
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
