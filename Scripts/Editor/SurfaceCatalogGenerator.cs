using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoomInVR.Surfaces;
using UnityEditor;
using UnityEngine;
using static RoomInVR.Placement.Editor.RoomInVREditorUtility;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// Tools > Room In VR > Generate Surface Catalog: creates a material and a <see cref="SurfaceFinish"/>
    /// for every color of the <see cref="SurfacePalette"/> and for every covering in the textures folder
    /// ("Textures/Wand/&lt;Name&gt;/" and "Textures/Boden/&lt;Name&gt;/", each with a color and an optional
    /// normal map), and collects them in the <see cref="SurfaceCatalog"/>.
    /// </summary>
    public static class SurfaceCatalogGenerator
    {
        const string LitShader = "Universal Render Pipeline/Lit";
        const float PaintSmoothness = 0.12f; // matte wall paint
        const float CoveringSmoothness = 0.25f;
        const int SwatchSize = 128;

        static string MaterialsFolder => SurfacesFolder + "/Materials";
        static string FinishesFolder => SurfacesFolder + "/Finishes";
        public static string SwatchesFolder => SurfacesFolder + "/Swatches";

        /// <summary>
        /// Texture sub folder -> its menu tab and the surface "apply to all" uses by default.
        /// Every finish can be used on every surface (e.g. floor tiles on a wall).
        /// </summary>
        static readonly (string folder, SurfaceKind defaultSurface, string category)[] CoveringFolders =
        {
            ("Wand", SurfaceKind.Wall, "Wandbeläge"),
            ("Boden", SurfaceKind.Floor, "Böden"),
            ("Decke", SurfaceKind.Ceiling, "Decken"),
        };

        public static SurfaceCatalog GetOrCreate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SurfaceCatalog>(SurfaceCatalogPath);
            return catalog ? catalog : Generate();
        }

        [MenuItem(MenuRoot + "Generate Surface Catalog")]
        public static SurfaceCatalog Generate()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(FinishesFolder);
            EnsureFolder(SwatchesFolder);
            EnsureFolder(SurfaceTexturesFolder);

            var finishes = new List<SurfaceFinish>();
            var swatch = RoundedSpriteFactory.GetOrCreate(RoundedSpritePath);
            foreach (var (name, group, hex) in SurfacePalette.Colors)
                finishes.Add(CreatePaint(name, group, hex, swatch));
            foreach (var (folder, defaultSurface, category) in CoveringFolders)
                finishes.AddRange(CreateCoverings($"{SurfaceTexturesFolder}/{folder}", defaultSurface, category));

            var catalog = AssetDatabase.LoadAssetAtPath<SurfaceCatalog>(SurfaceCatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<SurfaceCatalog>();
                AssetDatabase.CreateAsset(catalog, SurfaceCatalogPath);
            }
            catalog.SetFinishes(finishes);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Room In VR] Surface catalog has {finishes.Count} finishes: {SurfaceCatalogPath}", catalog);
            return catalog;
        }

        static SurfaceFinish CreatePaint(string name, string group, string hex, Sprite swatch)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            var material = GetOrCreateMaterial($"Farbe_{name}", out _);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", PaintSmoothness);
            EditorUtility.SetDirty(material);

            var finish = GetOrCreateFinish($"Farbe_{name}");
            finish.Configure(name, group, material, SurfaceKind.All, SurfaceKind.Wall, swatch, color);
            EditorUtility.SetDirty(finish);
            return finish;
        }

        static IEnumerable<SurfaceFinish> CreateCoverings(string folder, SurfaceKind defaultSurface, string category)
        {
            if (!AssetDatabase.IsValidFolder(folder)) yield break;
            foreach (var coveringFolder in AssetDatabase.GetSubFolders(folder).OrderBy(f => f))
            {
                var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { coveringFolder })
                    .Select(AssetDatabase.GUIDToAssetPath).ToList();
                string colorPath = textures.FirstOrDefault(IsColorMap) ?? textures.FirstOrDefault(p => !IsNormalMap(p));
                if (colorPath == null) continue;
                // Unity expects OpenGL normal maps ("NormalGL" / "nor_gl"), so prefer those over DirectX ones.
                string normalPath = textures.Where(IsNormalMap).OrderByDescending(p => p.ToLowerInvariant().Contains("gl")).FirstOrDefault();

                string name = Path.GetFileName(coveringFolder);
                string assetName = $"{Path.GetFileName(folder)}_{name}";
                var colorMap = AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath);

                var material = GetOrCreateMaterial(assetName, out bool isNew);
                material.SetColor("_BaseColor", Color.white);
                material.SetTexture("_BaseMap", colorMap);
                if (isNew) material.SetFloat("_Smoothness", CoveringSmoothness); // tiling and smoothness stay yours after that
                if (normalPath != null)
                {
                    material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                    material.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(material);

                var finish = GetOrCreateFinish(assetName);
                finish.Configure(name.Replace('_', ' '), category, material, SurfaceKind.All, defaultSurface,
                    CreateSwatch(colorMap, $"{SwatchesFolder}/{assetName}.png"), Color.white);
                EditorUtility.SetDirty(finish);
                yield return finish;
            }
        }

        // File name conventions of ambientCG ("..._NormalGL.jpg", "..._Color.jpg") and Poly Haven ("..._nor_gl_1k.jpg", "..._diff_1k.jpg").
        public static bool IsNormalMap(string path)
        {
            string file = Path.GetFileName(path).ToLowerInvariant();
            return file.Contains("normal") || file.Contains("_nor_") || file.Contains("_nor.");
        }

        static bool IsColorMap(string path)
        {
            string file = Path.GetFileName(path).ToLowerInvariant();
            return file.Contains("color") || file.Contains("albedo") || file.Contains("diff");
        }

        /// <summary>
        /// The generated walls and floor have texture coordinates in meters,
        /// so a new covering material repeats its texture once per meter (change "Tiling" to resize).
        /// </summary>
        static Material GetOrCreateMaterial(string assetName, out bool isNew)
        {
            string path = $"{MaterialsFolder}/{assetName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            isNew = !material;
            if (isNew)
            {
                material = new Material(Shader.Find(LitShader)) { name = assetName };
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static SurfaceFinish GetOrCreateFinish(string assetName)
        {
            string path = $"{FinishesFolder}/{assetName}.asset";
            var finish = AssetDatabase.LoadAssetAtPath<SurfaceFinish>(path);
            if (finish) return finish;
            finish = ScriptableObject.CreateInstance<SurfaceFinish>();
            AssetDatabase.CreateAsset(finish, path);
            return finish;
        }

        /// <summary>Saves a small copy of the color map as the menu swatch.</summary>
        static Sprite CreateSwatch(Texture2D colorMap, string path)
        {
            var target = RenderTexture.GetTemporary(SwatchSize, SwatchSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Graphics.Blit(colorMap, target);
            RenderTexture.active = target;
            var swatch = new Texture2D(SwatchSize, SwatchSize, TextureFormat.RGBA32, false);
            swatch.ReadPixels(new Rect(0, 0, SwatchSize, SwatchSize), 0, 0);
            swatch.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);

            File.WriteAllBytes(path, swatch.EncodeToPNG());
            Object.DestroyImmediate(swatch);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }

    /// <summary>Import settings for coverings (normal maps, size limit for Quest) and their menu swatches.</summary>
    class SurfaceTextureImportSettings : AssetPostprocessor
    {
        const int MaxTextureSize = 1024;

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(RoomInVREditorUtility.SurfaceTexturesFolder))
            {
                importer.maxTextureSize = MaxTextureSize;
                if (SurfaceCatalogGenerator.IsNormalMap(assetPath))
                    importer.textureType = TextureImporterType.NormalMap;
            }
            else if (assetPath.StartsWith(SurfaceCatalogGenerator.SwatchesFolder))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
            }
        }
    }
}
