using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Handles the VR interaction for placing furniture on the floor or, for wall furniture
    /// (<see cref="FurnitureMount.Wall"/>), on a wall:
    /// <list type="bullet">
    /// <item>New furniture: <see cref="BeginPlacement"/> (called by the catalog menu) shows a ghost at the
    /// spot the right controller points at. Trigger places, B cancels.</item>
    /// <item>Existing furniture: grab it with the grip, point to the new spot, release the grip.
    /// B deletes the piece you hold.</item>
    /// <item>X / Y on the left controller rotate floor furniture (right A stays free for jumping):
    /// in steps with the grid on, freely while held with the grid off.
    /// Wall furniture always turns its back to the wall.</item>
    /// <item>Placement aids (see <see cref="PlacementSnapping"/>): the grid snaps edges to a grid, the magnet
    /// pulls furniture flush and parallel against close walls and neighbors.</item>
    /// </list>
    /// Room state changes go through <see cref="RoomLayout"/>.
    /// </summary>
    public class FurniturePlacementController : MonoBehaviour
    {
        enum Mode { Idle, PlacingNew, Moving }

        [Header("References")]
        [SerializeField] RoomLayout layout;
        [Tooltip("Ray used to place new furniture. Empty = the XR Origin's 'Right Controller'.")]
        [SerializeField] Transform rayOrigin;
        [SerializeField] Material validGhostMaterial;
        [SerializeField] Material invalidGhostMaterial;
        [Tooltip("Optional sound when furniture is placed and its catalog item has no own sound.")]
        [SerializeField] AudioClip placeSound;
        [Tooltip("Optional sound when the magnet pulls furniture against a wall or neighbor.")]
        [SerializeField] AudioClip magnetSound;
        [Tooltip("Controller vibration when the magnet engages (0 = off).")]
        [SerializeField, Range(0f, 1f)] float magnetHapticStrength = 0.3f;
        [Tooltip("The magnet has to hold this long (seconds) before click and vibration play, " +
                 "so quickly passing a wall stays silent.")]
        [SerializeField, Range(0.01f, 0.3f)] float magnetFeedbackDelay = 0.06f;

        [Header("Input")]
        [SerializeField] InputActionProperty placeAction =
            new(new InputAction("Place", InputActionType.Button, "<XRController>{RightHand}/triggerPressed"));
        [SerializeField] InputActionProperty rotateLeftAction =
            new(new InputAction("Rotate Left", InputActionType.Button, "<XRController>{LeftHand}/primaryButton"));
        [SerializeField] InputActionProperty rotateRightAction =
            new(new InputAction("Rotate Right", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton"));
        [SerializeField] InputActionProperty cancelAction =
            new(new InputAction("Cancel / Delete", InputActionType.Button, "<XRController>{RightHand}/secondaryButton"));

        [Header("Placement Rules")]
        [SerializeField] float maxRayDistance = 15f;
        [Tooltip("Steepest surface (degrees) that still counts as floor.")]
        [SerializeField, Range(0f, 45f)] float maxFloorSlope = 10f;
        [Tooltip("Largest tilt from vertical (degrees) that still counts as wall.")]
        [SerializeField, Range(0f, 45f)] float maxWallTilt = 10f;
        [Tooltip("With the grid on, X / Y rotate by this angle (snapped to the room axes).")]
        [SerializeField] float rotationStep = 45f;
        [Tooltip("With the grid off, holding X / Y rotates freely at this speed (degrees per second).")]
        [SerializeField] float freeRotationSpeed = 60f;
        [Tooltip("New furniture starts at a multiple of this angle (room axes), with its front towards you.")]
        [SerializeField] float startAngleStep = 90f;
        [Tooltip("How much furniture may touch other objects (meters) before the spot counts as blocked.")]
        [SerializeField] float collisionTolerance = 0.02f;
        [Tooltip("Stay in placement mode after placing, to place several of the same item.")]
        [SerializeField] bool keepPlacingAfterPlace;
        [Tooltip("Only colliders with a FloorSurface component count as floor.")]
        [SerializeField] bool onlyMarkedFloors;
        [SerializeField] LayerMask surfaceLayers = Physics.DefaultRaycastLayers;
        [SerializeField] LayerMask obstacleLayers = Physics.DefaultRaycastLayers;

        [Header("Placement Aids (switchable in the catalog menu)")]
        [Tooltip("Edges snap to a grid and X / Y rotate in steps. Off = free position and rotation.")]
        [SerializeField] bool gridEnabled = true;
        [Tooltip("Furniture is pulled flush against close walls and neighbors and turns parallel to them.")]
        [SerializeField] bool magnetEnabled = true;
        [SerializeField] PlacementSnapping snapping = new();
        [SerializeField] Color gridColor = new(1f, 0.97f, 0.92f, 0.35f);

        public event Action<FurnitureItem> PlacementStarted;
        public event Action PlacementEnded;
        /// <summary>Raised when the grid or the magnet is switched on or off.</summary>
        public event Action PlacementAidsChanged;

        /// <summary>The catalog item currently being placed, or null.</summary>
        public FurnitureItem CurrentItem => mode == Mode.PlacingNew ? pendingItem : null;
        public bool IsBusy => mode != Mode.Idle;

        public bool GridEnabled
        {
            get => gridEnabled;
            set => SetPlacementAid(ref gridEnabled, value);
        }

        /// <summary>Cell size of the grid (meters); other tools (e.g. the roof slope) snap to the same grid.</summary>
        public float GridSize => snapping.GridSize;

        public bool MagnetEnabled
        {
            get => magnetEnabled;
            set => SetPlacementAid(ref magnetEnabled, value);
        }

        void SetPlacementAid(ref bool field, bool value)
        {
            if (field == value) return;
            field = value;
            PlacementAidsChanged?.Invoke();
        }

        Mode mode;
        FurnitureItem pendingItem;
        PlaceableFurniture moving;
        Transform activeRayOrigin;
        PlacementGhost ghost;
        PlacementGridVisual grid;
        Bounds placementBounds;
        FurnitureMount mount;
        Quaternion baseRotation;
        float yaw;                  // rotation chosen by the user
        bool hasTarget, targetValid;
        Vector3 targetPosition;
        float targetYaw;            // rotation the furniture gets (may be turned by a wall or the magnet)
        float magnetHoldTime;       // how long the magnet has held without a break (for the feedback delay)

        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Collider[] overlaps = new Collider[32];

        void Awake()
        {
            if (!layout) layout = FindAnyObjectByType<RoomLayout>();
            if (!layout) layout = gameObject.AddComponent<RoomLayout>();
            if (!rayOrigin) rayOrigin = XRRigLookup.FindController(right: true);
            if (!rayOrigin) Debug.LogWarning("[Placement] No ray origin found. Assign 'Ray Origin' (right controller).", this);
            if (!validGhostMaterial) validGhostMaterial = PlacementGhost.CreateMaterial(new Color(0.25f, 0.9f, 0.45f, 0.45f));
            if (!invalidGhostMaterial) invalidGhostMaterial = PlacementGhost.CreateMaterial(new Color(1f, 0.25f, 0.25f, 0.45f));
            grid = new PlacementGridVisual(snapping.GridSize, gridColor);
        }

        void OnDestroy() => grid?.Destroy();

        void OnEnable()
        {
            SetEnabled(placeAction, true);
            SetEnabled(rotateLeftAction, true);
            SetEnabled(rotateRightAction, true);
            SetEnabled(cancelAction, true);
            PlaceableFurniture.GrabStarted += OnGrabStarted;
            PlaceableFurniture.GrabEnded += OnGrabEnded;
        }

        void OnDisable()
        {
            EndMode();
            SetEnabled(placeAction, false);
            SetEnabled(rotateLeftAction, false);
            SetEnabled(rotateRightAction, false);
            SetEnabled(cancelAction, false);
            PlaceableFurniture.GrabStarted -= OnGrabStarted;
            PlaceableFurniture.GrabEnded -= OnGrabEnded;
        }

        // ---------------------------------------------------------------- public API

        /// <summary>Starts placing a new piece of furniture from the catalog.</summary>
        public void BeginPlacement(FurnitureItem item)
        {
            if (item == null || !item.IsValid) return;
            EndMode();
            if (!rayOrigin) rayOrigin = XRRigLookup.FindController(right: true);
            if (!rayOrigin) return;

            var prefab = item.Prefab;
            pendingItem = item;
            mount = item.Mount;
            baseRotation = item.BaseRotation;
            placementBounds = item.PlacementBounds;
            activeRayOrigin = rayOrigin;
            yaw = layout.SnapYaw(FacingYaw(activeRayOrigin), startAngleStep);
            ghost = PlacementGhost.Create(prefab, item.SpawnScale, validGhostMaterial, invalidGhostMaterial);
            ghost.SetVisible(false);
            mode = Mode.PlacingNew;
            PlacementStarted?.Invoke(item);
        }

        public void CancelPlacement() => EndMode();

        // ---------------------------------------------------------------- moving existing furniture

        void OnGrabStarted(PlaceableFurniture furniture, IXRSelectInteractor interactor)
        {
            if (mode == Mode.Moving) return; // already moving something with the other hand
            EndMode();

            FurniturePopIn.Complete(furniture.transform); // measure it at its real size
            moving = furniture;
            mount = furniture.Item ? furniture.Item.Mount : FurnitureMount.Floor;
            activeRayOrigin = RayOriginOf(interactor);
            baseRotation = furniture.BaseRotation;
            yaw = furniture.Yaw;
            placementBounds = furniture.PlacementBounds;
            ghost = PlacementGhost.Create(furniture.gameObject, furniture.transform.lossyScale, validGhostMaterial, invalidGhostMaterial);
            ghost.SetVisible(false);
            furniture.SetVisible(false);
            mode = Mode.Moving;
            PlacementStarted?.Invoke(furniture.Item);
        }

        void OnGrabEnded(PlaceableFurniture furniture, IXRSelectInteractor interactor, bool canceled)
        {
            if (mode != Mode.Moving || furniture != moving) return;
            bool move = !canceled && hasTarget && targetValid;
            if (move) layout.Move(furniture, targetPosition, targetYaw);
            EndMode(); // invalid spot: furniture stays where it was
            if (move) PlayPlacedFeedback(furniture, startFactor: 0.85f);
        }

        // ---------------------------------------------------------------- per frame

        void Update()
        {
            if (mode == Mode.Idle) return;
            if ((mode == Mode.Moving && !moving) || !activeRayOrigin) { EndMode(); return; }

            HandleRotationInput();
            UpdateTarget();

            if (WasPressed(cancelAction))
            {
                if (mode == Mode.Moving) DeleteMovingFurniture();
                else EndMode();
                return;
            }

            if (mode == Mode.PlacingNew && WasPressed(placeAction) && hasTarget && targetValid)
            {
                var placed = layout.Spawn(pendingItem, targetPosition, targetYaw);
                if (placed) PlayPlacedFeedback(placed, startFactor: 0f);
                if (!keepPlacingAfterPlace) EndMode();
            }
        }

        /// <summary>Grid on: X / Y turn in steps along the room axes. Grid off: holding X / Y turns freely.</summary>
        void HandleRotationInput()
        {
            if (mount == FurnitureMount.Wall) return; // wall furniture always faces away from the wall

            if (gridEnabled)
            {
                if (WasPressed(rotateLeftAction)) yaw = layout.SnapYaw(yaw - rotationStep, rotationStep);
                if (WasPressed(rotateRightAction)) yaw = layout.SnapYaw(yaw + rotationStep, rotationStep);
                return;
            }

            float direction = (IsPressed(rotateRightAction) ? 1f : 0f) - (IsPressed(rotateLeftAction) ? 1f : 0f);
            yaw = Mathf.Repeat(yaw + direction * freeRotationSpeed * Time.deltaTime, 360f);
        }

        void UpdateTarget()
        {
            var ray = new Ray(activeRayOrigin.position, activeRayOrigin.forward);
            hasTarget = TryFindSurface(ray, out RaycastHit surface) && !PlacementRayBlockers.IsBlocked(ray, surface.distance);
            ghost.SetVisible(hasTarget);
            if (!hasTarget) { grid.Hide(); magnetHoldTime = 0f; return; }

            bool onWall = mount == FurnitureMount.Wall;
            // The point of the furniture that touches the surface:
            // bottom center on the floor, back center on a wall, top center on the ceiling.
            Vector3 contact = mount switch
            {
                FurnitureMount.Wall => new Vector3(placementBounds.center.x, placementBounds.center.y, placementBounds.max.z),
                FurnitureMount.Ceiling => new Vector3(placementBounds.center.x, placementBounds.max.y, placementBounds.center.z),
                _ => new Vector3(placementBounds.center.x, placementBounds.min.y, placementBounds.center.z),
            };
            Vector3 PositionFor(float furnitureYaw) => surface.point - Quaternion.Euler(0f, furnitureYaw, 0f) * contact;

            targetYaw = onWall ? WallYaw(surface.normal) : yaw;
            targetPosition = PositionFor(targetYaw);
            Quaternion frameRotation = onWall ? Quaternion.Euler(0f, targetYaw, 0f) : layout.RoomRotation;

            // The magnet turns floor furniture parallel to a close wall or neighbor (also when it is slanted).
            if (magnetEnabled && !onWall && snapping.TryAlignToNearestWall(targetPosition, targetYaw, placementBounds,
                    obstacleLayers, IsNoSnapTarget, IsUpright, out float alignedYaw, out Quaternion wallRotation))
            {
                targetYaw = alignedYaw;
                targetPosition = PositionFor(targetYaw);
                frameRotation = wallRotation;
            }

            Quaternion rotation = Quaternion.Euler(0f, targetYaw, 0f);
            Vector3 origin = layout.transform.position;
            var frame = onWall ? SnapFrame.Wall(frameRotation, origin) : SnapFrame.Floor(frameRotation, origin);
            targetPosition = snapping.Snap(targetPosition, rotation, placementBounds, frame,
                gridEnabled, magnetEnabled, collisionTolerance, obstacleLayers, IsNoSnapTarget, out bool magnetized);

            UpdateMagnetFeedback(magnetized);

            if (gridEnabled) grid.Show(frame, targetPosition + rotation * contact, GridPatchSize(onWall), onWall);
            else grid.Hide();

            targetValid = IsSpaceFree(targetPosition, rotation, surface.collider);
            ghost.SetPose(targetPosition, rotation * baseRotation);
            ghost.SetValid(targetValid);
        }

        Vector2 GridPatchSize(bool onWall)
        {
            Vector3 size = placementBounds.size;
            if (onWall) return new Vector2(size.x, size.y);
            float footprint = Mathf.Max(size.x, size.z); // big enough for 45° turns as well
            return new Vector2(footprint, footprint);
        }

        bool TryFindSurface(Ray ray, out RaycastHit surface)
        {
            surface = default;
            int count = Physics.RaycastNonAlloc(ray, hits, maxRayDistance, surfaceLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, 0, count, RaycastHitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                var col = hits[i].collider;
                if (IsMovingFurniture(col) || col.GetComponentInParent<XROrigin>()) continue;
                if (col.GetComponentInParent<PlaceableFurniture>()) return false; // pointing at other furniture
                if (!FitsMount(hits[i].normal)) return false;                      // e.g. a wall for floor furniture
                if (mount == FurnitureMount.Floor && onlyMarkedFloors && !col.GetComponentInParent<FloorSurface>()) return false;
                surface = hits[i];
                return true;
            }
            return false;
        }

        bool FitsMount(Vector3 normal) => mount switch
        {
            FurnitureMount.Wall => IsUpright(normal),
            FurnitureMount.Ceiling => Vector3.Angle(normal, Vector3.down) <= maxFloorSlope,
            _ => Vector3.Angle(normal, Vector3.up) <= maxFloorSlope,
        };

        /// <summary>Whether a surface with this normal counts as wall.</summary>
        bool IsUpright(Vector3 normal) => Mathf.Abs(Vector3.Angle(normal, Vector3.up) - 90f) <= maxWallTilt;

        bool IsSpaceFree(Vector3 position, Quaternion yawRotation, Collider surface)
        {
            Vector3 center = position + yawRotation * placementBounds.center + Vector3.up * collisionTolerance;
            Vector3 halfExtents = Vector3.Max(placementBounds.extents - Vector3.one * collisionTolerance, Vector3.one * 0.001f);
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, overlaps, yawRotation, obstacleLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (overlaps[i] == surface || IsMovingFurniture(overlaps[i])) continue;
                return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Plays the magnet feedback once, after the magnet has held for <see cref="magnetFeedbackDelay"/>.</summary>
        void UpdateMagnetFeedback(bool magnetized)
        {
            if (!magnetized) { magnetHoldTime = 0f; return; }

            float before = magnetHoldTime;
            magnetHoldTime += Time.deltaTime;
            if (before < magnetFeedbackDelay && magnetHoldTime >= magnetFeedbackDelay)
                PlayMagnetFeedback(targetPosition);
        }

        /// <summary>A click and a short vibration of the pointing controller, so snapping can be felt.</summary>
        void PlayMagnetFeedback(Vector3 position)
        {
            if (magnetSound) AudioSource.PlayClipAtPoint(magnetSound, position);
            var haptics = activeRayOrigin.GetComponentInParent<HapticImpulsePlayer>();
            if (haptics && magnetHapticStrength > 0f) haptics.SendHapticImpulse(magnetHapticStrength, 0.04f);
        }

        void PlayPlacedFeedback(PlaceableFurniture furniture, float startFactor)
        {
            FurniturePopIn.Play(furniture.transform, startFactor);
            var sound = furniture.Item && furniture.Item.PlaceSound ? furniture.Item.PlaceSound : placeSound;
            if (sound) AudioSource.PlayClipAtPoint(sound, furniture.transform.position);
        }

        void DeleteMovingFurniture()
        {
            var furniture = moving;
            moving = null; // so EndMode does not show it again
            EndMode();
            layout.Remove(furniture);
        }

        void EndMode()
        {
            if (mode == Mode.Idle) return;
            ghost?.Destroy();
            ghost = null;
            grid.Hide();
            if (moving) moving.SetVisible(true);
            moving = null;
            pendingItem = null;
            activeRayOrigin = null;
            hasTarget = targetValid = false;
            magnetHoldTime = 0f;
            mode = Mode.Idle;
            PlacementEnded?.Invoke();
        }

        bool IsMovingFurniture(Collider col) => moving && col.transform.IsChildOf(moving.transform);

        /// <summary>Furniture does not dock to itself or to the player.</summary>
        bool IsNoSnapTarget(Collider col) => IsMovingFurniture(col) || col.GetComponentInParent<XROrigin>();

        static Transform RayOriginOf(IXRSelectInteractor interactor)
        {
            if (interactor is ICurveInteractionDataProvider curve && curve.curveOrigin) return curve.curveOrigin;
            return interactor.transform;
        }

        /// <summary>Yaw that makes the model's front face the user exactly (before snapping to the room axes).</summary>
        static float FacingYaw(Transform origin)
        {
            Vector3 forward = Vector3.ProjectOnPlane(origin.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) return 0f;
            float towardsUser = Quaternion.LookRotation(forward).eulerAngles.y + 180f;
            return Mathf.Repeat(towardsUser - FurnitureFacing.FrontYaw, 360f);
        }

        /// <summary>Yaw that turns the model's back to the wall, so its front faces into the room.</summary>
        static float WallYaw(Vector3 wallNormal)
        {
            Vector3 outwards = Vector3.ProjectOnPlane(wallNormal, Vector3.up);
            return Mathf.Repeat(Quaternion.LookRotation(outwards).eulerAngles.y - FurnitureFacing.FrontYaw, 360f);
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

        sealed class RaycastHitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly RaycastHitDistanceComparer Instance = new();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
