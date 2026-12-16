using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace RoomInVR.Placement
{
    /// <summary>
    /// A world-space UI panel that floats above a hand (the left controller by default),
    /// always faces the user and can be shown/hidden with a controller button.
    /// It also blocks the placement ray, so clicking the menu never places furniture behind it.
    /// Knows nothing about furniture; the content lives on the panel (e.g. <see cref="FurnitureCatalogMenu"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public class HandMenuPanel : MonoBehaviour, IPlacementRayBlocker
    {
        [Tooltip("The world-space canvas that is moved and shown/hidden.")]
        [SerializeField] RectTransform panel;
        [Tooltip("The panel floats above this transform. Empty = the XR Origin's 'Left Controller'.")]
        [SerializeField] Transform anchor;
        [SerializeField] InputActionProperty toggleAction =
            new(new InputAction("Toggle Menu", InputActionType.Button, "<XRController>{LeftHand}/menuButton"));
        [Tooltip("Optional button on the panel that hides it (the menu button shows it again).")]
        [SerializeField] Button closeButton;

        [SerializeField] bool visibleOnStart = true;
        [Tooltip("World space offset from the anchor.")]
        [SerializeField] Vector3 offsetFromAnchor = new(0f, 0.15f, 0f);
        [SerializeField] float followSmoothing = 12f;

        bool snapNextFrame = true;

        public bool IsVisible => panel && panel.gameObject.activeSelf;

        void Awake()
        {
            if (!anchor) anchor = XRRigLookup.FindController(right: false);
            EnsureXREventSystem();
            if (closeButton) closeButton.onClick.AddListener(() => SetVisible(false));
            SetVisible(visibleOnStart);
        }

        void OnEnable()
        {
            PlacementRayBlockers.Register(this);
            if (OwnsToggleAction) toggleAction.action.Enable();
        }

        void OnDisable()
        {
            PlacementRayBlockers.Unregister(this);
            if (OwnsToggleAction) toggleAction.action.Disable();
        }

        void Update()
        {
            if (toggleAction.action != null && toggleAction.action.WasPressedThisFrame())
                SetVisible(!IsVisible);
        }

        void LateUpdate()
        {
            if (IsVisible) FollowAnchor();
        }

        public void SetVisible(bool visible)
        {
            panel.gameObject.SetActive(visible);
            if (visible) snapNextFrame = true;
        }

        public bool BlocksRay(Ray ray, float maxDistance)
        {
            if (!IsVisible) return false;
            var plane = new Plane(panel.forward, panel.position);
            if (!plane.Raycast(ray, out float distance) || distance > maxDistance) return false;
            Vector3 local = panel.InverseTransformPoint(ray.GetPoint(distance));
            return panel.rect.Contains(local);
        }

        void FollowAnchor()
        {
            var cam = Camera.main;
            if (!cam) return;
            Transform head = cam.transform;

            Vector3 targetPosition = anchor
                ? anchor.position + offsetFromAnchor
                : head.position + Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized * 0.6f - Vector3.up * 0.15f;

            Vector3 lookDirection = targetPosition - head.position;
            if (lookDirection.sqrMagnitude < 0.0001f) return;
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);

            if (snapNextFrame)
            {
                panel.SetPositionAndRotation(targetPosition, targetRotation);
                snapNextFrame = false;
                return;
            }

            float t = 1f - Mathf.Exp(-followSmoothing * Time.deltaTime);
            panel.SetPositionAndRotation(
                Vector3.Lerp(panel.position, targetPosition, t),
                Quaternion.Slerp(panel.rotation, targetRotation, t));
        }

        // Actions from a shared asset (references) are enabled by the Input Action Manager.
        bool OwnsToggleAction => toggleAction.action != null && toggleAction.reference == null;

        static void EnsureXREventSystem()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>();
            if (!eventSystem)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
                return;
            }
            if (!eventSystem.GetComponent<XRUIInputModule>())
                Debug.LogWarning("[Hand Menu] The EventSystem has no XRUIInputModule, so controller rays cannot click the menu.", eventSystem);
        }
    }
}
