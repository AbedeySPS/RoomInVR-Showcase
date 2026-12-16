using System;
using UnityEngine;

namespace RoomInVR.Surfaces
{
    /// <summary>The kinds of room surfaces. Flags, so a finish can be allowed on several kinds.</summary>
    [Flags]
    public enum SurfaceKind
    {
        None = 0,
        Floor = 1,
        Wall = 2,
        Ceiling = 4,
        All = Floor | Wall | Ceiling,
    }

    /// <summary>
    /// One paint color or covering (wallpaper, tiles, parquet, ...) for walls, floor or ceiling.
    /// Pure data: the look is a material asset, the menu shows the swatch.
    /// </summary>
    [CreateAssetMenu(menuName = "Room In VR/Surface Finish", fileName = "SurfaceFinish")]
    public class SurfaceFinish : ScriptableObject
    {
        [SerializeField] string displayName;
        [Tooltip("Tab in the menu, e.g. \"Grün\" or \"Böden\".")]
        [SerializeField] string category = "Farben";
        [SerializeField] Material material;
        [SerializeField] SurfaceKind usableOn = SurfaceKind.All;
        [Tooltip("What \"apply to all\" paints until the brush has been used on a surface (e.g. Floor for parquet).")]
        [SerializeField] SurfaceKind defaultSurface = SurfaceKind.Wall;
        [Tooltip("Shown in the menu tile, multiplied with the swatch color.")]
        [SerializeField] Sprite swatch;
        [SerializeField] Color swatchColor = Color.white;

        /// <summary>
        /// Stable key for save files: the asset name. The surface catalog generator names every finish uniquely,
        /// and "Room in VR/Speichern prüfen" checks that these names stay unique.
        /// </summary>
        public string Id => name;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Category => category;
        public Material Material => material;
        public SurfaceKind UsableOn => usableOn;
        public SurfaceKind DefaultSurface => defaultSurface;
        public Sprite Swatch => swatch;
        public Color SwatchColor => swatchColor;
        public bool IsValid => material != null;

        public bool CanBeUsedOn(SurfaceKind kind) => (usableOn & kind) != 0;

        /// <summary>Used by the editor tooling that generates the surface catalog.</summary>
        public void Configure(string newDisplayName, string newCategory, Material newMaterial, SurfaceKind newUsableOn,
            SurfaceKind newDefaultSurface, Sprite newSwatch, Color newSwatchColor)
        {
            displayName = newDisplayName;
            category = newCategory;
            material = newMaterial;
            usableOn = newUsableOn;
            defaultSurface = newDefaultSurface;
            swatch = newSwatch;
            swatchColor = newSwatchColor;
        }
    }
}
