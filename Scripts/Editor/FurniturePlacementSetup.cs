using System.IO;
using System.Linq;
using RoomInVR.Generation;
using RoomInVR.Lighting;
using RoomInVR.Surfaces;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using static RoomInVR.Placement.Editor.RoomInVREditorUtility;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// Tools > Room In VR > Add Furniture Placement To Open Scene: adds everything furniture placement
    /// needs to the open scene. Only adds what is missing and never turns off existing objects,
    /// so you can also run it again, e.g. after deleting the menu.
    /// </summary>
    public static class FurniturePlacementSetup
    {
        const string XRRigPrefabName = "XR Origin (XR Rig)";
        const string PlaceSoundName = "Button Pop"; // from the XR Interaction Toolkit Starter Assets
        const string MagnetSoundName = "MagnetSnap"; // Assets/RoomInVR/Audio

        [MenuItem(MenuRoot + "Add Furniture Placement To Open Scene")]
        public static void AddToOpenScene()
        {
            Undo.SetCurrentGroupName("Add Furniture Placement");
            var origin = EnsureXRRig();
            EnsureXREventSystem();
            EnsureFloor();

            var controller = Object.FindAnyObjectByType<FurniturePlacementController>(FindObjectsInactive.Include);
            if (!controller) controller = CreatePlacement(origin);
            EnsureSurfacePainting(controller.gameObject);
            EnsureLighting(controller.gameObject);
            if (!Object.FindAnyObjectByType<FurnitureCatalogMenu>(FindObjectsInactive.Include))
                AddCatalogMenu(controller, origin);

            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            Selection.activeObject = controller.gameObject;
            Debug.Log("[Room In VR] Furniture placement is set up. Save the scene. Test with a headset (Quest Link / SteamVR) or the XR Interaction Simulator.", controller);
        }

        /// <summary>Lamp switching (with its on/off symbols) and the room light (evening mode) live next to the furniture placement.</summary>
        static void EnsureLighting(GameObject root)
        {
            var lighting = root.GetComponent<RoomLighting>();
            if (!lighting) lighting = Undo.AddComponent<RoomLighting>(root);
            var so = new SerializedObject(lighting);
            var sky = so.FindProperty("eveningSky");
            if (sky != null && !sky.objectReferenceValue)
            {
                sky.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(LightingFolder + "/Abendhimmel.mat");
                so.ApplyModifiedProperties();
            }
            if (root.GetComponent<LampSwitcher>()) return;
            SetFields(Undo.AddComponent<LampSwitcher>(root),
                ("onSymbol", AssetDatabase.LoadAssetAtPath<Sprite>(LightingFolder + "/Icons/LampOn.png")),
                ("offSymbol", AssetDatabase.LoadAssetAtPath<Sprite>(LightingFolder + "/Icons/LampOff.png")),
                ("background", RoundedSpriteFactory.GetOrCreate(RoundedSpritePath)),
                ("switchOnSound", AssetDatabase.LoadAssetAtPath<AudioClip>(RootFolder + "/Audio/LampSwitchOn.wav")),
                ("switchOffSound", AssetDatabase.LoadAssetAtPath<AudioClip>(RootFolder + "/Audio/LampSwitchOff.wav")));
        }

        /// <summary>
        /// Wall and floor painting and the roof slopes live next to the furniture placement. Also makes hand-placed
        /// floors (with a <see cref="FloorSurface"/>) paintable; generated floors and walls are handled at runtime.
        /// </summary>
        static void EnsureSurfacePainting(GameObject root)
        {
            if (!root.GetComponent<RoomSurfaces>()) Undo.AddComponent<RoomSurfaces>(root);
            if (!root.GetComponent<SurfacePainter>()) Undo.AddComponent<SurfacePainter>(root);
            if (!root.GetComponent<RoofSlopes>()) Undo.AddComponent<RoofSlopes>(root);
            if (!root.GetComponent<RoofSlopeTool>()) Undo.AddComponent<RoofSlopeTool>(root);

            foreach (var floor in Object.FindObjectsByType<FloorSurface>(FindObjectsInactive.Include))
            {
                if (floor.GetComponent<PaintableSurface>() || !floor.GetComponent<Renderer>()) continue;
                var surface = Undo.AddComponent<PaintableSurface>(floor.gameObject);
                surface.Initialize(SurfaceKind.Floor, floor.name);
            }
        }

        static FurniturePlacementController CreatePlacement(XROrigin origin)
        {
            var root = new GameObject("Furniture Placement");
            Undo.RegisterCreatedObjectUndo(root, "Add Furniture Placement");
            var placedParent = new GameObject("Placed Furniture").transform;
            placedParent.SetParent(root.transform, false);

            var layout = root.AddComponent<RoomLayout>();
            var controller = root.AddComponent<FurniturePlacementController>();
            SetFields(layout, ("furnitureParent", placedParent));
            SetFields(controller,
                ("layout", layout),
                ("rayOrigin", FindController(origin, XRRigLookup.RightControllerName)),
                ("validGhostMaterial", GetOrCreateGhostMaterial("PlacementGhost_Valid", new Color(0.25f, 0.9f, 0.45f, 0.45f))),
                ("invalidGhostMaterial", GetOrCreateGhostMaterial("PlacementGhost_Invalid", new Color(1f, 0.25f, 0.25f, 0.45f))),
                ("placeSound", FindAsset<AudioClip>(PlaceSoundName)),
                ("magnetSound", FindAsset<AudioClip>(MagnetSoundName)));
            return controller;
        }

        static void AddCatalogMenu(FurniturePlacementController controller, XROrigin origin)
        {
            var prefab = CatalogMenuPrefabBuilder.GetOrCreate();
            var menu = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller.transform);
            Undo.RegisterCreatedObjectUndo(menu, "Add Catalog Menu");

            // Scene references cannot live in the prefab, so they are set on the instance.
            SetFields(menu.GetComponentInChildren<FurnitureCatalogMenu>(true), ("placement", controller));
            SetFields(menu.GetComponent<HandMenuPanel>(), ("anchor", FindController(origin, XRRigLookup.LeftControllerName)));
        }

        static Transform FindController(XROrigin origin, string controllerName) =>
            origin ? XRRigLookup.FindRecursive(origin.transform, controllerName) : null;

        // ---------------------------------------------------------------- scene helpers

        /// <summary>
        /// Adds the Starter Assets XR rig if the scene has none. Existing objects are never changed;
        /// other active cameras are only reported, so you can decide yourself what to turn off.
        /// </summary>
        static XROrigin EnsureXRRig()
        {
            var origin = Object.FindAnyObjectByType<XROrigin>(FindObjectsInactive.Include);
            if (!origin)
            {
                var prefab = FindAsset<GameObject>(XRRigPrefabName);
                if (!prefab)
                {
                    Debug.LogWarning("[Room In VR] No 'XR Origin (XR Rig)' prefab found. Import the XR Interaction Toolkit 'Starter Assets' sample.");
                    return null;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Undo.RegisterCreatedObjectUndo(instance, "Add XR Origin");
                origin = instance.GetComponent<XROrigin>();

                foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
                {
                    if (cam.transform.IsChildOf(instance.transform)) continue;
                    Debug.LogWarning($"[Room In VR] '{cam.name}' is still active next to the XR Origin's camera. " +
                                     "Turn it off for VR, otherwise two cameras render and Camera.main is ambiguous.", cam);
                }
            }

            if (!Object.FindAnyObjectByType<XRInteractionManager>(FindObjectsInactive.Include))
            {
                var manager = new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
                Undo.RegisterCreatedObjectUndo(manager, "Add XR Interaction Manager");
            }
            return origin;
        }

        /// <summary>
        /// Makes sure controller rays can click UI. Existing input modules are left untouched
        /// (only reported), so nothing of yours is switched off.
        /// </summary>
        static void EnsureXREventSystem()
        {
            var eventSystem = Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (!eventSystem)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
                Undo.RegisterCreatedObjectUndo(go, "Add EventSystem");
                return;
            }
            if (eventSystem.GetComponent<XRUIInputModule>()) return;

            Undo.AddComponent<XRUIInputModule>(eventSystem.gameObject);
            foreach (var module in eventSystem.GetComponents<BaseInputModule>())
            {
                if (module is XRUIInputModule || !module.enabled) continue;
                Debug.LogWarning($"[Room In VR] The EventSystem also has an enabled {module.GetType().Name}. " +
                                 "Only one input module is used at a time; disable it if controller rays cannot click the menu.", module);
            }
        }

        static void EnsureFloor()
        {
            bool sceneHasColliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude)
                .Any(c => !c.isTrigger && !c.GetComponentInParent<XROrigin>());
            if (sceneHasColliders) return;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2f, 1f, 2f); // 20 x 20 m
            floor.AddComponent<FloorSurface>();
            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
            if (floorMaterial) floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            Undo.RegisterCreatedObjectUndo(floor, "Add Floor");
            Debug.Log("[Room In VR] The scene had no colliders, so a 20 x 20 m floor was added.", floor);
        }

        // ---------------------------------------------------------------- asset helpers

        /// <summary>First asset of this type with exactly this name, or null.</summary>
        static T FindAsset<T>(string assetName) where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}") // names like "XR Origin (XR Rig)" confuse the search syntax
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path) == assetName)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .FirstOrDefault();

        static Material GetOrCreateGhostMaterial(string materialName, Color color)
        {
            string path = $"{MaterialsFolder}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;

            EnsureFolder(MaterialsFolder);
            material = PlacementGhost.CreateMaterial(color);
            material.name = materialName;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
