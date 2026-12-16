using UnityEngine;
using UnityEngine.Rendering;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Transparent preview copy of a furniture model. Green when the spot is free, red when blocked.
    /// Has no colliders and no behaviours, so it never interferes with physics or interaction.
    /// </summary>
    public sealed class PlacementGhost
    {
        readonly GameObject root;
        readonly Renderer[] renderers;
        readonly Material validMaterial;
        readonly Material invalidMaterial;
        bool? isValid;

        PlacementGhost(GameObject root, Material valid, Material invalid)
        {
            this.root = root;
            validMaterial = valid;
            invalidMaterial = invalid;
            renderers = root.GetComponentsInChildren<Renderer>(true);
            SetValid(true);
        }

        public static PlacementGhost Create(GameObject source, Vector3 scale, Material valid, Material invalid)
        {
            // Instantiate below an inactive holder so no Awake/OnEnable of the copy ever runs.
            var holder = new GameObject("PlacementGhostHolder");
            holder.SetActive(false);
            var copy = Object.Instantiate(source, holder.transform);
            copy.name = source.name + " (Preview)";
            StripToVisuals(copy);

            copy.transform.SetParent(null, false);
            copy.transform.localScale = scale;
            Object.Destroy(holder);
            SetLayerRecursive(copy, 2); // Ignore Raycast
            copy.SetActive(true);
            return new PlacementGhost(copy, valid, invalid);
        }

        public void SetPose(Vector3 position, Quaternion rotation) => root.transform.SetPositionAndRotation(position, rotation);

        public void SetVisible(bool visible)
        {
            if (root.activeSelf != visible) root.SetActive(visible);
        }

        public void SetValid(bool valid)
        {
            if (isValid == valid) return;
            isValid = valid;
            var mat = valid ? validMaterial : invalidMaterial;
            foreach (var r in renderers)
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        public void Destroy()
        {
            if (root) Object.Destroy(root);
        }

        static void StripToVisuals(GameObject go)
        {
            // Behaviours first (they may [RequireComponent] colliders/rigidbodies), then physics.
            foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
            foreach (var j in go.GetComponentsInChildren<Joint>(true)) Object.DestroyImmediate(j);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        /// <summary>Creates a transparent unlit URP material at runtime (fallback if none is assigned).</summary>
        public static Material CreateMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = "PlacementGhost (Runtime)" };
            ConfigureTransparent(mat, color);
            return mat;
        }

        public static void ConfigureTransparent(Material mat, Color color)
        {
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
        }
    }
}
