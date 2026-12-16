using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace RoomInVR.Planning
{
    [Serializable]
    public class WallPath
    {
        public Vector2 start, end, control1, control2;
        public bool curved;
        // shortcut: 48 Teilstrecken liefern Kurvennäherungen, für garantierte Toleranzen adaptiv unterteilen.
        public int Steps => curved ? 48 : 1;
        public WallPath Copy() => (WallPath)MemberwiseClone();
        public static WallPath Line(Vector2 start, Vector2 end) => new() { start = start, end = end };
        public static WallPath Curve(Vector2 start, Vector2 end, Vector2 bend) => new()
        {
            start = start, end = end, curved = true,
            control1 = start + (bend - start) * (2f / 3f),
            control2 = end + (bend - end) * (2f / 3f)
        };
        public Vector2 Point(float t)
        {
            if (!curved) return Vector2.Lerp(start, end, t);
            float u = 1 - t;
            return u * u * u * start + 3 * u * u * t * control1 + 3 * u * t * t * control2 + t * t * t * end;
        }
        public Vector2 Derivative(float t) => curved
            ? 3 * (1-t) * (1-t) * (control1-start) + 6 * (1-t) * t * (control2-control1) + 3 * t * t * (end-control2)
            : end-start;
        public Vector2 Tangent(float t) => curved
            ? (3 * (1 - t) * (1 - t) * (control1 - start) + 6 * (1 - t) * t * (control2 - control1) + 3 * t * t * (end - control2)).normalized
            : (end - start).normalized;
        public float Length
        {
            get
            {
                float length = 0;
                for (int i = 1; i <= Steps; i++) length += Vector2.Distance(Point((i - 1f) / Steps), Point((float)i / Steps));
                return length;
            }
        }
        public WallPath Slice(float from, float to)
        {
            if (!curved) return Line(Point(from), Point(to));
            // Die Ableitung des kubischen Verlaufs ergibt die Kontrollpunkte eines Teilstücks.
            float range = (to - from) / 3;
            return new WallPath { curved = true, start = Point(from), end = Point(to), control1 = Point(from) + range * Derivative(from), control2 = Point(to) - range * Derivative(to) };
        }
        // Wandkoordinate s: Abstand entlang des gerichteten Verlaufs, mit derselben Teilstreckennäherung wie Length.
        public float DistanceAt(float t)
        {
            float scaled = Mathf.Clamp01(t) * Steps, distance = 0;
            int whole = Mathf.Min(Steps - 1, Mathf.FloorToInt(scaled));
            for (int i = 0; i < whole; i++) distance += Vector2.Distance(Point((float)i / Steps), Point((i + 1f) / Steps));
            return distance + Vector2.Distance(Point((float)whole / Steps), Point((whole + 1f) / Steps)) * (scaled - whole);
        }
        public float ParameterAt(float distance)
        {
            if (distance <= 0) return 0;
            float walked = 0;
            for (int i = 0; i < Steps; i++)
            {
                float segment = Vector2.Distance(Point((float)i / Steps), Point((i + 1f) / Steps));
                if (walked + segment >= distance) return segment < .0000001f ? (float)i / Steps : (i + (distance - walked) / segment) / Steps;
                walked += segment;
            }
            return 1;
        }
        public WallPath WithLength(float length)
        {
            float scale = length / Length;
            var path = Copy();
            path.end = start + (end - start) * scale;
            path.control1 = start + (control1 - start) * scale;
            path.control2 = start + (control2 - start) * scale;
            return path;
        }
    }

    [Serializable]
    public class PlanWall
    {
        public string id = Guid.NewGuid().ToString("N");
        public WallPath path;
        public float thickness = .2f;
        public float bottom;
        public float height = 2.6f;
        public PlanWall Copy() => new() { id = id, path = path.Copy(), thickness = thickness, bottom = bottom, height = height };
    }

    public enum OpeningKind { Door, Window }

    // Rechteckige Öffnung in lokalen Wandkoordinaten (s, h): start und width entlang der gerichteten
    // Mittellinie, sill als absolute Höhe der Unterkante (Brüstung), height als lichte Öffnungshöhe.
    [Serializable]
    public class PlanOpening
    {
        public string id = Guid.NewGuid().ToString("N");
        public string wallId;
        public OpeningKind kind;
        public float start, width, sill, height;
        public float End => start + width;
        public float Top => sill + height;
        public string Label => kind == OpeningKind.Window ? "Fenster" : "Tür";
        public PlanOpening Copy() => (PlanOpening)MemberwiseClone();
    }

    [Serializable]
    public class FloorPlanState
    {
        public int formatVersion = 1;
        public int revision;
        public List<WallPath> boundary = new();
        public List<PlanWall> walls = new();
        public List<PlanOpening> openings = new();
        public FloorPlanState Copy() => new()
        {
            formatVersion = formatVersion, revision = revision,
            boundary = boundary.Select(path => path.Copy()).ToList(), walls = walls.Select(wall => wall.Copy()).ToList(),
            openings = openings?.Select(opening => opening.Copy()).ToList()
        };
    }

    [Serializable]
    public class FloorPlanModel
    {
        [SerializeField] FloorPlanState state = new();
        public FloorPlanState Snapshot => Working();
        public event Action Changed;
        public const float CoordinateLimit = 1000;
        const float Tolerance = .001f;

        public bool SetBoundary(IReadOnlyList<WallPath> paths, float thickness, float height, out string message)
        {
            if (paths == null || paths.Count < 3 || !Dimensions(thickness, height))
                return Fail("Mindestens drei Konturkanten und gültige Wandmaße eingeben.", out message);
            var candidate = new FloorPlanState { boundary = paths.Select(path => path.Copy()).ToList() };
            if (candidate.boundary.Any(path => !ValidPath(path)))
                return Fail("Die Kontur enthält einen ungültigen oder zu kurzen Verlauf.", out message);
            for (int i = 0; i < paths.Count; i++)
                if (Vector2.Distance(paths[i].end, paths[(i + 1) % paths.Count].start) > Tolerance)
                    return Fail("Die Außenkontur muss geschlossen sein.", out message);
            var polygon = Polygon(candidate);
            if (Mathf.Abs(Area(polygon)) < .01f || !SimplePolygon(polygon))
                return Fail("Die Außenkontur darf sich nicht schneiden und muss eine Fläche einschließen.", out message);
            float orientation = Mathf.Sign(Area(polygon));
            for (int i = 0; i < paths.Count; i++)
            {
                var path = paths[i].Copy();
                var previous = paths[(i + paths.Count - 1) % paths.Count];
                var next = paths[(i + 1) % paths.Count];
                Vector2 startOffset = CornerOffset(previous.Tangent(1), path.Tangent(0), orientation, thickness / 2);
                Vector2 endOffset = CornerOffset(path.Tangent(1), next.Tangent(0), orientation, thickness / 2);
                path.start += startOffset;
                path.end += endOffset;
                path.control1 += Normal(paths[i].Tangent(0)) * orientation * thickness / 2;
                path.control2 += Normal(paths[i].Tangent(1)) * orientation * thickness / 2;
                candidate.walls.Add(new PlanWall { path = path, thickness = thickness, height = height });
            }
            if (!Validate(candidate, out message)) return false;
            Commit(candidate);
            message = "Außenkontur übernommen. Innenwände können ergänzt werden.";
            return true;
        }

        public bool AddWall(WallPath path, float thickness, float height, out string message)
        {
            if (state.boundary.Count == 0) return Fail("Zuerst eine Außenkontur zeichnen und schließen.", out message);
            if (!ValidPath(path)) return Fail("Der Wandverlauf muss mindestens 1 cm lang sein und darf sich nicht selbst schneiden oder zurücklaufen.", out message);
            if (!Dimensions(thickness, height)) return Fail("Wanddicke 0,01–2 m und Höhe 0,10–20 m eingeben.", out message);
            var candidate = Working();
            var added = new PlanWall { path = path.Copy(), thickness = thickness, height = height };
            if (!InsidePath(path, Polygon(candidate))) return Fail("Die Wand liegt außerhalb der Außenkontur. Endpunkte oder Biegung nach innen verschieben.", out message);
            if (!Insert(candidate, added, out message) || !Validate(candidate, out message)) return false;
            Commit(candidate);
            message = "Wand hinzugefügt.";
            return true;
        }

        public bool UpdateWall(string id, float length, float thickness, float height, out string message)
        {
            var current = state.walls.Find(wall => wall.id == id);
            if (current == null) return Fail("Zuerst eine vorhandene Wand auswählen.", out message);
            if (!Finite(length) || length < .01f || !Dimensions(thickness, height)) return Fail("Länge ab 0,01 m, Dicke 0,01–2 m und Höhe 0,10–20 m eingeben.", out message);
            var candidate = Working();
            var replacement = current.Copy();
            replacement.path = current.path.WithLength(length);
            replacement.thickness = thickness;
            replacement.height = height;
            candidate.walls.RemoveAll(wall => wall.id == id);
            if (!Insert(candidate, replacement, out message) || !Validate(candidate, out message)) return false;
            Commit(candidate);
            message = "Wandmaße übernommen. Die Länge bezieht sich auf die Mittellinie.";
            return true;
        }

        public bool RemoveWall(string id, out string message)
        {
            var candidate = Working();
            if (candidate.walls.RemoveAll(wall => wall.id == id) == 0) return Fail("Zuerst eine vorhandene Wand auswählen.", out message);
            int removedOpenings = candidate.openings.RemoveAll(opening => opening.wallId == id);
            if (!Validate(candidate, out message)) return false;
            Commit(candidate);
            message = "Wand gelöscht" + (removedOpenings > 0 ? $" – zusammen mit {removedOpenings} Tür- bzw. Fensteröffnung(en)" : "") +
                ". Die geschlossene Boden-Außenkontur bleibt erhalten.";
            return true;
        }

        public const float MinOpeningSize = .2f, OpeningGap = .01f;

        public bool AddOpening(string wallId, OpeningKind kind, float start, float width, float sill, float height, out string message, out string id)
        {
            id = null;
            if (!state.walls.Exists(wall => wall.id == wallId)) return Fail("Zuerst eine vorhandene Wand treffen.", out message);
            var candidate = Working();
            var opening = new PlanOpening { wallId = wallId, kind = kind, start = start, width = width, sill = sill, height = height };
            candidate.openings.Add(opening);
            if (!Validate(candidate, out message)) return false;
            Commit(candidate);
            id = opening.id;
            message = $"{opening.Label} gesetzt. Maße und Position links bearbeiten.";
            return true;
        }

        public bool UpdateOpening(string id, float start, float width, float sill, float height, out string message)
        {
            var candidate = Working();
            var opening = candidate.openings.Find(value => value.id == id);
            if (opening == null) return Fail("Zuerst eine vorhandene Tür oder ein Fenster auswählen.", out message);
            opening.start = start; opening.width = width; opening.sill = sill; opening.height = height;
            if (!Validate(candidate, out message)) return false;
            Commit(candidate);
            message = $"{opening.Label}: Maße übernommen.";
            return true;
        }

        public bool RemoveOpening(string id, out string message)
        {
            var candidate = Working();
            var opening = candidate.openings.Find(value => value.id == id);
            if (opening == null) return Fail("Zuerst eine vorhandene Tür oder ein Fenster auswählen.", out message);
            candidate.openings.Remove(opening);
            Commit(candidate);
            message = $"{opening.Label} entfernt. Die Wand ist an dieser Stelle wieder geschlossen.";
            return true;
        }

        // Ersetzt den Plan durch einen geladenen Stand. Er wird wie eine Änderung vollständig geprüft;
        // bei einem Fehler bleibt der aktuelle Plan erhalten. Die Revision zählt vom aktuellen Stand weiter.
        public bool Load(FloorPlanState plan, out string message)
        {
            if (plan == null || plan.boundary == null || plan.walls == null || plan.boundary.Any(path => path == null) || plan.walls.Any(wall => wall?.path == null) ||
                (plan.openings != null && plan.openings.Any(opening => opening == null)))
                return Fail("Der gespeicherte Grundriss ist unvollständig. Der aktuelle Grundriss bleibt erhalten.", out message);
            var candidate = plan.Copy();
            candidate.openings ??= new List<PlanOpening>();
            if (!ValidateSnapshot(candidate, out message)) return false;
            Commit(candidate);
            return true;
        }

        // Freie Länge an einem Wandende, die von angeschlossenen Wänden belegt wird.
        public static float EndMargin(FloorPlanState plan, PlanWall wall, bool atStart)
        {
            var point = atStart ? wall.path.start : wall.path.end;
            var inward = atStart ? wall.path.Tangent(0) : -wall.path.Tangent(1);
            float margin = 0;
            foreach (var other in plan.walls)
            {
                if (other.id == wall.id) continue;
                bool otherStart = Vector2.Distance(other.path.start, point) < Tolerance;
                if (!otherStart && Vector2.Distance(other.path.end, point) >= Tolerance) continue;
                var away = otherStart ? other.path.Tangent(0) : -other.path.Tangent(1);
                float sin = Mathf.Abs(Cross(inward, away)), cos = Mathf.Abs(Vector2.Dot(inward, away));
                // Gerade Fortsetzung belegt nichts; schräge Anschlüsse ragen um ihren Gehrungsanteil in die Wand.
                if (sin < .1f) continue;
                margin = Mathf.Max(margin, other.thickness / 2 / sin + wall.thickness / 2 * cos / sin);
            }
            return margin;
        }

        static string OpeningError(FloorPlanState plan, PlanOpening opening)
        {
            if (opening == null || string.IsNullOrEmpty(opening.id) || !Enum.IsDefined(typeof(OpeningKind), opening.kind))
                return "Eine Öffnung hat keine gültige ID oder Art.";
            string label = opening.Label;
            var wall = plan.walls.Find(value => value.id == opening.wallId);
            if (wall == null) return $"{label} gehört zu keiner vorhandenen Wand.";
            if (!Finite(opening.start) || !Finite(opening.width) || !Finite(opening.sill) || !Finite(opening.height))
                return $"{label}: Maße müssen endliche Zahlen sein.";
            if (opening.width < MinOpeningSize - .0001f || opening.height < MinOpeningSize - .0001f)
                return $"{label}: Breite und Höhe müssen mindestens {M(MinOpeningSize)} m betragen.";
            if (!Centimeter(opening.width) || !Centimeter(opening.height) || !Centimeter(opening.sill))
                return $"{label}: Breite, Höhe und Brüstung werden auf 0,01 m genau angegeben.";
            float length = wall.path.Length;
            float from = EndMargin(plan, wall, true) + OpeningGap, to = length - EndMargin(plan, wall, false) - OpeningGap;
            if (opening.start < from - Tolerance || opening.End > to + Tolerance)
                return to - from < opening.width
                    ? $"{label} ist zu breit für diese Wand. Höchstens {M(Mathf.Max(0, to - from))} m sind frei."
                    : $"{label} reicht über das Wandende oder in eine angeschlossene Wand. Abstand vom Wandanfang zwischen {M(from)} und {M(to - opening.width)} m wählen.";
            float bottom = wall.bottom, top = wall.bottom + wall.height;
            if (opening.kind == OpeningKind.Window && opening.sill < bottom + OpeningGap - Tolerance)
                return "Fenster benötigt eine Brüstung über der Wandunterkante. Für eine bodentiefe Öffnung eine Tür verwenden.";
            if (opening.sill < bottom - Tolerance) return $"{label} beginnt unterhalb der Wandunterkante.";
            if (opening.Top > top - OpeningGap + Tolerance)
                return $"{label} passt nicht in die Wandhöhe. Oberkante höchstens {M(top - OpeningGap)} m (Wand endet bei {M(top)} m).";
            foreach (var other in plan.openings)
                if (other != opening && other.wallId == opening.wallId &&
                    opening.start < other.End + OpeningGap - Tolerance && other.start < opening.End + OpeningGap - Tolerance)
                    return $"{label} überschneidet oder berührt eine andere Öffnung in derselben Wand.";
            return null;
        }
        static string M(float value) => value.ToString("0.00", CultureInfo.GetCultureInfo("de-DE"));
        static bool Centimeter(float value) => Mathf.Abs(value * 100 - Mathf.Round(value * 100)) < .01f;

        FloorPlanState Working()
        {
            var copy = state.Copy();
            copy.openings ??= new List<PlanOpening>();
            return copy;
        }

        void Commit(FloorPlanState candidate)
        {
            candidate.revision = state.revision + 1;
            state = candidate;
            Changed?.Invoke();
        }

        static bool Insert(FloorPlanState candidate, PlanWall added, out string message)
        {
            foreach (var wall in candidate.walls)
                if (Covers(wall.path, added.path))
                {
                    if (Mathf.Abs(wall.thickness - added.thickness) > Tolerance || Mathf.Abs(wall.height - added.height) > Tolerance)
                        return Fail("Hier liegt bereits eine Wand mit anderen Maßen.", out message);
                    return Fail("Diese Wand ist bereits vorhanden; es wurde kein Duplikat angelegt.", out message);
                }
            var newCuts = new List<float> { 0, 1 };
            var cuts = new Dictionary<string, List<float>>();
            foreach (var wall in candidate.walls)
            {
                var values = new List<float> { 0, 1 };
                Intersections(added.path, wall.path, newCuts, values);
                cuts[wall.id] = values;
            }
            var pieces = Pieces(added, newCuts);
            bool addedAnything = false;
            foreach (var piece in pieces)
            {
                bool duplicate = false;
                foreach (var existing in candidate.walls)
                {
                    if (!Covers(existing.path, piece.path)) continue;
                    if (Mathf.Abs(existing.thickness - added.thickness) > Tolerance || Mathf.Abs(existing.height - added.height) > Tolerance)
                        return Fail("Hier liegt bereits eine Wand mit anderen Maßen. Die vorhandene Wand auswählen und bearbeiten.", out message);
                    duplicate = true;
                    break;
                }
                if (!duplicate) addedAnything = true;
            }
            if (!addedAnything) return Fail("Diese Wand ist bereits vorhanden; es wurde kein Duplikat angelegt.", out message);
            var result = new List<PlanWall>();
            foreach (var wall in candidate.walls)
            {
                var split = Pieces(wall, cuts[wall.id]);
                if (!Reassign(candidate.openings, wall, split, out message)) return false;
                result.AddRange(split);
            }
            if (!Reassign(candidate.openings, added, pieces, out message)) return false;
            foreach (var piece in pieces)
                if (!result.Any(existing => Covers(existing.path, piece.path))) result.Add(piece);
            candidate.walls = result;
            message = "";
            return true;
        }

        // Türen und Fenster wandern beim Teilen auf die Teilwand, die sie vollständig enthält.
        static bool Reassign(List<PlanOpening> openings, PlanWall wall, List<PlanWall> pieces, out string message)
        {
            message = "";
            if (openings == null || pieces.Count == 0) return true;
            foreach (var opening in openings.Where(value => value.wallId == wall.id))
            {
                float offset = 0;
                PlanWall target = null;
                foreach (var piece in pieces)
                {
                    float length = piece.path.Length;
                    if (opening.start >= offset - Tolerance && opening.End <= offset + length + Tolerance) { target = piece; break; }
                    offset += length;
                }
                if (target == null)
                    return Fail($"Der neue Anschluss schneidet eine {(opening.kind == OpeningKind.Window ? "Fensteröffnung" : "Türöffnung")}. Anschluss verschieben oder die Öffnung zuerst versetzen.", out message);
                opening.wallId = target.id;
                opening.start -= offset;
            }
            return true;
        }

        static List<PlanWall> Pieces(PlanWall wall, List<float> cuts)
        {
            var sorted = cuts.OrderBy(value => value).Aggregate(new List<float>(), (list, value) =>
            {
                if (list.Count == 0 || value - list[list.Count - 1] > .00001f) list.Add(value);
                return list;
            });
            var result = new List<PlanWall>();
            for (int i = 1; i < sorted.Count; i++)
            {
                var piece = wall.Copy();
                piece.path = wall.path.Slice(sorted[i - 1], sorted[i]);
                if (piece.path.Length < .000001f) continue;
                if (result.Count > 0) piece.id = Guid.NewGuid().ToString("N");
                result.Add(piece);
            }
            return result;
        }

        static bool Covers(WallPath outer, WallPath inner)
        {
            if (!outer.curved && !inner.curved)
                return Distance(inner.start, outer.start, outer.end) < Tolerance && Distance(inner.end, outer.start, outer.end) < Tolerance;
            float from = NearestParameter(outer, inner.start), to = NearestParameter(outer, inner.end);
            for (int i = 0; i <= 8; i++)
                if (Vector2.Distance(outer.Point(Mathf.Lerp(from, to, i / 8f)), inner.Point(i / 8f)) > Tolerance) return false;
            return true;
        }
        public static float NearestParameter(WallPath path, Vector2 point)
        {
            float best = 0, distance = float.MaxValue;
            for (int i = 0; i < path.Steps; i++)
            {
                var a = path.Point((float)i / path.Steps); var direction = path.Point((i + 1f) / path.Steps) - a;
                float fraction = direction.sqrMagnitude < .00000001f ? 0 : Mathf.Clamp01(Vector2.Dot(point - a, direction) / direction.sqrMagnitude);
                float candidate = (i + fraction) / path.Steps;
                float d = Vector2.Distance(path.Point(candidate), point);
                if (d < distance) { distance = d; best = candidate; }
            }
            for (int i = 0; i < 5; i++)
            {
                var derivative = path.Derivative(best);
                if (derivative.sqrMagnitude < .00000001f) break;
                best = Mathf.Clamp01(best - Vector2.Dot(path.Point(best) - point, derivative) / derivative.sqrMagnitude);
            }
            return best;
        }

        static void Intersections(WallPath a, WallPath b, List<float> aCuts, List<float> bCuts)
        {
            for (int i = 0; i < a.Steps; i++)
                for (int j = 0; j < b.Steps; j++)
                {
                    var p = a.Point((float)i / a.Steps); var r = a.Point((i + 1f) / a.Steps) - p;
                    var q = b.Point((float)j / b.Steps); var s = b.Point((j + 1f) / b.Steps) - q;
                    float cross = Cross(r, s);
                    if (Mathf.Abs(cross) > .0000001f)
                    {
                        float t = Cross(q - p, s) / cross, u = Cross(q - p, r) / cross;
                        if (t >= -.00001f && t <= 1.00001f && u >= -.00001f && u <= 1.00001f)
                        {
                            float ta = (i + Mathf.Clamp01(t)) / a.Steps, tb = (j + Mathf.Clamp01(u)) / b.Steps;
                            for (int iteration = 0; iteration < 6; iteration++)
                            {
                                var difference = a.Point(ta) - b.Point(tb);
                                var da = a.Derivative(ta); var db = b.Derivative(tb);
                                float determinant = Cross(da, db);
                                if (Mathf.Abs(determinant) < .0000001f) break;
                                ta = Mathf.Clamp01(ta - Cross(difference, db) / determinant);
                                tb = Mathf.Clamp01(tb - Cross(difference, da) / determinant);
                            }
                            aCuts.Add(ta);
                            bCuts.Add(tb);
                        }
                    }
                    else if (!a.curved && !b.curved)
                    {
                        if (Distance(p, q, q + s) < Tolerance) bCuts.Add(Mathf.Clamp01(Vector2.Dot(p - q, s) / s.sqrMagnitude));
                        if (Distance(p + r, q, q + s) < Tolerance) bCuts.Add(Mathf.Clamp01(Vector2.Dot(p + r - q, s) / s.sqrMagnitude));
                        if (Distance(q, p, p + r) < Tolerance) aCuts.Add(Mathf.Clamp01(Vector2.Dot(q - p, r) / r.sqrMagnitude));
                        if (Distance(q + s, p, p + r) < Tolerance) aCuts.Add(Mathf.Clamp01(Vector2.Dot(q + s - p, r) / r.sqrMagnitude));
                    }
                }
        }

        public static bool ValidateSnapshot(FloorPlanState candidate, out string message)
        {
            if (candidate == null || candidate.formatVersion != 1 || candidate.revision < 0 || candidate.boundary == null || candidate.walls == null)
                return Fail("Das Grundrissformat ist ungültig oder wird noch nicht unterstützt.", out message);
            if (candidate.boundary.Count < 3 || candidate.boundary.Any(path => !ValidPath(path)))
                return Fail("Zuerst eine gültige Außenkontur übernehmen.", out message);
            for (int i = 0; i < candidate.boundary.Count; i++)
                if (Vector2.Distance(candidate.boundary[i].end, candidate.boundary[(i + 1) % candidate.boundary.Count].start) > Tolerance)
                    return Fail("Die Außenkontur muss geschlossen sein.", out message);
            var polygon = Polygon(candidate);
            if (Mathf.Abs(Area(polygon)) < .01f || !SimplePolygon(polygon))
                return Fail("Die Außenkontur darf sich nicht schneiden und muss eine Fläche einschließen.", out message);
            if (candidate.walls.Any(wall => wall == null || string.IsNullOrEmpty(wall.id) || !Finite(wall.bottom) || Mathf.Abs(wall.bottom) > CoordinateLimit) ||
                candidate.walls.Select(wall => wall.id).Distinct().Count() != candidate.walls.Count)
                return Fail("Die Wände benötigen eindeutige IDs und gültige Höhen.", out message);
            if (candidate.openings == null || candidate.openings.Any(opening => opening == null || string.IsNullOrEmpty(opening.id)) ||
                candidate.openings.Select(opening => opening.id).Distinct().Count() != candidate.openings.Count)
                return Fail("Türen und Fenster benötigen eindeutige IDs.", out message);
            return Validate(candidate, out message);
        }

        static bool Validate(FloorPlanState candidate, out string message)
        {
            var polygon = Polygon(candidate);
            if (candidate.walls.Any(wall => !ValidPath(wall.path) || !Dimensions(wall.thickness, wall.height) || !InsidePath(wall.path, polygon)))
                return Fail("Die Änderung passt nicht in die Außenkontur. Der letzte gültige Grundriss bleibt erhalten.", out message);
            foreach (var opening in candidate.openings ?? new List<PlanOpening>())
            {
                string error = OpeningError(candidate, opening);
                if (error != null) return Fail(error + " Der letzte gültige Grundriss bleibt erhalten.", out message);
            }
            message = "";
            return true;
        }
        static bool ValidPath(WallPath path)
        {
            if (path == null || !ValidPoint(path.start) || !ValidPoint(path.end) ||
                (path.curved && (!ValidPoint(path.control1) || !ValidPoint(path.control2)))) return false;
            if (path.Length < .0099f) return false;
            var samples = new List<Vector2>();
            for (int i = 0; i <= path.Steps; i++) samples.Add(path.Point((float)i / path.Steps));
            for (int i = 0; i < samples.Count - 1; i++)
                for (int j = i + 2; j < samples.Count - 1; j++)
                    if (SegmentsCross(samples[i], samples[i + 1], samples[j], samples[j + 1]) || SegmentsOverlap(samples[i], samples[i + 1], samples[j], samples[j + 1])) return false;
            return true;
        }
        static bool InsidePath(WallPath path, List<Vector2> polygon)
        {
            for (int i = 0; i < path.Steps; i++)
            {
                var a = path.Point((float)i / path.Steps); var b = path.Point((i + 1f) / path.Steps);
                if (!Contains(polygon, a) || !Contains(polygon, b) || !Contains(polygon, (a + b) / 2)) return false;
                for (int edge = 0; edge < polygon.Count; edge++)
                    if (SegmentsCross(a, b, polygon[edge], polygon[(edge + 1) % polygon.Count])) return false;
            }
            return true;
        }
        public static List<Vector2> Polygon(FloorPlanState plan)
        {
            var points = new List<Vector2>();
            foreach (var path in plan.boundary)
                for (int i = 0; i < path.Steps; i++) points.Add(path.Point((float)i / path.Steps));
            return points;
        }
        public static bool Contains(IReadOnlyList<Vector2> polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                if (Distance(point, polygon[j], polygon[i]) < Tolerance) return true;
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x) inside = !inside;
            }
            return inside;
        }
        public static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return Vector2.Distance(p, a + d * (d.sqrMagnitude < .00000001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)));
        }
        public static float Distance(WallPath path, Vector2 point)
        {
            float distance = float.MaxValue;
            for (int i = 0; i < path.Steps; i++) distance = Mathf.Min(distance, Distance(point, path.Point((float)i / path.Steps), path.Point((i + 1f) / path.Steps)));
            return distance;
        }
        static bool SimplePolygon(List<Vector2> points)
        {
            for (int i = 0; i < points.Count; i++)
            {
                if (Vector2.Distance(points[i], points[(i + 1) % points.Count]) < .00001f) return false;
                for (int j = i + 1; j < points.Count; j++)
                {
                    if (j == i + 1 || (i == 0 && j == points.Count - 1)) continue;
                    var a = points[i]; var b = points[(i + 1) % points.Count];
                    var c = points[j]; var d = points[(j + 1) % points.Count];
                    if (SegmentsCross(a, b, c, d) || Distance(a, c, d) < Tolerance || Distance(c, a, b) < Tolerance) return false;
                }
            }
            return true;
        }
        static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float x = Cross(b - a, c - a), y = Cross(b - a, d - a), z = Cross(d - c, a - c), w = Cross(d - c, b - c);
            return x * y < -.0000000001f && z * w < -.0000000001f;
        }
        static bool SegmentsOverlap(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var ab = b - a; var cd = d - c;
            if (ab.sqrMagnitude < .0000000001f || cd.sqrMagnitude < .0000000001f) return false;
            if (Mathf.Abs(Cross(ab, cd)) > .00001f * ab.magnitude * cd.magnitude || Mathf.Abs(Cross(ab, c - a)) > .00001f * ab.magnitude) return false;
            float from = Vector2.Dot(c - a, ab) / ab.sqrMagnitude, to = Vector2.Dot(d - a, ab) / ab.sqrMagnitude;
            return Mathf.Min(1, Mathf.Max(from, to)) - Mathf.Max(0, Mathf.Min(from, to)) > .00001f;
        }
        public static float Area(IReadOnlyList<Vector2> points)
        {
            float sum = 0;
            for (int i = 0; i < points.Count; i++) sum += Cross(points[i], points[(i + 1) % points.Count]);
            return sum / 2;
        }
        static Vector2 CornerOffset(Vector2 incoming, Vector2 outgoing, float orientation, float halfThickness)
        {
            var a = Normal(incoming) * orientation; var b = Normal(outgoing) * orientation;
            var bisector = (a + b).normalized;
            float denominator = Vector2.Dot(bisector, b);
            return denominator < .05f ? b * halfThickness : bisector * (halfThickness / denominator);
        }
        static Vector2 Normal(Vector2 direction) => new(-direction.y, direction.x);
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static bool ValidPoint(Vector2 point) => Finite(point.x) && Finite(point.y) && Mathf.Abs(point.x) <= CoordinateLimit && Mathf.Abs(point.y) <= CoordinateLimit;
        static bool Dimensions(float thickness, float height) => Finite(thickness) && Finite(height) && thickness >= .01f && thickness <= 2 && height >= .1f && height <= 20;
        static bool Fail(string text, out string message) { message = text; return false; }
    }
}
