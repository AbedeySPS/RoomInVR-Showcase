using System;
using System.Linq;
using RoomInVR.Generation;
using RoomInVR.Placement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace RoomInVR.Surfaces
{
    /// <summary>
    /// Pulls the top edge of an outer wall into the room to make a roof slope (Dachschräge).
    /// After <see cref="Begin"/> (room menu) the right ray picks a wall the same way the brush does
    /// (<see cref="SurfaceRay"/>); a line shows where the wall would start to lean (Kniestock).
    /// Hold the trigger and move the controller: towards you pulls the top edge in, up/down moves the knee line.
    /// Both snap to the furniture grid while it is switched on. Releasing keeps the slope and removes wall furniture
    /// hanging in the sloped part; B cancels the pull, or ends the tool. Pulling back to 0 makes the wall upright again.
    /// Painting, furniture placement and this tool exclude each other.
    /// </summary>
    public class RoofSlopeTool : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Empty = found in the scene or added next to this tool.")]
        [SerializeField] RoofSlopes slopes;
        [Tooltip("Empty = the XR Origin's 'Right Controller'.")]
        [SerializeField] Transform rayOrigin;
        [Tooltip("Optional sound when a slope is set.")]
        [SerializeField] AudioClip slopeSound;

        [Header("Input")]
        [SerializeField] InputActionProperty dragAction =
            new(new InputAction("Pull Roof Slope", InputActionType.Button, "<XRController>{RightHand}/triggerPressed"));
        [SerializeField] InputActionProperty stopAction =
            new(new InputAction("Stop Roof Slope", InputActionType.Button, "<XRController>{RightHand}/secondaryButton"));

        [Header("Gesture")]
        [Tooltip("How far the top edge moves into the room per meter the controller moves towards you.")]
        [SerializeField, Min(.1f)] float insetPerMeter = 3f;
        [Tooltip("How far the knee line moves per meter the controller moves up or down.")]
        [SerializeField, Min(.1f)] float kneePerMeter = 2f;
        [Tooltip("Furthest the top edge can be pulled into the room (meters).")]
        [SerializeField, Min(.1f)] float maxInset = 3f;
        [Tooltip("The leaning part keeps at least this height (meters).")]
        [SerializeField, Min(.05f)] float minSlopeHeight = .3f;
        [Tooltip("Step (meters) while the grid is off, so the wall is not rebuilt for every tiny movement.")]
        [SerializeField, Min(.001f)] float freeStep = .01f;
        [SerializeField] float maxRayDistance = 15f;
        [SerializeField] LayerMask surfaceLayers = Physics.DefaultRaycastLayers;

        [Header("Look and feel")]
        [SerializeField] Color lineColor = new(.93f, .55f, .36f, .95f);
        [SerializeField] Color gridColor = new(1f, .97f, .92f, .35f);
        [SerializeField, Min(.001f)] float lineWidth = .012f;
        [Tooltip("Controller vibration for every grid step while pulling (0 = off).")]
        [SerializeField, Range(0f, 1f)] float stepHapticStrength = .15f;

        /// <summary>Raised when the tool turns on/off, the wall under the ray changes or the values change.</summary>
        public event Action Changed;

        public bool IsActive { get; private set; }
        public bool IsDragging => dragged != null;
        /// <summary>Whether the ray points at (or the user pulls) an outer wall; <see cref="ShownSlope"/> then holds its values.</summary>
        public bool HasWall => Target != null;
        /// <summary>Knee height and inset of the wall under the ray (a preview of the knee line before pulling).</summary>
        public WallSlope ShownSlope { get; private set; }
        /// <summary>True while the ray points at a wall that cannot lean (inner, curved or very low walls).</summary>
        public bool PointsAtOtherWall { get; private set; }

        RoofSlopeGeometry.OuterWall hovered, dragged;
        RoofSlopeGeometry.OuterWall Target => dragged ?? hovered;
        SurfacePainter painter;
        FurniturePlacementController placement;
        RoomLayout layout;
        PlacementGridVisual grid;
        LineRenderer kneeLine, topLine;
        Material lineMaterial;
        Vector3 dragStart;
        WallSlope dragBase, beforeDrag, lastTried;
        float pointedAt; // meters along the wall where the ray hit

        float GridSize => placement ? placement.GridSize : .1f;
        bool GridOn => !placement || placement.GridEnabled;

        void Awake()
        {
            if (!slopes) slopes = FindAnyObjectByType<RoofSlopes>();
            if (!slopes) slopes = gameObject.AddComponent<RoofSlopes>();
            painter = FindAnyObjectByType<SurfacePainter>();
            placement = FindAnyObjectByType<FurniturePlacementController>();
            layout = FindAnyObjectByType<RoomLayout>();
            grid = new PlacementGridVisual(GridSize, gridColor);
            lineMaterial = PlacementGhost.CreateMaterial(lineColor);
            lineMaterial.name = "Roof Slope Line (Runtime)";
            kneeLine = CreateLine("Roof Slope Knee Line");
            topLine = CreateLine("Roof Slope Top Line");
        }

        void OnDestroy()
        {
            grid?.Destroy();
            if (lineMaterial) Destroy(lineMaterial);
        }

        void OnEnable()
        {
            SetEnabled(dragAction, true);
            SetEnabled(stopAction, true);
            if (painter) painter.PaintingChanged += OnPaintingChanged;
            if (placement) placement.PlacementStarted += OnPlacementStarted;
        }

        void OnDisable()
        {
            Stop();
            SetEnabled(dragAction, false);
            SetEnabled(stopAction, false);
            if (painter) painter.PaintingChanged -= OnPaintingChanged;
            if (placement) placement.PlacementStarted -= OnPlacementStarted;
        }

        public void Begin()
        {
            if (!rayOrigin) rayOrigin = XRRigLookup.FindController(right: true);
            if (painter) painter.Stop();
            if (placement) placement.CancelPlacement();
            if (IsActive) return;
            IsActive = true;
            Changed?.Invoke();
        }

        public void Stop()
        {
            if (!IsActive) return;
            if (dragged != null) CancelDrag();
            IsActive = false;
            hovered = null;
            PointsAtOtherWall = false;
            HideGuides();
            Changed?.Invoke();
        }

        void OnPaintingChanged()
        {
            if (painter && painter.CurrentFinish) Stop();
        }

        void OnPlacementStarted(FurnitureItem _) => Stop();

        void Update()
        {
            if (!IsActive || !rayOrigin) return;
            if (WasPressed(stopAction))
            {
                if (dragged != null) CancelDrag();
                else Stop();
                return;
            }
            if (dragged != null)
            {
                if (IsPressed(dragAction)) Drag();
                else EndDrag();
                return;
            }
            UpdateHover();
            if (hovered != null && WasPressed(dragAction)) BeginDrag();
        }

        // ---------------------------------------------------------------- pointing

        void UpdateHover()
        {
            var ray = new Ray(rayOrigin.position, rayOrigin.forward);
            RoofSlopeGeometry.OuterWall wall = null;
            bool otherWall = false;
            if (SurfaceRay.TryFind(ray, maxRayDistance, surfaceLayers, out RaycastHit hit, out var surface) && surface.Kind == SurfaceKind.Wall)
            {
                if (slopes.TryGetOuterWall(surface.GetComponent<GeneratedFloorPart>(), out wall) && wall.Top - wall.Bottom >= minSlopeHeight + .05f)
                    pointedAt = Mathf.Clamp(wall.U(hit.point), 0, wall.Length);
                else
                {
                    wall = null;
                    otherWall = true;
                }
            }

            bool changed = !SameWall(wall, hovered) || otherWall != PointsAtOtherWall;
            hovered = wall;
            PointsAtOtherWall = otherWall;
            if (hovered != null)
            {
                // A sloped wall shows its slope; an upright one previews the knee line at the pointed height.
                var current = slopes.Get(hovered.Wall.id);
                var shown = current.IsSloped ? current : new WallSlope(ClampKnee(hovered, Snap(hit.point.y)), 0);
                if (!shown.SameAs(ShownSlope)) changed = true;
                ShownSlope = shown;
                ShowGuides(hovered, ShownSlope);
            }
            else HideGuides();
            if (changed) Changed?.Invoke();
        }

        // ---------------------------------------------------------------- pulling

        void BeginDrag()
        {
            dragged = hovered;
            dragStart = rayOrigin.position;
            beforeDrag = slopes.Get(dragged.Wall.id);
            dragBase = ShownSlope;
            lastTried = beforeDrag.IsSloped ? beforeDrag : new WallSlope(dragBase.Knee, 0);
            Changed?.Invoke();
        }

        void Drag()
        {
            Vector3 moved = rayOrigin.position - dragStart;
            float inset = Mathf.Clamp(Snap(dragBase.Inset + Vector3.Dot(moved, dragged.Inward3) * insetPerMeter), 0, maxInset);
            float knee = ClampKnee(dragged, Snap(dragBase.Knee + moved.y * kneePerMeter));
            var next = new WallSlope(knee, inset < WallSlope.MinInset ? 0 : inset);
            if (!next.SameAs(lastTried))
            {
                lastTried = next;
                // Without a slope there is nothing to rebuild; the knee line still follows.
                bool applied = next.IsSloped || slopes.Get(dragged.Wall.id).IsSloped
                    ? slopes.Set(dragged.Wall.id, next)
                    : true;
                if (applied)
                {
                    ShownSlope = next;
                    PlayStepHaptic();
                    Changed?.Invoke();
                }
            }
            ShowGuides(dragged, ShownSlope);
        }

        void EndDrag()
        {
            var wall = dragged;
            dragged = null;
            var slope = slopes.Get(wall.Wall.id);
            if (slope.IsSloped)
            {
                RemoveWallFurnitureInSlope(wall, slope);
                if (slopeSound) AudioSource.PlayClipAtPoint(slopeSound, wall.Point(pointedAt, wall.HalfThickness, slope.Knee));
            }
            Changed?.Invoke();
        }

        void CancelDrag()
        {
            var wall = dragged;
            dragged = null;
            slopes.Set(wall.Wall.id, beforeDrag);
            ShownSlope = beforeDrag.IsSloped ? beforeDrag : dragBase;
            Changed?.Invoke();
        }

        /// <summary>Wall furniture (cabinets, shelves, ...) that hangs in the leaning part of the wall can no longer stay there.</summary>
        void RemoveWallFurnitureInSlope(RoofSlopeGeometry.OuterWall wall, WallSlope slope)
        {
            var plan = slopes.Plan;
            if (plan == null) return;
            var dormers = RoofSlopeGeometry.UprightColumns(wall.Wall, plan, slope.Knee);
            foreach (var furniture in PlaceableFurniture.All.ToArray())
            {
                if (!furniture || !furniture.Item || furniture.Item.Mount != FurnitureMount.Wall) continue;
                if (!TryGetBounds(furniture, out Bounds bounds) || bounds.max.y <= slope.Knee + .01f) continue;

                float alongMin = float.MaxValue, alongMax = float.MinValue, fromWall = float.MaxValue;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    float along = wall.U(corner);
                    alongMin = Mathf.Min(alongMin, along);
                    alongMax = Mathf.Max(alongMax, along);
                    fromWall = Mathf.Min(fromWall, wall.N(corner));
                }
                bool onThisWall = fromWall < wall.HalfThickness + .15f && fromWall > -wall.HalfThickness &&
                                  alongMax > 0 && alongMin < wall.Length;
                if (!onThisWall) continue;
                if (dormers.Any(dormer => alongMin >= dormer.x - .01f && alongMax <= dormer.y + .01f)) continue; // hangs in a dormer

                if (layout) layout.Remove(furniture);
                else Destroy(furniture.gameObject);
            }
        }

        static bool TryGetBounds(PlaceableFurniture furniture, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var part in furniture.Colliders ?? Array.Empty<Collider>())
            {
                if (!part || !part.enabled) continue;
                if (found) bounds.Encapsulate(part.bounds);
                else { bounds = part.bounds; found = true; }
            }
            return found;
        }

        // ---------------------------------------------------------------- guides

        void ShowGuides(RoofSlopeGeometry.OuterWall wall, WallSlope slope)
        {
            float face = wall.HalfThickness + .004f; // just in front of the wall
            SetLine(kneeLine, wall.Point(0, face, slope.Knee), wall.Point(wall.Length, face, slope.Knee));
            if (slope.IsSloped)
            {
                float top = wall.Top - lineWidth;
                SetLine(topLine, wall.Point(0, face + slope.Inset, top), wall.Point(wall.Length, face + slope.Inset, top));
            }
            else topLine.gameObject.SetActive(false);

            if (GridOn)
            {
                // Same grid as for furniture on a wall, here in the plane of the wall around the knee line.
                Vector3 origin = layout ? layout.transform.position : Vector3.zero;
                var frame = SnapFrame.Wall(Quaternion.LookRotation(-wall.Inward3), origin);
                grid.Show(frame, wall.Point(pointedAt, wall.HalfThickness, slope.Knee), new Vector2(.6f, .6f), onWall: true);
            }
            else grid.Hide();
        }

        void HideGuides()
        {
            if (kneeLine) kneeLine.gameObject.SetActive(false);
            if (topLine) topLine.gameObject.SetActive(false);
            grid?.Hide();
        }

        LineRenderer CreateLine(string lineName)
        {
            var go = new GameObject(lineName) { layer = 2 }; // Ignore Raycast
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = lineWidth;
            line.numCapVertices = 2;
            line.sharedMaterial = lineMaterial;
            line.startColor = line.endColor = lineColor;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            go.SetActive(false);
            return line;
        }

        static void SetLine(LineRenderer line, Vector3 from, Vector3 to)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            if (!line.gameObject.activeSelf) line.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Rounds a length to the furniture grid (heights measured from the floor), or to <see cref="freeStep"/> without it.</summary>
        float Snap(float meters)
        {
            float step = GridOn ? GridSize : freeStep;
            return Mathf.Round(meters / step) * step;
        }

        float ClampKnee(RoofSlopeGeometry.OuterWall wall, float knee) => Mathf.Clamp(knee, wall.Bottom, wall.Top - minSlopeHeight);

        static bool SameWall(RoofSlopeGeometry.OuterWall a, RoofSlopeGeometry.OuterWall b) => a?.Wall.id == b?.Wall.id;

        void PlayStepHaptic()
        {
            if (stepHapticStrength <= 0f) return;
            var haptics = rayOrigin.GetComponentInParent<HapticImpulsePlayer>();
            if (haptics) haptics.SendHapticImpulse(stepHapticStrength, .03f);
        }

        static bool IsPressed(InputActionProperty property) =>
            property.action != null && property.action.IsPressed();

        static bool WasPressed(InputActionProperty property) =>
            property.action != null && property.action.WasPressedThisFrame();

        static void SetEnabled(InputActionProperty property, bool enabled)
        {
            // Actions from a shared asset (references) are managed by the Input Action Manager.
            if (property.action == null || property.reference != null) return;
            if (enabled) property.action.Enable();
            else property.action.Disable();
        }
    }
}
