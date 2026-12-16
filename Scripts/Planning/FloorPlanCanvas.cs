using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoomInVR.Planning
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class FloorPlanCanvas : MaskableGraphic, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        [SerializeField] FloorPlanEditor editor;
        Vector2 dragPosition;
        readonly Color gridMinor = new(.13f, .19f, .23f), gridMajor = new(.22f, .3f, .34f);
        readonly Color wallColor = new(.85f, .9f, .91f), accent = new(.22f, .85f, .81f);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!editor) return;
            var rect = rectTransform.rect;
            Quad(vh, rect.min, rect.max, new Color(.045f, .07f, .09f));
            // Rasterlinien im Abstand der Einrastpunkte (beim Herauszoomen weiter auseinander).
            float step = editor.GridStep;
            while (step * editor.PixelsPerMeter < 18) step *= 2;
            var min = editor.LocalToPlan(rect.min); var max = editor.LocalToPlan(rect.max);
            for (int i = Mathf.CeilToInt(min.x / step); i <= Mathf.FloorToInt(max.x / step); i++)
                Line(vh, editor.PlanToLocal(new Vector2(i * step, min.y)), editor.PlanToLocal(new Vector2(i * step, max.y)), i % 5 == 0 ? gridMajor : gridMinor, 1);
            for (int i = Mathf.CeilToInt(min.y / step); i <= Mathf.FloorToInt(max.y / step); i++)
                Line(vh, editor.PlanToLocal(new Vector2(min.x, i * step)), editor.PlanToLocal(new Vector2(max.x, i * step)), i % 5 == 0 ? gridMajor : gridMinor, 1);
            foreach (var boundary in editor.Plan.boundary) Path(vh, boundary, new Color(.28f, .49f, .52f), 2);
            foreach (var wall in editor.Plan.walls)
            {
                bool selected = wall.id == editor.SelectedId;
                Path(vh, wall.path, selected ? accent : wallColor, Mathf.Clamp(wall.thickness * editor.PixelsPerMeter, 3, 20));
                if (selected) { Handle(vh, wall.path.start, accent); Handle(vh, wall.path.end, accent); }
            }
            WallJoins(vh);
            Openings(vh);
            foreach (var path in editor.BoundaryDraft) Path(vh, path, accent, 3);
            foreach (var point in editor.Pending) Handle(vh, point, accent);
            if (!editor.HasCursor) return;
            var color = editor.Plan.boundary.Count == 0 || FloorPlanModel.Contains(FloorPlanModel.Polygon(editor.Plan), editor.Cursor)
                || editor.ActiveTool == FloorPlanEditor.Tool.Boundary ? accent : new Color(1, .55f, .4f);
            if (editor.Pending.Count > 0)
            {
                var path = editor.ActiveTool == FloorPlanEditor.Tool.Curve && editor.Pending.Count == 2
                    ? WallPath.Curve(editor.Pending[0], editor.Pending[1], editor.Cursor)
                    : WallPath.Line(editor.Pending[editor.Pending.Count - 1], editor.Cursor);
                if (editor.ActiveTool == FloorPlanEditor.Tool.Boundary && editor.BoundaryCurveEnd.HasValue)
                    path = WallPath.Curve(editor.Pending[editor.Pending.Count - 1], editor.BoundaryCurveEnd.Value, editor.Cursor);
                Path(vh, path, color, 2);
            }
            var cursor = editor.PlanToLocal(editor.Cursor);
            Line(vh, cursor + Vector2.left * 9, cursor + Vector2.right * 9, color, 2);
            Line(vh, cursor + Vector2.down * 9, cursor + Vector2.up * 9, color, 2);
            if (editor.SnappedTo != PlanSnapping.Magnet.None)
            {
                // Raute: der Magnet hält den Cursor (groß am Startpunkt, dort schließt ein Klick die Außenkontur).
                float r = editor.SnappedTo switch { PlanSnapping.Magnet.Start => 16, PlanSnapping.Magnet.Corner => 12, _ => 8 };
                Line(vh, cursor + new Vector2(0, r), cursor + new Vector2(r, 0), accent, 3);
                Line(vh, cursor + new Vector2(r, 0), cursor + new Vector2(0, -r), accent, 3);
                Line(vh, cursor + new Vector2(0, -r), cursor + new Vector2(-r, 0), accent, 3);
                Line(vh, cursor + new Vector2(-r, 0), cursor + new Vector2(0, r), accent, 3);
            }
        }
        void Path(VertexHelper vh, WallPath path, Color color, float width)
        {
            int first = vh.currentVertCount;
            for (int i = 0; i <= path.Steps; i++)
            {
                var point = editor.PlanToLocal(path.Point((float)i / path.Steps));
                var before = editor.PlanToLocal(path.Point(Mathf.Max(0, (i - 1f) / path.Steps)));
                var after = editor.PlanToLocal(path.Point(Mathf.Min(1, (i + 1f) / path.Steps)));
                var incoming = i == 0 ? (after - point).normalized : (point - before).normalized;
                var outgoing = i == path.Steps ? incoming : (after - point).normalized;
                var normalA = new Vector2(-incoming.y, incoming.x);
                var normalB = new Vector2(-outgoing.y, outgoing.x);
                var bisector = (normalA + normalB).normalized;
                float denominator = Vector2.Dot(bisector, normalB);
                var offset = denominator < .25f ? normalB * width / 2 : bisector * (width / 2 / denominator);
                vh.AddVert(point - offset, color, Vector2.zero);
                vh.AddVert(point + offset, color, Vector2.zero);
                if (i == 0) continue;
                int index = first + (i - 1) * 2;
                vh.AddTriangle(index, index + 1, index + 3);
                vh.AddTriangle(index + 3, index + 2, index);
            }
        }
        // Fenster: hellblaues Band mit Glaslinie; Tür: Aussparung mit Schwellenlinie. Auswahl in Akzentfarbe.
        void Openings(VertexHelper vh)
        {
            var background = new Color(.045f, .07f, .09f);
            var glass = new Color(.55f, .8f, 1f);
            foreach (var opening in editor.Plan.openings)
            {
                var wall = editor.Plan.walls.Find(value => value.id == opening.wallId);
                if (wall == null) continue;
                var path = wall.path.Slice(wall.path.ParameterAt(opening.start), wall.path.ParameterAt(opening.End));
                float width = Mathf.Clamp(wall.thickness * editor.PixelsPerMeter, 3, 20);
                bool selected = opening.id == editor.SelectedOpeningId;
                Path(vh, path, opening.kind == OpeningKind.Window ? (selected ? accent : glass) : background, width + 1);
                Path(vh, path, opening.kind == OpeningKind.Window ? background : selected ? accent : wallColor, Mathf.Max(1.5f, width * .25f));
                if (selected) { Handle(vh, path.start, accent); Handle(vh, path.end, accent); }
            }
        }
        void WallJoins(VertexHelper vh)
        {
            var walls = editor.Plan.walls;
            foreach (var wall in walls)
                for (int end = 0; end < 2; end++)
                {
                    var point = end == 0 ? wall.path.start : wall.path.end;
                    var direction = end == 0 ? wall.path.Tangent(0) : -wall.path.Tangent(1);
                    PlanWall neighbor = null; int matches = 0; bool neighborStart = false;
                    foreach (var other in walls)
                    {
                        if (other.id == wall.id) continue;
                        bool atStart = Vector2.Distance(other.path.start, point) < .001f;
                        bool atEnd = Vector2.Distance(other.path.end, point) < .001f;
                        if (!atStart && !atEnd) continue;
                        neighbor = other; neighborStart = atStart; matches++;
                    }
                    if (matches != 1 || string.CompareOrdinal(wall.id, neighbor.id) >= 0) continue;
                    var otherDirection = neighborStart ? neighbor.path.Tangent(0) : -neighbor.path.Tangent(1);
                    float cross = direction.x * otherDirection.y - direction.y * otherDirection.x;
                    if (Mathf.Abs(cross) < .0001f) continue;
                    var position = editor.PlanToLocal(point);
                    var a = new Vector2(-direction.y, direction.x) * Mathf.Clamp(wall.thickness * editor.PixelsPerMeter, 3, 20) / 2;
                    var b = new Vector2(-otherDirection.y, otherDirection.x) * Mathf.Clamp(neighbor.thickness * editor.PixelsPerMeter, 3, 20) / 2;
                    var color = wall.id == editor.SelectedId || neighbor.id == editor.SelectedId ? accent : wallColor;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var difference = -side * (a + b);
                        float distance = (difference.x * otherDirection.y - difference.y * otherDirection.x) / cross;
                        var miter = side * a + direction * distance;
                        if (miter.magnitude > 4 * Mathf.Max(a.magnitude, b.magnitude)) miter = Vector2.zero;
                        int index = vh.currentVertCount;
                        vh.AddVert(position, color, Vector2.zero);
                        vh.AddVert(position + side * a, color, Vector2.zero);
                        vh.AddVert(position + miter, color, Vector2.zero);
                        vh.AddVert(position - side * b, color, Vector2.zero);
                        vh.AddTriangle(index, index + 1, index + 2);
                        vh.AddTriangle(index + 2, index + 3, index);
                    }
                }
        }
        void Handle(VertexHelper vh, Vector2 point, Color color)
        {
            var local = editor.PlanToLocal(point);
            if (rectTransform.rect.Contains(local)) Quad(vh, local - Vector2.one * 5, local + Vector2.one * 5, color);
        }
        void Line(VertexHelper vh, Vector2 a, Vector2 b, Color color, float width)
        {
            var delta = b - a;
            float from = 0, to = 1;
            var rect = rectTransform.rect;
            if (!Clip(-delta.x, a.x - rect.xMin, ref from, ref to) || !Clip(delta.x, rect.xMax - a.x, ref from, ref to) ||
                !Clip(-delta.y, a.y - rect.yMin, ref from, ref to) || !Clip(delta.y, rect.yMax - a.y, ref from, ref to)) return;
            b = a + delta * to; a += delta * from;
            var offset = new Vector2(-delta.y, delta.x).normalized * width / 2;
            int index = vh.currentVertCount;
            vh.AddVert(a - offset, color, Vector2.zero); vh.AddVert(a + offset, color, Vector2.zero);
            vh.AddVert(b + offset, color, Vector2.zero); vh.AddVert(b - offset, color, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2); vh.AddTriangle(index + 2, index + 3, index);
        }
        static bool Clip(float p, float q, ref float from, ref float to)
        {
            if (Mathf.Abs(p) < .000001f) return q >= 0;
            float ratio = q / p;
            if (p < 0) { if (ratio > to) return false; from = Mathf.Max(from, ratio); }
            else { if (ratio < from) return false; to = Mathf.Min(to, ratio); }
            return true;
        }
        static void Quad(VertexHelper vh, Vector2 min, Vector2 max, Color color)
        {
            int index = vh.currentVertCount;
            vh.AddVert(min, color, Vector2.zero); vh.AddVert(new Vector2(min.x, max.y), color, Vector2.zero);
            vh.AddVert(max, color, Vector2.zero); vh.AddVert(new Vector2(max.x, min.y), color, Vector2.zero);
            vh.AddTriangle(index, index + 1, index + 2); vh.AddTriangle(index + 2, index + 3, index);
        }
        bool Local(PointerEventData data, out Vector2 point) => RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position, data.pressEventCamera ? data.pressEventCamera : data.enterEventCamera, out point);
        public void OnPointerClick(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left && Local(data, out var point)) editor.Click(point); }
        public void OnPointerMove(PointerEventData data) { if (Local(data, out var point)) editor.Hover(point); }
        public void OnPointerExit(PointerEventData data) => editor.Exit();
        public void OnBeginDrag(PointerEventData data) { Local(data, out dragPosition); }
        public void OnDrag(PointerEventData data)
        {
            if (editor.ActiveTool != FloorPlanEditor.Tool.Pan || !Local(data, out var point)) return;
            editor.Pan(point - dragPosition); dragPosition = point;
        }
        public void OnScroll(PointerEventData data) => editor.Zoom(data.scrollDelta.y > 0 ? 1.2f : 1 / 1.2f);
    }
}
