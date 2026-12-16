using System;
using System.Collections.Generic;
using System.Linq;
using RoomInVR.Planning;
using UnityEngine;

namespace RoomInVR.Generation
{
    /// <summary>
    /// The roof slopes (Dachschrägen) of the generated floor. They only live in VR: generating the floor again
    /// starts with upright walls. Changing a slope rebuilds that wall's mesh and keeps its paint.
    /// </summary>
    public class RoofSlopes : MonoBehaviour
    {
        [Tooltip("Empty = found in the scene.")]
        [SerializeField] FloorPlanGenerator generator;

        readonly Dictionary<string, WallSlope> slopes = new();

        /// <summary>Raised with the wall id after a slope changed.</summary>
        public event Action<string> SlopeChanged;

        public FloorPlanState Plan => generator ? generator.Plan : null;

        void Awake()
        {
            if (!generator) generator = FindAnyObjectByType<FloorPlanGenerator>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            if (generator) generator.Generated += OnFloorGenerated;
        }

        void OnDisable()
        {
            if (generator) generator.Generated -= OnFloorGenerated;
        }

        void OnFloorGenerated(GameObject _) => slopes.Clear();

        /// <summary>Whether the part is a straight outer wall of the current floor; only those can get a slope.</summary>
        public bool TryGetOuterWall(GeneratedFloorPart part, out RoofSlopeGeometry.OuterWall wall)
        {
            wall = null;
            var plan = Plan;
            if (!part || part.Kind != FloorPartKind.Wall || plan == null || !generator.Output ||
                !part.transform.IsChildOf(generator.Output.transform))
                return false;
            var planWall = plan.walls.Find(value => value.id == part.SourceId);
            return planWall != null && RoofSlopeGeometry.TryGetOuterWall(planWall, plan, out wall);
        }

        /// <summary>The slope of a wall; not sloped (<see cref="WallSlope.IsSloped"/> false) for upright walls.</summary>
        public WallSlope Get(string wallId) => slopes.TryGetValue(wallId, out var slope) ? slope : default;

        /// <summary>Sets (or with inset 0 removes) the slope of a wall. Returns false if the wall cannot take it.</summary>
        public bool Set(string wallId, WallSlope slope)
        {
            var plan = Plan;
            var wall = plan?.walls.Find(value => value.id == wallId);
            if (wall == null || !generator.Output) return false;

            bool had = slopes.TryGetValue(wallId, out var previous);
            if (slope.IsSloped) slopes[wallId] = slope;
            else slopes.Remove(wallId);

            if (!TryRebuild(wall, plan, out string error))
            {
                Debug.LogWarning($"[Roof Slopes] Slope not possible: {error}", this);
                if (had) slopes[wallId] = previous;
                else slopes.Remove(wallId);
                return false;
            }
            SlopeChanged?.Invoke(wallId);
            return true;
        }

        /// <summary>Rebuilds the wall's mesh. Builds it first, so a failure changes nothing.</summary>
        bool TryRebuild(PlanWall wall, FloorPlanState plan, out string error)
        {
            error = null;
            Mesh mesh;
            try { mesh = RoofSlopeGeometry.BuildWallMesh(wall, plan, Get(wall.id)); }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }

            var part = generator.Output.GetComponentsInChildren<GeneratedFloorPart>(true)
                .FirstOrDefault(value => value.Kind == FloorPartKind.Wall && value.SourceId == wall.id);
            if (part) part.ReplaceMesh(mesh);
            else Destroy(mesh);
            return true;
        }
    }
}
