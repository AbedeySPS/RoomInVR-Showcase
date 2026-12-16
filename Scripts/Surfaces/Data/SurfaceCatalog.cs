using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoomInVR.Surfaces
{
    /// <summary>The paint colors and coverings the user can choose from, in menu order.</summary>
    [CreateAssetMenu(menuName = "Room In VR/Surface Catalog", fileName = "SurfaceCatalog")]
    public class SurfaceCatalog : ScriptableObject
    {
        [SerializeField] List<SurfaceFinish> finishes = new();

        public IReadOnlyList<SurfaceFinish> Finishes => finishes;

        public IReadOnlyList<string> Categories =>
            finishes.Where(f => f != null && f.IsValid).Select(f => f.Category).Distinct().ToList();

        public IReadOnlyList<SurfaceFinish> InCategory(string category) =>
            finishes.Where(f => f != null && f.IsValid && f.Category == category).ToList();

        /// <summary>Finds a finish by <see cref="SurfaceFinish.Id"/>, e.g. when a saved room is loaded. Null if unknown.</summary>
        public SurfaceFinish Find(string id) =>
            string.IsNullOrEmpty(id) ? null : finishes.FirstOrDefault(f => f != null && f.IsValid && f.Id == id);

        public void SetFinishes(IEnumerable<SurfaceFinish> newFinishes)
        {
            finishes = newFinishes.Where(f => f != null).ToList();
        }
    }
}
