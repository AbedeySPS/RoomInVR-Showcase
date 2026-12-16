using RoomInVR.Placement;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace RoomInVR.Surfaces
{
    /// <summary>
    /// Picks the floor, wall or ceiling a controller ray points at. Shared by the brush (<see cref="SurfacePainter"/>)
    /// and the roof slope tool (<see cref="RoofSlopeTool"/>), so both select surfaces the same way.
    /// </summary>
    public static class SurfaceRay
    {
        /// <summary>The first thing the ray hits, if it is a paintable surface (not the player, and no menu in front).</summary>
        public static bool TryFind(Ray ray, float maxDistance, LayerMask layers, out RaycastHit hit, out PaintableSurface surface)
        {
            surface = null;
            if (!Physics.Raycast(ray, out hit, maxDistance, layers, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.GetComponentInParent<XROrigin>()) return false;
            if (PlacementRayBlockers.IsBlocked(ray, hit.distance)) return false;
            surface = hit.collider.GetComponentInParent<PaintableSurface>();
            return surface;
        }
    }
}
