using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>Where a piece of furniture is placed.</summary>
    public enum FurnitureMount
    {
        /// <summary>Stands on the floor.</summary>
        Floor,
        /// <summary>Hangs on a wall with its back (towel holder, upper cabinet, ...).</summary>
        Wall,
        /// <summary>Hangs from the ceiling with its top (ceiling and pendant lamps).</summary>
        Ceiling,
    }

    /// <summary>The light a lamp gives when it is switched on (each kind has its own brightness and reach).</summary>
    public enum LampLightType
    {
        /// <summary>Not a lamp.</summary>
        None,
        /// <summary>Soft light close around the lamp.</summary>
        Table,
        /// <summary>Medium light from the top of a floor lamp.</summary>
        Standing,
        /// <summary>Light in front of the wall, reaching far into the room.</summary>
        Wall,
        /// <summary>Strong light below the lamp that lights the whole room.</summary>
        Ceiling,
    }

    /// <summary>
    /// Data description of one piece of furniture that can be placed in the room.
    /// Pure data (ScriptableObject): knows nothing about input, UI or the scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Room In VR/Furniture Item", fileName = "FurnitureItem")]
    public class FurnitureItem : ScriptableObject
    {
        [SerializeField] string displayName;
        [SerializeField] string category = "Misc";
        [SerializeField] GameObject prefab;
        [Tooltip("Size correction for models that are imported too big or too small. 1 = prefab size.")]
        [SerializeField, Min(0.01f)] float scale = 1f;
        [SerializeField] FurnitureMount mount = FurnitureMount.Floor;
        [Tooltip("Turns the model (euler degrees), for models whose front is not on -Z or that lie on their side.")]
        [SerializeField] Vector3 modelRotation;
        [Tooltip("Optional icon shown in the catalog menu.")]
        [SerializeField] Sprite icon;
        [Tooltip("Optional sound when it is placed (e.g. wood or metal). Empty = the placement controller's default.")]
        [SerializeField] AudioClip placeSound;
        [Tooltip("Lamps: the light they give when switched on. None = no lamp.")]
        [SerializeField] LampLightType lampLight = LampLightType.None;

        /// <summary>
        /// Stable key for save files: the asset name. The catalog generator names every item after
        /// its prefab, and "Room in VR/Speichern prüfen" checks that these names stay unique.
        /// </summary>
        public string Id => name;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Category => string.IsNullOrWhiteSpace(category) ? "Misc" : category;
        public GameObject Prefab => prefab;
        /// <summary>Local scale a placed instance gets (prefab scale x size correction).</summary>
        public Vector3 SpawnScale => prefab.transform.localScale * scale;
        public FurnitureMount Mount => mount;
        /// <summary>Rotation a placed instance has before it is turned by the user (prefab rotation plus <c>modelRotation</c>).</summary>
        public Quaternion BaseRotation => Quaternion.Euler(modelRotation) * prefab.transform.rotation;
        public Sprite Icon => icon;
        public AudioClip PlaceSound => placeSound;
        public LampLightType LampLight => lampLight;
        public bool IsLamp => lampLight != LampLightType.None;
        public bool IsValid => prefab != null;

        /// <summary>Bounds of a placed instance before it is turned (see <see cref="FurnitureBounds.ToPlacementSpace"/>).</summary>
        public Bounds PlacementBounds =>
            FurnitureBounds.ToPlacementSpace(FurnitureBounds.CalculateLocal(prefab), BaseRotation, SpawnScale);

        /// <summary>Used by the editor tooling that generates the catalog.</summary>
        public void Configure(string newDisplayName, string newCategory, GameObject newPrefab, float newScale,
            FurnitureMount newMount, AudioClip newPlaceSound, LampLightType newLampLight = LampLightType.None,
            Vector3 newModelRotation = default)
        {
            displayName = newDisplayName;
            category = newCategory;
            prefab = newPrefab;
            scale = newScale;
            mount = newMount;
            placeSound = newPlaceSound;
            lampLight = newLampLight;
            modelRotation = newModelRotation;
        }

        /// <summary>Used by the editor tooling that renders the preview icons.</summary>
        public void SetIcon(Sprite newIcon) => icon = newIcon;
    }
}
