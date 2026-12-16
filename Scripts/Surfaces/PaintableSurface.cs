using UnityEngine;

namespace RoomInVR.Surfaces
{
    /// <summary>
    /// Marks a floor, wall or ceiling that can get a <see cref="SurfaceFinish"/>.
    /// Every material slot of the renderer is painted on its own: generated walls have one slot per side,
    /// generated floors one slot per room. Generated walls and floors get this component automatically
    /// (see <see cref="RoomSurfaces"/>); add it by hand to other surfaces in a scene.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public class PaintableSurface : MonoBehaviour
    {
        [SerializeField] SurfaceKind kind = SurfaceKind.Wall;
        [Tooltip("Remembers the finishes when the surface is rebuilt. Empty = object name.")]
        [SerializeField] string id;

        Renderer surfaceRenderer;
        Material[] appliedMaterials; // the finishes it has, without a preview on top
        Material[] defaultMaterials; // what it had before it was first painted

        public SurfaceKind Kind => kind;
        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public int SlotCount => SurfaceRenderer.sharedMaterials.Length;

        Renderer SurfaceRenderer => surfaceRenderer ? surfaceRenderer : surfaceRenderer = GetComponent<Renderer>();

        public void Initialize(SurfaceKind surfaceKind, string surfaceId)
        {
            kind = surfaceKind;
            id = surfaceId;
        }

        /// <summary>Id of one slot, used to remember its finish.</summary>
        public string SlotId(int slot) => SlotCount == 1 ? Id : $"{Id}#{slot}";

        /// <summary>The slot a ray hit (needs a mesh collider with the same mesh), 0 otherwise.</summary>
        public int SlotAt(RaycastHit hit)
        {
            if (SlotCount == 1 || hit.triangleIndex < 0 || !TryGetComponent(out MeshFilter filter) || !filter.sharedMesh) return 0;
            var mesh = filter.sharedMesh;
            int index = hit.triangleIndex * 3;
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
            {
                var range = mesh.GetSubMesh(slot);
                if (index >= range.indexStart && index < range.indexStart + range.indexCount) return slot;
            }
            return 0;
        }

        public void Apply(SurfaceFinish finish, int slot)
        {
            Remember();
            appliedMaterials[slot] = finish.Material;
            SurfaceRenderer.sharedMaterials = appliedMaterials;
        }

        /// <summary>Gives one slot its look from before it was first painted (e.g. when a saved room is loaded).</summary>
        public void ResetSlot(int slot)
        {
            if (defaultMaterials == null) return; // never painted
            appliedMaterials[slot] = defaultMaterials[slot];
            SurfaceRenderer.sharedMaterials = appliedMaterials;
        }

        /// <summary>Shows a finish on one slot until <see cref="EndPreview"/>, without applying it.</summary>
        public void ShowPreview(SurfaceFinish finish, int slot)
        {
            Remember();
            var materials = (Material[])appliedMaterials.Clone();
            materials[slot] = finish.Material;
            SurfaceRenderer.sharedMaterials = materials;
        }

        public void EndPreview()
        {
            if (appliedMaterials != null) SurfaceRenderer.sharedMaterials = appliedMaterials;
        }

        void Remember()
        {
            if (appliedMaterials != null) return;
            appliedMaterials = SurfaceRenderer.sharedMaterials; // the getter returns a new array each time
            defaultMaterials = SurfaceRenderer.sharedMaterials;
        }
    }
}
