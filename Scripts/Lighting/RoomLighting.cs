using System;
using System.Collections.Generic;
using System.Linq;
using RoomInVR.Placement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoomInVR.Lighting
{
    /// <summary>
    /// Light of the whole room.
    /// <list type="bullet">
    /// <item>Evening mode: a dusk sky (<see cref="eveningSky"/>) with a low sun, a dark, slightly cool room and
    /// dimmed reflections, so switched-on lamps stand out.</item>
    /// <item>Bounce light: in a real room lamp light bounces off walls and ceiling and brightens the whole room.
    /// Real-time lights here have no bounces, so every room with lit lamps gets one soft fill light in its middle
    /// (ceiling lamps add the most). Like the lamps it stays in its room (see <see cref="RoomLightIsolation"/>).</item>
    /// </list>
    /// Also sets how many lamps can be on at once and switches all off.
    /// </summary>
    public class RoomLighting : MonoBehaviour
    {
        static readonly Color WarmBounce = new(1f, 0.8f, 0.6f);
        static readonly int SunDirection = Shader.PropertyToID("_SunDirection");

        [Tooltip("Empty = the brightest directional light in the scene.")]
        [SerializeField] Light mainLight;

        [Header("Evening")]
        [Tooltip("Sky in the evening (material with the 'RoomInVR/Evening Sky' shader). Empty = the day sky stays.")]
        [SerializeField] Material eveningSky;
        [Tooltip("Ambient light in the evening (replaces the day's ambient light). Dark and slightly cool, so lamps stand out.")]
        [SerializeField] Color eveningAmbientColor = new(0.07f, 0.075f, 0.1f);
        [Tooltip("Reflections in the evening, relative to the day.")]
        [SerializeField, Range(0f, 1f)] float eveningReflections = 0.15f;
        [Tooltip("Sun light in the room in the evening, relative to the day. Low: it has no shadows and would color all walls.")]
        [SerializeField, Range(0f, 1f)] float eveningSunLight = 0.03f;
        [Tooltip("Height of the evening sun above the horizon (degrees).")]
        [SerializeField, Range(0f, 30f)] float eveningSunHeight = 4f;
        [SerializeField] Color eveningSunColor = new(1f, 0.55f, 0.3f);

        [Header("Bounce light: fill light brightness per lit lamp in a room")]
        [SerializeField, Range(0f, 3f)] float ceilingBounce = 1.2f;
        [SerializeField, Range(0f, 3f)] float wallBounce = 0.5f;
        [SerializeField, Range(0f, 3f)] float standingBounce = 0.4f;
        [SerializeField, Range(0f, 3f)] float tableBounce = 0.2f;
        [Tooltip("Height of the fill light above the floor (m).")]
        [SerializeField] float fillHeight = 1.5f;
        [Tooltip("Lamps outside all rooms (or without generated rooms) brighten the ambient light instead, by this much per fill brightness.")]
        [SerializeField, Range(0f, 0.5f)] float ambientBounce = 0.1f;

        [Tooltip("Lamps that can be on at the same time; each costs performance on the Quest.")]
        [SerializeField, Range(1, 8)] int maxLitLamps = 8;

        public bool EveningMode { get; private set; }
        public event Action Changed;

        float dayMainIntensity, dayAmbientIntensity, dayReflectionIntensity;
        Quaternion dayMainRotation;
        Color dayMainColor, dayAmbientLight, daySky, dayEquator, dayGround;
        Material daySkybox, eveningSkyInstance; // own copy of the evening sky, so the asset is not changed
        float outsideBounce; // bounce of lamps that are in no room
        readonly List<Light> fills = new();

        void Awake()
        {
            LampLight.MaxLit = maxLitLamps;
            if (!GetComponent<RoomLightIsolation>()) gameObject.AddComponent<RoomLightIsolation>();
            if (!mainLight)
                mainLight = FindObjectsByType<Light>(FindObjectsInactive.Exclude)
                    .Where(l => l.type == LightType.Directional).OrderByDescending(l => l.intensity).FirstOrDefault();

            if (mainLight)
            {
                dayMainIntensity = mainLight.intensity;
                dayMainColor = mainLight.color;
                dayMainRotation = mainLight.transform.rotation;
            }
            dayAmbientIntensity = RenderSettings.ambientIntensity;
            dayReflectionIntensity = RenderSettings.reflectionIntensity;
            dayAmbientLight = RenderSettings.ambientLight;
            daySky = RenderSettings.ambientSkyColor;
            dayEquator = RenderSettings.ambientEquatorColor;
            dayGround = RenderSettings.ambientGroundColor;
            daySkybox = RenderSettings.skybox;
            if (eveningSky) eveningSkyInstance = new Material(eveningSky);
        }

#if UNITY_EDITOR
        // Tuning in the editor: the copy follows changes to the material asset while the game runs.
        void Update()
        {
            if (!EveningMode || !eveningSky || !eveningSkyInstance) return;
            eveningSkyInstance.CopyPropertiesFromMaterial(eveningSky);
            if (mainLight) eveningSkyInstance.SetVector(SunDirection, -mainLight.transform.forward);
        }
#endif

        void OnEnable() => LampLight.LightsChanged += UpdateBounce;
        void OnDisable() => LampLight.LightsChanged -= UpdateBounce;

        void OnDestroy()
        {
            if (eveningSkyInstance) Destroy(eveningSkyInstance);
            if (RenderSettings.skybox == eveningSkyInstance) RenderSettings.skybox = daySkybox;
        }

        public void SetEveningMode(bool evening)
        {
            if (evening == EveningMode) return;
            EveningMode = evening;

            if (mainLight)
            {
                mainLight.intensity = dayMainIntensity * (evening ? eveningSunLight : 1f);
                mainLight.color = evening ? eveningSunColor : dayMainColor;
                // Same direction, but low above the horizon.
                float yaw = dayMainRotation.eulerAngles.y;
                mainLight.transform.rotation = evening ? Quaternion.Euler(eveningSunHeight, yaw, 0f) : dayMainRotation;
            }
            if (eveningSkyInstance)
            {
                if (mainLight) eveningSkyInstance.SetVector(SunDirection, -mainLight.transform.forward);
                RenderSettings.skybox = evening ? eveningSkyInstance : daySkybox;
            }
            RenderSettings.reflectionIntensity = dayReflectionIntensity * (evening ? eveningReflections : 1f);
            ApplyAmbient();
            Changed?.Invoke();
        }

        /// <summary>One fill light per room with lit lamps, as bright as their bounce together.</summary>
        void UpdateBounce()
        {
            var isolation = RoomLightIsolation.Active;
            int roomCount = isolation ? isolation.RoomCount : 0;
            var perRoom = new float[roomCount];
            outsideBounce = 0f;
            foreach (var lamp in LampLight.Lit)
            {
                int room = roomCount > 0 ? isolation.RoomAt(lamp.LightPosition) : -1;
                if (room >= 0) perRoom[room] += Bounce(lamp.Type);
                else outsideBounce += Bounce(lamp.Type);
            }

            for (int room = 0; room < Mathf.Max(roomCount, fills.Count); room++)
            {
                bool lit = room < roomCount && perRoom[room] > 0f;
                if (!lit)
                {
                    if (room < fills.Count) fills[room].enabled = false;
                    continue;
                }
                var fill = Fill(room);
                var (area, floorHeight) = isolation.RoomBounds(room);
                fill.transform.position = new Vector3(area.center.x, floorHeight + fillHeight, area.center.y);
                fill.range = Mathf.Max(area.width, area.height) * 0.9f + 1.5f;
                fill.intensity = perRoom[room];
                RoomLightIsolation.SetLightLayers(fill, RoomLightIsolation.RoomLayer(room)); // its room and the furniture in it
                fill.enabled = true;
            }
            ApplyAmbient();
        }

        Light Fill(int room)
        {
            while (fills.Count <= room)
            {
                var holder = new GameObject($"Raumaufhellung · {fills.Count + 1}");
                holder.transform.SetParent(transform, false);
                var light = holder.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = WarmBounce;
                light.shadows = LightShadows.None;
                light.enabled = false;
                fills.Add(light);
            }
            return fills[room];
        }

        /// <summary>Ambient light = day or evening level (plus the bounce of lamps that are in no room).</summary>
        void ApplyAmbient()
        {
            bool evening = EveningMode;
            float bounce = outsideBounce * ambientBounce;
            Color add = WarmBounce * bounce;

            // Ambient light comes from the skybox, three colors or one color, depending on the scene.
            RenderSettings.ambientIntensity = (evening ? 0.2f * dayAmbientIntensity : dayAmbientIntensity) + bounce;
            RenderSettings.ambientLight = (evening ? eveningAmbientColor : dayAmbientLight) + add;
            RenderSettings.ambientSkyColor = (evening ? eveningAmbientColor : daySky) + add;
            RenderSettings.ambientEquatorColor = (evening ? eveningAmbientColor * 0.6f : dayEquator) + add;
            RenderSettings.ambientGroundColor = (evening ? eveningAmbientColor * 0.3f : dayGround) + add;
            if (RenderSettings.ambientMode == AmbientMode.Skybox) DynamicGI.UpdateEnvironment();
        }

        float Bounce(LampLightType type) => type switch
        {
            LampLightType.Ceiling => ceilingBounce,
            LampLightType.Wall => wallBounce,
            LampLightType.Table => tableBounce,
            _ => standingBounce,
        };

        public void AllLampsOff() => LampLight.AllOff();
    }
}
