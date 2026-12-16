using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Optional marker for colliders furniture may stand on. Only needed when
    /// <see cref="FurniturePlacementController"/> has "Only Marked Floors" enabled;
    /// otherwise every upward facing surface that is not furniture counts as floor.
    /// </summary>
    [DisallowMultipleComponent]
    public class FloorSurface : MonoBehaviour { }
}
