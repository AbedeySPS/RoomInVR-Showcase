using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>Bounding box math for furniture models (works on prefab assets and scene instances).</summary>
    public static class FurnitureBounds
    {
        /// <summary>Combined bounds of all mesh renderers, expressed in the root's local space.</summary>
        public static Bounds CalculateLocal(GameObject root)
        {
            Matrix4x4 worldToRoot = root.transform.worldToLocalMatrix;
            bool hasBounds = false;
            Bounds result = new Bounds(Vector3.zero, Vector3.zero);

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer) continue;

                Bounds source;
                Matrix4x4 toRoot;
                if (renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh)
                {
                    source = filter.sharedMesh.bounds;
                    toRoot = worldToRoot * renderer.transform.localToWorldMatrix;
                }
                else
                {
                    source = renderer.bounds; // world space AABB
                    toRoot = worldToRoot;
                }

                foreach (var corner in Corners(source))
                {
                    Vector3 p = toRoot.MultiplyPoint3x4(corner);
                    if (!hasBounds) { result = new Bounds(p, Vector3.zero); hasBounds = true; }
                    else result.Encapsulate(p);
                }
            }

            return hasBounds ? result : new Bounds(Vector3.zero, Vector3.one * 0.25f);
        }

        /// <summary>
        /// Converts root-local bounds into "placement space": world-axis aligned for an object with
        /// the given base rotation and scale but no yaw and no position. Its min.y is the object's bottom.
        /// </summary>
        public static Bounds ToPlacementSpace(Bounds local, Quaternion baseRotation, Vector3 scale)
        {
            Bounds result = default;
            bool first = true;
            foreach (var corner in Corners(local))
            {
                Vector3 p = baseRotation * Vector3.Scale(corner, scale);
                if (first) { result = new Bounds(p, Vector3.zero); first = false; }
                else result.Encapsulate(p);
            }
            return result;
        }

        static Vector3[] Corners(Bounds b)
        {
            Vector3 min = b.min, max = b.max;
            return new[]
            {
                new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z),
                new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z),
                new Vector3(min.x, min.y, max.z), new Vector3(max.x, min.y, max.z),
                new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z),
            };
        }
    }
}
