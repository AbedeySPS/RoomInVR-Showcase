using System.Collections.Generic;
using RoomInVR.Generation;
using UnityEngine;

namespace RoomInVR.Lighting
{
    /// <summary>
    /// Draws a generated floor, wall or ceiling as one renderer per room or wall side, each on the rendering layer
    /// of the room it faces (see <see cref="RoomLightIsolation"/>). The part's own renderer stays (for painting and
    /// the materials) but does not draw. Follows material changes (painting, previews) and new meshes (roof slopes).
    /// </summary>
    [DisallowMultipleComponent]
    public class RoomLightPieces : MonoBehaviour
    {
        const float SideProbe = 0.25f; // how far in front of a wall side its room is looked up

        RoomLightIsolation isolation;
        FloorPartKind kind;
        MeshFilter filter;
        MeshRenderer source;
        Mesh builtFrom;
        readonly List<(MeshRenderer renderer, Mesh mesh, int slot)> pieces = new();
        readonly List<Material> materials = new();

        public void Initialize(RoomLightIsolation owner, GeneratedFloorPart part)
        {
            isolation = owner;
            kind = part.Kind;
            filter = GetComponent<MeshFilter>();
            source = GetComponent<MeshRenderer>();
            Rebuild();
        }

        void LateUpdate()
        {
            if (!source) return;
            if (filter.sharedMesh != builtFrom) Rebuild(); // e.g. a roof slope was added
            source.GetSharedMaterials(materials);
            foreach (var (renderer, _, slot) in pieces)
            {
                var material = slot < materials.Count ? materials[slot] : null;
                if (renderer.sharedMaterial != material) renderer.sharedMaterial = material;
            }
        }

        void Rebuild()
        {
            Clear();
            builtFrom = filter.sharedMesh;
            if (!builtFrom || isolation.RoomCount == 0)
            {
                source.forceRenderingOff = false;
                return;
            }

            switch (kind)
            {
                case FloorPartKind.Floor:
                    for (int slot = 0; slot < builtFrom.subMeshCount; slot++)
                    {
                        int room = isolation.RoomOfFloorSlot(slot); // -1: underside and edges of the slab
                        AddPiece(SubMesh(builtFrom, slot), slot, room < 0 ? RoomLightIsolation.Outside : RoomLightIsolation.RoomLayer(room));
                    }
                    break;
                case FloorPartKind.Wall:
                    // A long wall can run along several rooms: its side is cut where the room in front of it changes.
                    for (int slot = 0; slot < builtFrom.subMeshCount; slot++)
                        foreach (var (mesh, room) in SplitSideByRoom(builtFrom, slot))
                            AddPiece(mesh, slot, room < 0 ? RoomLightIsolation.Outside : RoomLightIsolation.RoomLayer(room));
                    break;
                case FloorPartKind.Ceiling:
                    float height = transform.TransformPoint(builtFrom.bounds.min).y;
                    for (int room = 0; room < isolation.RoomCount; room++)
                        AddPiece(CeilingPiece(isolation.RoomTriangles(room), height), 0, RoomLightIsolation.RoomLayer(room));
                    break;
            }
            source.forceRenderingOff = true;
        }

        void AddPiece(Mesh mesh, int slot, uint layer)
        {
            var piece = new GameObject($"Licht-Raum · {slot}");
            piece.transform.SetParent(transform, false);
            piece.layer = gameObject.layer;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            renderer.renderingLayerMask = layer;
            pieces.Add((renderer, mesh, slot));
        }

        const float SampleStep = 0.02f; // how finely the rooms along a wall side are looked up

        /// <summary>
        /// Splits one wall side (material slot) into pieces with one room each. Walks along the side, looks up the room
        /// just in front of it and cuts where the room changes; the cut lies inside the wall between the rooms.
        /// </summary>
        List<(Mesh mesh, int room)> SplitSideByRoom(Mesh mesh, int slot)
        {
            var result = new List<(Mesh, int)>();
            var vertices = mesh.vertices;
            var indices = mesh.GetTriangles(slot);
            if (!SideFrame(vertices, indices, out Vector3 center, out Vector3 normal))
            {
                result.Add((SubMesh(mesh, slot), RoomInFront(mesh, slot)));
                return result;
            }
            Vector3 along = Vector3.Cross(Vector3.up, normal);

            float min = float.MaxValue, max = float.MinValue;
            foreach (int index in indices)
            {
                float u = Vector3.Dot(transform.TransformPoint(vertices[index]) - center, along);
                min = Mathf.Min(min, u);
                max = Mathf.Max(max, u);
            }

            // Runs of the same room along the side: (start, end, room).
            var runs = new List<(float start, float end, int room)>();
            for (float u = min; ; u = Mathf.Min(u + SampleStep, max))
            {
                int room = isolation.RoomAt(center + along * u + normal * SideProbe);
                if (runs.Count > 0 && runs[^1].room == room) runs[^1] = (runs[^1].start, u, room);
                else
                {
                    if (runs.Count > 0) runs[^1] = (runs[^1].start, u - SampleStep * 0.5f, runs[^1].room);
                    runs.Add((runs.Count > 0 ? u - SampleStep * 0.5f : min, u, room));
                }
                if (u >= max) break;
            }

            if (runs.Count == 1)
            {
                result.Add((SubMesh(mesh, slot), runs[0].room));
                return result;
            }
            var uv = mesh.uv;
            for (int i = 0; i < runs.Count; i++)
            {
                float start = i == 0 ? float.NegativeInfinity : runs[i].start;
                float end = i == runs.Count - 1 ? float.PositiveInfinity : runs[i].end;
                var piece = ClipSide(vertices, uv, indices, center, along, start, end);
                if (piece) result.Add((piece, runs[i].room));
            }
            return result;
        }

        /// <summary>Middle and outward direction (horizontal) of a wall side, from its upright triangles.</summary>
        bool SideFrame(Vector3[] vertices, int[] indices, out Vector3 center, out Vector3 normal)
        {
            center = Vector3.zero;
            Vector3 normalSum = Vector3.zero;
            float areaSum = 0f;
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                Vector3 a = transform.TransformPoint(vertices[indices[i]]);
                Vector3 b = transform.TransformPoint(vertices[indices[i + 1]]);
                Vector3 c = transform.TransformPoint(vertices[indices[i + 2]]);
                Vector3 cross = Vector3.Cross(b - a, c - a);
                float area = cross.magnitude;
                if (area < 1e-6f || Mathf.Abs(cross.y / area) > 0.5f) continue;
                normalSum += cross; // weighted by area
                center += (a + b + c) / 3f * area;
                areaSum += area;
            }
            normal = new Vector3(normalSum.x, 0f, normalSum.z);
            if (areaSum <= 0f || normal.sqrMagnitude < 1e-8f) return false;
            center /= areaSum;
            normal.Normalize();
            return true;
        }

        /// <summary>The part of a wall side between two positions along it (triangles cut at both ends).</summary>
        Mesh ClipSide(Vector3[] vertices, Vector2[] uv, int[] indices, Vector3 center, Vector3 along, float start, float end)
        {
            bool hasUv = uv != null && uv.Length == vertices.Length;
            var outVertices = new List<Vector3>();
            var outUv = new List<Vector2>();
            var outIndices = new List<int>();
            var polygon = new List<(Vector3 position, Vector2 uv, float u)>(8);
            var clipped = new List<(Vector3 position, Vector2 uv, float u)>(8);

            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                polygon.Clear();
                for (int k = 0; k < 3; k++)
                {
                    int index = indices[i + k];
                    Vector3 local = vertices[index];
                    float u = Vector3.Dot(transform.TransformPoint(local) - center, along);
                    polygon.Add((local, hasUv ? uv[index] : Vector2.zero, u));
                }
                ClipAgainst(polygon, clipped, start, keepAbove: true);
                ClipAgainst(clipped, polygon, end, keepAbove: false);
                if (polygon.Count < 3) continue;

                int first = outVertices.Count;
                foreach (var point in polygon) { outVertices.Add(point.position); outUv.Add(point.uv); }
                for (int k = 1; k + 1 < polygon.Count; k++) outIndices.AddRange(new[] { first, first + k, first + k + 1 });
            }
            if (outIndices.Count == 0) return null;

            var piece = new Mesh { name = "Wand · Raum" };
            if (outVertices.Count > 65535) piece.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            piece.SetVertices(outVertices);
            if (hasUv) piece.SetUVs(0, outUv);
            piece.SetTriangles(outIndices, 0);
            piece.RecalculateNormals();
            piece.RecalculateTangents();
            piece.RecalculateBounds();
            return piece;
        }

        /// <summary>Sutherland–Hodgman against one plane "u = limit"; keeps the side above or below it.</summary>
        static void ClipAgainst(List<(Vector3 position, Vector2 uv, float u)> input, List<(Vector3 position, Vector2 uv, float u)> output,
            float limit, bool keepAbove)
        {
            output.Clear();
            if (float.IsInfinity(limit)) { output.AddRange(input); return; }
            for (int i = 0; i < input.Count; i++)
            {
                var current = input[i];
                var next = input[(i + 1) % input.Count];
                bool currentIn = keepAbove ? current.u >= limit : current.u <= limit;
                bool nextIn = keepAbove ? next.u >= limit : next.u <= limit;
                if (currentIn) output.Add(current);
                if (currentIn != nextIn)
                {
                    float t = (limit - current.u) / (next.u - current.u);
                    output.Add((Vector3.Lerp(current.position, next.position, t), Vector2.Lerp(current.uv, next.uv, t), limit));
                }
            }
        }

        /// <summary>The room a wall side faces: votes of its upright triangles, weighted by area.</summary>
        int RoomInFront(Mesh mesh, int slot)
        {
            var vertices = mesh.vertices;
            var indices = mesh.GetTriangles(slot);
            var votes = new Dictionary<int, float>();
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                Vector3 a = transform.TransformPoint(vertices[indices[i]]);
                Vector3 b = transform.TransformPoint(vertices[indices[i + 1]]);
                Vector3 c = transform.TransformPoint(vertices[indices[i + 2]]);
                Vector3 cross = Vector3.Cross(b - a, c - a);
                float area = cross.magnitude;
                if (area < 1e-6f) continue;
                Vector3 normal = cross / area;
                if (Mathf.Abs(normal.y) > 0.5f) continue; // top or bottom of the wall
                Vector3 flatNormal = new Vector3(normal.x, 0f, normal.z).normalized;
                int room = isolation.RoomAt((a + b + c) / 3f + flatNormal * SideProbe);
                votes[room] = (votes.TryGetValue(room, out float sum) ? sum : 0f) + area;
            }
            int best = -1;
            float bestArea = -1f;
            foreach (var pair in votes)
                if (pair.Value > bestArea) { best = pair.Key; bestArea = pair.Value; }
            return best;
        }

        static Mesh SubMesh(Mesh mesh, int slot)
        {
            var copy = Instantiate(mesh);
            var indices = mesh.GetTriangles(slot);
            copy.subMeshCount = 1;
            copy.SetTriangles(indices, 0);
            copy.name = $"{mesh.name} · {slot}";
            return copy;
        }

        /// <summary>The room's floor outline at ceiling height, facing down (in this part's local space).</summary>
        Mesh CeilingPiece(IReadOnlyList<Vector2> triangles, float height)
        {
            var vertices = new Vector3[triangles.Count];
            var uv = new Vector2[triangles.Count];
            var indices = new int[triangles.Count];
            for (int i = 0; i < triangles.Count; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    var p = triangles[i + k];
                    vertices[i + k] = transform.InverseTransformPoint(new Vector3(p.x, height, p.y));
                    uv[i + k] = p;
                    indices[i + k] = i + (2 - k); // reversed: the floor faces up, the ceiling down
                }
            var mesh = new Mesh { name = "Decke · Raum" };
            if (vertices.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        void Clear()
        {
            foreach (var (renderer, mesh, _) in pieces)
            {
                if (renderer) Destroy(renderer.gameObject);
                if (mesh) Destroy(mesh);
            }
            pieces.Clear();
        }

        void OnDestroy() => Clear();
    }
}
