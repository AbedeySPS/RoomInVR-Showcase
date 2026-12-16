using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace RoomInVR.Planning
{
    public class FloorPlanEditor : MonoBehaviour
    {
        public enum Tool { Select, Boundary, Line, Curve, Delete, Pan, Window, Door }
        [SerializeField] FloorPlanDocument document;
        [SerializeField] RoomInVR.Generation.FloorPlanGenerator generator;
        [SerializeField] FloorPlanCanvas drawing;
        [SerializeField] GameObject editorPanel, xrTestPanel;
        [SerializeField] Text status, selection, coordinates, revision;
        [SerializeField] InputField pointX, pointZ, length, thickness, height, roomWidth, roomDepth;
        [SerializeField] Button[] toolButtons;
        [SerializeField] Text rectangleLabel;
        Tool tool;
        string selectedId, selectedOpeningId;
        // Bedienfeld für Türen und Fenster; wird zur Laufzeit aus den vorhandenen Szenenelementen geklont.
        InputField openingStart, openingWidth, openingHeight, openingSill;
        Text openingInfo;
        Button windowButton, doorButton;
        // Speicherplätze unter dem Bedienfeld für Türen und Fenster; ebenfalls zur Laufzeit erzeugt.
        RoomInVR.Saving.RoomSaveSystem saveSystem;
        readonly List<Text> slotLabels = new();
        string armedSlotAction;
        readonly List<Vector2> pending = new();
        readonly List<WallPath> boundaryDraft = new();
        FloorPlanState snapshot;
        Vector2 cursor;
        Vector2? boundaryCurveEnd;
        bool boundaryCurve;
        bool hasCursor, replaceRectangleArmed, replaceNumber;
        // Raster: grob (50 cm, Start) oder fein (10 cm). Der Magnet (Bildschirmpixel) ist im groben Raster stärker.
        bool fineGrid;
        PlanSwitch gridSwitch;
        InputField activeNumber;
        Keyboard subscribedKeyboard;
        public FloorPlanState Plan => snapshot ?? document.Model.Snapshot;
        public Tool ActiveTool => tool;
        public string SelectedId => selectedId;
        public string SelectedOpeningId => selectedOpeningId;
        public Vector2 ViewCenter { get; private set; }
        public float PixelsPerMeter { get; private set; } = 65;
        public IReadOnlyList<Vector2> Pending => pending;
        public IReadOnlyList<WallPath> BoundaryDraft => boundaryDraft;
        public Vector2 Cursor => cursor;
        public bool HasCursor => hasCursor;
        public Vector2? BoundaryCurveEnd => boundaryCurveEnd;
        /// <summary>Abstand der Rasterpunkte, auf die Wände einrasten (m).</summary>
        public float GridStep => fineGrid ? .1f : .5f;
        /// <summary>Woran der Magnet den Cursor gerade hält.</summary>
        public PlanSnapping.Magnet SnappedTo { get; private set; }

        void Awake() { BuildOpeningPanel(); BuildSavePanel(); BuildGridSwitch(); }
        void OnEnable()
        {
            document.Model.Changed += Refresh;
            Refresh();
            SetTool((int)(Plan.boundary.Count == 0 ? Tool.Boundary : Tool.Select));
            subscribedKeyboard = Keyboard.current;
            if (subscribedKeyboard != null) subscribedKeyboard.onTextInput += TypeNumber;
        }
        void OnDisable()
        {
            document.Model.Changed -= Refresh;
            if (subscribedKeyboard != null) subscribedKeyboard.onTextInput -= TypeNumber;
        }
        void Update()
        {
            if (!activeNumber || !editorPanel.activeInHierarchy) return;
            if (Keyboard.current?.backspaceKey.wasPressedThisFrame == true) NumericKey("Zurück");
            if (Keyboard.current?.enterKey.wasPressedThisFrame == true) NumericKey("OK");
        }
        void TypeNumber(char value)
        {
            if (editorPanel.activeInHierarchy && (char.IsDigit(value) || value == ',' || value == '.' || value == '-')) NumericKey(value.ToString());
        }
        public void FocusNumber(InputField field)
        {
            if (activeNumber) activeNumber.GetComponent<Image>().color = new Color(.13f, .17f, .21f);
            activeNumber = field;
            replaceNumber = true;
            activeNumber.GetComponent<Image>().color = new Color(.08f, .4f, .42f);
        }
        public void NumericKey(string key)
        {
            if (!activeNumber) { Message("Zuerst ein Zahlenfeld auswählen.", true); return; }
            if (key == "OK")
            {
                activeNumber.GetComponent<Image>().color = new Color(.13f, .17f, .21f);
                activeNumber = null;
                return;
            }
            if (key == "Zurück") activeNumber.text = replaceNumber || activeNumber.text.Length == 0 ? "" : activeNumber.text.Substring(0, activeNumber.text.Length - 1);
            else if ((key.Length == 1 && (char.IsDigit(key[0]) || key == "," || key == "." || key == "-")) && (replaceNumber || activeNumber.text.Length < 12))
                activeNumber.text = replaceNumber ? key : activeNumber.text + key;
            replaceNumber = false;
        }
        public void ShowEditor() { editorPanel.SetActive(true); xrTestPanel.SetActive(false); drawing.SetVerticesDirty(); }
        public void ShowXRTest() { editorPanel.SetActive(false); xrTestPanel.SetActive(true); }
        public void GenerateFloor()
        {
            if (!generator.TryGenerate(document.Model.Snapshot, out string message)) { Message(message, true); return; }
            editorPanel.SetActive(false);
            xrTestPanel.SetActive(false);
            generator.Enter();
        }
        public void SetTool(int mode)
        {
            armedSlotAction = null;
            if (tool == Tool.Boundary && pending.Count > 0 && (mode == (int)Tool.Line || mode == (int)Tool.Curve))
            {
                boundaryCurve = mode == (int)Tool.Curve;
                boundaryCurveEnd = null;
                for (int i = 0; i < toolButtons.Length; i++) toolButtons[i].GetComponent<Image>().color = i == (int)Tool.Boundary || i == mode
                    ? new Color(.08f, .4f, .42f) : new Color(.13f, .17f, .21f);
                Message(boundaryCurve ? "Konturkurve: nächsten Endpunkt und danach den Biegungspunkt setzen." : "Außenkontur: nächsten Eckpunkt setzen.");
                drawing.SetVerticesDirty();
                return;
            }
            tool = (Tool)mode;
            boundaryCurve = false; boundaryCurveEnd = null;
            pending.Clear();
            hasCursor = false;
            boundaryDraft.Clear();
            replaceRectangleArmed = false;
            rectangleLabel.text = "Rechteck anlegen";
            for (int i = 0; i < toolButtons.Length; i++)
            {
                var image = toolButtons[i].GetComponent<Image>();
                image.color = i == mode ? new Color(.08f, .4f, .42f) : new Color(.13f, .17f, .21f);
            }
            if (windowButton) windowButton.GetComponent<Image>().color = tool == Tool.Window ? new Color(.08f, .4f, .42f) : new Color(.13f, .17f, .21f);
            if (doorButton) doorButton.GetComponent<Image>().color = tool == Tool.Door ? new Color(.08f, .4f, .42f) : new Color(.13f, .17f, .21f);
            Message(tool switch
            {
                Tool.Boundary => "Außenkontur: Eckpunkte setzen. Nach dem Startpunkt bei Bedarf Kurve wählen. Übernehmen ersetzt den bisherigen Plan.",
                Tool.Line => "Gerade: Start und Ende setzen. Zeichnen rastet im gewählten Raster ein; genaue Punkte unten eingeben.",
                Tool.Curve => "Kurve: Start, Ende und danach den Biegungspunkt setzen.",
                Tool.Delete => "Löschen: Eine Wand, ein Fenster oder eine Tür anklicken. Die Boden-Außenkontur bleibt erhalten.",
                Tool.Window => "Fenster: Eine Wand anklicken. Die Lage rastet in 10 cm ein; Maße links vorher einstellen.",
                Tool.Door => "Tür: Eine Wand anklicken. Die Lage rastet in 10 cm ein; Maße links vorher einstellen.",
                Tool.Pan => "Ansicht: Die Zeichenfläche mit gedrücktem Trigger oder der Maus verschieben.",
                _ => "Auswahl: Eine Wand, ein Fenster oder eine Tür anklicken, um die Maße zu bearbeiten."
            });
            drawing.SetVerticesDirty();
        }
        public void Cancel()
        {
            pending.Clear(); boundaryDraft.Clear(); hasCursor = false;
            SetTool((int)Tool.Select);
        }
        public void Hover(Vector2 local)
        {
            cursor = SnapPoint(LocalToPlan(local));
            hasCursor = true;
            coordinates.text = $"X {Format(cursor.x)} m   Z {Format(cursor.y)} m" + SnappedTo switch
            {
                PlanSnapping.Magnet.Start => "   ·   Startpunkt: klicken schließt die Kontur",
                PlanSnapping.Magnet.Corner => "   ·   an Ecke",
                PlanSnapping.Magnet.Wall => "   ·   an Wand",
                _ => "",
            };
            drawing.SetVerticesDirty();
        }
        public void Exit() { hasCursor = false; SnappedTo = PlanSnapping.Magnet.None; drawing.SetVerticesDirty(); }
        public void Click(Vector2 local) => EnterPoint(SnapPoint(LocalToPlan(local)));

        /// <summary>
        /// Rastet einen Punkt ein. Beim Zeichnen von Wänden zieht der Magnet an: Startpunkt der Außenkontur (schließt sie),
        /// dann Ecken, dann Wände (schwächer, sonst kommt man an Ecken nicht vorbei). Sonst gilt das Raster;
        /// Türen und Fenster rasten immer in 10 cm ein.
        /// </summary>
        Vector2 SnapPoint(Vector2 point)
        {
            SnappedTo = PlanSnapping.Magnet.None;
            if (tool is Tool.Window or Tool.Door) return PlanSnapping.ToGrid(point, .1f);
            if (tool is not (Tool.Boundary or Tool.Line or Tool.Curve)) return PlanSnapping.ToGrid(point, GridStep);

            float reach = (fineGrid ? 28 : 45) / PixelsPerMeter;
            if (tool == Tool.Boundary && pending.Count >= 3 && !boundaryCurveEnd.HasValue && Vector2.Distance(point, pending[0]) <= reach)
                return Snapped(PlanSnapping.Magnet.Start, pending[0]);
            var walls = Plan.boundary.Concat(Plan.walls.Select(wall => wall.path)).ToList();
            // Gesetzte Punkte zählen als Ecken, außer bei der Außenkontur (dort schließt nur der Startpunkt).
            var corners = walls.SelectMany(path => new[] { path.start, path.end })
                .Concat(tool == Tool.Boundary ? Enumerable.Empty<Vector2>() : pending.Take(pending.Count - 1));
            if (PlanSnapping.TryCorner(point, reach, corners, out var corner)) return Snapped(PlanSnapping.Magnet.Corner, corner);
            if (PlanSnapping.TryWall(point, reach * .6f, walls, GridStep, out var onWall)) return Snapped(PlanSnapping.Magnet.Wall, onWall);
            return PlanSnapping.ToGrid(point, GridStep);
        }

        Vector2 Snapped(PlanSnapping.Magnet magnet, Vector2 point) { SnappedTo = magnet; return point; }

        public void ToggleGrid()
        {
            fineGrid = !fineGrid;
            gridSwitch?.SetOn(fineGrid);
            Message(fineGrid ? "Feines Raster: Wände rasten in 10 cm ein (genauer)." : "Grobes Raster: Wände rasten in 50 cm ein (leichter zu treffen).");
            drawing.SetVerticesDirty();
        }

        /// <summary>Schalter „Feines Raster“ neben „Kontur übernehmen“ und „Abbrechen“ (aus = 50 cm, an = 10 cm).</summary>
        void BuildGridSwitch()
        {
            if (gridSwitch != null || !editorPanel || toolButtons == null || toolButtons.Length == 0) return;
            gridSwitch = new PlanSwitch(ToolButton("Feines Raster", new Vector2(140, -280), new Vector2(230, 60), ToggleGrid));
            gridSwitch.SetOn(fineGrid);
        }

        public void ExactPoint()
        {
            if (!Parse(pointX, out float x) || !Parse(pointZ, out float z)) { Message("X und Z als gültige Meterwerte eingeben, z. B. 3,47.", true); return; }
            EnterPoint(new Vector2(RoundCentimeter(x), RoundCentimeter(z)));
        }
        public void EnterPoint(Vector2 point)
        {
            if (!FloorPlanModel.ValidPoint(point)) { Message("Punkte müssen innerhalb ±1000 m liegen und endliche Zahlen enthalten.", true); return; }
            if (tool == Tool.Pan) return;
            if (tool == Tool.Window || tool == Tool.Door) { PlaceOpening(point); drawing.SetVerticesDirty(); return; }
            if (tool == Tool.Select || tool == Tool.Delete)
            {
                var opening = HitOpening(point);
                if (opening != null)
                {
                    selectedId = null;
                    if (tool == Tool.Delete)
                    {
                        bool removed = document.Model.RemoveOpening(opening.id, out string removeMessage);
                        selectedOpeningId = null;
                        Refresh();
                        Message(removeMessage, !removed);
                    }
                    else
                    {
                        selectedOpeningId = opening.id;
                        LoadSelection();
                        Message($"{opening.Label} ausgewählt. Position und Maße links bearbeiten.");
                    }
                    drawing.SetVerticesDirty();
                    return;
                }
                selectedOpeningId = null;
                var nearest = Plan.walls.OrderBy(wall => FloorPlanModel.Distance(wall.path, point)).FirstOrDefault();
                selectedId = nearest != null && FloorPlanModel.Distance(nearest.path, point) <= Mathf.Max(.08f, 16 / PixelsPerMeter) ? nearest.id : null;
                if (selectedId != null && tool == Tool.Delete)
                {
                    bool ok = document.Model.RemoveWall(selectedId, out string message);
                    selectedId = null;
                    Refresh();
                    Message(message, !ok);
                }
                else { LoadSelection(); Message(selectedId == null ? "Keine Wand getroffen. Näher an eine Wand zeigen." : "Wand ausgewählt. Maße rechts bearbeiten."); }
                drawing.SetVerticesDirty();
                return;
            }
            if (tool == Tool.Boundary)
            {
                if (boundaryCurve && pending.Count > 0)
                {
                    if (!boundaryCurveEnd.HasValue)
                    {
                        if (Vector2.Distance(pending[pending.Count - 1], point) < .0099f) { Message("Der Endpunkt muss vom Startpunkt abweichen.", true); return; }
                        boundaryCurveEnd = point;
                        Message("Jetzt den Biegungspunkt der Konturkurve setzen.");
                    }
                    else
                    {
                        boundaryDraft.Add(WallPath.Curve(pending[pending.Count - 1], boundaryCurveEnd.Value, point));
                        pending.Add(boundaryCurveEnd.Value); boundaryCurveEnd = null;
                        Message("Konturkurve gesetzt. Weitere Kante zeichnen oder Kontur übernehmen.");
                    }
                    drawing.SetVerticesDirty();
                    return;
                }
                if (pending.Count >= 3 && Vector2.Distance(point, pending[0]) < .005f) { CloseBoundary(); return; } // der Magnet setzt genau auf den Startpunkt
                if (pending.Count > 0)
                {
                    if (Vector2.Distance(pending[pending.Count - 1], point) < .0099f) { Message("Der neue Eckpunkt liegt bereits am letzten Punkt.", true); return; }
                    boundaryDraft.Add(WallPath.Line(pending[pending.Count - 1], point));
                }
                pending.Add(point);
                Message($"Außenkontur: {pending.Count} Eckpunkte. Ab drei Punkten mit „Kontur übernehmen“ schließen.");
            }
            else
            {
                pending.Add(point);
                int required = tool == Tool.Curve ? 3 : 2;
                if (pending.Count == required)
                {
                    if (!Dimensions(out float t, out float h)) { pending.RemoveAt(pending.Count - 1); return; }
                    var path = tool == Tool.Curve ? WallPath.Curve(pending[0], pending[1], pending[2]) : WallPath.Line(pending[0], pending[1]);
                    bool ok = document.Model.AddWall(path, t, h, out string message);
                    if (ok) pending.Clear(); else pending.RemoveAt(pending.Count - 1);
                    Message(message, !ok);
                }
                else Message(tool == Tool.Curve && pending.Count == 2 ? "Jetzt den Biegungspunkt setzen. Er steuert die Kurve, nicht die Wandlänge." : "Jetzt den Endpunkt setzen.");
            }
            drawing.SetVerticesDirty();
        }
        public void CloseBoundary()
        {
            if (pending.Count < 3 || tool != Tool.Boundary) { Message("Im Modus Außenkontur mindestens drei Eckpunkte setzen.", true); return; }
            if (!Dimensions(out float t, out float h)) return;
            if (boundaryCurveEnd.HasValue) { Message("Zuerst den Biegungspunkt setzen oder eine gerade Konturkante wählen.", true); return; }
            var paths = new List<WallPath>(boundaryDraft);
            if (Vector2.Distance(pending[pending.Count - 1], pending[0]) > .001f) paths.Add(WallPath.Line(pending[pending.Count - 1], pending[0]));
            bool ok = document.Model.SetBoundary(paths, t, h, out string message);
            if (ok) { pending.Clear(); boundaryDraft.Clear(); selectedId = null; SetTool((int)Tool.Select); Fit(); }
            Message(message, !ok);
            drawing.SetVerticesDirty();
        }
        public void CreateRectangle()
        {
            if (!Parse(roomWidth, out float w) || !Parse(roomDepth, out float d) || w < .1f || d < .1f || !Dimensions(out float t, out float h))
            { Message("Positive lichte Breite und Tiefe ab 0,10 m sowie gültige Wandmaße eingeben.", true); return; }
            if (Plan.boundary.Count > 0 && !replaceRectangleArmed)
            {
                replaceRectangleArmed = true;
                rectangleLabel.text = "Ersetzen bestätigen";
                Message("Ein neues Rechteck ersetzt den aktuellen Grundriss. Zum Bestätigen erneut „Rechteck anlegen“ drücken.", true);
                return;
            }
            // Die Eingaben sind lichte Innenmaße; die Außenkontur enthält zwei Wanddicken zusätzlich.
            w = RoundCentimeter(w); d = RoundCentimeter(d);
            var points = new[] { new Vector2(-t, -t), new Vector2(w + t, -t), new Vector2(w + t, d + t), new Vector2(-t, d + t) };
            var paths = Enumerable.Range(0, 4).Select(i => WallPath.Line(points[i], points[(i + 1) % 4])).ToList();
            bool ok = document.Model.SetBoundary(paths, t, h, out string message);
            replaceRectangleArmed = false;
            rectangleLabel.text = "Rechteck anlegen";
            if (ok) { pending.Clear(); boundaryDraft.Clear(); selectedId = null; SetTool((int)Tool.Select); Fit(); }
            Message(ok ? $"Rechteck mit {Format(w)} × {Format(d)} m lichtem Innenmaß angelegt." : message, !ok);
        }
        public void ApplyDimensions()
        {
            if (!Parse(length, out float value) || !Dimensions(out float t, out float h)) { Message("Gültige Wandmaße in Metern eingeben.", true); return; }
            bool ok = document.Model.UpdateWall(selectedId, RoundCentimeter(value), t, h, out string message);
            Refresh();
            Message(message, !ok);
        }
        public void DeleteSelection()
        {
            bool ok = document.Model.RemoveWall(selectedId, out string message);
            if (ok) selectedId = null;
            Refresh();
            Message(message, !ok);
        }
        public void ZoomIn() => Zoom(1.4f);
        public void ZoomOut() => Zoom(1 / 1.4f);
        public void Zoom(float factor)
        {
            PixelsPerMeter = Mathf.Clamp(PixelsPerMeter * factor, .5f, 500);
            drawing.SetVerticesDirty();
        }
        public void Pan(Vector2 localDelta)
        {
            ViewCenter -= localDelta / PixelsPerMeter;
            ViewCenter = new Vector2(Mathf.Clamp(ViewCenter.x, -1000, 1000), Mathf.Clamp(ViewCenter.y, -1000, 1000));
            drawing.SetVerticesDirty();
        }
        public void Fit()
        {
            var points = FloorPlanModel.Polygon(Plan);
            if (points.Count == 0) { ViewCenter = Vector2.zero; PixelsPerMeter = 65; }
            else
            {
                var min = points.Aggregate(Vector2.Min); var max = points.Aggregate(Vector2.Max);
                ViewCenter = (min + max) / 2;
                var size = drawing.rectTransform.rect.size;
                PixelsPerMeter = Mathf.Clamp(Mathf.Min(size.x / Mathf.Max(1, max.x - min.x + 1), size.y / Mathf.Max(1, max.y - min.y + 1)), .5f, 500);
            }
            drawing.SetVerticesDirty();
        }
        public Vector2 LocalToPlan(Vector2 local) => ViewCenter + local / PixelsPerMeter;
        public Vector2 PlanToLocal(Vector2 point) => (point - ViewCenter) * PixelsPerMeter;
        void Refresh()
        {
            replaceRectangleArmed = false;
            armedSlotAction = null;
            rectangleLabel.text = "Rechteck anlegen";
            snapshot = document.Model.Snapshot;
            revision.text = $"Revision {snapshot.revision}  ·  {snapshot.walls.Count} Wände" +
                (snapshot.openings.Count > 0 ? $"  ·  {snapshot.openings.Count} Öffnungen" : "");
            if (selectedOpeningId != null && !snapshot.openings.Exists(opening => opening.id == selectedOpeningId)) selectedOpeningId = null;
            LoadSelection();
            drawing.SetVerticesDirty();
        }
        void LoadSelection()
        {
            LoadOpening();
            var wall = Plan.walls.Find(value => value.id == selectedId);
            selection.text = wall == null ? "Keine Wand ausgewählt" : (wall.path.curved ? "Gebogene Wand" : "Gerade Wand") + $"\nStart: X {Format(wall.path.start.x)} / Z {Format(wall.path.start.y)}\nEnde: X {Format(wall.path.end.x)} / Z {Format(wall.path.end.y)}";
            if (wall == null) return;
            length.text = Format(wall.path.Length);
            thickness.text = Format(wall.thickness);
            height.text = Format(wall.height);
        }
        public void SetWindowTool() => SetOpeningTool(Tool.Window);
        public void SetDoorTool() => SetOpeningTool(Tool.Door);
        void SetOpeningTool(Tool kind)
        {
            SetTool((int)kind);
            selectedOpeningId = null;
            // Übliche Ausgangsmaße; sie können vor dem Setzen geändert werden.
            bool window = kind == Tool.Window;
            openingWidth.text = Format(window ? 1 : .9f);
            openingHeight.text = Format(window ? 1.2f : 2.1f);
            openingSill.text = Format(window ? .9f : 0);
            openingStart.text = "";
            LoadOpening();
        }

        void PlaceOpening(Vector2 point)
        {
            var wall = NearestWall(point);
            if (wall == null) { Message("Keine Wand getroffen. Näher an eine Wand zeigen.", true); return; }
            if (!OpeningDimensions(out float width, out float height, out float sill)) return;
            var plan = Plan;
            float length = wall.path.Length;
            float center = wall.path.DistanceAt(FloorPlanModel.NearestParameter(wall.path, point));
            float start = Mathf.Round((center - width / 2) * 10) / 10;
            // Am Wandende auf die nächste zulässige Position schieben, statt das Setzen abzulehnen.
            float from = FloorPlanModel.EndMargin(plan, wall, true) + FloorPlanModel.OpeningGap;
            float to = length - FloorPlanModel.EndMargin(plan, wall, false) - FloorPlanModel.OpeningGap;
            if (start < from) start = Mathf.Ceil(from * 100 - .001f) / 100;
            if (start + width > to) start = Mathf.Floor((to - width) * 100 + .001f) / 100;
            var kind = tool == Tool.Window ? OpeningKind.Window : OpeningKind.Door;
            bool ok = document.Model.AddOpening(wall.id, kind, start, width, wall.bottom + sill, height, out string message, out string id);
            if (ok) { selectedOpeningId = id; selectedId = null; Refresh(); }
            Message(message, !ok);
        }

        public void ApplyOpening()
        {
            var opening = Plan.openings.Find(value => value.id == selectedOpeningId);
            if (opening == null) { Message("Zuerst ein Fenster oder eine Tür auswählen.", true); return; }
            var wall = Plan.walls.Find(value => value.id == opening.wallId);
            if (!Parse(openingStart, out float start) || !OpeningDimensions(out float width, out float height, out float sill))
            { Message("Abstand, Breite, Höhe und Brüstung als Meterwerte eingeben, z. B. 1,25.", true); return; }
            bool ok = document.Model.UpdateOpening(opening.id, RoundCentimeter(start), width, wall.bottom + sill, height, out string message);
            Refresh();
            Message(message, !ok);
        }

        public void DeleteOpening()
        {
            bool ok = document.Model.RemoveOpening(selectedOpeningId, out string message);
            if (ok) selectedOpeningId = null;
            Refresh();
            Message(message, !ok);
        }

        PlanWall NearestWall(Vector2 point)
        {
            var nearest = Plan.walls.OrderBy(wall => FloorPlanModel.Distance(wall.path, point)).FirstOrDefault();
            return nearest != null && FloorPlanModel.Distance(nearest.path, point) <= Mathf.Max(.08f, 16 / PixelsPerMeter) ? nearest : null;
        }

        PlanOpening HitOpening(Vector2 point)
        {
            float reach = Mathf.Max(.08f, 16 / PixelsPerMeter);
            PlanOpening best = null;
            float bestDistance = float.MaxValue;
            foreach (var opening in Plan.openings)
            {
                var wall = Plan.walls.Find(value => value.id == opening.wallId);
                if (wall == null) continue;
                float distance = FloorPlanModel.Distance(wall.path, point);
                if (distance > reach + wall.thickness / 2 || distance >= bestDistance) continue;
                float s = wall.path.DistanceAt(FloorPlanModel.NearestParameter(wall.path, point));
                if (s < opening.start - reach || s > opening.End + reach) continue;
                best = opening;
                bestDistance = distance;
            }
            return best;
        }

        void LoadOpening()
        {
            if (openingInfo == null) return;
            var opening = Plan.openings.Find(value => value.id == selectedOpeningId);
            var wall = opening == null ? null : Plan.walls.Find(value => value.id == opening.wallId);
            if (opening == null || wall == null)
            {
                openingInfo.text = "Kein Fenster und keine Tür ausgewählt.\nWerkzeug wählen und eine Wand anklicken.";
                return;
            }
            openingInfo.text = $"{opening.Label} ausgewählt\nWandlänge {Format(wall.path.Length)} m · Wandhöhe {Format(wall.height)} m";
            openingStart.text = Format(opening.start);
            openingWidth.text = Format(opening.width);
            openingHeight.text = Format(opening.height);
            openingSill.text = Format(opening.sill - wall.bottom);
        }

        bool OpeningDimensions(out float width, out float height, out float sill)
        {
            bool ok = Parse(openingWidth, out width) & Parse(openingHeight, out height) & Parse(openingSill, out sill);
            if (ok && width >= FloorPlanModel.MinOpeningSize && height >= FloorPlanModel.MinOpeningSize && sill >= 0)
            {
                width = RoundCentimeter(width); height = RoundCentimeter(height); sill = RoundCentimeter(sill);
                return true;
            }
            Message($"Breite und Höhe ab {Format(FloorPlanModel.MinOpeningSize)} m und eine Brüstung ab 0,00 m eingeben.", true);
            return false;
        }

        void BuildOpeningPanel()
        {
            if (openingInfo || !editorPanel || !thickness || !selection || toolButtons == null || toolButtons.Length == 0) return;
            var parent = editorPanel.transform;
            const float x = -945;
            var background = parent.Find("Hintergrund");
            if (background)
                Place(Instantiate(background.gameObject, parent), "Öffnungen Hintergrund", new Vector2(x, 0), new Vector2(430, 1160));
            Label("Fenster und Türen", new Vector2(x, 520), new Vector2(390, 62), 26);
            windowButton = ToolButton("Fenster setzen", new Vector2(x - 107, 440), new Vector2(200, 66), SetWindowTool);
            doorButton = ToolButton("Tür setzen", new Vector2(x + 107, 440), new Vector2(200, 66), SetDoorTool);
            openingInfo = Label("", new Vector2(x, 340), new Vector2(390, 90), 0);
            openingStart = NumberRow("Abstand ab Wandanfang", 240);
            openingWidth = NumberRow("Breite", 170);
            openingHeight = NumberRow("Höhe", 100);
            openingSill = NumberRow("Brüstung", 30);
            ToolButton("Öffnung übernehmen", new Vector2(x, -60), new Vector2(380, 60), ApplyOpening);
            ToolButton("Öffnung löschen", new Vector2(x, -130), new Vector2(380, 60), DeleteOpening);
            Label("Abstand: vom Anfang der Wand-Mittellinie bis zur Öffnung.\nBrüstung: Unterkante über der Wandunterkante.\nZahlen über das Tastenfeld rechts eingeben.",
                new Vector2(x, -270), new Vector2(390, 170), 0);
            openingWidth.text = Format(1); openingHeight.text = Format(1.2f); openingSill.text = Format(.9f);
            LoadOpening();

            InputField NumberRow(string title, float y)
            {
                Label(title, new Vector2(x - 100, y), new Vector2(190, 54), 0);
                var field = Instantiate(thickness.gameObject, parent).GetComponent<InputField>();
                Place(field.gameObject, title, new Vector2(x + 112, y), new Vector2(155, 54));
                field.text = "";
                return field;
            }
        }
        void BuildSavePanel()
        {
            if (slotLabels.Count > 0 || !editorPanel || !selection || toolButtons == null || toolButtons.Length == 0) return;
            saveSystem = FindAnyObjectByType<RoomInVR.Saving.RoomSaveSystem>(FindObjectsInactive.Include);
            if (!saveSystem) saveSystem = gameObject.AddComponent<RoomInVR.Saving.RoomSaveSystem>();
            const float x = -945;
            Label("Raum speichern und laden", new Vector2(x, -392), new Vector2(390, 44), 24);
            for (int i = 0; i < RoomInVR.Saving.RoomSaveSystem.SlotCount; i++)
            {
                int slot = i;
                float y = -440 - 52 * i;
                slotLabels.Add(Label("", new Vector2(x - 130, y), new Vector2(130, 46), 17));
                ToolButton("Speichern", new Vector2(x + 5, y), new Vector2(130, 46), () => SaveSlot(slot));
                ToolButton("Laden", new Vector2(x + 135, y), new Vector2(120, 46), () => LoadSlot(slot));
            }
            RefreshSlots();
        }
        void RefreshSlots()
        {
            for (int i = 0; i < slotLabels.Count; i++) slotLabels[i].text = saveSystem.Describe(i);
        }
        public void SaveSlot(int slot)
        {
            if (Plan.boundary.Count == 0) { Message("Zuerst eine Außenkontur übernehmen, dann speichern.", true); return; }
            if (saveSystem.HasSave(slot) && !ConfirmSlot("save" + slot, $"Platz {slot + 1} ist belegt. Zum Überschreiben noch einmal Speichern drücken.")) return;
            armedSlotAction = null;
            bool ok = saveSystem.Save(slot, out string message);
            RefreshSlots();
            Message(message, !ok);
        }
        public void LoadSlot(int slot)
        {
            if (!saveSystem.HasSave(slot)) { armedSlotAction = null; Message($"Platz {slot + 1} ist leer.", true); return; }
            if (Plan.boundary.Count > 0 && !ConfirmSlot("load" + slot, "Laden ersetzt den aktuellen Raum mit allen Möbeln. Zum Bestätigen noch einmal Laden drücken.")) return;
            armedSlotAction = null;
            bool ok = saveSystem.Load(slot, out string message);
            if (ok)
            {
                selectedId = selectedOpeningId = null;
                SetTool((int)Tool.Select);
                Fit();
            }
            RefreshSlots();
            Message(message, !ok);
        }
        // Erster Druck fragt nach, ein zweiter Druck derselben Taste bestätigt.
        bool ConfirmSlot(string action, string prompt)
        {
            if (armedSlotAction == action) return true;
            armedSlotAction = action;
            Message(prompt);
            return false;
        }
        Text Label(string value, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Instantiate(selection.gameObject, editorPanel.transform).GetComponent<Text>();
            Place(text.gameObject, "Text", position, size);
            if (fontSize > 0) text.fontSize = fontSize;
            text.text = value;
            return text;
        }
        Button ToolButton(string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var button = Instantiate(toolButtons[0].gameObject, editorPanel.transform).GetComponent<Button>();
            Place(button.gameObject, label, position, size);
            // Persistente Aufrufe der Vorlage nicht übernehmen.
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            button.GetComponent<Image>().color = new Color(.13f, .17f, .21f);
            var caption = button.GetComponentInChildren<Text>(true);
            if (caption)
            {
                caption.text = label;
                caption.rectTransform.sizeDelta = new Vector2(size.x - 12, size.y);
            }
            return button;
        }
        static void Place(GameObject item, string name, Vector2 position, Vector2 size)
        {
            item.name = name;
            var rect = (RectTransform)item.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            item.SetActive(true);
        }

        bool Dimensions(out float t, out float h)
        {
            bool tOk = Parse(thickness, out t), hOk = Parse(height, out h);
            if (tOk && hOk && t >= .01f && t <= 2 && h >= .1f && h <= 20) { t = RoundCentimeter(t); h = RoundCentimeter(h); return true; }
            Message("Wanddicke 0,01–2 m und Höhe 0,10–20 m eingeben.", true);
            return false;
        }
        void Message(string value, bool error = false)
        {
            status.text = value;
            status.color = error ? new Color(1, .67f, .53f) : new Color(.76f, .84f, .87f);
        }
        static bool Parse(InputField input, out float value) => float.TryParse(input.text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && FloorPlanModel.Finite(value);
        static float RoundCentimeter(float value) => Mathf.Round(value * 100) / 100;
        public static string Format(float value) => value.ToString("0.00", CultureInfo.GetCultureInfo("de-DE"));
    }
}
