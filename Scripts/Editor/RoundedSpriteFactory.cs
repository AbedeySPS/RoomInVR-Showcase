using System.IO;
using UnityEditor;
using UnityEngine;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// Creates a white, anti-aliased rounded rectangle sprite for UI backgrounds (9-sliced,
    /// so it stretches to any size). The visible corner radius of an Image is set with
    /// <c>pixelsPerUnitMultiplier = Radius / wantedRadius</c>.
    /// </summary>
    public static class RoundedSpriteFactory
    {
        /// <summary>Corner radius of the sprite in pixels (at multiplier 1).</summary>
        public const int Radius = 32;
        const int Size = 2 * Radius + 2;

        public static Sprite GetOrCreate(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite) return sprite;

            RoomInVREditorUtility.EnsureFolder(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, CreateTexturePng());
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * Radius;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static byte[] CreateTexturePng()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * Coverage(x, y)));
            texture.SetPixels32(pixels);
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            return png;
        }

        /// <summary>How much of the pixel lies inside the rounded rectangle (0..1), for smooth edges.</summary>
        static float Coverage(int x, int y)
        {
            // Distance from the pixel center to the nearest corner circle center (0 outside the corners).
            float cx = Mathf.Max(Radius - (x + 0.5f), (x + 0.5f) - (Size - Radius), 0f);
            float cy = Mathf.Max(Radius - (y + 0.5f), (y + 0.5f) - (Size - Radius), 0f);
            float distance = Mathf.Sqrt(cx * cx + cy * cy);
            return Mathf.Clamp01(Radius - distance + 0.5f);
        }
    }
}
