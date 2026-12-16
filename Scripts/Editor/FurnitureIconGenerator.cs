using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static RoomInVR.Placement.Editor.RoomInVREditorUtility;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// Renders a preview picture of every catalog item into a PNG (in an isolated preview scene)
    /// and assigns it as the item's icon. Run it again after adding furniture.
    /// </summary>
    public static class FurnitureIconGenerator
    {
        const int IconSize = 256;
        const float FieldOfView = 25f;
        // Looks at the model's front from slightly above and 35 degrees to the side.
        static readonly Quaternion ViewRotation = Quaternion.Euler(20f, FurnitureFacing.FrontYaw + 180f + 35f, 0f);
        // Same color as the tiles, so the icon blends in even if a pipeline drops the alpha.
        static readonly Color BackgroundColor = new(0.22f, 0.25f, 0.30f, 0f);

        [MenuItem(MenuRoot + "Generate Furniture Icons")]
        public static void GenerateAll()
        {
            var catalog = FurnitureCatalogGenerator.GetOrCreate();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var camera = CreateStudio(scene);
                RenderAllIcons(catalog, scene, camera);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh(); // imports the PNGs as sprites (see FurnitureIconImportSettings)
            AssignIcons(catalog);
        }

        static void RenderAllIcons(FurnitureCatalog catalog, Scene scene, Camera camera)
        {
            var items = catalog.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null || !item.IsValid) continue;
                if (EditorUtility.DisplayCancelableProgressBar("Rendering furniture icons", item.DisplayName, i / (float)items.Count))
                    break;

                var texture = Render(item, scene, camera);
                string path = IconPath(item);
                EnsureFolder(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
        }

        static void AssignIcons(FurnitureCatalog catalog)
        {
            int assigned = 0;
            foreach (var item in catalog.Items)
            {
                var sprite = item ? AssetDatabase.LoadAssetAtPath<Sprite>(IconPath(item)) : null;
                if (!sprite) continue;
                item.SetIcon(sprite);
                EditorUtility.SetDirty(item);
                assigned++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Room In VR] {assigned} furniture icons generated in {IconsFolder}.");
        }

        static string IconPath(FurnitureItem item)
        {
            string packFolder = FurnitureCatalogGenerator.PackFolderOf(AssetDatabase.GetAssetPath(item.Prefab));
            return $"{IconsFolder}/{packFolder}/{item.Prefab.name}.png";
        }

        // ---------------------------------------------------------------- rendering

        /// <summary>Camera and lights in the preview scene, reused for all icons.</summary>
        static Camera CreateStudio(Scene scene)
        {
            AddLight(scene, Quaternion.Euler(40f, 150f, 0f), 1.3f);  // key light
            AddLight(scene, Quaternion.Euler(15f, -40f, 0f), 0.5f);  // fill light from the other side

            var go = new GameObject("Icon Camera");
            SceneManager.MoveGameObjectToScene(go, scene);
            var camera = go.AddComponent<Camera>();
            camera.scene = scene;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            camera.fieldOfView = FieldOfView;
            camera.enabled = false; // only renders when asked
            return camera;
        }

        static void AddLight(Scene scene, Quaternion rotation, float intensity)
        {
            var go = new GameObject("Light");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
        }

        static Texture2D Render(FurnitureItem item, Scene scene, Camera camera)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(item.Prefab, scene);
            try
            {
                model.transform.SetPositionAndRotation(Vector3.zero, item.BaseRotation);
                FrameBounds(camera, WorldBounds(model));
                return RenderToTexture(camera);
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        /// <summary>Moves the camera so the whole model fits into the picture.</summary>
        static void FrameBounds(Camera camera, Bounds bounds)
        {
            float radius = Mathf.Max(bounds.extents.magnitude, 0.01f);
            float distance = radius / Mathf.Sin(FieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.SetPositionAndRotation(bounds.center - ViewRotation * Vector3.forward * distance, ViewRotation);
            camera.nearClipPlane = Mathf.Max(0.01f, distance - 2f * radius);
            camera.farClipPlane = distance + 2f * radius;
        }

        static Texture2D RenderToTexture(Camera camera)
        {
            var descriptor = new RenderTextureDescriptor(IconSize, IconSize, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = 4,
                sRGB = true,
            };
            var renderTexture = RenderTexture.GetTemporary(descriptor);
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                camera.Render();

                RenderTexture.active = renderTexture;
                var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
                texture.Apply();
                return texture;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }

        static Bounds WorldBounds(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(model.transform.position, Vector3.one * 0.5f);
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }
    }

    /// <summary>Imports everything in the icons folder as UI sprites.</summary>
    class FurnitureIconImportSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            // Furniture previews and the lamp on/off symbols.
            if (!assetPath.StartsWith(RoomInVREditorUtility.IconsFolder) &&
                !assetPath.StartsWith(RoomInVREditorUtility.LightingFolder + "/Icons")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
        }
    }
}
