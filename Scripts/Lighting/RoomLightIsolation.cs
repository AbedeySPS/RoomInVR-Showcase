using System.Collections.Generic;
using RoomInVR.Generation;
using RoomInVR.Placement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RoomInVR.Lighting
{
    /// <summary>
    /// Keeps lamp light in the room the lamp is in. Lamps have no shadows (too expensive on the Quest),
    /// so without this their light would shine through walls into the next room.
    /// <para>
    /// Uses URP rendering layers: every room gets its own layer ("Raum 1", "Raum 2", ...), the outside of the
    /// outer walls gets "Außen". A lamp's light only reaches the layer of its room. Furniture gets the layer of the
    /// room it stands in (when it is placed or moved). A layer belongs to a whole renderer, so every room of the floor and ceiling and every wall
    /// side gets its own renderer here (<see cref="RoomLightPieces"/>); the generated parts keep their colliders
    /// and materials, so painting, saving and roof slopes work as before.
    /// </para>
    /// </summary>
    public class RoomLightIsolation : MonoBehaviour
    {
        public const int FirstRoomLayer = 1, RoomLayerCount = 14, OutsideLayer = 15;
        const uint DefaultLayer = 1u; // furniture outside all rooms, hands, menus

        [Tooltip("Empty = found in the scene.")]
        [SerializeField] FloorPlanGenerator generator;
        [Tooltip("Empty = found in the scene. Its furniture gets the layer of the room it stands in.")]
        [SerializeField] RoomLayout layout;

        static RoomLightIsolation active;

        /// <summary>Floor triangles of one room, flattened to x/z, for "which room is this point in".</summary>
        class RoomArea
        {
            public readonly List<Vector2> triangles = new(); // 3 points per triangle
            public Rect bounds;
            public float floorHeight;
        }

        readonly List<RoomArea> rooms = new();
        readonly List<int> roomOfFloorSlot = new(); // -1: not a room (underside and edges of the floor slab)

        /// <summary>Rooms of the current floor, numbered like the floor's material slots.</summary>
        public int RoomCount => rooms.Count;

        /// <summary>
        /// Rendering layers a lamp at this position may light: its room and the furniture.
        /// Everything if there are no rooms (e.g. a hand-built test scene) or the lamp is outside all rooms.
        /// </summary>
        public static uint LightMaskAt(Vector3 position)
        {
            if (!active || active.rooms.Count == 0) return uint.MaxValue;
            int room = active.RoomAt(position);
            return room < 0 ? uint.MaxValue : RoomLayer(room);
        }

        public static uint RoomLayer(int room) => 1u << (FirstRoomLayer + room % RoomLayerCount);
        public static uint Outside => 1u << OutsideLayer;

        void Awake()
        {
            if (!generator) generator = FindAnyObjectByType<FloorPlanGenerator>(FindObjectsInactive.Include);
            if (!layout) layout = FindAnyObjectByType<RoomLayout>(FindObjectsInactive.Include);
            // The sun and other directional lights shine everywhere, on all room layers.
            foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (light.type == LightType.Directional) SetLightLayers(light, uint.MaxValue);
        }

        /// <summary>
        /// Rendering layers a light shines on. URP reads them from the light's additional data
        /// (<c>Light.renderingLayerMask</c> is only used for shadows there).
        /// </summary>
        public static void SetLightLayers(Light light, uint layers)
        {
            light.GetUniversalAdditionalLightData().renderingLayers = layers;
        }

        void OnEnable()
        {
            active = this;
            if (layout)
            {
                layout.FurniturePlaced += AssignRoom;
                layout.FurnitureMoved += AssignRoom;
            }
            if (!generator) return;
            generator.Generated += Build;
            if (generator.Output) Build(generator.Output);
        }

        void OnDisable()
        {
            if (active == this) active = null;
            if (generator) generator.Generated -= Build;
            if (layout)
            {
                layout.FurniturePlaced -= AssignRoom;
                layout.FurnitureMoved -= AssignRoom;
            }
        }

        /// <summary>Puts the furniture on the layer of the room it stands in, so only that room's lamps light it.</summary>
        void AssignRoom(PlaceableFurniture furniture)
        {
            if (!furniture) return;
            var renderers = furniture.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            int room = rooms.Count > 0 ? RoomAt(bounds.center) : -1;
            uint layer = room < 0 ? DefaultLayer : RoomLayer(room);
            foreach (var r in renderers) r.renderingLayerMask = layer;
        }

        void Build(GameObject floorRoot)
        {
            rooms.Clear();
            roomOfFloorSlot.Clear();
            var parts = floorRoot.GetComponentsInChildren<GeneratedFloorPart>(true);
            foreach (var part in parts)
                if (part.Kind == FloorPartKind.Floor) ReadRooms(part);
            Debug.Log($"[Room In VR] Licht: {rooms.Count} Räume erkannt, Lampenlicht bleibt im eigenen Raum.", this);

            foreach (var part in parts)
                if (part.Kind is FloorPartKind.Floor or FloorPartKind.Wall or FloorPartKind.Ceiling)
                {
                    var pieces = part.GetComponent<RoomLightPieces>();
                    if (!pieces) pieces = part.gameObject.AddComponent<RoomLightPieces>();
                    pieces.Initialize(this, part);
                }

            // The rooms may be numbered differently now.
            foreach (var furniture in PlaceableFurniture.All) AssignRoom(furniture);
        }

        /// <summary>
        /// The generated floor has the top face of every room in its own material slot (see FloorRooms);
        /// slot 0 holds the underside and edges of the floor slab. Only slots that face up are rooms.
        /// </summary>
        void ReadRooms(GeneratedFloorPart floor)
        {
            var mesh = floor.GetComponent<MeshFilter>().sharedMesh;
            if (!mesh) return;
            var vertices = mesh.vertices;
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
            {
                var area = new RoomArea();
                var indices = mesh.GetTriangles(slot);
                if (!FacesUp(floor.transform, vertices, indices))
                {
                    roomOfFloorSlot.Add(-1);
                    continue;
                }
                Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
                foreach (int index in indices)
                {
                    Vector3 world = floor.transform.TransformPoint(vertices[index]);
                    var flat = new Vector2(world.x, world.z);
                    area.triangles.Add(flat);
                    min = Vector2.Min(min, flat);
                    max = Vector2.Max(max, flat);
                }
                area.bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                area.floorHeight = floor.transform.position.y;
                roomOfFloorSlot.Add(rooms.Count);
                rooms.Add(area);
            }
        }

        /// <summary>The room a material slot of the generated floor shows, -1 if it is no room.</summary>
        public int RoomOfFloorSlot(int slot) => slot >= 0 && slot < roomOfFloorSlot.Count ? roomOfFloorSlot[slot] : -1;

        /// <summary>True if most of the triangles' area faces up.</summary>
        static bool FacesUp(Transform transform, Vector3[] vertices, int[] indices)
        {
            float up = 0f, other = 0f;
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                Vector3 a = transform.TransformPoint(vertices[indices[i]]);
                Vector3 b = transform.TransformPoint(vertices[indices[i + 1]]);
                Vector3 c = transform.TransformPoint(vertices[indices[i + 2]]);
                Vector3 cross = Vector3.Cross(b - a, c - a);
                float area = cross.magnitude;
                if (area < 1e-8f) continue;
                if (cross.y / area > 0.9f) up += area; else other += area;
            }
            return up > other;
        }

        /// <summary>The room a point is in (seen from above), -1 outside all rooms.</summary>
        public int RoomAt(Vector3 position)
        {
            var point = new Vector2(position.x, position.z);
            for (int room = 0; room < rooms.Count; room++)
            {
                var area = rooms[room];
                if (!area.bounds.Contains(point)) continue;
                for (int i = 0; i + 2 < area.triangles.Count; i += 3)
                    if (InTriangle(point, area.triangles[i], area.triangles[i + 1], area.triangles[i + 2])) return room;
            }
            return -1;
        }

        /// <summary>Size of one room seen from above (x/z) and the height of its floor.</summary>
        public (Rect area, float floorHeight) RoomBounds(int room) => (rooms[room].bounds, rooms[room].floorHeight);

        public static RoomLightIsolation Active => active;

        /// <summary>Floor triangles of one room in world space (x/z), 3 points per triangle.</summary>
        public IReadOnlyList<Vector2> RoomTriangles(int room) => rooms[room].triangles;

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            bool negative = d1 < 0f || d2 < 0f || d3 < 0f, positive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(negative && positive);
        }

        static float Cross(Vector2 p, Vector2 a, Vector2 b) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }
}
