using System;
using RoomInVR.Placement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoomInVR.Surfaces
{
    /// <summary>
    /// The brush: after <see cref="Begin"/> (called by the room menu) the surface the right controller
    /// points at shows the finish as a preview; the trigger paints it, B ends painting.
    /// Painting and furniture placement exclude each other.
    /// </summary>
    public class SurfacePainter : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Empty = found in the scene.")]
        [SerializeField] RoomSurfaces surfaces;
        [Tooltip("Empty = the XR Origin's 'Right Controller'.")]
        [SerializeField] Transform rayOrigin;
        [Tooltip("Optional sound when a surface is painted.")]
        [SerializeField] AudioClip paintSound;

        [Header("Input")]
        [SerializeField] InputActionProperty paintAction =
            new(new InputAction("Paint", InputActionType.Button, "<XRController>{RightHand}/triggerPressed"));
        [SerializeField] InputActionProperty stopAction =
            new(new InputAction("Stop Painting", InputActionType.Button, "<XRController>{RightHand}/secondaryButton"));

        [SerializeField] float maxRayDistance = 15f;
        [SerializeField] LayerMask surfaceLayers = Physics.DefaultRaycastLayers;

        public event Action PaintingChanged;

        /// <summary>The finish on the brush, or null when not painting.</summary>
        public SurfaceFinish CurrentFinish { get; private set; }

        /// <summary>
        /// What <see cref="PaintAll"/> paints: the kind of surface painted last with the brush,
        /// before that the finish's default (e.g. floor for parquet).
        /// </summary>
        public SurfaceKind TargetKind { get; private set; }

        FurniturePlacementController placement;
        PaintableSurface hovered;
        int hoveredSlot;

        void Awake()
        {
            if (!surfaces) surfaces = FindAnyObjectByType<RoomSurfaces>();
            placement = FindAnyObjectByType<FurniturePlacementController>();
        }

        void OnEnable()
        {
            SetEnabled(paintAction, true);
            SetEnabled(stopAction, true);
            if (placement) placement.PlacementStarted += OnPlacementStarted;
        }

        void OnDisable()
        {
            Stop();
            SetEnabled(paintAction, false);
            SetEnabled(stopAction, false);
            if (placement) placement.PlacementStarted -= OnPlacementStarted;
        }

        public void Begin(SurfaceFinish finish)
        {
            if (!finish || !finish.IsValid) return;
            if (!rayOrigin) rayOrigin = XRRigLookup.FindController(right: true);
            if (placement) placement.CancelPlacement();
            SetHovered(null, 0);
            CurrentFinish = finish;
            TargetKind = finish.DefaultSurface;
            PaintingChanged?.Invoke();
        }

        public void Stop()
        {
            if (!CurrentFinish) return;
            SetHovered(null, 0);
            CurrentFinish = null;
            PaintingChanged?.Invoke();
        }

        /// <summary>Gives every surface of the <see cref="TargetKind"/> (e.g. all walls) the current finish.</summary>
        public void PaintAll()
        {
            if (!CurrentFinish || !surfaces) return;
            SetHovered(null, 0);
            surfaces.PaintAll(TargetKind, CurrentFinish);
            PlaySound(rayOrigin ? rayOrigin.position : transform.position);
        }

        void OnPlacementStarted(FurnitureItem _) => Stop();

        void Update()
        {
            if (!CurrentFinish || !rayOrigin) return;
            if (WasPressed(stopAction)) { Stop(); return; }

            var ray = new Ray(rayOrigin.position, rayOrigin.forward);
            if (FindSurface(ray, out RaycastHit hit, out var surface)) SetHovered(surface, surface.SlotAt(hit));
            else SetHovered(null, 0);

            if (hovered && WasPressed(paintAction) && surfaces)
            {
                surfaces.Paint(hovered, hoveredSlot, CurrentFinish);
                PlaySound(hit.point);
                if (hovered.Kind != TargetKind)
                {
                    TargetKind = hovered.Kind;
                    PaintingChanged?.Invoke();
                }
            }
        }

        /// <summary>The first thing the ray hits, if it is a surface this finish fits on (and no menu is in front).</summary>
        bool FindSurface(Ray ray, out RaycastHit hit, out PaintableSurface surface) =>
            SurfaceRay.TryFind(ray, maxRayDistance, surfaceLayers, out hit, out surface) && CurrentFinish.CanBeUsedOn(surface.Kind);

        /// <summary>Shows the finish as a live preview on the surface slot the ray points at (e.g. one wall side).</summary>
        void SetHovered(PaintableSurface surface, int slot)
        {
            if (surface == hovered && slot == hoveredSlot) return;
            if (hovered) hovered.EndPreview();
            hovered = surface;
            hoveredSlot = slot;
            if (hovered) hovered.ShowPreview(CurrentFinish, slot);
        }

        void PlaySound(Vector3 position)
        {
            if (paintSound) AudioSource.PlayClipAtPoint(paintSound, position);
        }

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
