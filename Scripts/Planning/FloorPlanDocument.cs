using UnityEngine;

namespace RoomInVR.Planning
{
    public class FloorPlanDocument : MonoBehaviour
    {
        [SerializeField] FloorPlanModel model = new();
        public FloorPlanModel Model => model;
    }
}
