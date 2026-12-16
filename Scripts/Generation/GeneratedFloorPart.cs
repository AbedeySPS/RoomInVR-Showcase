using System.Linq;
using UnityEngine;

namespace RoomInVR.Generation
{
    public enum FloorPartKind { Floor, Wall, WindowFrame, WindowGlass, Ceiling }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class GeneratedFloorPart : MonoBehaviour
    {
        [SerializeField] string sourceId;
        [SerializeField] int revision;
        [SerializeField] FloorPartKind kind;
        public string SourceId => sourceId;
        public int Revision => revision;
        public FloorPartKind Kind => kind;

        public void Initialize(string id, int planRevision, FloorPartKind partKind, Mesh mesh, Material material)
        {
            sourceId = id;
            revision = planRevision;
            kind = partKind;
            GetComponent<MeshFilter>().sharedMesh = mesh;
            // One material per slot (e.g. both wall sides, every room of the floor), all the same at first.
            GetComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(material, mesh.subMeshCount).ToArray();
            GetComponent<MeshCollider>().sharedMesh = mesh;
        }
        /// <summary>Swaps the mesh (e.g. a wall that got a roof slope) and keeps the materials; needs the same slot count.</summary>
        public void ReplaceMesh(Mesh mesh)
        {
            var filter = GetComponent<MeshFilter>();
            var previous = filter.sharedMesh;
            filter.sharedMesh = mesh;
            var meshCollider = GetComponent<MeshCollider>();
            meshCollider.sharedMesh = null; // forces the collider to take the new shape
            meshCollider.sharedMesh = mesh;
            if (previous && previous != mesh)
            {
                if (Application.isPlaying) Destroy(previous); else DestroyImmediate(previous);
            }
        }

        public void ReleaseMesh()
        {
            var filter = GetComponent<MeshFilter>();
            if (!filter) return;
            var mesh = filter.sharedMesh;
            if (!mesh) return;
            filter.sharedMesh = null;
            var collider = GetComponent<MeshCollider>();
            if (collider) collider.sharedMesh = null;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }
        void OnDestroy() => ReleaseMesh();
    }
}
