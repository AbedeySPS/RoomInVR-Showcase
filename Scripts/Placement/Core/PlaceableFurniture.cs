using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace RoomInVR.Placement
{
    /// <summary>
    /// A piece of furniture standing in the room. Adds a collider and an XR interactable to itself,
    /// so the user can grab it (grip) to move it. It only reports grabs; the actual moving is done
    /// by <see cref="FurniturePlacementController"/>.
    /// You can also add this component to furniture you placed by hand in the editor.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlaceableFurniture : MonoBehaviour
    {
        static readonly List<PlaceableFurniture> all = new();

        /// <summary>All active furniture in the loaded scenes.</summary>
        public static IReadOnlyList<PlaceableFurniture> All => all;

        /// <summary>Raised when an interactor (e.g. controller grip) starts grabbing a piece of furniture.</summary>
        public static event Action<PlaceableFurniture, IXRSelectInteractor> GrabStarted;
        /// <summary>Raised when the grab ends. The bool is true if the grab was canceled (not released by the user).</summary>
        public static event Action<PlaceableFurniture, IXRSelectInteractor, bool> GrabEnded;

        [SerializeField] FurnitureItem item;

        Bounds localBounds;
        Renderer[] renderers;
        XRSimpleInteractable interactable;

        public FurnitureItem Item => item;
        /// <summary>Rotation of the model before yaw is applied (e.g. the prefab root rotation).</summary>
        public Quaternion BaseRotation { get; private set; }
        /// <summary>Rotation around the world up axis, in degrees.</summary>
        public float Yaw { get; private set; }
        public Bounds LocalBounds => localBounds;
        public Bounds PlacementBounds => FurnitureBounds.ToPlacementSpace(localBounds, BaseRotation, transform.lossyScale);
        public Collider[] Colliders { get; private set; }

        void Awake()
        {
            BaseRotation = transform.rotation;
            Yaw = 0f;
            localBounds = FurnitureBounds.CalculateLocal(gameObject);
            renderers = GetComponentsInChildren<Renderer>(true);
            EnsureCollider();
            EnsureInteractable();
        }

        /// <summary>Called by <see cref="RoomLayout"/> right after spawning.</summary>
        public void Initialize(FurnitureItem sourceItem, Quaternion baseRotation, float yaw)
        {
            item = sourceItem;
            BaseRotation = baseRotation;
            Yaw = yaw;
        }

        public void ApplyPose(Vector3 position, float yaw)
        {
            Yaw = yaw;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * BaseRotation);
        }

        /// <summary>Raised when the furniture is hidden (while it is moved) or shown again.</summary>
        public event System.Action<bool> VisibilityChanged;

        public void SetVisible(bool visible)
        {
            foreach (var r in renderers)
                if (r) r.enabled = visible;
            VisibilityChanged?.Invoke(visible);
        }

        void OnEnable()
        {
            all.Add(this);
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
            all.Remove(this);
            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
        }

        void OnSelectEntered(SelectEnterEventArgs args) => GrabStarted?.Invoke(this, args.interactorObject);
        void OnSelectExited(SelectExitEventArgs args) => GrabEnded?.Invoke(this, args.interactorObject, args.isCanceled);

        void EnsureCollider()
        {
            Colliders = GetComponentsInChildren<Collider>(true);
            if (Colliders.Length == 0)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = localBounds.center;
                box.size = localBounds.size;
                Colliders = new Collider[] { box };
            }

            // A kinematic rigidbody keeps moving colliders cheap for the physics engine.
            if (!TryGetComponent(out Rigidbody body))
            {
                body = gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        void EnsureInteractable()
        {
            // Must be added after the collider: interactables collect their colliders in Awake.
            if (!TryGetComponent(out interactable))
                interactable = gameObject.AddComponent<XRSimpleInteractable>();
        }
    }
}
