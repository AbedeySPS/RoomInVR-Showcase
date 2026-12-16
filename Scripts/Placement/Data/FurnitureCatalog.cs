using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>The list of furniture the user can choose from.</summary>
    [CreateAssetMenu(menuName = "Room In VR/Furniture Catalog", fileName = "FurnitureCatalog")]
    public class FurnitureCatalog : ScriptableObject
    {
        [SerializeField] List<FurnitureItem> items = new();

        public IReadOnlyList<FurnitureItem> Items => items;

        public IReadOnlyList<string> Categories =>
            items.Where(i => i != null && i.IsValid).Select(i => i.Category).Distinct().ToList();

        public IReadOnlyList<FurnitureItem> InCategory(string category) =>
            items.Where(i => i != null && i.IsValid && i.Category == category).ToList();

        /// <summary>Finds an item by <see cref="FurnitureItem.Id"/>, e.g. when a saved room is loaded. Null if unknown.</summary>
        public FurnitureItem Find(string id) =>
            string.IsNullOrEmpty(id) ? null : items.FirstOrDefault(i => i != null && i.IsValid && i.Id == id);

        public void SetItems(IEnumerable<FurnitureItem> newItems)
        {
            items = newItems.Where(i => i != null).ToList();
        }
    }
}
