using System.Globalization;
using RoomInVR.Placement;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RoomInVR.Surfaces
{
    /// <summary>
    /// The room page of the hand menu: browses the <see cref="SurfaceCatalog"/> (colors and coverings),
    /// puts the clicked finish on the brush (<see cref="SurfacePainter"/>) and explains the controls.
    /// Also turns the roof slope tool (<see cref="RoofSlopeTool"/>) on and off.
    /// </summary>
    [DisallowMultipleComponent]
    public class RoomSurfaceMenu : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] SurfaceCatalog catalog;
        public SurfaceCatalog Catalog => catalog;
        [Tooltip("Empty = found in the scene.")]
        [SerializeField] SurfacePainter painter;

        [Header("UI (set up in the prefab)")]
        [SerializeField] PagedCatalogView<SurfaceFinish> catalogView = new();
        [Tooltip("Paints all fitting surfaces with the finish on the brush.")]
        [SerializeField] Button applyToAllButton;
        [SerializeField] TMP_Text hintLabel;

        [Header("Hints (rich text allowed)")]
        [SerializeField, TextArea(3, 6)] string idleHint =
            "<b>Farbe oder Belag wählen</b>, dann mit dem Strahl auf eine Wand oder den Boden zeigen – " +
            "die Fläche zeigt sofort eine Vorschau.";
        [Tooltip("{0} = name of the finish, {1} = label of the apply-to-all button.")]
        [SerializeField, TextArea(3, 6)] string paintingHint =
            "<b>{0}</b> – auf eine Wand oder den Boden zeigen\n" +
            "Trigger (rechts): auftragen, beliebig oft\n" +
            "„{1}“: alles auf einmal\n" +
            "B (rechts): fertig";

        [Header("Roof slope")]
        [Tooltip("Empty = found in the scene or added next to the brush.")]
        [SerializeField] RoofSlopeTool roofSlopeTool;
        [Tooltip("Turns the roof slope tool on and off. Empty = created below the apply-to-all button.")]
        [SerializeField] Button roofSlopeButton;
        [SerializeField] string roofSlopeLabel = "Dachschräge ziehen";
        [SerializeField] string roofSlopeActiveLabel = "Dachschräge fertig";
        [SerializeField, TextArea(3, 6)] string roofSlopeHint =
            "<b>Dachschräge</b> – auf eine gerade Außenwand zeigen\n" +
            "Trigger halten: zu dir ziehen = Schräge, hoch/runter = Kniestock\n" +
            "Loslassen: übernehmen · B (rechts): abbrechen bzw. fertig";
        [Tooltip("{0} = knee wall height, {1} = how far the top edge is pulled in (meters, already formatted).")]
        [SerializeField] string roofSlopeValues = "\nKniestock <b>{0} m</b> · Schräge <b>{1} m</b>";
        [SerializeField] string roofSlopeOtherWall = "\nNur gerade Außenwände können schräg werden.";

        [Header("Apply-to-all button label")]
        [SerializeField] string allWallsLabel = "Alle Wände";
        [SerializeField] string wholeFloorLabel = "Ganzer Boden";
        [SerializeField] string wholeCeilingLabel = "Ganze Decke";

        TMP_Text applyToAllLabel;
        TMP_Text roofSlopeButtonLabel;

        void Awake()
        {
            if (!painter) painter = FindAnyObjectByType<SurfacePainter>();
            if (!catalog) Debug.LogWarning("[Room Menu] No SurfaceCatalog assigned.", this);

            catalogView.ItemClicked += OnFinishClicked;
            catalogView.Build(
                catalog ? catalog.Categories : new string[0],
                category => catalog.InCategory(category),
                (button, finish) => { button.SetLabel(finish.DisplayName); button.SetIcon(finish.Swatch, finish.SwatchColor); },
                finish => painter && painter.CurrentFinish == finish);

            applyToAllButton.onClick.AddListener(() => { if (painter) painter.PaintAll(); });
            applyToAllLabel = applyToAllButton.GetComponentInChildren<TMP_Text>(true);

            if (!roofSlopeTool) roofSlopeTool = FindAnyObjectByType<RoofSlopeTool>();
            if (!roofSlopeTool && painter) roofSlopeTool = painter.gameObject.AddComponent<RoofSlopeTool>();
            if (!roofSlopeButton) roofSlopeButton = CreateRoofSlopeButton();
            roofSlopeButtonLabel = roofSlopeButton.GetComponentInChildren<TMP_Text>(true);
            roofSlopeButton.onClick.AddListener(ToggleRoofSlope);
        }

        /// <summary>For menus built before the roof slope existed: a copy of the apply-to-all button right below it.</summary>
        Button CreateRoofSlopeButton()
        {
            var copy = Instantiate(applyToAllButton.gameObject, applyToAllButton.transform.parent);
            copy.name = "Roof Slope Button";
            copy.transform.SetSiblingIndex(applyToAllButton.transform.GetSiblingIndex() + 1);
            var button = copy.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            button.interactable = true;
            return button;
        }

        void ToggleRoofSlope()
        {
            if (!roofSlopeTool) return;
            if (roofSlopeTool.IsActive) roofSlopeTool.Stop();
            else roofSlopeTool.Begin();
        }

        void OnEnable()
        {
            if (painter) painter.PaintingChanged += Refresh;
            if (roofSlopeTool) roofSlopeTool.Changed += Refresh;
            Refresh();
        }

        /// <summary>
        /// Called when the page is hidden: another tab was chosen or the menu was closed.
        /// Ends painting and the roof slope tool, so they never stay active unnoticed.
        /// </summary>
        void OnDisable()
        {
            if (painter)
            {
                painter.PaintingChanged -= Refresh;
                painter.Stop();
            }
            if (roofSlopeTool)
            {
                roofSlopeTool.Changed -= Refresh;
                roofSlopeTool.Stop();
            }
        }

        void OnFinishClicked(SurfaceFinish finish)
        {
            if (!painter) return;
            if (painter.CurrentFinish == finish) painter.Stop();
            else painter.Begin(finish);
        }

        void Refresh()
        {
            catalogView.RefreshSelection();
            var finish = painter ? painter.CurrentFinish : null;
            string allLabel = ApplyToAllLabel(finish ? painter.TargetKind : SurfaceKind.Wall);
            applyToAllButton.interactable = finish;
            if (applyToAllLabel) applyToAllLabel.text = allLabel;
            hintLabel.text = finish ? string.Format(paintingHint, finish.DisplayName, allLabel) : idleHint;

            bool sloping = roofSlopeTool && roofSlopeTool.IsActive;
            if (roofSlopeButtonLabel) roofSlopeButtonLabel.text = sloping ? roofSlopeActiveLabel : roofSlopeLabel;
            if (sloping) hintLabel.text = RoofSlopeHint();
        }

        string RoofSlopeHint()
        {
            if (roofSlopeTool.HasWall)
                return roofSlopeHint + string.Format(roofSlopeValues, Meters(roofSlopeTool.ShownSlope.Knee), Meters(roofSlopeTool.ShownSlope.Inset));
            return roofSlopeTool.PointsAtOtherWall ? roofSlopeHint + roofSlopeOtherWall : roofSlopeHint;
        }

        /// <summary>German number format (1,20) without depending on the device's culture data.</summary>
        static string Meters(float value) => value.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');

        string ApplyToAllLabel(SurfaceKind kind) => kind switch
        {
            SurfaceKind.Floor => wholeFloorLabel,
            SurfaceKind.Ceiling => wholeCeilingLabel,
            _ => allWallsLabel,
        };
    }
}
