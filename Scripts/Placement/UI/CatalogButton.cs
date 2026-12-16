using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RoomInVR.Placement
{
    /// <summary>
    /// One button in the catalog menu (category tab or furniture tile).
    /// Design it in the menu prefab; the menu copies it and only sets text, icon and selection.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class CatalogButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] TMP_Text label;
        [Tooltip("Optional. Hidden when the item has no icon.")]
        [SerializeField] Image icon;
        [SerializeField] Color normalColor = new(0.23f, 0.21f, 0.19f, 1f);
        [SerializeField] Color selectedColor = new(0.80f, 0.47f, 0.32f, 1f);
        [SerializeField] Color labelColor = new(0.96f, 0.94f, 0.91f, 1f);
        [Tooltip("Text color while selected, e.g. dark text on a light selected tab.")]
        [SerializeField] Color selectedLabelColor = new(0.96f, 0.94f, 0.91f, 1f);

        public void SetLabel(string text) => label.text = text;

        public void SetIcon(Sprite sprite) => SetIcon(sprite, Color.white);

        /// <param name="tint">Multiplied with the sprite, e.g. a white swatch tinted in a paint color.</param>
        public void SetIcon(Sprite sprite, Color tint)
        {
            if (!icon) return;
            icon.sprite = sprite;
            icon.color = tint;
            icon.gameObject.SetActive(sprite != null);
        }

        public void SetSelected(bool selected)
        {
            background.color = selected ? selectedColor : normalColor;
            label.color = selected ? selectedLabelColor : labelColor;
        }

        public void SetOnClick(UnityAction onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }
    }
}
