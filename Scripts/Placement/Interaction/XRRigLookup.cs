using Unity.XR.CoreUtils;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>Finds the controllers of the XR rig (XRI Starter Assets naming) when nothing is assigned.</summary>
    public static class XRRigLookup
    {
        public const string RightControllerName = "Right Controller";
        public const string LeftControllerName = "Left Controller";

        public static Transform FindController(bool right)
        {
            string controllerName = right ? RightControllerName : LeftControllerName;
            var origin = Object.FindAnyObjectByType<XROrigin>();
            if (origin)
            {
                var found = FindRecursive(origin.transform, controllerName);
                if (found) return found;
            }

            var go = GameObject.Find(controllerName);
            return go ? go.transform : null;
        }

        public static Transform FindRecursive(Transform parent, string childName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == childName) return child;
                var found = FindRecursive(child, childName);
                if (found) return found;
            }
            return null;
        }
    }
}
