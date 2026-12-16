using System.IO;
using UnityEditor;
using UnityEngine;

namespace RoomInVR.Placement.Editor
{
    /// <summary>Asset locations and small helpers shared by the Room In VR editor tools.</summary>
    public static class RoomInVREditorUtility
    {
        public const string MenuRoot = "Tools/Room In VR/";

        public const string RootFolder = "Assets/RoomInVR";
        public const string CatalogPath = RootFolder + "/Catalog/FurnitureCatalog.asset";
        public const string ItemsFolder = RootFolder + "/Catalog/Items";
        public const string IconsFolder = RootFolder + "/Catalog/Icons";
        public const string MaterialsFolder = RootFolder + "/Materials";
        public const string MenuPrefabPath = RootFolder + "/Prefabs/FurnitureCatalogMenu.prefab";
        public const string RoundedSpritePath = RootFolder + "/Prefabs/UI/RoundedRect.png";
        public const string SurfacesFolder = RootFolder + "/Surfaces";
        public const string SurfaceCatalogPath = SurfacesFolder + "/SurfaceCatalog.asset";
        /// <summary>Put coverings here: one folder per covering in "Wand" or "Boden", with a color map and optionally a normal map.</summary>
        public const string SurfaceTexturesFolder = SurfacesFolder + "/Textures";
        public const string WoodPlaceSoundPath = RootFolder + "/Audio/placement_plop.wav";
        public const string MetalPlaceSoundPath = RootFolder + "/Audio/metal_plop.aiff";

        public const string FurniturePrefabsFolder = "Assets/Furniture Mega Pack/Prefabs";
        public const string LampPrefabsFolder = "Assets/Awesome_Lamp_Collection/Prefabs";
        public const string LightingFolder = RootFolder + "/Lighting";
        public const string FloorMaterialPath = "Assets/Furniture Mega Pack/Materials/mat_Floor.mat";

        /// <summary>Creates the folder and all missing parent folders.</summary>
        public static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>Assigns private [SerializeField] references, like dragging them in the Inspector.</summary>
        public static void SetFields(Object target, params (string name, Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var property = serialized.FindProperty(name);
                if (property == null) Debug.LogError($"[Room In VR] Field '{name}' not found on {target.GetType().Name}.", target);
                else property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
