using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoomInVR.Placement;
using RoomInVR.Planning;
using RoomInVR.Surfaces;
using UnityEngine;

namespace RoomInVR.Saving
{
    // Speichert Grundriss, Möbel sowie Farben und Beläge in festen Speicherplätzen unter Application.persistentDataPath
    // (auf der Quest im App-Speicher). Fehlende Referenzen sucht das System selbst in der Szene,
    // damit es ohne Szenenänderung vom Grundrisseditor angelegt werden kann.
    public class RoomSaveSystem : MonoBehaviour
    {
        public const int SlotCount = 3;
        [SerializeField] FloorPlanDocument document;
        [SerializeField] RoomLayout layout;
        [SerializeField] FurnitureCatalog catalog;
        [SerializeField] RoomSurfaces surfaces;
        [SerializeField] SurfaceCatalog surfaceCatalog;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Raeume");
        public static string SlotPath(int slot) => Path.Combine(Folder, $"raum-{slot + 1}.json");

        void Awake() => ResolveReferences();

        void ResolveReferences()
        {
            if (!document) document = FindAnyObjectByType<FloorPlanDocument>(FindObjectsInactive.Include);
            if (!layout) layout = FindAnyObjectByType<RoomLayout>(FindObjectsInactive.Include);
            if (!catalog)
            {
                var menu = FindAnyObjectByType<FurnitureCatalogMenu>(FindObjectsInactive.Include);
                if (menu) catalog = menu.Catalog;
            }
            if (!surfaces) surfaces = FindAnyObjectByType<RoomSurfaces>(FindObjectsInactive.Include);
            if (!surfaceCatalog)
            {
                var menu = FindAnyObjectByType<RoomSurfaceMenu>(FindObjectsInactive.Include);
                if (menu) surfaceCatalog = menu.Catalog;
            }
        }

        public bool HasSave(int slot) => ValidSlot(slot) && File.Exists(SlotPath(slot));

        public string Describe(int slot)
        {
            if (!HasSave(slot)) return $"Platz {slot + 1}\nleer";
            return $"Platz {slot + 1}\n{File.GetLastWriteTime(SlotPath(slot)):dd.MM. HH:mm}";
        }

        public bool Save(int slot, out string message)
        {
            ResolveReferences();
            if (!ValidSlot(slot)) return Fail("Unbekannter Speicherplatz.", out message);
            if (!document) return Fail("Kein Grundriss in der Szene gefunden.", out message);
            var room = Capture();
            try
            {
                WriteRoom(SlotPath(slot), room);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return Fail($"Speichern fehlgeschlagen: {exception.Message}", out message);
            }
            message = $"Raum auf Platz {slot + 1} gespeichert: {room.plan.walls.Count} Wände, {room.plan.openings.Count} Öffnungen, {room.furniture.Count} Möbel, {Painted(room)} Farben und Beläge.";
            return true;
        }

        public bool Load(int slot, out string message)
        {
            ResolveReferences();
            if (!ValidSlot(slot)) return Fail("Unbekannter Speicherplatz.", out message);
            if (!HasSave(slot)) return Fail($"Platz {slot + 1} ist leer.", out message);
            string json;
            try { json = File.ReadAllText(SlotPath(slot)); }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return Fail($"Laden fehlgeschlagen: {exception.Message}", out message);
            }
            if (!TryParse(json, out var room, out message)) return false;
            if (!Apply(room, out message)) return false;
            message = $"Platz {slot + 1} geladen. " + message;
            return true;
        }

        public SavedRoom Capture()
        {
            ResolveReferences();
            var room = new SavedRoom { plan = document.Model.Snapshot };
            if (layout)
                room.furniture = layout.Furniture
                    .Where(piece => piece && piece.Item)
                    .Select(piece => new SavedFurniture { item = piece.Item.Id, position = piece.transform.position, yaw = piece.Yaw })
                    .ToList();
            if (surfaces)
            {
                room.surfaces = surfaces.PaintedSlots
                    .Where(slot => slot.finish)
                    .Select(slot => new SavedSurface { surface = slot.slotId, finish = slot.finish.Id })
                    .ToList();
                room.surfacesForAll = surfaces.PaintedKinds
                    .Where(kind => kind.finish)
                    .Select(kind => new SavedSurfaceKind { kind = kind.kind, finish = kind.finish.Id })
                    .ToList();
            }
            return room;
        }

        // Lädt zuerst den Grundriss. Nur wenn er gültig ist, werden die Möbel ersetzt.
        public bool Apply(SavedRoom room, out string message)
        {
            ResolveReferences();
            if (!document) return Fail("Kein Grundriss in der Szene gefunden.", out message);
            if (!document.Model.Load(room.plan, out message)) return false;
            int placed = 0, missing = 0;
            if (layout)
            {
                layout.Clear();
                foreach (var saved in room.furniture ?? new List<SavedFurniture>())
                {
                    var item = catalog ? catalog.Find(saved?.item) : null;
                    if (item == null || !Finite(saved.position) || !FloorPlanModel.Finite(saved.yaw)) { missing++; continue; }
                    if (layout.Spawn(item, saved.position, saved.yaw)) placed++;
                    else missing++;
                }
            }
            else missing = room.furniture?.Count ?? 0;
            int painted = 0, missingFinishes = 0;
            if (surfaces)
            {
                var slots = (room.surfaces ?? new List<SavedSurface>()).Where(saved => saved != null)
                    .Select(saved => (saved.surface, FindFinish(saved.finish))).ToList();
                var kinds = (room.surfacesForAll ?? new List<SavedSurfaceKind>()).Where(saved => saved != null)
                    .Select(saved => (saved.kind, FindFinish(saved.finish))).ToList();
                painted = surfaces.Restore(slots, kinds);
                missingFinishes = slots.Count + kinds.Count - painted;
            }
            else missingFinishes = Painted(room);
            message = $"{room.plan.walls.Count} Wände, {placed} Möbel, {painted} Farben und Beläge." +
                (missing > 0 ? $" {missing} Möbel nicht gefunden." : "") +
                (missingFinishes > 0 ? $" {missingFinishes} Farben oder Beläge nicht gefunden." : "") +
                " Stockwerk erzeugen, um den Raum zu begehen.";
            return true;
        }

        public static string ToJson(SavedRoom room) => JsonUtility.ToJson(room, true);

        public static bool TryParse(string json, out SavedRoom room, out string message)
        {
            room = null;
            try { room = JsonUtility.FromJson<SavedRoom>(json); }
            catch (ArgumentException) { }
            if (room == null || room.plan == null) return Fail("Die Speicherdatei ist beschädigt.", out message);
            if (room.formatVersion < SavedRoom.OldestFormat || room.formatVersion > SavedRoom.CurrentFormat)
                return Fail($"Die Speicherdatei hat Format {room.formatVersion}; unterstützt werden die Formate {SavedRoom.OldestFormat} bis {SavedRoom.CurrentFormat}.", out message);
            // Ältere Dateien haben noch keine Listen für Farben und Beläge.
            room.furniture ??= new List<SavedFurniture>();
            room.surfaces ??= new List<SavedSurface>();
            room.surfacesForAll ??= new List<SavedSurfaceKind>();
            message = "";
            return true;
        }

        // Erst vollständig in eine Hilfsdatei im selben Ordner schreiben und auf den Datenträger bringen,
        // dann in einem Schritt an ihren Platz setzen. Ein Abbruch hinterlässt so entweder den alten oder den
        // neuen Speicherstand, nie eine halb geschriebene Datei. Eine Hilfsdatei von einem früheren Abbruch
        // wird einfach überschrieben.
        public static void WriteRoom(string path, SavedRoom room)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".tmp";
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false)))
            {
                writer.Write(ToJson(room));
                writer.Flush();
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        SurfaceFinish FindFinish(string id) => surfaceCatalog ? surfaceCatalog.Find(id) : null;
        static int Painted(SavedRoom room) => (room.surfaces?.Count ?? 0) + (room.surfacesForAll?.Count ?? 0);
        static bool ValidSlot(int slot) => slot >= 0 && slot < SlotCount;
        static bool Finite(Vector3 value) => FloorPlanModel.Finite(value.x) && FloorPlanModel.Finite(value.y) && FloorPlanModel.Finite(value.z);
        static bool Fail(string text, out string message) { message = text; return false; }
    }
}
