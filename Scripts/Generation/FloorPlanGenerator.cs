using System;
using System.Collections.Generic;
using System.Linq;
using RoomInVR.Planning;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace RoomInVR.Generation
{
    public class FloorPlanGenerator : MonoBehaviour
    {
        [SerializeField] FloorPlanEditor editor;
        [SerializeField] QuestSceneControls controls;
        [SerializeField] TeleportationArea teleportTemplate;
        [SerializeField] Material floorMaterial, wallMaterial;
        [SerializeField] Material windowFrameMaterial, windowGlassMaterial;
        [SerializeField] GameObject[] testEnvironment;
        [SerializeField] GameObject visitPanel;
        [SerializeField] Text visitStatus;
        List<Vector2> boundary;
        List<List<Vector2>> obstacles;
        bool[] environmentWasActive;
        public const float Clearance = .35f;
        public const string CeilingId = "ceiling";
        public const float CeilingThickness = .15f;
        public static float CeilingHeight(FloorPlanState plan) => plan.walls.Max(wall => wall.bottom + wall.height);
        public GameObject Output { get; private set; }
        public int GeneratedRevision { get; private set; } = -1;
        public Vector3 VisitStart { get; private set; }
        public Vector3 VisitForward { get; private set; } = Vector3.forward;
        public bool IsVisiting { get; private set; }
        /// <summary>Copy of the plan the current floor was generated from (e.g. to rebuild a wall with a roof slope).</summary>
        public FloorPlanState Plan { get; private set; }
        /// <summary>Raised with the new floor after a successful generation (e.g. to paint walls again).</summary>
        public event Action<GameObject> Generated;

        public bool TryGenerate(FloorPlanState plan, out string message)
        {
            if (!FloorPlanModel.ValidateSnapshot(plan, out message)) return false;
            if (!floorMaterial || !wallMaterial || !teleportTemplate || !teleportTemplate.teleportationProvider)
            { message = "Bodenmaterial, Wandmaterial oder Teleportationsanbindung fehlt."; return false; }
            if (plan.openings.Any(opening => opening.kind == OpeningKind.Window) && (!windowFrameMaterial || !windowGlassMaterial))
            { message = "Material für Fensterrahmen oder Fensterglas fehlt."; return false; }
            GameObject candidate = null;
            List<Vector2> nextBoundary;
            List<List<Vector2>> nextObstacles;
            Vector2 start;
            try
            {
                nextBoundary = FloorPlanGeometry.CleanPolygon(FloorPlanModel.Polygon(plan));
                var wallBodies = plan.walls.Select(wall => WallBodies(wall, plan)).ToList();
                // Nur Wandkörper im Bereich 0–2 m versperren den Weg; Türstürze darüber bleiben begehbar.
                nextObstacles = wallBodies.SelectMany(bodies => bodies).Where(body => body.bottom < 2 && body.top > 0).Select(body => body.outline).ToList();
                if (!FindStart(nextBoundary, nextObstacles, out start))
                    throw new InvalidOperationException("Kein sicherer Startplatz gefunden. Mehr freie Bodenfläche mit mindestens 70 cm Breite einplanen.");
                candidate = new GameObject("Erzeugtes Stockwerk · Revision " + plan.revision);
                candidate.SetActive(false);
                var floor = CreatePart(candidate, "Boden", "boundary", plan.revision, FloorPartKind.Floor, FloorMesh(plan, nextBoundary), floorMaterial);
                // Decke: gleiche Kontur wie der Boden, auf der höchsten Wandoberkante, anfangs in Wandfarbe.
                float ceiling = CeilingHeight(plan);
                AddPart(candidate, "Decke", CeilingId, plan.revision, FloorPartKind.Ceiling, nextBoundary, ceiling, ceiling + CeilingThickness, wallMaterial);
                // One material slot per wall side, so the front and back can be painted differently.
                // A new floor starts with upright walls; roof slopes are added in VR (see RoofSlopes).
                foreach (var wall in plan.walls)
                    CreatePart(candidate, "Wand · " + wall.id, wall.id, plan.revision, FloorPartKind.Wall, RoofSlopeGeometry.BuildWallMesh(wall, plan), wallMaterial);
                foreach (var opening in plan.openings.Where(value => value.kind == OpeningKind.Window))
                    AddWindow(candidate, opening, plan);
                var teleport = floor.gameObject.AddComponent<GeneratedTeleportArea>();
                teleport.Generator = this;
                teleport.teleportationProvider = teleportTemplate.teleportationProvider;
                teleport.interactionManager = teleportTemplate.interactionManager;
                teleport.interactionLayers = teleportTemplate.interactionLayers;
                teleport.matchOrientation = teleportTemplate.matchOrientation;
                teleport.matchDirectionalInput = teleportTemplate.matchDirectionalInput;
                teleport.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
                teleport.filterSelectionByHitNormal = true;
                teleport.upNormalToleranceDegrees = 5;
                teleport.colliders.Clear();
                teleport.colliders.Add(floor.GetComponent<MeshCollider>());

            }
            catch (Exception exception)
            {
                DisposeOutput(candidate);
                message = "Stockwerk nicht erzeugt: " + exception.Message;
                return false;
            }
            var previous = Output;
            if (previous) previous.SetActive(false);
            Output = candidate;
            boundary = nextBoundary;
            obstacles = nextObstacles;
            VisitStart = new Vector3(start.x, .02f, start.y);
            var forward = FindViewForward(nextBoundary, nextObstacles, start);
            VisitForward = new Vector3(forward.x, 0, forward.y);
            GeneratedRevision = plan.revision;
            Plan = plan.Copy();
            Output.SetActive(IsVisiting);
            DisposeOutput(previous);
            Generated?.Invoke(Output);
            Physics.SyncTransforms();
            if (IsVisiting) controls.ResetToStart();
            int windows = plan.openings.Count(opening => opening.kind == OpeningKind.Window), doors = plan.openings.Count - windows;
            message = $"Stockwerk erzeugt: Revision {plan.revision}, {plan.walls.Count} Wände mit Decke" +
                (plan.openings.Count > 0 ? $", {windows} Fenster, {doors} Türöffnungen." : ".");
            return true;
        }

        public void Enter()
        {
            if (!Output || IsVisiting) return;
            environmentWasActive = testEnvironment.Select(item => item.activeSelf).ToArray();
            foreach (var item in testEnvironment) item.SetActive(false);
            IsVisiting = true;
            Output.SetActive(true);
            visitPanel.transform.SetPositionAndRotation(VisitStart + Vector3.up * Mathf.Max(.4f, controls.EyeHeight - .1f) + VisitForward * .75f, Quaternion.LookRotation(VisitForward));
            visitStatus.text = $"Stockwerk · Revision {GeneratedRevision}\nTeleportieren und umsehen. Linken Stick drücken: zurück zum Editor.";
            visitPanel.SetActive(true);
            controls.ResetToStart();
        }

        public void ReturnToEditor()
        {
            if (!IsVisiting) return;
            IsVisiting = false;
            Output.SetActive(false);
            for (int i = 0; i < testEnvironment.Length; i++) testEnvironment[i].SetActive(environmentWasActive[i]);
            visitPanel.SetActive(false);
            editor.ShowEditor();
            controls.ResetToStart();
        }

        public bool CanStandAt(Vector3 position) => boundary != null &&
            Mathf.Abs(position.y) < .05f && IsWalkable(boundary, obstacles, new Vector2(position.x, position.z));

        static bool IsWalkable(List<Vector2> floor, List<List<Vector2>> walls, Vector2 point)
        {
            if (!FloorPlanModel.Contains(floor, point) || DistanceToEdge(floor, point) < Clearance) return false;
            return walls.All(wall => !FloorPlanModel.Contains(wall, point) && DistanceToEdge(wall, point) >= Clearance);
        }
        static float DistanceToEdge(List<Vector2> polygon, Vector2 point)
        {
            float distance = float.MaxValue;
            for (int i = 0; i < polygon.Count; i++)
                distance = Mathf.Min(distance, FloorPlanModel.Distance(point, polygon[i], polygon[(i + 1) % polygon.Count]));
            return distance;
        }
        static bool FindStart(List<Vector2> floor, List<List<Vector2>> walls, out Vector2 start)
        {
            var min = new Vector2(floor.Min(p => p.x), floor.Min(p => p.y));
            var max = new Vector2(floor.Max(p => p.x), floor.Max(p => p.y));
            start = (min + max) / 2;
            if (IsWalkable(floor, walls, start)) return true;
            var triangles = FloorPlanGeometry.Triangulate(floor);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                start = (floor[triangles[i]] + floor[triangles[i + 1]] + floor[triangles[i + 2]]) / 3;
                if (IsWalkable(floor, walls, start)) return true;
            }
            // shortcut: begrenzte Startplatzsuche; bei sehr großen, schmalen Plänen eine adaptive Flächensuche ergänzen.
            for (int z = 1; z < 64; z++)
                for (int x = 1; x < 64; x++)
                {
                    start = new Vector2(Mathf.Lerp(min.x, max.x, x / 64f), Mathf.Lerp(min.y, max.y, z / 64f));
                    if (IsWalkable(floor, walls, start)) return true;
                }
            return false;
        }
        static Vector2 FindViewForward(List<Vector2> floor, List<List<Vector2>> walls, Vector2 start)
        {
            foreach (var direction in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left,
                new Vector2(1, 1).normalized, new Vector2(1, -1).normalized, new Vector2(-1, -1).normalized, new Vector2(-1, 1).normalized })
            {
                var side = new Vector2(-direction.y, direction.x) * .54f;
                var center = start + direction * .75f;
                if (IsWalkable(floor, walls, center) && IsWalkable(floor, walls, center + side) && IsWalkable(floor, walls, center - side) &&
                    IsWalkable(floor, walls, start + direction * .25f) && IsWalkable(floor, walls, start + direction * .5f)) return direction;
            }
            return Vector2.up;
        }
        static GeneratedFloorPart AddPart(GameObject root, string name, string id, int revision, FloorPartKind kind, List<Vector2> polygon, float bottom, float top, Material material) =>
            AddPart(root, name, id, revision, kind, new List<WallBody> { new(polygon, bottom, top) }, material);

        static GeneratedFloorPart AddPart(GameObject root, string name, string id, int revision, FloorPartKind kind, IReadOnlyList<WallBody> bodies, Material material)
        {
            var builder = new FloorPlanGeometry.MeshBuilder(1);
            foreach (var body in bodies) builder.AddExtrusion(body.outline, body.bottom, body.top);
            return CreatePart(root, name, id, revision, kind, builder.Build(name), material);
        }

        static GeneratedFloorPart CreatePart(GameObject root, string name, string id, int revision, FloorPartKind kind, Mesh mesh, Material material)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            var part = obj.AddComponent<GeneratedFloorPart>();
            part.Initialize(id, revision, kind, mesh, material);
            return part;
        }

        // Bodenplatte: Seiten und Unterseite in Slot 0, die Oberseite jedes Raums in einem eigenen Slot (1, 2, ...),
        // damit jeder Raum einen eigenen Bodenbelag bekommen kann. Räume trennen sich an Wänden (auch an Türöffnungen).
        static Mesh FloorMesh(FloorPlanState plan, List<Vector2> boundary)
        {
            var walls = plan.walls.Where(wall => wall.bottom < .1f).Select(wall => FloorPlanGeometry.WallOutline(wall, plan.walls)).ToList();
            var rooms = FloorRooms.Split(boundary, walls);
            var builder = new FloorPlanGeometry.MeshBuilder(1 + rooms.Count);
            builder.AddExtrusion(boundary, -.15f, 0, withTop: false);
            for (int room = 0; room < rooms.Count; room++)
                foreach (var face in rooms[room]) builder.AddTopFace(face, 0, 1 + room);
            return builder.Build("Boden");
        }

        public readonly struct WallBody
        {
            public readonly List<Vector2> outline;
            public readonly float bottom, top;
            public WallBody(List<Vector2> outline, float bottom, float top) { this.outline = outline; this.bottom = bottom; this.top = top; }
        }

        // Zerlegt eine Wand an ihren Öffnungen in volle Abschnitte, Brüstungen und Stürze.
        public static List<WallBody> WallBodies(PlanWall wall, FloorPlanState plan)
        {
            float bottom = wall.bottom, top = wall.bottom + wall.height;
            var openings = plan.openings.Where(opening => opening.wallId == wall.id).OrderBy(opening => opening.start).ToList();
            if (openings.Count == 0) return new List<WallBody> { new(FloorPlanGeometry.WallOutline(wall, plan.walls), bottom, top) };
            var bodies = new List<WallBody>();
            float length = wall.path.Length, cursor = 0;
            foreach (var opening in openings)
            {
                bodies.Add(new WallBody(FloorPlanGeometry.WallSliceOutline(wall, cursor, opening.start, plan.walls, wall.thickness), bottom, top));
                var outline = FloorPlanGeometry.WallSliceOutline(wall, opening.start, opening.End, plan.walls, wall.thickness);
                if (opening.sill - bottom > .0001f) bodies.Add(new WallBody(outline, bottom, opening.sill));
                if (top - opening.Top > .0001f) bodies.Add(new WallBody(outline, opening.Top, top));
                cursor = opening.End;
            }
            bodies.Add(new WallBody(FloorPlanGeometry.WallSliceOutline(wall, cursor, length, plan.walls, wall.thickness), bottom, top));
            return bodies;
        }

        // Fensteraufbau: umlaufender Rahmen und Glasscheibe, beide mit Kollision, mittig in der Laibung.
        void AddWindow(GameObject root, PlanOpening opening, FloorPlanState plan)
        {
            var wall = plan.walls.Single(value => value.id == opening.wallId);
            float depth = Mathf.Clamp(wall.thickness * .6f, Mathf.Min(.04f, wall.thickness), wall.thickness);
            float bar = Mathf.Min(.06f, opening.width / 4, opening.height / 4);
            var none = Array.Empty<PlanWall>();
            List<Vector2> Slice(float from, float to, float thickness) => FloorPlanGeometry.WallSliceOutline(wall, from, to, none, thickness);
            var frame = new List<WallBody>
            {
                new(Slice(opening.start, opening.start + bar, depth), opening.sill, opening.Top),
                new(Slice(opening.End - bar, opening.End, depth), opening.sill, opening.Top),
                new(Slice(opening.start + bar, opening.End - bar, depth), opening.sill, opening.sill + bar),
                new(Slice(opening.start + bar, opening.End - bar, depth), opening.Top - bar, opening.Top)
            };
            AddPart(root, "Fensterrahmen · " + opening.id, opening.id, plan.revision, FloorPartKind.WindowFrame, frame, windowFrameMaterial);
            AddPart(root, "Fensterglas · " + opening.id, opening.id + "/glas", plan.revision, FloorPartKind.WindowGlass,
                Slice(opening.start + bar, opening.End - bar, .012f), opening.sill + bar, opening.Top - bar, windowGlassMaterial);
        }

        static void DisposeOutput(GameObject output)
        {
            if (!output) return;
            output.SetActive(false);
            foreach (var part in output.GetComponentsInChildren<GeneratedFloorPart>(true)) part.ReleaseMesh();
            if (Application.isPlaying) Destroy(output); else DestroyImmediate(output);
        }
        void OnDestroy() => DisposeOutput(Output);
    }
}
