using System.Collections.Generic;
using System.Linq;
using RoomInVR.Lighting;
using RoomInVR.Surfaces;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using static RoomInVR.Placement.Editor.RoomInVREditorUtility;

namespace RoomInVR.Placement.Editor
{
    /// <summary>
    /// Creates the catalog menu prefab with a sensible default design. After that the prefab is yours:
    /// open it and change sizes, colors, fonts and the button templates directly in the editor.
    /// </summary>
    public static class CatalogMenuPrefabBuilder
    {
        // Default design, only used when the prefab is (re)built.
        const float PanelWidth = 700f; // room for three tabs
        const float WorldScale = 0.00035f; // meters per UI pixel -> panel is about 25 cm wide
        const float Padding = 28f;
        const float Spacing = 10f;
        const int CategoryColumns = 4;
        const float CategoryHeight = 48f;
        const int ItemColumns = 3;
        const int ItemRows = 3;
        const float TileHeight = 172f;
        const float IconHeight = 104f;

        // Corner radii in UI pixels.
        const float PanelRadius = 32f;
        const float TileRadius = 20f;
        const float PillRadius = 24f;

        // Warm, calm interior palette: dark walnut surfaces, sand-colored text, terracotta accent.
        static readonly Color PanelColor = new(0.11f, 0.10f, 0.09f, 0.95f);
        static readonly Color TileColor = new(0.17f, 0.155f, 0.14f, 1f);
        static readonly Color ChipColor = new(0.23f, 0.21f, 0.19f, 1f);
        static readonly Color AccentColor = new(0.80f, 0.47f, 0.32f, 1f);
        static readonly Color AidsBarColor = new(0.80f, 0.47f, 0.32f, 0.14f); // accent tint: marks the switches as settings
        static readonly Color SwitchColor = new(0.11f, 0.10f, 0.09f, 0.75f);
        static readonly Color TrackOffColor = new(0.36f, 0.33f, 0.30f, 1f);
        static readonly Color KnobColor = new(0.97f, 0.95f, 0.92f, 1f);
        static readonly Color HintBoxColor = new(1f, 0.97f, 0.92f, 0.05f);
        static readonly Color TabBarColor = new(0.06f, 0.055f, 0.05f, 1f); // darker than the panel: a recessed bar
        static readonly Color SelectedTabColor = new(0.93f, 0.89f, 0.82f, 1f); // light sand, so tabs differ from the terracotta categories
        static readonly Color SelectedTabTextColor = new(0.13f, 0.11f, 0.10f, 1f);
        static readonly Color TextColor = new(0.96f, 0.94f, 0.91f, 1f);
        static readonly Color MutedTextColor = new(0.72f, 0.68f, 0.63f, 1f);

        static float ContentWidth => PanelWidth - 2f * Padding;

        [MenuItem(MenuRoot + "Rebuild Catalog Menu Prefab")]
        static void RebuildFromMenu()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefabPath);
            if (exists && !EditorUtility.DisplayDialog("Rebuild catalog menu prefab?",
                    "This replaces FurnitureCatalogMenu.prefab and discards your design changes to it.", "Rebuild", "Cancel"))
                return;

            var prefab = Build();
            RemoveStaleOverrides(prefab);
            Selection.activeObject = prefab;
        }

        /// <summary>
        /// A rebuild keeps the ids of objects with the same name, so overrides that scene instances stored
        /// for the old menu would land on new objects (e.g. hide a label). Keeps only the overrides of the
        /// menu root (position, name, hand anchor); the menu finds everything else at runtime.
        /// </summary>
        static void RemoveStaleOverrides(GameObject prefab)
        {
            var keep = new HashSet<Object> { prefab, prefab.transform, prefab.GetComponent<HandMenuPanel>() };
            foreach (var instance in PrefabUtility.FindAllInstancesOfPrefab(prefab))
            {
                var modifications = PrefabUtility.GetPropertyModifications(instance);
                if (modifications == null) continue;
                var kept = modifications.Where(m => keep.Contains(m.target)).ToArray();
                if (kept.Length == modifications.Length) continue;
                PrefabUtility.SetPropertyModifications(instance, kept);
                EditorSceneManager.MarkSceneDirty(instance.scene);
                Debug.Log($"[Room In VR] Removed {modifications.Length - kept.Length} outdated overrides from the menu in '{instance.scene.name}'. Save the scene.", instance);
            }
        }

        public static GameObject GetOrCreate()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MenuPrefabPath);
            return prefab ? prefab : Build();
        }

        static GameObject Build()
        {
            var rounded = RoundedSpriteFactory.GetOrCreate(RoundedSpritePath);
            var root = new GameObject("Furniture Catalog Menu");
            try
            {
                var panel = CreatePanel(root.transform, rounded);
                var closeButton = CreateMenuHeader(panel, rounded);
                var tabBar = CreateTabBar(panel, rounded);
                var furnitureTab = CreateTab(tabBar, "Möbel", rounded);
                var lightTab = CreateTab(tabBar, "Licht", rounded);
                var roomTab = CreateTab(tabBar, "Wände / Böden", rounded);

                // Furniture page: placement aids, catalog, controls.
                var furniturePage = CreatePage(panel, "Furniture Page");
                var (gridSwitch, magnetSwitch) = CreatePlacementAids(furniturePage, rounded);
                var furnitureView = CreateCatalogView(furniturePage, rounded);
                var furnitureMenu = furniturePage.gameObject.AddComponent<FurnitureCatalogMenu>();
                SetFields(furnitureMenu,
                    ("catalog", FurnitureCatalogGenerator.GetOrCreate()),
                    ("hintLabel", CreateHintBox(furniturePage, rounded)),
                    ("gridSwitch", gridSwitch),
                    ("magnetSwitch", magnetSwitch));
                SetCatalogViewFields(furnitureMenu, furnitureView);

                // Light page: lamps from the same catalog, evening mode, all off.
                var lightPage = CreatePage(panel, "Light Page");
                var (eveningSwitch, allOffButton) = CreateLightingControls(lightPage, rounded);
                SetFields(lightPage.gameObject.AddComponent<LightingMenuControls>(),
                    ("eveningSwitch", eveningSwitch), ("allOffButton", allOffButton));
                var lampView = CreateCatalogView(lightPage, rounded);
                var lampMenu = lightPage.gameObject.AddComponent<FurnitureCatalogMenu>();
                SetFields(lampMenu,
                    ("catalog", FurnitureCatalogGenerator.GetOrCreate()),
                    ("hintLabel", CreateHintBox(lightPage, rounded)));
                SetCatalogViewFields(lampMenu, lampView);
                var serializedLampMenu = new SerializedObject(lampMenu);
                serializedLampMenu.FindProperty("showsLamps").boolValue = true;
                serializedLampMenu.FindProperty("idleHint").stringValue =
                    "<b>Neue Lampe:</b> Lampe mit dem Trigger (rechts) auswählen, dann auf Boden, Wand oder Decke zeigen.\n" +
                    "<b>Ein/Aus:</b> Mit dem Strahl auf eine Lampe zeigen und Trigger (rechts) drücken.\n" +
                    "<b>Verschieben:</b> Grip (rechts) gedrückt halten.";
                serializedLampMenu.ApplyModifiedPropertiesWithoutUndo();

                // Room page: colors and coverings for walls and floor.
                var roomPage = CreatePage(panel, "Room Page");
                var roomView = CreateCatalogView(roomPage, rounded);
                var roomMenu = roomPage.gameObject.AddComponent<RoomSurfaceMenu>();
                SetFields(roomMenu,
                    ("catalog", SurfaceCatalogGenerator.GetOrCreate()),
                    ("applyToAllButton", CreateWideButton(roomPage, "Apply To All", "Überall anwenden", rounded)),
                    ("roofSlopeButton", CreateWideButton(roomPage, "Roof Slope Button", "Dachschräge ziehen", rounded)),
                    ("hintLabel", CreateHintBox(roomPage, rounded)));
                SetCatalogViewFields(roomMenu, roomView);

                SetFields(root.AddComponent<HandMenuPanel>(), ("panel", panel), ("closeButton", closeButton));
                SetTabs(root.AddComponent<MenuTabs>(), (furnitureTab, furniturePage), (lightTab, lightPage), (roomTab, roomPage));

                // Store the laid-out sizes and positions; otherwise every scene instance records them as overrides.
                LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

                EnsureFolder(System.IO.Path.GetDirectoryName(MenuPrefabPath));
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, MenuPrefabPath);
                Debug.Log($"[Room In VR] Catalog menu prefab created: {MenuPrefabPath}", prefab);
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------- sections

        static RectTransform CreatePanel(Transform parent, Sprite rounded)
        {
            var panel = CreateUIObject("Panel", parent);
            panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            panel.sizeDelta = new Vector2(PanelWidth, 800f); // height follows the content
            panel.localScale = Vector3.one * WorldScale;
            AddRoundedImage(panel.gameObject, rounded, PanelColor, PanelRadius);

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)Padding, (int)Padding, (int)Padding, (int)Padding);
            layout.spacing = 2f * Spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return panel;
        }

        /// <summary>A big tab button in the title row; the selected one is highlighted.</summary>
        /// <summary>
        /// Top row: a drawing of the controller's menu button (circle with three lines) with the hint
        /// that it shows and hides the menu, and a close button for pointing at with the ray.
        /// </summary>
        static Button CreateMenuHeader(Transform panel, Sprite rounded)
        {
            const float height = 44f, badgeSize = 34f, lineWidth = 16f, lineHeight = 2.5f;
            var row = CreateRow(panel, "Header", height);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            layout.spacing = 12f;

            // Menu button badge: round like the real button, with its "≡" marking.
            var badge = CreateUIObject("Menu Button Icon", row);
            AddRoundedImage(badge.gameObject, rounded, ChipColor, badgeSize / 2f).raycastTarget = false;
            var badgeLayout = badge.gameObject.AddComponent<LayoutElement>();
            badgeLayout.minWidth = badgeLayout.preferredWidth = badgeLayout.minHeight = badgeLayout.preferredHeight = badgeSize;
            var lines = badge.gameObject.AddComponent<VerticalLayoutGroup>();
            lines.childAlignment = TextAnchor.MiddleCenter;
            lines.spacing = 3.5f;
            lines.childControlWidth = lines.childControlHeight = true;
            lines.childForceExpandWidth = lines.childForceExpandHeight = false;
            for (int i = 0; i < 3; i++)
            {
                var line = CreateUIObject("Line", badge);
                AddRoundedImage(line.gameObject, rounded, TextColor, lineHeight / 2f).raycastTarget = false;
                var size = line.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = lineWidth;
                size.preferredHeight = lineHeight;
            }

            var caption = CreateText(row, "Caption", "Menütaste (links): Menü ein-/ausblenden", 18, MutedTextColor, TextAlignmentOptions.MidlineLeft);
            caption.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var (close, _) = CreateButton(row, "Close Button", rounded, ChipColor, height / 2f);
            var closeLayout = close.gameObject.AddComponent<LayoutElement>();
            closeLayout.minWidth = closeLayout.preferredWidth = closeLayout.minHeight = closeLayout.preferredHeight = height;
            var cross = CreateText(close.transform, "Label", "×", 34, TextColor, TextAlignmentOptions.Center);
            Stretch(cross.rectTransform, 0f);
            return close;
        }

        /// <summary>
        /// A recessed dark bar holding the tabs (segmented control). The active tab is light with dark text,
        /// so the tabs look different from the terracotta category chips below.
        /// </summary>
        static Transform CreateTabBar(Transform panel, Sprite rounded)
        {
            const float height = 64f, inset = 6f;
            var bar = CreateRow(panel, "Tabs", height);
            AddRoundedImage(bar.gameObject, rounded, TabBarColor, height / 2f).raycastTarget = false;
            var layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset((int)inset, (int)inset, (int)inset, (int)inset);
            layout.spacing = inset;
            return bar;
        }

        static CatalogButton CreateTab(Transform bar, string text, Sprite rounded)
        {
            var (button, background) = CreateButton(bar, text + " Tab", rounded, Color.clear, PillRadius);
            button.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var label = CreateText(button.transform, "Label", text, 22, MutedTextColor, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            Stretch(label.rectTransform, 6f);
            return CreateCatalogButton(button, background, label, icon: null, Color.clear,
                SelectedTabColor, MutedTextColor, SelectedTabTextColor);
        }

        /// <summary>A page below the tabs; its sections are stacked like in the panel.</summary>
        static Transform CreatePage(Transform panel, string name)
        {
            var page = CreateUIObject(name, panel);
            var layout = page.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 2f * Spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return page;
        }

        static void SetTabs(MenuTabs tabs, params (CatalogButton button, Transform page)[] entries)
        {
            var serialized = new SerializedObject(tabs);
            var list = serialized.FindProperty("tabs");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("button").objectReferenceValue = entries[i].button;
                element.FindPropertyRelative("page").objectReferenceValue = entries[i].page.gameObject;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Category tabs, item grid and pager, as used by <see cref="PagedCatalogView{TItem}"/>.</summary>
        static (CatalogButton category, CatalogButton item, Button previous, TMP_Text pageLabel, Button next)
            CreateCatalogView(Transform page, Sprite rounded)
        {
            var categoryTemplate = CreateCategorySection(page, rounded);
            var itemTemplate = CreateItemSection(page, rounded);
            var (previous, pageLabel, next) = CreatePager(page, rounded);
            return (categoryTemplate, itemTemplate, previous, pageLabel, next);
        }

        /// <summary>Connects the parts to the menu's "catalogView" field.</summary>
        static void SetCatalogViewFields(Object menu,
            (CatalogButton category, CatalogButton item, Button previous, TMP_Text pageLabel, Button next) view)
        {
            SetFields(menu,
                ("catalogView.categoryTemplate", view.category),
                ("catalogView.itemTemplate", view.item),
                ("catalogView.previousPageButton", view.previous),
                ("catalogView.nextPageButton", view.next),
                ("catalogView.pageLabel", view.pageLabel));
            var serialized = new SerializedObject(menu);
            serialized.FindProperty("catalogView.itemsPerPage").intValue = ItemColumns * ItemRows;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A tinted bar with a caption; its switches and buttons read as settings rather than as catalog buttons.</summary>
        static Transform CreateSettingsBar(Transform page, string name, string caption, Sprite rounded)
        {
            var bar = CreateRow(page, name, 68f);
            AddRoundedImage(bar.gameObject, rounded, AidsBarColor, TileRadius).raycastTarget = false;
            var layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 8, 8, 8);
            layout.childAlignment = TextAnchor.MiddleLeft;

            var text = CreateText(bar, "Caption", caption, 20, MutedTextColor, TextAlignmentOptions.MidlineLeft);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return bar;
        }

        static (ToggleSwitch grid, ToggleSwitch magnet) CreatePlacementAids(Transform page, Sprite rounded)
        {
            var bar = CreateSettingsBar(page, "Placement Aids", "Platzierhilfen", rounded);
            return (CreateSwitch(bar, "Grid Switch", "Raster", rounded),
                    CreateSwitch(bar, "Magnet Switch", "Magnet", rounded));
        }

        /// <summary>Evening mode switch and a button that turns all lamps off.</summary>
        static (ToggleSwitch evening, Button allOff) CreateLightingControls(Transform page, Sprite rounded)
        {
            var bar = CreateSettingsBar(page, "Lighting Controls", "Licht", rounded);
            var evening = CreateSwitch(bar, "Evening Switch", "Abendmodus", rounded, width: 228f);
            evening.SetOn(false);

            var (allOff, _) = CreateButton(bar, "All Off Button", rounded, SwitchColor, PillRadius);
            allOff.gameObject.AddComponent<LayoutElement>().preferredWidth = 150f;
            var label = CreateText(allOff.transform, "Label", "Alle aus", 21, TextColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 6f);
            return (evening, allOff);
        }

        static ToggleSwitch CreateSwitch(Transform parent, string name, string text, Sprite rounded, float width = 178f)
        {
            const float trackWidth = 56f, trackHeight = 30f, knobSize = 22f;

            var (button, _) = CreateButton(parent, name, rounded, SwitchColor, PillRadius);
            button.gameObject.AddComponent<LayoutElement>().preferredWidth = width;
            var layout = button.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 12, 0, 0);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var label = CreateText(button.transform, "Label", text, 21, TextColor, TextAlignmentOptions.MidlineLeft);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var track = CreateUIObject("Track", button.transform);
            var trackImage = AddRoundedImage(track.gameObject, rounded, TrackOffColor, trackHeight / 2f);
            trackImage.raycastTarget = false;
            var trackLayout = track.gameObject.AddComponent<LayoutElement>();
            trackLayout.minWidth = trackLayout.preferredWidth = trackWidth;
            trackLayout.minHeight = trackLayout.preferredHeight = trackHeight;

            var knob = CreateUIObject("Knob", track);
            knob.sizeDelta = Vector2.one * knobSize;
            AddRoundedImage(knob.gameObject, rounded, KnobColor, knobSize / 2f).raycastTarget = false;

            var toggle = button.gameObject.AddComponent<ToggleSwitch>();
            SetFields(toggle, ("button", button), ("track", trackImage), ("knob", knob));
            var serialized = new SerializedObject(toggle);
            serialized.FindProperty("onColor").colorValue = AccentColor;
            serialized.FindProperty("offColor").colorValue = TrackOffColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            toggle.SetOn(true);
            return toggle;
        }

        static CatalogButton CreateCategorySection(Transform panel, Sprite rounded)
        {
            float width = (ContentWidth - (CategoryColumns - 1) * Spacing) / CategoryColumns;
            var grid = CreateGrid(panel, "Categories", new Vector2(width, CategoryHeight), CategoryColumns);

            var (button, background) = CreateButton(grid, "Category Button Template", rounded, ChipColor, PillRadius);
            var label = CreateText(button.transform, "Label", "Kategorie", 21, TextColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 6f);

            return CreateTemplate(CreateCatalogButton(button, background, label, icon: null, ChipColor));
        }

        static CatalogButton CreateItemSection(Transform panel, Sprite rounded)
        {
            float width = (ContentWidth - (ItemColumns - 1) * Spacing) / ItemColumns;
            var grid = CreateGrid(panel, "Items", new Vector2(width, TileHeight), ItemColumns);
            // Fixed height, so the panel does not shrink on a page with fewer items.
            SetHeight(grid.gameObject, ItemRows * TileHeight + (ItemRows - 1) * Spacing);

            var (button, background) = CreateButton(grid, "Item Tile Template", rounded, TileColor, TileRadius);
            var tileLayout = button.gameObject.AddComponent<VerticalLayoutGroup>();
            tileLayout.padding = new RectOffset(10, 10, 12, 8);
            tileLayout.spacing = 6f;
            tileLayout.childAlignment = TextAnchor.UpperCenter;
            tileLayout.childControlWidth = tileLayout.childControlHeight = true;
            tileLayout.childForceExpandWidth = tileLayout.childForceExpandHeight = false;

            var icon = CreateUIObject("Icon", button.transform).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconLayout = icon.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredHeight = IconHeight;
            iconLayout.flexibleWidth = 1f;

            // Two lines: name and size (see FurnitureCatalogMenu.itemLabelFormat).
            var label = CreateText(button.transform, "Label", "Möbel\n<size=75%>100 × 50 × 80 cm", 20, TextColor, TextAlignmentOptions.Top);
            label.lineSpacing = -8f;
            label.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            return CreateTemplate(CreateCatalogButton(button, background, label, icon, TileColor));
        }

        static (Button previous, TMP_Text pageLabel, Button next) CreatePager(Transform panel, Sprite rounded)
        {
            var row = CreateRow(panel, "Pager", 52f);
            var previous = CreateLabeledButton(row, "Previous Page", "‹", rounded);
            var pageLabel = CreateText(row, "Page Label", "1 / 1", 24, MutedTextColor, TextAlignmentOptions.Center);
            pageLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var next = CreateLabeledButton(row, "Next Page", "›", rounded);
            return (previous, pageLabel, next);
        }

        static TMP_Text CreateHintBox(Transform panel, Sprite rounded)
        {
            var box = CreateUIObject("Hint Box", panel);
            AddRoundedImage(box.gameObject, rounded, HintBoxColor, TileRadius).raycastTarget = false;
            SetHeight(box.gameObject, 170f); // room for the control explanation (about 6 lines)

            // The layout group sizes the text, so it always fills the box.
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 14, 14);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            return CreateText(box, "Hint", "", 19, MutedTextColor, TextAlignmentOptions.TopLeft);
        }

        // ---------------------------------------------------------------- building blocks

        /// <summary>Without the optional colors: terracotta when selected, light text in both states.</summary>
        static CatalogButton CreateCatalogButton(Button button, Image background, TMP_Text label, Image icon, Color normalColor,
            Color? selectedColor = null, Color? labelColor = null, Color? selectedLabelColor = null)
        {
            var catalogButton = button.gameObject.AddComponent<CatalogButton>();
            SetFields(catalogButton, ("button", button), ("background", background), ("label", label), ("icon", icon));

            var serialized = new SerializedObject(catalogButton);
            serialized.FindProperty("normalColor").colorValue = normalColor;
            serialized.FindProperty("selectedColor").colorValue = selectedColor ?? AccentColor;
            serialized.FindProperty("labelColor").colorValue = labelColor ?? TextColor;
            serialized.FindProperty("selectedLabelColor").colorValue = selectedLabelColor ?? TextColor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalogButton;
        }

        static CatalogButton CreateTemplate(CatalogButton button)
        {
            button.gameObject.SetActive(false); // templates are copied at runtime
            return button;
        }

        /// <summary>A full-width button, e.g. "apply to all".</summary>
        static Button CreateWideButton(Transform parent, string name, string text, Sprite rounded)
        {
            var (button, _) = CreateButton(parent, name, rounded, ChipColor, PillRadius);
            SetHeight(button.gameObject, 52f);
            var label = CreateText(button.transform, "Label", text, 22, TextColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 6f);
            return button;
        }

        static Button CreateLabeledButton(Transform parent, string name, string text, Sprite rounded)
        {
            var (button, _) = CreateButton(parent, name, rounded, ChipColor, PillRadius);
            button.gameObject.AddComponent<LayoutElement>().preferredWidth = 110f;
            var label = CreateText(button.transform, "Label", text, 34, TextColor, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 0f);
            return button;
        }

        static (Button button, Image background) CreateButton(Transform parent, string name, Sprite rounded, Color color, float radius)
        {
            var rect = CreateUIObject(name, parent);
            var background = AddRoundedImage(rect.gameObject, rounded, color, radius);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            // Tints on top of the background color: brighter when the ray points at it.
            var colors = button.colors;
            colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.75f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.88f, 0.88f, 0.88f, 0.3f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            return (button, background);
        }

        static Transform CreateRow(Transform parent, string name, float height)
        {
            var row = CreateUIObject(name, parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = Spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            SetHeight(row.gameObject, height);
            return row;
        }

        static Transform CreateGrid(Transform parent, string name, Vector2 cellSize, int columns)
        {
            var rect = CreateUIObject(name, parent);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = Vector2.one * Spacing;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            return rect;
        }

        static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            var tmp = CreateUIObject(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            // Stores the final vertex color too; otherwise every scene instance records it as an override.
            tmp.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
            return tmp;
        }

        /// <param name="radius">Corner radius in UI pixels.</param>
        static Image AddRoundedImage(GameObject go, Sprite rounded, Color color, float radius)
        {
            var image = go.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = RoundedSpriteFactory.Radius / radius;
            image.color = color;
            return image;
        }

        static RectTransform CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void SetHeight(GameObject go, float height)
        {
            var element = go.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }

        static void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(margin, margin);
            rect.offsetMax = new Vector2(-margin, -margin);
        }
    }
}
