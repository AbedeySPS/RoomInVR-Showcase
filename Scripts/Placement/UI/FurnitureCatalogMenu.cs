using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace RoomInVR.Placement
{
    /// <summary>
    /// The furniture page of the hand menu: browses the <see cref="FurnitureCatalog"/>, starts placing
    /// the clicked piece, shows the grid/magnet switches and a hint that explains the controls
    /// for the current situation. The layout is designed in the menu prefab; the hint texts can be
    /// edited in the Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public class FurnitureCatalogMenu : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] FurnitureCatalog catalog;
        public FurnitureCatalog Catalog => catalog;
        [Tooltip("Empty = found in the scene.")]
        [SerializeField] FurniturePlacementController placement;
        [Tooltip("Off: the furniture page (everything but lamps). On: the light page (only lamps).")]
        [SerializeField] bool showsLamps;

        [Header("UI (set up in the prefab)")]
        [SerializeField] PagedCatalogView<FurnitureItem> catalogView = new();
        [SerializeField] TMP_Text hintLabel;
        [Tooltip("Optional. Switches the grid on and off.")]
        [SerializeField] ToggleSwitch gridSwitch;
        [Tooltip("Optional. Switches the magnet (snapping to walls and neighbors) on and off.")]
        [SerializeField] ToggleSwitch magnetSwitch;

        [Tooltip("Tile text. {0} = name, {1} = width, {2} = depth, {3} = height (cm).")]
        [SerializeField] string itemLabelFormat = "{0}\n<size=75%><alpha=#B0>{1} × {2} × {3} cm";

        [Header("Hints (rich text allowed)")]
        [SerializeField, TextArea(3, 6)] string idleHint =
            "<b>Neues Möbel:</b> Möbel mit dem Trigger (rechts) auswählen, dann auf den Boden zeigen.\n" +
            "<b>Verschieben:</b> Mit dem Strahl auf ein Möbel zeigen, Grip (rechts) gedrückt halten, " +
            "verschieben und loslassen.";
        [Tooltip("{0} = name of the furniture.")]
        [SerializeField, TextArea(3, 6)] string placingHint =
            "<b>{0} platzieren</b> – auf den Boden zeigen\n" +
            "Trigger (rechts): absetzen\n" +
            "X / Y (links): drehen (ohne Raster: gedrückt halten)\n" +
            "B (rechts): abbrechen";
        [Tooltip("{0} = name of the furniture. Used for wall furniture.")]
        [SerializeField, TextArea(3, 6)] string wallPlacingHint =
            "<b>{0} aufhängen</b> – auf eine Wand zeigen\n" +
            "Trigger (rechts): aufhängen\n" +
            "B (rechts): abbrechen";
        [Tooltip("{0} = name of the furniture. Used for ceiling lamps.")]
        [SerializeField, TextArea(3, 6)] string ceilingPlacingHint =
            "<b>{0} aufhängen</b> – auf die Decke zeigen\n" +
            "Trigger (rechts): aufhängen\n" +
            "X / Y (links): drehen      B (rechts): abbrechen";
        [SerializeField, TextArea(3, 6)] string movingHint =
            "<b>Möbel verschieben</b> – Grip gedrückt halten und zur neuen Stelle verschieben\n" +
            "Grip loslassen: absetzen\n" +
            "X / Y (links): drehen (ohne Raster: gedrückt halten)\n" +
            "B (rechts): löschen";

        void Awake()
        {
            if (!placement) placement = FindAnyObjectByType<FurniturePlacementController>();
            if (!catalog) Debug.LogWarning("[Catalog Menu] No FurnitureCatalog assigned.", this);

            catalogView.ItemClicked += OnItemClicked;
            catalogView.Build(
                catalog ? catalog.Categories.Where(c => catalog.InCategory(c).Any(i => i.IsLamp == showsLamps)).ToList() : new List<string>(),
                category => catalog.InCategory(category).Where(i => i.IsLamp == showsLamps).ToList(),
                (button, item) => { button.SetLabel(ItemLabel(item)); button.SetIcon(item.Icon); },
                item => placement && placement.CurrentItem == item);

            if (gridSwitch) gridSwitch.SetOnClick(() => { if (placement) placement.GridEnabled = !placement.GridEnabled; });
            if (magnetSwitch) magnetSwitch.SetOnClick(() => { if (placement) placement.MagnetEnabled = !placement.MagnetEnabled; });
        }

        void OnEnable()
        {
            if (!placement) return;
            placement.PlacementStarted += OnPlacementStarted;
            placement.PlacementEnded += RefreshSelection;
            placement.PlacementAidsChanged += RefreshSwitches;
            RefreshSwitches();
            RefreshSelection();
        }

        void OnDisable()
        {
            if (!placement) return;
            placement.PlacementStarted -= OnPlacementStarted;
            placement.PlacementEnded -= RefreshSelection;
            placement.PlacementAidsChanged -= RefreshSwitches;
        }

        void OnItemClicked(FurnitureItem item)
        {
            if (!placement) return;
            if (placement.CurrentItem == item) placement.CancelPlacement();
            else placement.BeginPlacement(item);
        }

        void OnPlacementStarted(FurnitureItem _) => RefreshSelection();

        string ItemLabel(FurnitureItem item)
        {
            Vector3 size = item.PlacementBounds.size * 100f;
            return string.Format(itemLabelFormat, item.DisplayName,
                Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.z), Mathf.RoundToInt(size.y));
        }

        void RefreshSwitches()
        {
            if (gridSwitch) gridSwitch.SetOn(placement.GridEnabled);
            if (magnetSwitch) magnetSwitch.SetOn(placement.MagnetEnabled);
        }

        void RefreshSelection()
        {
            catalogView.RefreshSelection();
            hintLabel.text = HintText(placement ? placement.CurrentItem : null);
        }

        string HintText(FurnitureItem placingItem)
        {
            if (!placement || !placement.IsBusy) return idleHint;
            if (!placingItem) return movingHint;
            string hint = placingItem.Mount switch
            {
                FurnitureMount.Wall => wallPlacingHint,
                FurnitureMount.Ceiling => ceilingPlacingHint,
                _ => placingHint,
            };
            return string.Format(hint, placingItem.DisplayName);
        }
    }
}
