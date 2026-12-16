using System;
using System.Collections.Generic;
using RoomInVR.Lighting;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Owns the state of the room: creates, moves and removes furniture.
    /// The interaction code goes through this class, so features like saving/loading
    /// a room layout or undo only need to hook in here.
    /// </summary>
    public class RoomLayout : MonoBehaviour
    {
        [Tooltip("Parent for spawned furniture. Defaults to this transform.")]
        [SerializeField] Transform furnitureParent;

        public event Action<PlaceableFurniture> FurniturePlaced;
        public event Action<PlaceableFurniture> FurnitureMoved;
        public event Action<PlaceableFurniture> FurnitureRemoved;

        public IReadOnlyList<PlaceableFurniture> Furniture => PlaceableFurniture.All;

        Transform Parent => furnitureParent ? furnitureParent : transform;

        /// <summary>
        /// Direction of the room's axes (walls). Comes from this object's rotation,
        /// so turning the "Furniture Placement" object turns the grid furniture snaps to.
        /// </summary>
        public float RoomYaw => transform.eulerAngles.y;
        public Quaternion RoomRotation => Quaternion.Euler(0f, RoomYaw, 0f);

        /// <summary>Rounds a yaw to the nearest multiple of <paramref name="step"/>, measured from the room axes.</summary>
        public float SnapYaw(float yaw, float step)
        {
            if (step <= 0f) return Mathf.Repeat(yaw, 360f);
            float relative = Mathf.DeltaAngle(RoomYaw, yaw);
            return Mathf.Repeat(RoomYaw + Mathf.Round(relative / step) * step, 360f);
        }

        public PlaceableFurniture Spawn(FurnitureItem item, Vector3 position, float yaw)
        {
            if (item == null || !item.IsValid)
            {
                Debug.LogWarning("[RoomLayout] Cannot spawn: item has no prefab.", this);
                return null;
            }

            Quaternion baseRotation = item.BaseRotation;
            var instance = Instantiate(item.Prefab, position, Quaternion.Euler(0f, yaw, 0f) * baseRotation, Parent);
            instance.name = item.Prefab.name;
            instance.transform.localScale = item.SpawnScale;

            if (!instance.TryGetComponent(out PlaceableFurniture furniture))
                furniture = instance.AddComponent<PlaceableFurniture>();
            furniture.Initialize(item, baseRotation, yaw);
            if (item.IsLamp)
            {
                var lamp = instance.AddComponent<LampLight>();
                lamp.Initialize(item.LampLight);
                lamp.SetOn(true); // a new lamp shows right away what it does
            }

            FurniturePlaced?.Invoke(furniture);
            return furniture;
        }

        public void Move(PlaceableFurniture furniture, Vector3 position, float yaw)
        {
            furniture.ApplyPose(position, yaw);
            FurnitureMoved?.Invoke(furniture);
        }

        public void Remove(PlaceableFurniture furniture)
        {
            if (!furniture) return;
            FurnitureRemoved?.Invoke(furniture);
            Destroy(furniture.gameObject);
        }

        public void Clear()
        {
            for (int i = PlaceableFurniture.All.Count - 1; i >= 0; i--)
                Remove(PlaceableFurniture.All[i]);
        }
    }
}
