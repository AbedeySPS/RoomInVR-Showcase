using System.Collections.Generic;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Something without a collider that should still stop the placement ray, e.g. a UI panel.
    /// Prevents placing furniture "through" the menu when clicking a button.
    /// </summary>
    public interface IPlacementRayBlocker
    {
        bool BlocksRay(Ray ray, float maxDistance);
    }

    public static class PlacementRayBlockers
    {
        static readonly List<IPlacementRayBlocker> blockers = new();

        public static void Register(IPlacementRayBlocker blocker)
        {
            if (!blockers.Contains(blocker)) blockers.Add(blocker);
        }

        public static void Unregister(IPlacementRayBlocker blocker) => blockers.Remove(blocker);

        public static bool IsBlocked(Ray ray, float maxDistance)
        {
            foreach (var b in blockers)
                if (b.BlocksRay(ray, maxDistance)) return true;
            return false;
        }
    }
}
