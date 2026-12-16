using System;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// The coordinate system snapping works in: a rotation, the grid origin and which of its
    /// local axes snap to the grid or dock to neighbors (1 = yes, 0 = no).
    /// </summary>
    public readonly struct SnapFrame
    {
        public readonly Quaternion Rotation;
        public readonly Vector3 Origin;
        public readonly Vector3 GridAxes;
        public readonly Vector3 DockAxes;

        SnapFrame(Quaternion rotation, Vector3 origin, Vector3 gridAxes, Vector3 dockAxes)
        {
            Rotation = rotation;
            Origin = origin;
            GridAxes = gridAxes;
            DockAxes = dockAxes;
        }

        /// <summary>On the floor: grid and docking along both horizontal axes of the frame (room or wall).</summary>
        public static SnapFrame Floor(Quaternion rotation, Vector3 roomOrigin) =>
            new(rotation, roomOrigin, new Vector3(1, 0, 1), new Vector3(1, 0, 1));

        /// <summary>On a wall (rotation = furniture yaw, x runs along the wall): grid along the wall and in height, docking sideways.</summary>
        public static SnapFrame Wall(Quaternion wallRotation, Vector3 roomOrigin) =>
            new(wallRotation, roomOrigin, new Vector3(1, 1, 0), new Vector3(1, 0, 0));
    }

    /// <summary>
    /// Placement helpers that make it easy to line furniture up. Both can be switched on and off:
    /// <list type="bullet">
    /// <item>Magnet: furniture closer than <see cref="magnetDistance"/> to a wall or a neighbor moves flush
    /// against it; closer than <see cref="alignDistance"/> it also turns its nearest side parallel to it
    /// (also for slanted walls).</item>
    /// <item>Grid: the furniture edges snap to a grid on all axes the magnet did not already decide.</item>
    /// </list>
    /// </summary>
    [Serializable]
    public class PlacementSnapping
    {
        [Tooltip("Furniture edges snap to this grid (meters).")]
        [SerializeField, Min(0.01f)] float gridSize = 0.1f;
        [Tooltip("The magnet pulls furniture against walls/neighbors closer than this (meters).")]
        [SerializeField, Min(0f)] float magnetDistance = 0.10f;
        [Tooltip("Closer than this to a wall/neighbor (meters), the magnet also turns the furniture parallel to it.")]
        [SerializeField, Min(0f)] float alignDistance = 0.10f;

        public float GridSize => gridSize;

        // Directions (in furniture space) the magnet looks for walls: the four sides and the four corners.
        static readonly Vector3[] SearchDirections =
        {
            Vector3.forward, Vector3.back, Vector3.right, Vector3.left,
            new Vector3(1, 0, 1).normalized, new Vector3(1, 0, -1).normalized,
            new Vector3(-1, 0, 1).normalized, new Vector3(-1, 0, -1).normalized,
        };

        readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>
        /// If a wall or another piece of furniture is within magnet distance, returns the yaw that turns the
        /// side of the furniture nearest to it flat against it, and a frame aligned with that surface.
        /// </summary>
        /// <param name="isUpright">Whether a surface normal belongs to a wall (vertical enough).</param>
        public bool TryAlignToNearestWall(Vector3 position, float yaw, Bounds bounds, LayerMask obstacles,
            Func<Collider, bool> ignore, Func<Vector3, bool> isUpright, out float alignedYaw, out Quaternion wallRotation)
        {
            alignedYaw = yaw;
            wallRotation = Quaternion.identity;
            if (alignDistance <= 0f) return false;

            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = position + rotation * bounds.center;
            float bestGap = alignDistance;
            Vector3 wallNormal = Vector3.zero;

            foreach (var localDirection in SearchDirections)
            {
                Vector3 direction = rotation * localDirection;
                float reach = HalfWidthAlong(direction, rotation, bounds.extents) + alignDistance;
                if (!Physics.Raycast(center, direction, out RaycastHit hit, reach, obstacles, QueryTriggerInteraction.Ignore)) continue;
                if (ignore(hit.collider) || !isUpright(hit.normal)) continue;

                Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                float gap = Vector3.Dot(center - hit.point, normal) - HalfWidthAlong(normal, rotation, bounds.extents);
                if (gap >= bestGap) continue;
                bestGap = gap;
                wallNormal = normal;
            }
            if (wallNormal == Vector3.zero) return false;

            // Turn the side that already points most towards the wall exactly onto it.
            Vector3 towardsWall = -wallNormal;
            Vector3 nearestSide = rotation * Vector3.forward;
            foreach (var side in new[] { Vector3.back, Vector3.right, Vector3.left })
                if (Vector3.Dot(rotation * side, towardsWall) > Vector3.Dot(nearestSide, towardsWall))
                    nearestSide = rotation * side;

            alignedYaw = Mathf.Repeat(yaw + Vector3.SignedAngle(nearestSide, towardsWall, Vector3.up), 360f);
            wallRotation = Quaternion.LookRotation(wallNormal);
            return true;
        }

        /// <summary>Applies the magnet (docking) and/or the grid to a position.</summary>
        /// <param name="bounds">Furniture bounds in placement space (see <see cref="FurnitureBounds.ToPlacementSpace"/>).</param>
        /// <param name="skin">Collision tolerance; the free-space check shrinks the box by the same amount.</param>
        /// <param name="ignore">Colliders that are no obstacles (e.g. the furniture being moved).</param>
        /// <param name="magnetized">True if the magnet pulled the furniture against something.</param>
        public Vector3 Snap(Vector3 position, Quaternion rotation, Bounds bounds, SnapFrame frame,
            bool useGrid, bool useMagnet, float skin, LayerMask obstacles, Func<Collider, bool> ignore, out bool magnetized)
        {
            Vector3 docked = useMagnet ? Dock(ref position, rotation, bounds, frame, skin, obstacles, ignore) : Vector3.zero;
            if (useGrid) SnapToGrid(ref position, rotation, bounds, frame, frame.GridAxes - docked);
            magnetized = docked != Vector3.zero;
            return position;
        }

        /// <summary>Moves the furniture flush against close obstacles. Returns the frame axes that docked.</summary>
        Vector3 Dock(ref Vector3 position, Quaternion rotation, Bounds bounds, SnapFrame frame,
            float skin, LayerMask obstacles, Func<Collider, bool> ignore)
        {
            Vector3 docked = Vector3.zero;
            Vector3 center = position + rotation * bounds.center;
            Vector3 halfExtents = Vector3.Max(bounds.extents - Vector3.one * skin, Vector3.one * 0.001f);

            for (int axis = 0; axis < 3; axis++)
            {
                if (frame.DockAxes[axis] == 0f) continue;
                Vector3 direction = frame.Rotation * Unit(axis);
                float forward = GapTowards(center, halfExtents, rotation, direction, skin, obstacles, ignore);
                float backward = GapTowards(center, halfExtents, rotation, -direction, skin, obstacles, ignore);
                if (float.IsInfinity(forward) && float.IsInfinity(backward)) continue;

                position += forward <= backward ? direction * forward : -direction * backward;
                docked[axis] = 1f;
            }
            return docked;
        }

        /// <summary>Gap to the closest obstacle in this direction, or infinity if it is further than the magnet distance.</summary>
        float GapTowards(Vector3 center, Vector3 halfExtents, Quaternion rotation, Vector3 direction,
            float skin, LayerMask obstacles, Func<Collider, bool> ignore)
        {
            // The box is smaller by "skin", so it travels skin + gap before it touches anything.
            int count = Physics.BoxCastNonAlloc(center, halfExtents, direction, hits, rotation,
                magnetDistance + skin, obstacles, QueryTriggerInteraction.Ignore);

            float gap = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance <= 0f || ignore(hits[i].collider)) continue; // 0 = already overlapping
                gap = Mathf.Min(gap, Mathf.Max(0f, hits[i].distance - skin));
            }
            return gap;
        }

        void SnapToGrid(ref Vector3 position, Quaternion rotation, Bounds bounds, SnapFrame frame, Vector3 axes)
        {
            // Snap the lower edges (not the center), so furniture of any size lines up along the grid.
            Vector3 min = MinInFrame(position, rotation, bounds, frame);
            Vector3 offset = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
                if (axes[axis] > 0f)
                    offset[axis] = Mathf.Round(min[axis] / gridSize) * gridSize - min[axis];
            position += frame.Rotation * offset;
        }

        /// <summary>Distance from the center to the edge of the (turned) footprint, measured along a horizontal direction.</summary>
        static float HalfWidthAlong(Vector3 direction, Quaternion rotation, Vector3 extents) =>
            Mathf.Abs(Vector3.Dot(direction, rotation * Vector3.right)) * extents.x +
            Mathf.Abs(Vector3.Dot(direction, rotation * Vector3.forward)) * extents.z;

        static Vector3 MinInFrame(Vector3 position, Quaternion rotation, Bounds bounds, SnapFrame frame)
        {
            Quaternion toFrame = Quaternion.Inverse(frame.Rotation);
            Vector3 min = Vector3.positiveInfinity;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                min = Vector3.Min(min, toFrame * (position + rotation * corner - frame.Origin));
            }
            return min;
        }

        static Vector3 Unit(int axis) => axis switch { 0 => Vector3.right, 1 => Vector3.up, _ => Vector3.forward };
    }
}
