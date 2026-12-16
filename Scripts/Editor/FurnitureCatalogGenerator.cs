using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using static RoomInVR.Placement.Editor.RoomInVREditorUtility;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// Creates one <see cref="FurnitureItem"/> per prefab of the Furniture Mega Pack (category = folder)
    /// with German display names and collects them in the <see cref="FurnitureCatalog"/>.
    /// Running it again updates the items and keeps their icons.
    /// </summary>
    public static class FurnitureCatalogGenerator
    {
        /// <summary>
        /// The Mega Pack prefabs scale their models by 220 instead of 100 (cm -> m),
        /// which makes everything 2.2 times too big. This brings them back to real size.
        /// </summary>
        const float MegaPackScaleCorrection = 100f / 220f;

        /// <summary>
        /// Mega Pack models that hang on a wall: holders, showers, cooker hoods and the
        /// upper kitchen cabinets (variants 05-07 of every cabinet style).
        /// </summary>
        static readonly Regex WallMounted = new(@"^(TowelHanger|TissueHanger|ShowerSystem|KitchenExhaust)\d*$|^Cabinet[A-Z]0[5-7]$");

        /// <summary>
        /// Mega Pack models that sound like metal (or ceramic) when placed: bathroom fixtures and
        /// kitchen appliances. Everything else (furniture, cabinets) gets the wood sound.
        /// </summary>
        static readonly Regex MetalSounding = new(
            @"^(BathTub|ShowerSystem|Toilet|TowelHanger|TissueHanger|WashBasin|GasStove|KitchenExhaust|KitchenOven|MicrowaveOven|Refrigerator|Sink)\d*$");

        public static FurnitureCatalog GetOrCreate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
            return catalog ? catalog : Generate();
        }

        [MenuItem(MenuRoot + "Generate Furniture Catalog")]
        public static FurnitureCatalog Generate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(CatalogPath);
            if (!catalog)
            {
                EnsureFolder(Path.GetDirectoryName(CatalogPath));
                catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var woodSound = AssetDatabase.LoadAssetAtPath<AudioClip>(WoodPlaceSoundPath);
            var metalSound = AssetDatabase.LoadAssetAtPath<AudioClip>(MetalPlaceSoundPath);
            var items = new List<FurnitureItem>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { FurniturePrefabsFolder }))
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!prefab) continue;
                string packFolder = PackFolderOf(prefabPath);
                var mount = WallMounted.IsMatch(prefab.name) ? FurnitureMount.Wall : FurnitureMount.Floor;
                var placeSound = MetalSounding.IsMatch(prefab.name) ? metalSound : woodSound;
                items.Add(CreateOrUpdateItem(prefab, packFolder, GermanFurnitureNames.Item(prefab.name, mount),
                    GermanFurnitureNames.Category(packFolder), MegaPackScaleCorrection, mount, placeSound, LampLightType.None));
            }
            items.AddRange(CreateLamps(metalSound));

            catalog.SetItems(items.OrderBy(i => i.Category).ThenBy(i => i.name));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Room In VR] Furniture catalog has {items.Count} items: {CatalogPath}", catalog);
            return catalog;
        }

        // ---------------------------------------------------------------- lamps (Awesome Lamp Collection)

        /// <summary>Folder name for the lamp items and icons.</summary>
        const string LampFolder = "Lamps";

        /// <summary>One color variant per lamp model (the pack has several per model).</summary>
        static readonly string[] LampVariants =
        {
            "Lamp01.2", "Lamp02.1", "Lamp03.1", "Lamp04.1", "Lamp05.1", "Lamp06.1", "Lamp07.1", "Lamp08.1", "Lamp09.1",
            "Lamp10.1", "Lamp11.1", "Lamp12.1", "Lamp13.1", "Lamp14.1", "Lamp15.1", "Lamp16.1", "Lamp17.1", "Lamp18.1",
            "Lamp19.1", "Lamp20.1", "Lamp21.1", "Lamp22.1", "Lamp23.1", "Lamp24.1", "Lamp25.1", "Lamp26.1",
        };

        /// <summary>Name, menu tab, where it is mounted, its light, size and a turn for models that are not upright/front on -Z.</summary>
        readonly struct LampKind
        {
            public readonly string Name, Category;
            public readonly FurnitureMount Mount;
            public readonly LampLightType Light;
            public readonly float Scale;
            public readonly Vector3 ModelRotation;
            public LampKind(string name, string category, FurnitureMount mount, LampLightType light,
                float scale = 1f, Vector3 modelRotation = default)
            {
                Name = name; Category = category; Mount = mount; Light = light; Scale = scale; ModelRotation = modelRotation;
            }
        }

        const string CeilingLamps = "Deckenlampen", WallLamps = "Wandlampen", FloorLamps = "Stehlampen", TableLamps = "Tischlampen";

        /// <summary>Order of the lamp tabs in the menu (tabs appear in the order of their first item).</summary>
        static readonly string[] LampCategoryOrder = { CeilingLamps, WallLamps, FloorLamps, TableLamps };

        static LampKind Ceiling(string name, float scale = 1f) =>
            new(name, CeilingLamps, FurnitureMount.Ceiling, LampLightType.Ceiling, scale);
        static LampKind Wall(string name, Vector3 modelRotation = default) =>
            new(name, WallLamps, FurnitureMount.Wall, LampLightType.Wall, 1f, modelRotation);
        static LampKind Standing(string name) => new(name, FloorLamps, FurnitureMount.Floor, LampLightType.Standing);
        static LampKind Table(string name) => new(name, TableLamps, FurnitureMount.Floor, LampLightType.Table);

        /// <summary>
        /// Kind of each lamp model by its number (LampNN), sorted from the preview pictures and the model sizes.
        /// Table lamps stand on the floor until furniture can be placed on furniture.
        /// </summary>
        static readonly Dictionary<int, LampKind> LampKinds = new()
        {
            [1] = Table("Schreibtischlampe"),
            [2] = Standing("Säulenleuchte"),
            [3] = Standing("Laternen-Stehlampe"),
            [4] = Wall("Wandleuchte oval"),
            [5] = Table("Tischlampe mit Schirm"),
            [6] = Table("Zylinderlampe"),
            [7] = Table("Nachttischlampe"),
            [8] = Table("LED-Schreibtischlampe"),
            [9] = Table("Tischlampe klassisch"),
            [10] = Table("Etagenlampe"),
            // Lamp11 and Lamp21 are modelled with their mount on the front (-Z): turn them around.
            [11] = Wall("Bügel-Wandleuchte", modelRotation: new Vector3(0f, 180f, 0f)),
            [12] = Wall("Wandpaneel"),
            [13] = Table("Dreieckslampe aus Holz"),
            [14] = Table("Gelenk-Schreibtischlampe"),
            [15] = Table("Bügel-Schreibtischlampe"),
            // The pendant lamps are modelled with long cables (up to 1.6 m), too low for a normal room.
            [16] = Ceiling("Ring-Pendelleuchte", scale: 0.65f),
            // Lamp17 and Lamp23 are modelled with their back on the side (+X): turn them so it faces the wall.
            [17] = Wall("Wandleuchte Rahmen", modelRotation: new Vector3(0f, 90f, 0f)),
            [18] = Ceiling("Spiral-Pendelleuchte", scale: 0.65f),
            [19] = Standing("LED-Stehleuchte"),
            [20] = Ceiling("Pendelleuchte Kuppel", scale: 0.75f),
            [21] = Wall("Wandstrahler", modelRotation: new Vector3(0f, 180f, 0f)),
            [22] = Ceiling("Deckenstrahler"),
            [23] = Wall("Wandleuchte Waben", modelRotation: new Vector3(0f, 90f, 0f)),
            [24] = Table("Deko-Leuchte Schleife"),
            [25] = Table("Deko-Leuchte Bogen"),
            [26] = Wall("LED-Wandleiste"),
        };

        static readonly LampKind UnsortedLamp = new("Lampe", "Lampen", FurnitureMount.Floor, LampLightType.Standing);

        static IEnumerable<FurnitureItem> CreateLamps(AudioClip placeSound)
        {
            var lamps = new List<(GameObject prefab, LampKind kind)>();
            foreach (string variant in LampVariants)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{LampPrefabsFolder}/{variant}.prefab");
                if (!prefab) { Debug.LogWarning($"[Room In VR] Lamp prefab '{variant}' not found in {LampPrefabsFolder}."); continue; }

                int model = int.Parse(variant.Substring(4, 2));
                lamps.Add((prefab, LampKinds.TryGetValue(model, out var known) ? known : UnsortedLamp));
            }

            // Stable sort: lamps keep their model order inside a tab; unsorted lamps come last.
            foreach (var (prefab, kind) in lamps.OrderBy(l => CategoryRank(l.kind.Category)))
            {
                // The lamp models are made in centimeters and imported at their real size.
                yield return CreateOrUpdateItem(prefab, LampFolder, kind.Name, kind.Category, kind.Scale, kind.Mount, placeSound,
                    kind.Light, kind.ModelRotation);
            }
        }

        static int CategoryRank(string category)
        {
            int rank = System.Array.IndexOf(LampCategoryOrder, category);
            return rank < 0 ? LampCategoryOrder.Length : rank;
        }

        // ---------------------------------------------------------------- shared

        static FurnitureItem CreateOrUpdateItem(GameObject prefab, string assetFolder, string displayName, string category,
            float scale, FurnitureMount mount, AudioClip placeSound, LampLightType lampLight, Vector3 modelRotation = default)
        {
            string folder = $"{ItemsFolder}/{assetFolder}";
            string itemPath = $"{folder}/{prefab.name}.asset";
            EnsureFolder(folder);

            var item = AssetDatabase.LoadAssetAtPath<FurnitureItem>(itemPath);
            if (!item)
            {
                item = ScriptableObject.CreateInstance<FurnitureItem>();
                AssetDatabase.CreateAsset(item, itemPath);
            }
            item.Configure(displayName, category, prefab, scale, mount, placeSound, lampLight, modelRotation);
            EditorUtility.SetDirty(item);
            return item;
        }

        /// <summary>
        /// Folder of the prefab inside its pack, e.g. "Beds"; "Lamps" for the lamp collection.
        /// Also used to sort the generated items and icons.
        /// </summary>
        public static string PackFolderOf(string prefabPath) =>
            prefabPath.StartsWith(LampPrefabsFolder) ? LampFolder : Path.GetFileName(Path.GetDirectoryName(prefabPath));
    }
}
