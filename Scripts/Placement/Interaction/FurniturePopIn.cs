using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// Lets furniture "pop" into place: it grows to its size with a small overshoot.
    /// Added on demand and disabled while idle.
    /// </summary>
    [DisallowMultipleComponent]
    public class FurniturePopIn : MonoBehaviour
    {
        const float Duration = 0.35f;

        Vector3 targetScale;
        float startFactor;
        float elapsed;

        /// <param name="startFactor">Size at the start relative to the final size (0 = grows from nothing).</param>
        public static void Play(Transform target, float startFactor = 0f)
        {
            bool running = target.TryGetComponent(out FurniturePopIn pop) && pop.enabled;
            if (!pop) pop = target.gameObject.AddComponent<FurniturePopIn>();
            if (!running) pop.targetScale = target.localScale;

            pop.startFactor = startFactor;
            pop.elapsed = 0f;
            pop.enabled = true;
            pop.Apply(0f);
        }

        /// <summary>Jumps to the final size, e.g. before the furniture is measured or moved again.</summary>
        public static void Complete(Transform target)
        {
            if (target.TryGetComponent(out FurniturePopIn pop) && pop.enabled) pop.Finish();
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= Duration) Finish();
            else Apply(elapsed / Duration);
        }

        void Apply(float t) => transform.localScale = targetScale * Mathf.LerpUnclamped(startFactor, 1f, EaseOutBack(t));

        void Finish()
        {
            transform.localScale = targetScale;
            enabled = false;
        }

        /// <summary>Goes a bit past 1 and settles back (overshoot).</summary>
        static float EaseOutBack(float t)
        {
            const float overshoot = 1.70158f;
            float u = t - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }
    }
}
