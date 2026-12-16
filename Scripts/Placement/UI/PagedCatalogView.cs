using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoomInVR.Placement
{
    /// <summary>
    /// The browsing part of a catalog menu: category tabs and a paged grid of item tiles.
    /// Copies the template buttons from the prefab; the owning menu decides what a tile shows,
    /// which item is selected and what a click does. Used by the furniture and the room menu.
    /// </summary>
    [Serializable]
    public class PagedCatalogView<TItem> where TItem : class
    {
        [Tooltip("Inactive template for category tabs. Copies are added next to it.")]
        [SerializeField] CatalogButton categoryTemplate;
        [Tooltip("Inactive template for item tiles. Copies are added next to it.")]
        [SerializeField] CatalogButton itemTemplate;
        [Tooltip("Should match the item grid (columns x rows).")]
        [SerializeField, Min(1)] int itemsPerPage = 9;
        [SerializeField] Button previousPageButton;
        [SerializeField] Button nextPageButton;
        [SerializeField] TMP_Text pageLabel;

        /// <summary>Raised when the user clicks an item tile.</summary>
        public event Action<TItem> ItemClicked;

        readonly List<CatalogButton> categoryButtons = new();
        readonly List<CatalogButton> itemButtons = new();
        IReadOnlyList<string> categories = Array.Empty<string>();
        IReadOnlyList<TItem> items = Array.Empty<TItem>();
        Func<string, IReadOnlyList<TItem>> itemsInCategory;
        Action<CatalogButton, TItem> showItem;
        Func<TItem, bool> isSelected;
        string currentCategory;
        int page;

        int PageCount => Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)itemsPerPage));

        /// <param name="showItem">Fills a tile (label, icon) for an item.</param>
        /// <param name="isSelected">Whether an item is highlighted, e.g. the one being placed.</param>
        public void Build(IReadOnlyList<string> categoryNames, Func<string, IReadOnlyList<TItem>> itemsOfCategory,
            Action<CatalogButton, TItem> showItem, Func<TItem, bool> isSelected)
        {
            categories = categoryNames;
            itemsInCategory = itemsOfCategory;
            this.showItem = showItem;
            this.isSelected = isSelected;

            categoryTemplate.gameObject.SetActive(false);
            foreach (var category in categories)
            {
                var button = CreateFromTemplate(categoryTemplate);
                button.SetLabel(category);
                button.SetOnClick(() => SelectCategory(category));
                categoryButtons.Add(button);
            }

            itemTemplate.gameObject.SetActive(false);
            for (int slot = 0; slot < itemsPerPage; slot++)
            {
                int slotIndex = slot; // captured by the click handler
                var button = CreateFromTemplate(itemTemplate);
                button.SetOnClick(() => { var item = ItemInSlot(slotIndex); if (item != null) ItemClicked?.Invoke(item); });
                itemButtons.Add(button);
            }

            previousPageButton.onClick.AddListener(() => ShowPage(page - 1));
            nextPageButton.onClick.AddListener(() => ShowPage(page + 1));
            SelectCategory(categories.Count > 0 ? categories[0] : null);
        }

        public void SelectCategory(string category)
        {
            currentCategory = category;
            items = category != null ? itemsInCategory(category) : Array.Empty<TItem>();
            ShowPage(0);
        }

        /// <summary>Updates the highlighted category and items.</summary>
        public void RefreshSelection()
        {
            for (int i = 0; i < categoryButtons.Count; i++)
                categoryButtons[i].SetSelected(categories[i] == currentCategory);
            for (int slot = 0; slot < itemButtons.Count; slot++)
            {
                var item = ItemInSlot(slot);
                itemButtons[slot].SetSelected(item != null && isSelected(item));
            }
        }

        void ShowPage(int newPage)
        {
            page = Mathf.Clamp(newPage, 0, PageCount - 1);
            for (int slot = 0; slot < itemButtons.Count; slot++)
            {
                var item = ItemInSlot(slot);
                itemButtons[slot].gameObject.SetActive(item != null);
                if (item != null) showItem(itemButtons[slot], item);
            }

            pageLabel.text = $"{page + 1} / {PageCount}";
            previousPageButton.interactable = page > 0;
            nextPageButton.interactable = page < PageCount - 1;
            RefreshSelection();
        }

        TItem ItemInSlot(int slot)
        {
            int index = page * itemsPerPage + slot;
            return index < items.Count ? items[index] : null;
        }

        static CatalogButton CreateFromTemplate(CatalogButton template)
        {
            var copy = UnityEngine.Object.Instantiate(template, template.transform.parent);
            copy.gameObject.SetActive(true);
            return copy;
        }
    }
}
