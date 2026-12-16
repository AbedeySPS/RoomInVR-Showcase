using RoomInVR.Placement;
using RoomInVR.Surfaces;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace RoomInVR.Lighting
{
    /// <summary>
    /// Switches lamps: when the right controller points at a lamp, a bulb symbol appears in front of it
    /// (outline = off, glowing = on) and the trigger switches the lamp. Waits while another tool uses
    /// the trigger (placing furniture, painting, roof slope).
    /// </summary>
    public class LampSwitcher : MonoBehaviour
    {
        [Tooltip("Empty = the XR Origin's 'Right Controller'.")]
        [SerializeField] Transform rayOrigin;
        [SerializeField] InputActionProperty switchAction =
            new(new InputAction("Switch Lamp", InputActionType.Button, "<XRController>{RightHand}/triggerPressed"));
        [SerializeField] float maxRayDistance = 15f;

        [Header("Symbol")]
        [SerializeField] Sprite onSymbol;
        [SerializeField] Sprite offSymbol;
        [Tooltip("Optional round background behind the symbol.")]
        [SerializeField] Sprite background;
        [SerializeField] Color backgroundColor = new(0.11f, 0.10f, 0.09f, 0.85f);
        [Tooltip("Size of the symbol in meters.")]
        [SerializeField] float symbolSize = 0.09f;

        [Header("Feedback")]
        [SerializeField] AudioClip switchOnSound;
        [SerializeField] AudioClip switchOffSound;
        [SerializeField, Range(0f, 1f)] float switchVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] float hapticStrength = 0.2f;

        FurniturePlacementController placement;
        SurfacePainter painter;
        RoofSlopeTool roofSlope;
        Transform symbol;
        Image symbolImage;
        int lastBusyFrame = -10; // the trigger press that ends another tool (e.g. placing a lamp) must not switch

        void Awake()
        {
            placement = FindAnyObjectByType<FurniturePlacementController>();
            painter = FindAnyObjectByType<SurfacePainter>();
            roofSlope = FindAnyObjectByType<RoofSlopeTool>();
            CreateSymbol();
        }

        void OnEnable() => SetEnabled(switchAction, true);

        void OnDisable()
        {
            SetEnabled(switchAction, false);
            if (symbol) symbol.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (symbol) Destroy(symbol.gameObject);
        }

        void Update()
        {
            if (OtherToolActive()) lastBusyFrame = Time.frameCount;
            var lamp = Time.frameCount - lastBusyFrame <= 1 ? null : PointedLamp();
            symbol.gameObject.SetActive(lamp);
            if (!lamp) return;

            if (WasPressed(switchAction))
            {
                lamp.Toggle();
                var sound = lamp.IsOn ? switchOnSound : switchOffSound;
                if (sound) AudioSource.PlayClipAtPoint(sound, lamp.transform.position, switchVolume);
                var haptics = rayOrigin.GetComponentInParent<HapticImpulsePlayer>();
                if (haptics && hapticStrength > 0f) haptics.SendHapticImpulse(hapticStrength, 0.03f);
            }
            ShowSymbol(lamp);
        }

        bool OtherToolActive() =>
            (placement && placement.IsBusy) || (painter && painter.CurrentFinish) || (roofSlope && roofSlope.IsActive);

        LampLight PointedLamp()
        {
            if (!rayOrigin) rayOrigin = XRRigLookup.FindController(right: true);
            if (!rayOrigin) return null;
            var ray = new Ray(rayOrigin.position, rayOrigin.forward);
            if (!Physics.Raycast(ray, out var hit, maxRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
            if (hit.collider.GetComponentInParent<XROrigin>() || PlacementRayBlockers.IsBlocked(ray, hit.distance)) return null;
            return hit.collider.GetComponentInParent<LampLight>();
        }

        /// <summary>Floats the symbol between the lamp and the user, facing the user.</summary>
        void ShowSymbol(LampLight lamp)
        {
            var cam = Camera.main;
            if (!cam) return;
            var bounds = lamp.WorldBounds;
            Vector3 towardsUser = (cam.transform.position - bounds.center).normalized;
            float outside = Mathf.Min(bounds.extents.x, bounds.extents.z) + 0.08f;
            symbol.position = bounds.center + towardsUser * outside;
            symbol.rotation = Quaternion.LookRotation(symbol.position - cam.transform.position);
            symbolImage.sprite = lamp.IsOn ? onSymbol : offSymbol;
        }

        /// <summary>A small world-space canvas: round background with the bulb symbol on top.</summary>
        void CreateSymbol()
        {
            const float pixels = 100f;
            var canvas = new GameObject("Lamp Switch Symbol", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            symbol = canvas.transform;
            ((RectTransform)symbol).sizeDelta = Vector2.one * pixels;
            symbol.localScale = Vector3.one * (symbolSize / pixels);

            var back = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            back.transform.SetParent(symbol, false);
            back.rectTransform.sizeDelta = Vector2.one * pixels;
            back.sprite = background;
            back.type = Image.Type.Sliced;
            back.pixelsPerUnitMultiplier = 0.64f; // round with the 32 px corner sprite at this size
            back.color = background ? backgroundColor : Color.clear;
            back.raycastTarget = false;

            symbolImage = new GameObject("Bulb", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            symbolImage.transform.SetParent(symbol, false);
            symbolImage.rectTransform.sizeDelta = Vector2.one * pixels * 0.72f;
            symbolImage.preserveAspect = true;
            symbolImage.raycastTarget = false;
            symbol.gameObject.SetActive(false);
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
