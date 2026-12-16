using System;
using System.Collections.Generic;
using RoomInVR.Placement;
using UnityEngine;

namespace RoomInVR.Lighting
{
    /// <summary>
    /// A placed lamp that can be switched on and off: its shade and bulb glow (the material's emission)
    /// and a warm light without shadows shines into the room. Fades softly like a real bulb.
    /// Added to lamps by <see cref="RoomLayout"/>. Only <see cref="MaxLit"/> lamps can be on at once
    /// (every real-time light costs performance on the Quest); switching on one more turns off the oldest.
    /// </summary>
    [DisallowMultipleComponent]
    public class LampLight : MonoBehaviour
    {
        const float FadeSeconds = 0.2f;
        static readonly Color WarmWhite = new(1f, 0.78f, 0.52f); // about 2700 K, like a classic bulb
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        static readonly List<LampLight> lit = new(); // in the order they were switched on

        /// <summary>How many lamps can be on at the same time.</summary>
        public static int MaxLit { get; set; } = 8;

        /// <summary>Raised when any lamp is switched on or off.</summary>
        public static event Action<LampLight> Switched;

        /// <summary>Raised when a lamp is switched or its light moved (e.g. the lamp was put somewhere else).</summary>
        public static event Action LightsChanged;

        /// <summary>Brightness and reach of one kind of lamp (point lights without shadows).</summary>
        [Serializable]
        public struct LightSettings
        {
            public float intensity;
            [Tooltip("Distance (m) at which the light has faded out completely.")]
            public float range;
        }

        [SerializeField] LampLightType type = LampLightType.Standing;
        // Close to the floor a point light makes a bright spot, so table lamps are soft and their light sits on top.
        [SerializeField] LightSettings table = new() { intensity = 1.3f, range = 3f };
        [SerializeField] LightSettings standing = new() { intensity = 2f, range = 5f };
        [SerializeField] LightSettings wall = new() { intensity = 2.5f, range = 9f };
        [SerializeField] LightSettings ceiling = new() { intensity = 4f, range = 12f };
        [Tooltip("Wall lamps: how far in front of the lamp the light sits (no bright spot on the wall).")]
        [SerializeField] float wallDistance = 0.7f;
        [Tooltip("Ceiling lamps: how far below the lamp the light sits (no bright spot on the ceiling).")]
        [SerializeField] float ceilingDistance = 0.5f;
        [Tooltip("Smallest distance (m) of the light to walls and furniture beside it. Closer, a point light makes a bright spot.")]
        [SerializeField] float minSideDistance = 0.6f;
        [Tooltip("The same for the stronger wall and ceiling lamps.")]
        [SerializeField] float minSideDistanceStrong = 1f;

        float intensity;
        bool hidden; // while the lamp is being moved

        readonly List<(Material material, Color color)> glowing = new();
        Light lightSource;
        float level, target;

        public bool IsOn { get; private set; }
        public LampLightType Type => type;

        /// <summary>Where the light sits in the world.</summary>
        public Vector3 LightPosition => lightSource ? lightSource.transform.position : transform.position;

        /// <summary>Lamps that are switched on, oldest first.</summary>
        public static IReadOnlyList<LampLight> Lit => lit;

        /// <summary>Space the lamp takes in the world (all its renderers).</summary>
        public Bounds WorldBounds
        {
            get
            {
                var renderers = GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return new Bounds(transform.position, Vector3.zero);
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                return bounds;
            }
        }

        /// <summary>Called by <see cref="RoomLayout"/> right after spawning.</summary>
        public void Initialize(LampLightType lightType)
        {
            type = lightType;
            Build();
        }

        void Start()
        {
            if (!lightSource) Build(); // added by hand in the editor
        }

        public void Toggle() => SetOn(!IsOn);

        public void SetOn(bool on)
        {
            if (on == IsOn) return;
            IsOn = on;
            target = on ? 1f : 0f;
            lit.Remove(this);
            if (on)
            {
                lit.Add(this);
                while (lit.Count > MaxLit) lit[0].SetOn(false);
            }
            enabled = true; // runs the fade
            Switched?.Invoke(this);
            LightsChanged?.Invoke();
        }

        public static void AllOff()
        {
            for (int i = lit.Count - 1; i >= 0; i--) lit[i].SetOn(false);
        }

        void Update()
        {
            level = Mathf.MoveTowards(level, target, Time.deltaTime / FadeSeconds);
            Apply(level);
            if (Mathf.Approximately(level, target)) enabled = false;
        }

        void Apply(float amount)
        {
            if (lightSource)
            {
                lightSource.intensity = intensity * amount;
                lightSource.enabled = amount > 0f && !hidden;
            }
            foreach (var (material, color) in glowing) material.SetColor(EmissionColor, color * amount);
        }

        /// <summary>
        /// Finds the glowing materials (emission maps mark the parts that light up) and adds a point light
        /// placed and sized for the kind of lamp.
        /// </summary>
        void Build()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>())
                foreach (var material in renderer.materials) // own copies, so other lamps are not affected
                    if (material.IsKeywordEnabled("_EMISSION") && material.HasProperty(EmissionColor))
                        glowing.Add((material, material.GetColor(EmissionColor)));

            var holder = new GameObject("Lamp Light").transform;
            holder.SetParent(transform, false);
            lightSource = holder.gameObject.AddComponent<Light>();
            lightSource.type = LightType.Point;
            lightSource.color = WarmWhite;
            lightSource.shadows = LightShadows.None;

            var settings = type switch
            {
                LampLightType.Table => table,
                LampLightType.Wall => wall,
                LampLightType.Ceiling => ceiling,
                _ => standing,
            };
            intensity = settings.intensity;
            lightSource.range = settings.range;

            PlaceLight();

            // The light must not stay behind while the lamp is moved (only its ghost is shown then),
            // and has to find its place again where the lamp is put down.
            if (TryGetComponent(out PlaceableFurniture furniture))
                furniture.VisibilityChanged += visible =>
                {
                    hidden = !visible;
                    if (visible) PlaceLight();
                    Apply(level);
                };

            level = target = 0f;
            Apply(0f);
            enabled = false;
        }

        /// <summary>Puts the light where it looks good and lets it light only the room it is in.</summary>
        void PlaceLight()
        {
            if (!lightSource) return;
            var position = KeepAwayFromSides(PreferredPosition(WorldBounds));
            lightSource.transform.position = position;
            RoomLightIsolation.SetLightLayers(lightSource, RoomLightIsolation.LightMaskAt(position));
            if (IsOn) LightsChanged?.Invoke();
        }

        /// <summary>Pushes the light away from walls and furniture that are closer than <see cref="minSideDistance"/>.</summary>
        Vector3 KeepAwayFromSides(Vector3 position)
        {
            float minSideDistance = type is LampLightType.Wall or LampLightType.Ceiling ? minSideDistanceStrong : this.minSideDistance;
            const int Directions = 8;
            for (int i = 0; i < Directions; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 360f / Directions, 0f) * Vector3.forward;
                foreach (var hit in Physics.RaycastAll(position, direction, minSideDistance * 1.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform)) continue;
                    Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
                    if (normal.sqrMagnitude < 0.01f) continue; // floor or ceiling
                    normal.Normalize();
                    // Distance to the surface's plane; pushing one surface away at a time counts it only once.
                    float distance = Vector3.Dot(position - hit.point, normal);
                    if (distance >= 0f && distance < minSideDistance) position += normal * (minSideDistance - distance);
                }
            }
            return position;
        }

        Vector3 PreferredPosition(Bounds bounds)
        {
            switch (type)
            {
                case LampLightType.Table:
                    return new Vector3(bounds.center.x, bounds.max.y + 0.05f, bounds.center.z);
                case LampLightType.Wall:
                {
                    // The front faces into the room (see FurnitureFacing); a placed lamp knows its yaw.
                    float yaw = TryGetComponent(out PlaceableFurniture furniture) ? furniture.Yaw : transform.eulerAngles.y;
                    Vector3 front = Quaternion.Euler(0f, yaw + FurnitureFacing.FrontYaw, 0f) * Vector3.forward;
                    return bounds.center + front * wallDistance;
                }
                case LampLightType.Ceiling:
                    return new Vector3(bounds.center.x, bounds.min.y - ceilingDistance, bounds.center.z);
                default:
                    return new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, 0.9f), bounds.center.z);
            }
        }

        void OnDestroy()
        {
            lit.Remove(this);
            foreach (var (material, _) in glowing) Destroy(material);
        }
    }
}
