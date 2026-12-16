using System;
using System.Collections.Generic;
using RoomInVR.Planning;
using RoomInVR.Surfaces;
using UnityEngine;

namespace RoomInVR.Saving
{
    // Inhalt einer Speicherdatei: der Grundriss, die platzierten Möbel sowie Farben und Beläge. Als JSON auf dem Gerät abgelegt.
    // Format 1 kannte noch keine Farben und Beläge; solche Dateien werden weiter geladen, die Flächen bleiben dann ungestrichen.
    [Serializable]
    public class SavedRoom
    {
        public const int CurrentFormat = 2;
        public const int OldestFormat = 1;
        public int formatVersion = CurrentFormat;
        public FloorPlanState plan = new();
        public List<SavedFurniture> furniture = new();
        public List<SavedSurface> surfaces = new();
        public List<SavedSurfaceKind> surfacesForAll = new();
    }

    // Ein Möbelstück: Katalog-ID (FurnitureItem.Id), Position in Weltkoordinaten und Drehung um die Hochachse.
    // Der Generator legt das Stockwerk immer an dieselbe Stelle (Plan-X/Z = Welt-X/Z), daher reichen Weltkoordinaten.
    [Serializable]
    public class SavedFurniture
    {
        public string item;
        public Vector3 position;
        public float yaw;
    }

    // Eine einzeln gestrichene Fläche: Slot-ID (PaintableSurface.SlotId, z. B. Wand-ID und Seite) und Belag-ID (SurfaceFinish.Id).
    // Wand-IDs stammen aus dem Grundriss und bleiben beim Speichern erhalten, daher passt die Farbe nach dem Laden wieder.
    [Serializable]
    public class SavedSurface
    {
        public string surface;
        public string finish;
    }

    // Ein Belag aus „Alle Wände“, „Ganzer Boden“ oder „Ganze Decke“.
    [Serializable]
    public class SavedSurfaceKind
    {
        public SurfaceKind kind;
        public string finish;
    }
}
