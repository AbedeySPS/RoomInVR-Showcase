using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Shows the snapping grid as a transparent patch around the furniture preview.
    /// The lines stay fixed in the room while the patch follows the preview.
    /// </summary>
    public sealed class PlacementGridVisual
    {
        const int TexturePixels = 64;
        const float Margin = 0.6f;      // meters of grid shown around the furniture
        const float SurfaceOffset = 0.003f;

        readonly Transform quad;
        readonly Material material;
        readonly float cellSize;

        public PlacementGridVisual(float cellSize, Color lineColor)
        {
            this.cellSize = cellSize;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Placement Grid";
            go.layer = 2; // Ignore Raycast
            Object.Destroy(go.GetComponent<Collider>());

            material = PlacementGhost.CreateMaterial(Color.white);
            material.name = "Placement Grid (Runtime)";
            material.mainTexture = CreateLineTexture(lineColor);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f); // visible from both sides
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            quad = go.transform;
            Hide();
        }

        /// <summary>
        /// Shows the grid in the plane of the frame: the frame's x/z plane on the floor, x/y on a wall.
        /// </summary>
        /// <param name="center">Center of the patch (on the surface).</param>
        /// <param name="size">Size of the furniture along the two plane axes (meters).</param>
        public void Show(SnapFrame frame, Vector3 center, Vector2 size, bool onWall)
        {
            Vector2 patch = size + Vector2.one * (2f * Margin);
            Quaternion planeRotation = onWall ? frame.Rotation : frame.Rotation * Quaternion.Euler(90f, 0f, 0f);
            Vector3 normal = planeRotation * Vector3.back;

            quad.SetPositionAndRotation(center + normal * SurfaceOffset, planeRotation);
            quad.localScale = new Vector3(patch.x, patch.y, 1f);

            // Texture coordinates follow the room position, so the lines do not move with the patch.
            Vector3 local = Quaternion.Inverse(planeRotation) * (center - frame.Origin);
            Vector2 lowerLeft = new Vector2(local.x, local.y) - patch / 2f;
            material.mainTextureScale = patch / cellSize;
            material.mainTextureOffset = lowerLeft / cellSize;
            if (!quad.gameObject.activeSelf) quad.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (quad && quad.gameObject.activeSelf) quad.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            if (quad) Object.Destroy(quad.gameObject);
            Object.Destroy(material.mainTexture);
            Object.Destroy(material);
        }

        /// <summary>One grid cell: a thin line on the left and bottom edge, transparent elsewhere.</summary>
        static Texture2D CreateLineTexture(Color lineColor)
        {
            var texture = new Texture2D(TexturePixels, TexturePixels, TextureFormat.RGBA32, mipChain: true)
            {
                name = "Placement Grid Lines",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            var pixels = new Color[TexturePixels * TexturePixels];
            for (int y = 0; y < TexturePixels; y++)
                for (int x = 0; x < TexturePixels; x++)
                    pixels[y * TexturePixels + x] = x < 2 || y < 2 ? lineColor : Color.clear;
            texture.SetPixels(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return texture;
        }
    }
}
